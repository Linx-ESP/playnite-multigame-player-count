using System;
using System.Threading;
using System.Threading.Tasks;
using Playnite.SDK.Models;

namespace MultiGamePlayerCounts.Providers
{
    public interface IPlayerCountProvider : IDisposable
    {
        bool IsGameEligible(Game game);

        Task<PlayerCountResult> GetPlayerCountAsync(
            Game game,
            bool forceRefresh,
            CancellationToken cancellationToken);
    }

    public sealed class PlayerCountResult
    {
        public PlayerCountResult(
            string sourceName,
            string metricName,
            string gameName,
            long? playerCount,
            int? listingCount,
            DateTimeOffset retrievedAt,
            string message)
        {
            SourceName = sourceName;
            MetricName = metricName;
            GameName = gameName;
            PlayerCount = playerCount;
            ListingCount = listingCount;
            RetrievedAt = retrievedAt;
            Message = message;
        }

        public string SourceName { get; }

        public string MetricName { get; }

        public string GameName { get; }

        public long? PlayerCount { get; }

        public int? ListingCount { get; }

        public DateTimeOffset RetrievedAt { get; }

        public string Message { get; }

        public bool HasCount => PlayerCount.HasValue;
    }
}
