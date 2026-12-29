using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace MultiGamePlayerCounts.Providers
{
    internal static class RecompNiteGameMappings
    {
        private const string ResourceName =
            "MultiGamePlayerCounts.Providers.RecompNiteGameMappings.txt";
        private static readonly Dictionary<string, string> Mappings = Load();

        public static List<string> FindGameIds(IEnumerable<string> gameUrls)
        {
            var gameIds = new List<string>();
            if (gameUrls == null)
            {
                return gameIds;
            }

            foreach (var gameUrl in gameUrls)
            {
                if (TryNormalizeGithubUrl(gameUrl, out var normalizedUrl)
                    && Mappings.TryGetValue(normalizedUrl, out var gameId)
                    && !gameIds.Contains(gameId, StringComparer.OrdinalIgnoreCase))
                {
                    gameIds.Add(gameId);
                }
            }

            return gameIds;
        }

        private static Dictionary<string, string> Load()
        {
            using (var stream = typeof(RecompNiteGameMappings).GetTypeInfo()
                .Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException(
                        $"The embedded RecompNite mappings resource '{ResourceName}' was not found.");
                }

                using (var reader = new StreamReader(stream))
                {
                    if (!GameMappingParser.TryParse(
                        reader.ReadToEnd(),
                        out var mappings,
                        out var errors,
                        "GitHub URL"))
                    {
                        throw new FormatException(
                            "The embedded RecompNite mappings are invalid:"
                            + Environment.NewLine
                            + string.Join(Environment.NewLine, errors.ToArray()));
                    }

                    var normalizedMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var mapping in mappings)
                    {
                        if (!TryNormalizeGithubUrl(mapping.Key, out var normalizedUrl))
                        {
                            errors.Add($"GitHub URL '{mapping.Key}' must be an HTTPS URL on github.com.");
                            continue;
                        }

                        if (normalizedMappings.ContainsKey(normalizedUrl))
                        {
                            errors.Add($"GitHub URL '{mapping.Key}' duplicates another URL after normalization.");
                            continue;
                        }

                        normalizedMappings.Add(normalizedUrl, mapping.Value);
                    }

                    if (errors.Count > 0)
                    {
                        throw new FormatException(
                            "The embedded RecompNite mappings are invalid:"
                            + Environment.NewLine
                            + string.Join(Environment.NewLine, errors.ToArray()));
                    }

                    return normalizedMappings;
                }
            }
        }

        private static bool TryNormalizeGithubUrl(string url, out string normalizedUrl)
        {
            normalizedUrl = null;
            if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri)
                || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, System.StringComparison.OrdinalIgnoreCase)
                || !string.Equals(uri.Host, "github.com", System.StringComparison.OrdinalIgnoreCase)
                || !uri.IsDefaultPort)
            {
                return false;
            }

            var path = uri.GetComponents(UriComponents.Path, UriFormat.UriEscaped).Trim('/');
            if (path.Length == 0)
            {
                return false;
            }

            normalizedUrl = "https://github.com/" + path;
            return true;
        }
    }
}
