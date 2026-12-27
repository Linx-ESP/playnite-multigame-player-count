using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MultiGamePlayerCounts.Providers
{
    internal sealed class InfinityMpApiClient : IDisposable
    {
        private static readonly Uri BaseUri = new Uri("https://beholder.anarqz.dev/");
        private static readonly TimeSpan GameDirectoryCacheDuration = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ListingsCacheDuration = TimeSpan.FromSeconds(30);

        private readonly HttpClient httpClient;
        private readonly object cacheLock = new object();
        private readonly Dictionary<string, CachedValue<ListingsResponse>> listingsCache =
            new Dictionary<string, CachedValue<ListingsResponse>>(StringComparer.OrdinalIgnoreCase);
        private CachedValue<GameDirectoryResponse> gameDirectoryCache;

        public InfinityMpApiClient()
        {
            httpClient = new HttpClient
            {
                BaseAddress = BaseUri,
                Timeout = TimeSpan.FromSeconds(15)
            };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MultiGamePlayerCounts/0.1.0");
        }

        public async Task<IReadOnlyList<InfinityGame>> GetGamesAsync(
            bool forceRefresh,
            CancellationToken cancellationToken)
        {
            lock (cacheLock)
            {
                if (!forceRefresh && IsFresh(gameDirectoryCache))
                {
                    return gameDirectoryCache.Value.Items;
                }
            }

            var response = await GetJsonAsync<GameDirectoryResponse>("v2/games", cancellationToken)
                .ConfigureAwait(false);
            if (response.Items == null)
            {
                throw new InvalidDataException("InfinityMP returned a game directory without an items list.");
            }

            lock (cacheLock)
            {
                gameDirectoryCache = new CachedValue<GameDirectoryResponse>(
                    response,
                    DateTimeOffset.UtcNow.Add(GameDirectoryCacheDuration));
            }

            return response.Items;
        }

        public async Task<ListingsResponse> GetListingsAsync(
            string gameId,
            bool forceRefresh,
            CancellationToken cancellationToken)
        {
            lock (cacheLock)
            {
                if (!forceRefresh
                    && listingsCache.TryGetValue(gameId, out var cached)
                    && IsFresh(cached))
                {
                    return cached.Value;
                }
            }

            var escapedGameId = Uri.EscapeDataString(gameId);
            var response = await GetJsonAsync<ListingsResponse>(
                    $"v2/{escapedGameId}/listings",
                    cancellationToken)
                .ConfigureAwait(false);
            if (response.Items == null)
            {
                throw new InvalidDataException("InfinityMP returned a game listing without an items list.");
            }

            lock (cacheLock)
            {
                listingsCache[gameId] = new CachedValue<ListingsResponse>(
                    response,
                    DateTimeOffset.UtcNow.Add(ListingsCacheDuration));
            }

            return response;
        }

        public void Dispose()
        {
            httpClient.Dispose();
        }

        private async Task<T> GetJsonAsync<T>(string relativeUri, CancellationToken cancellationToken)
        {
            using (var response = await httpClient.GetAsync(relativeUri, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var serializer = new DataContractJsonSerializer(typeof(T));
                    var result = serializer.ReadObject(stream);
                    if (result is T typedResult)
                    {
                        return typedResult;
                    }
                }
            }

            throw new SerializationException("InfinityMP returned an empty or invalid JSON response.");
        }

        private static bool IsFresh<T>(CachedValue<T> cachedValue)
        {
            return cachedValue != null && cachedValue.ExpiresAt > DateTimeOffset.UtcNow;
        }

        private sealed class CachedValue<T>
        {
            public CachedValue(T value, DateTimeOffset expiresAt)
            {
                Value = value;
                ExpiresAt = expiresAt;
            }

            public T Value { get; }

            public DateTimeOffset ExpiresAt { get; }
        }
    }

    [DataContract]
    internal sealed class GameDirectoryResponse
    {
        [DataMember(Name = "items", IsRequired = true)]
        public List<InfinityGame> Items { get; set; }
    }

    [DataContract]
    internal sealed class InfinityGame
    {
        [DataMember(Name = "id", IsRequired = true)]
        public string Id { get; set; }

        [DataMember(Name = "title", IsRequired = true)]
        public string Title { get; set; }

        [DataMember(Name = "aliases")]
        public List<string> Aliases { get; set; }
    }

    [DataContract]
    internal sealed class ListingsResponse
    {
        [DataMember(Name = "items", IsRequired = true)]
        public List<ServerListing> Items { get; set; }
    }

    [DataContract]
    internal sealed class ServerListing
    {
        [DataMember(Name = "players", IsRequired = true)]
        public int Players { get; set; }
    }
}
