using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using MultiGamePlayerCounts.Providers;
using Playnite.SDK;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;

namespace MultiGamePlayerCounts.Views
{
    public partial class PlayerCountView : PluginUserControl
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        private readonly IPlayerCountProvider playerCountProvider;
        private CancellationTokenSource currentLoad;

        public PlayerCountView(IPlayerCountProvider playerCountProvider)
        {
            this.playerCountProvider = playerCountProvider ?? throw new ArgumentNullException(nameof(playerCountProvider));
            InitializeComponent();
        }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            currentLoad?.Cancel();

            if (newContext == null || !playerCountProvider.IsGameEligible(newContext))
            {
                Visibility = Visibility.Collapsed;
                PlayerCountButton.Content = "—";
                PlayerCountButton.Tag = "InfinityMP";
                PlayerCountButton.IsEnabled = false;
                return;
            }

            Visibility = Visibility.Visible;
            _ = LoadGameAsync(newContext, false);
        }

        private async void PlayerCountButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameContext != null && playerCountProvider.IsGameEligible(GameContext))
            {
                await LoadGameAsync(GameContext, true);
            }
        }

        private async Task LoadGameAsync(Game game, bool forceRefresh)
        {
            currentLoad?.Cancel();
            var load = new CancellationTokenSource();
            currentLoad = load;

            PlayerCountButton.Content = "…";
            PlayerCountButton.Tag = "InfinityMP";
            PlayerCountButton.ToolTip = "Loading the player count.";
            PlayerCountButton.IsEnabled = false;

            try
            {
                var result = await playerCountProvider.GetPlayerCountAsync(game, forceRefresh, load.Token);
                if (load.IsCancellationRequested || !ReferenceEquals(currentLoad, load))
                {
                    return;
                }

                if (!result.HasCount)
                {
                    Visibility = Visibility.Collapsed;
                    return;
                }

                PlayerCountButton.Content = result.PlayerCount.Value.ToString("N0");
                PlayerCountButton.Tag = result.SourceName;
                PlayerCountButton.ToolTip = $"{result.MetricName}\n{result.ListingCount.Value:N0} active listings\nClick to refresh.";
            }
            catch (OperationCanceledException) when (load.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Logger.Error(exception, $"Failed to retrieve InfinityMP player counts for {game.Name}.");
                if (!load.IsCancellationRequested && ReferenceEquals(currentLoad, load))
                {
                    PlayerCountButton.Content = "!";
                    PlayerCountButton.Tag = "Unavailable";
                    PlayerCountButton.ToolTip = "Could not load the InfinityMP count. Click to retry.";
                }
            }
            finally
            {
                if (ReferenceEquals(currentLoad, load))
                {
                    currentLoad = null;
                    PlayerCountButton.IsEnabled = GameContext != null
                        && playerCountProvider.IsGameEligible(GameContext);
                }

                load.Dispose();
            }
        }
    }
}
