using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace MultiGamePlayerCounts.Providers
{
    internal static class RecompNiteGameMappings
    {
        private const string ResourceName =
            "MultiGamePlayerCounts.Providers.RecompNiteGameMappings.txt";
        private static readonly Dictionary<string, string> Mappings = Load();

        public static string FindGameId(string gameName)
        {
            if (string.IsNullOrWhiteSpace(gameName))
            {
                return null;
            }

            return Mappings.TryGetValue(gameName.Trim(), out var gameId) ? gameId : null;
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
                    if (!GameMappingParser.TryParse(reader.ReadToEnd(), out var mappings, out var errors))
                    {
                        throw new FormatException(
                            "The embedded RecompNite mappings are invalid:"
                            + Environment.NewLine
                            + string.Join(Environment.NewLine, errors.ToArray()));
                    }

                    return mappings;
                }
            }
        }
    }
}
