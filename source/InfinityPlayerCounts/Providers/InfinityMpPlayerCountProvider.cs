using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK.Models;

namespace InfinityPlayerCounts.Providers
{
    public sealed class InfinityMpPlayerCountProvider : IPlayerCountProvider
    {
        private const string SourceName = "InfinityMP";
        private const string MetricName = "Players in listed servers and rooms";
        private static readonly Guid RecompNitePluginId = new Guid("6fd4556b-d593-4b98-b932-c8c149fcb888");
        private readonly InfinityMpApiClient apiClient;
        private readonly Func<string> getGameMappings;

        public InfinityMpPlayerCountProvider(Func<string> getGameMappings) : this(new InfinityMpApiClient(), getGameMappings)
        {
        }

        internal InfinityMpPlayerCountProvider(InfinityMpApiClient apiClient, Func<string> getGameMappings)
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

            return game.PluginId == RecompNitePluginId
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

            var mappedId = GameMappingParser.FindGameId(getGameMappings(), game.Name);
            var isRecompNiteGame = game.PluginId == RecompNitePluginId;
            if (!isRecompNiteGame && mappedId == null)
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

            var directory = await apiClient.GetGamesAsync(forceRefresh, cancellationToken).ConfigureAwait(false);
            var matches = FindMatches(directory, mappedId ?? game.Name);

            if (matches.Count == 0)
            {
                return new PlayerCountResult(
                    SourceName,
                    MetricName,
                    game.Name,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    mappedId == null
                        ? "No matching InfinityMP game was found."
                        : $"The configured InfinityMP game ID '{mappedId}' was not found.");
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
