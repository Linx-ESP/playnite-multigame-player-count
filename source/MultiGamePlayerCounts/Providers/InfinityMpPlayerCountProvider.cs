using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK.Models;

namespace MultiGamePlayerCounts.Providers
{
    public sealed class InfinityMpPlayerCountProvider : IPlayerCountProvider
    {
        private const string SourceName = "InfinityMP";
        private const string MetricName = "Players in listed servers and rooms";
        private static readonly Guid RecompNitePluginId = new Guid("6fd4556b-d593-4b98-b932-c8c149fcb888");
        private readonly InfinityMpApiClient apiClient;
        private readonly Func<string> getGameMappings;

        public InfinityMpPlayerCountProvider(Func<string> getGameMappings)
            : this(new InfinityMpApiClient(), getGameMappings)
        {
        }

        internal InfinityMpPlayerCountProvider(
            InfinityMpApiClient apiClient,
            Func<string> getGameMappings)
        {
            this.apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            this.getGameMappings = getGameMappings ?? throw new ArgumentNullException(nameof(getGameMappings));
        }

        public bool IsGameEligible(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (FindLinkedGameId(game) != null)
            {
                return true;
            }

            if (game.PluginId == RecompNitePluginId)
            {
                return RecompNiteGameMappings.FindGameIds(GetGameUrls(game)).Count > 0;
            }

            return GameMappingParser.FindGameId(getGameMappings(), game.Name) != null;
        }

        public async Task<PlayerCountResult> GetPlayerCountAsync(
            Game game,
            bool forceRefresh,
            CancellationToken cancellationToken)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var linkedGameId = FindLinkedGameId(game);
            var isRecompNiteGame = game.PluginId == RecompNitePluginId;
            var recompNiteMappedIds = linkedGameId == null && isRecompNiteGame
                ? RecompNiteGameMappings.FindGameIds(GetGameUrls(game))
                : new List<string>();
            if (recompNiteMappedIds.Count > 1)
            {
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    "This RecompNite game's GitHub links map to multiple InfinityMP game IDs.");
            }

            var mappedId = linkedGameId == null && !isRecompNiteGame
                ? GameMappingParser.FindGameId(getGameMappings(), game.Name)
                : null;
            var recompNiteMappedId = recompNiteMappedIds.FirstOrDefault();
            if (linkedGameId == null && recompNiteMappedId == null && mappedId == null)
            {
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    "This game has no matching InfinityMP app link, mapped RecompNite GitHub URL, or manual mapping.");
            }

            var configuredGameId = linkedGameId ?? recompNiteMappedId ?? mappedId;
            var directory = await apiClient.GetGamesAsync(forceRefresh, cancellationToken).ConfigureAwait(false);
            var matches = directory.Where(candidate => IsMatch(configuredGameId, candidate.Id)).ToList();

            if (matches.Count == 0)
            {
                var message = linkedGameId != null
                    ? $"The InfinityMP game ID '{linkedGameId}' from the game link was not found."
                    : recompNiteMappedId != null
                        ? $"The InfinityMP game ID '{recompNiteMappedId}' mapped from a RecompNite GitHub URL was not found."
                        : $"The configured InfinityMP game ID '{mappedId}' was not found.";
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    message);
            }

            if (matches.Count > 1)
            {
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    "More than one InfinityMP game matches this ID.");
            }

            var listings = await apiClient.GetListingsAsync(matches[0].Id, forceRefresh, cancellationToken)
                .ConfigureAwait(false);
            var players = listings.Items.Aggregate(0L, (total, listing) => checked(total + listing.Players));

            return new PlayerCountResult(
                SourceName,
                MetricName,
                matches[0].Title,
                players,
                listings.Items.Count,
                DateTimeOffset.UtcNow,
                null);
        }

        public void Dispose()
        {
            apiClient.Dispose();
        }

        private static string FindLinkedGameId(Game game)
        {
            if (game.Links == null)
            {
                return null;
            }

            foreach (var link in game.Links)
            {
                if (link == null
                    || !Uri.TryCreate(link.Url, UriKind.Absolute, out var uri)
                    || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(uri.Host, "infinitymp.dev", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var pathSegments = uri.AbsolutePath.Split(
                    new[] { '/' },
                    StringSplitOptions.RemoveEmptyEntries);
                if (pathSegments.Length != 2
                    || !string.Equals(pathSegments[0], "apps", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var gameId = Uri.UnescapeDataString(pathSegments[1]);
                if (!string.IsNullOrWhiteSpace(gameId) && !gameId.Contains("/"))
                {
                    return gameId;
                }
            }

            return null;
        }

        private static IEnumerable<string> GetGameUrls(Game game)
        {
            return game.Links == null
                ? Enumerable.Empty<string>()
                : game.Links.Where(link => link != null).Select(link => link.Url);
        }

        private static bool IsMatch(string left, string right)
        {
            return !string.IsNullOrWhiteSpace(left)
                && !string.IsNullOrWhiteSpace(right)
                && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
