using CheckLocalizations.Controls;
using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPlayniteShared.Common;
using CommonPluginsShared;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CheckLocalizations.Views
{
    /// <summary>
    /// Detail window showing localization rows and optional source link for the current game.
    /// </summary>
    public partial class CheckLocalizationsView : UserControl
    {
        private static ILogger Logger => LogManager.GetLogger();

        private LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;


        /// <summary>
        /// Initializes the detail view for <see cref="LocalizationsDatabase.GameContext"/> when set.
        /// </summary>
        public CheckLocalizationsView()
        {
            InitializeComponent();

            Game gameContext = PluginDatabase.GameContext;
            if (gameContext == null)
            {
                Common.LogDebug("[CheckLocalizationsView] open skipped gameContext=null");
                return;
            }

            PluginListLanguages PART_ListViewLanguages = new PluginListLanguages
            {
                WithColNotes = true,
                IgnoreSettings = true,
                GameContext = gameContext
            };
            _ = PART_Contener.Children.Add(PART_ListViewLanguages);

            GameLocalizations gameLocalizations = PluginDatabase.Get(gameContext, true);
            if (gameLocalizations?.SourcesLink != null)
            {
                PART_SourceLabel.Text = gameLocalizations.SourcesLink.GameName + " (" + gameLocalizations.SourcesLink.Name + ")";
                PART_SourceLink.Tag = gameLocalizations.SourcesLink.Url;
            }
        }


        private void PART_SourceLink_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            string link = ((Hyperlink)sender).Tag as string;
            if (!IsHttpOrHttpsUrl(link))
            {
                if (!string.IsNullOrWhiteSpace(link))
                {
                    Logger.Warn($"[CheckLocalizationsView] source link rejected scheme url=\"{link}\"");
                }

                return;
            }

            _ = ProcessStarter.StartUrl(link);
        }

        private static bool IsHttpOrHttpsUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                return false;
            }

            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }
    }
}
