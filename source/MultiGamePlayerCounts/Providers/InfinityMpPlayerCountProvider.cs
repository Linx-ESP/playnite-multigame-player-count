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
        private readonly Func<bool> getRecompNiteAutoMappingEnabled;

        public InfinityMpPlayerCountProvider(
            Func<string> getGameMappings,
            Func<bool> getRecompNiteAutoMappingEnabled)
            : this(new InfinityMpApiClient(), getGameMappings, getRecompNiteAutoMappingEnabled)
        {
        }

        internal InfinityMpPlayerCountProvider(
            InfinityMpApiClient apiClient,
            Func<string> getGameMappings,
            Func<bool> getRecompNiteAutoMappingEnabled)
        {
            this.apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            this.getGameMappings = getGameMappings ?? throw new ArgumentNullException(nameof(getGameMappings));
            this.getRecompNiteAutoMappingEnabled = getRecompNiteAutoMappingEnabled
                ?? throw new ArgumentNullException(nameof(getRecompNiteAutoMappingEnabled));
        }

        public bool IsGameEligible(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var isRecompNiteGame = game.PluginId == RecompNitePluginId;
            return FindLinkedGameId(game) != null
                || (isRecompNiteGame && RecompNiteGameMappings.FindGameId(game.Name) != null)
                || (isRecompNiteGame && getRecompNiteAutoMappingEnabled())
                || GameMappingParser.FindGameId(getGameMappings(), game.Name) != null;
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
            var mappedId = linkedGameId == null
                ? GameMappingParser.FindGameId(getGameMappings(), game.Name)
                : null;
            var isRecompNiteGame = game.PluginId == RecompNitePluginId;
            var recompNiteMappedId = isRecompNiteGame
                ? RecompNiteGameMappings.FindGameId(game.Name)
                : null;
            var isRecompNiteAutoMappingEnabled = isRecompNiteGame
                && getRecompNiteAutoMappingEnabled();
            if (!isRecompNiteAutoMappingEnabled
                && recompNiteMappedId == null
                && linkedGameId == null
                && mappedId == null)
            {
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    "This game is not eligible for InfinityMP counts.");
            }

            var configuredGameId = linkedGameId ?? mappedId ?? recompNiteMappedId;
            var directory = await apiClient.GetGamesAsync(forceRefresh, cancellationToken).ConfigureAwait(false);
            var matches = configuredGameId == null
                ? FindMatches(directory, game.Name)
                : directory.Where(candidate => IsMatch(configuredGameId, candidate.Id)).ToList();

            if (matches.Count == 0)
            {
                var message = linkedGameId != null
                    ? $"The InfinityMP game ID '{linkedGameId}' from the game link was not found."
                    : mappedId != null
                        ? $"The configured InfinityMP game ID '{mappedId}' was not found."
                        : recompNiteMappedId != null
                            ? $"The hardcoded InfinityMP game ID '{recompNiteMappedId}' was not found."
                            : "No matching InfinityMP game was found.";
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
                    "More than one InfinityMP game matches this name or ID.");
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

        private static bool MatchesGame(string gameName, InfinityGame candidate)
        {
            return IsMatch(gameName, candidate.Title)
                || IsMatch(gameName, candidate.Id)
                || (candidate.Aliases != null && candidate.Aliases.Any(alias => IsMatch(gameName, alias)));
        }

        private static List<InfinityGame> FindMatches(IReadOnlyList<InfinityGame> directory, string gameNameOrId)
        {
            return directory
                .Where(candidate => MatchesGame(gameNameOrId, candidate))
                .GroupBy(candidate => candidate.Id, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
        }

        private static bool IsMatch(string left, string right)
        {
            return !string.IsNullOrWhiteSpace(left)
                && !string.IsNullOrWhiteSpace(right)
                && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
