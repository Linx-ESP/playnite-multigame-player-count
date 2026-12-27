using System;
using System.Collections.Generic;
using MultiGamePlayerCounts.Providers;
using Playnite.SDK;

namespace MultiGamePlayerCounts.Settings
{
    public sealed class PluginSettings : ISettings
    {
        private string previousGameMappings;
        private bool previousEnableRecompNiteAutoMapping;

        public string GameMappings { get; set; } = string.Empty;

        public bool EnableRecompNiteAutoMapping { get; set; } = true;

        internal Plugin Plugin { get; set; }

        public void BeginEdit()
        {
            previousGameMappings = GameMappings;
            previousEnableRecompNiteAutoMapping = EnableRecompNiteAutoMapping;
        }

        public void CancelEdit()
        {
            GameMappings = previousGameMappings ?? string.Empty;
            EnableRecompNiteAutoMapping = previousEnableRecompNiteAutoMapping;
        }

        public void EndEdit()
        {
            Plugin?.SavePluginSettings(this);
            previousGameMappings = GameMappings;
            previousEnableRecompNiteAutoMapping = EnableRecompNiteAutoMapping;
        }

        public bool VerifySettings(out List<string> errors)
        {
            return GameMappingParser.TryParse(GameMappings, out _, out errors);
        }
    }
}
