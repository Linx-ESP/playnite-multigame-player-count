using System;
using System.Collections.Generic;
using InfinityPlayerCounts.Providers;
using Playnite.SDK;

namespace InfinityPlayerCounts.Settings
{
    public sealed class PluginSettings : ISettings
    {
        private string previousGameMappings;

        public string GameMappings { get; set; } = string.Empty;

        internal Plugin Plugin { get; set; }

        public void BeginEdit()
        {
            previousGameMappings = GameMappings;
        }

        public void CancelEdit()
        {
            GameMappings = previousGameMappings ?? string.Empty;
        }

        public void EndEdit()
        {
            Plugin?.SavePluginSettings(this);
            previousGameMappings = GameMappings;
        }

        public bool VerifySettings(out List<string> errors)
        {
            return GameMappingParser.TryParse(GameMappings, out _, out errors);
        }
    }
}
