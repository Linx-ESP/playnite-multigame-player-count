using System;
using System.Collections.Generic;
using System.Windows.Controls;
using MultiGamePlayerCounts.Providers;
using MultiGamePlayerCounts.Settings;
using MultiGamePlayerCounts.Views;
using Playnite.SDK;
using Playnite.SDK.Plugins;

namespace MultiGamePlayerCounts
{
    public sealed class Plugin : GenericPlugin
    {
        private const string ElementName = "PlayerCountView";
        private const string SourceName = "MultiGamePlayerCounts";
        private static readonly Guid PluginId = new Guid("2d38a5e1-9d14-4e77-9bf5-5fbb7e15d640");
        private readonly PluginSettings settings;
        private readonly IPlayerCountProvider playerCountProvider;

        public Plugin(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };

            settings = LoadPluginSettings<PluginSettings>() ?? new PluginSettings();
            settings.Plugin = this;
            playerCountProvider = new InfinityMpPlayerCountProvider(
                () => settings.GameMappings,
                () => settings.EnableRecompNiteAutoMapping);
            AddCustomElementSupport(new AddCustomElementSupportArgs
            {
                SourceName = SourceName,
                ElementList = new List<string> { ElementName }
            });
        }

        public override Guid Id => PluginId;

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunView)
        {
            return new PluginSettingsView();
        }

        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            if (args == null || !string.Equals(args.Name, ElementName, StringComparison.Ordinal))
            {
                return null;
            }

            return new PlayerCountView(playerCountProvider);
        }

        public override void Dispose()
        {
            (playerCountProvider as IDisposable)?.Dispose();
        }
    }
}
