using System;
using System.Collections.Generic;
using System.Linq;

namespace MultiGamePlayerCounts.Providers
{
    public static class GameMappingParser
    {
        public static bool TryParse(
            string text,
            out Dictionary<string, string> mappings,
            out List<string> errors,
            string keyDescription = "Playnite game name")
        {
            mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            errors = new List<string>();
            keyDescription = string.IsNullOrWhiteSpace(keyDescription) ? "mapping key" : keyDescription;

            var lines = (text ?? string.Empty).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            for (var index = 0; index < lines.Length; index++)
            {
                var line = lines[index].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0 || separatorIndex != line.LastIndexOf('='))
                {
                    errors.Add($"Line {index + 1}: use '{keyDescription} = InfinityMP game ID'.");
                    continue;
                }

                var mappingKey = line.Substring(0, separatorIndex).Trim();
                var gameId = line.Substring(separatorIndex + 1).Trim();
                if (mappingKey.Length == 0 || gameId.Length == 0)
                {
                    errors.Add($"Line {index + 1}: both the {keyDescription} and InfinityMP game ID are required.");
                    continue;
                }

                if (mappings.ContainsKey(mappingKey))
                {
                    errors.Add($"Line {index + 1}: the {keyDescription} '{mappingKey}' is mapped more than once.");
                    continue;
                }

                mappings.Add(mappingKey, gameId);
            }

            return errors.Count == 0;
        }

        public static string FindGameId(string mappingsText, string gameName)
        {
            if (!TryParse(mappingsText, out var mappings, out var errors))
            {
                throw new FormatException(string.Join(Environment.NewLine, errors.ToArray()));
            }

            return mappings.FirstOrDefault(
                mapping => string.Equals(mapping.Key, gameName, StringComparison.OrdinalIgnoreCase)).Value;
        }
    }
}
