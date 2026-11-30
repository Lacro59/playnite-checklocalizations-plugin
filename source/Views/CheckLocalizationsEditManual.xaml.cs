using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using Playnite.SDK.Models;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Localization = CheckLocalizations.Models.Localization;

namespace CheckLocalizations.Views
{
    /// <summary>
    /// Manual localization edit dialog: edits a clone and publishes only on save.
    /// </summary>
    public partial class CheckLocalizationsEditManual : UserControl
    {
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private List<GameLanguage> GameLanguageAvailable { get; set; } = new List<GameLanguage>();
        private GameLocalizations GameLocalizations { get; set; }


        /// <summary>
        /// Initializes the dialog for <paramref name="game"/> using a cache-only clone (no web call).
        /// </summary>
        /// <param name="game">Playnite game to edit.</param>
        public CheckLocalizationsEditManual(Game game)
        {
            InitializeComponent();

            GameLocalizations = PluginDatabase.GetClone(game) ?? PluginDatabase.GetDefault(game);
            Common.LogDebug($"[EditManual] open cacheOnly game=\"{game?.Name}\" id={game?.Id} manualCount={GameLocalizations.Items.Count(x => x.IsManual)}");

            ListViewLanguages.ItemsSource = GameLocalizations.Items.Where(x => x.IsManual).ToList();

            RefreshAvailable();
        }


        private void RefreshAvailable()
        {
            GameLanguageAvailable = new List<GameLanguage>();
            int userDefinedAvailable = 0;
            foreach (GameLanguage gameLanguage in PluginDatabase.PluginSettings.GameLanguages)
            {
                if (gameLanguage?.Name == null)
                {
                    continue;
                }

                if (GameLanguageAvailable.Any(x => x.Name.IsEqual(gameLanguage.Name)))
                {
                    continue;
                }

                // Exclude languages already present as manual rows (match canonical Name, including user-defined).
                if (GameLocalizations.Items.Any(s => s.IsManual && s.Language.IsEqual(gameLanguage.Name)))
                {
                    continue;
                }

                GameLanguageAvailable.Add(gameLanguage);
                if (gameLanguage.IsUserDefined)
                {
                    userDefinedAvailable++;
                }
            }

            GameLanguageAvailable.Sort((x, y) => string.Compare(
                x.DisplayName ?? x.Name,
                y.DisplayName ?? y.Name,
                System.StringComparison.CurrentCultureIgnoreCase));

            PART_LocalizationSelection.ItemsSource = null;
            PART_LocalizationSelection.ItemsSource = GameLanguageAvailable;
            PART_LocalizationSelection.SelectedIndex = -1;
            Common.LogDebug($"[EditManual] available={GameLanguageAvailable.Count} userDefinedAvailable={userDefinedAvailable}");
        }


        private void BtAdd_Click(object sender, RoutedEventArgs e)
        {
            string language = ((GameLanguage)PART_LocalizationSelection.SelectedItem).Name;
            SupportStatus ui = ((bool)PART_LocalizationUI.IsChecked) ? SupportStatus.Native : SupportStatus.NoNative;
            SupportStatus audio = ((bool)PART_LocalizationAudio.IsChecked) ? SupportStatus.Native : SupportStatus.NoNative;
            SupportStatus sub = ((bool)PART_LocalizationSub.IsChecked) ? SupportStatus.Native : SupportStatus.NoNative;

            Localization localization = new Localization
            {
                Language = language,
                Ui = ui,
                Audio = audio,
                Sub = sub,
                Notes = string.Empty,
                IsManual = true,
            };

            GameLocalizations.Items.Add(localization);
            GameLocalizations.SortItemsByDisplayName();

            ListViewLanguages.ItemsSource = null;
            ListViewLanguages.ItemsSource = GameLocalizations.Items.Where(x => x.IsManual).ToList();

            RefreshAvailable();
        }

        private void BtRemove_Click(object sender, RoutedEventArgs e)
        {
            int index = int.Parse(((Button)sender).Tag.ToString());
            _ = GameLocalizations.Items.Remove((Localization)ListViewLanguages.Items[index]);

            ListViewLanguages.ItemsSource = null;
            ListViewLanguages.ItemsSource = GameLocalizations.Items.Where(x => x.IsManual).ToList();

            RefreshAvailable();
        }

        private void BtSave_Click(object sender, RoutedEventArgs e)
        {
            Common.LogDebug($"[EditManual] save id={GameLocalizations.Id} manualCount={GameLocalizations.Items.Count(x => x.IsManual)}");
            PluginDatabase.AddOrUpdate(GameLocalizations);
            ((Window)Parent).Close();
        }


        private void PART_LocalizationSelection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PART_LocalizationAdd.IsEnabled = true;
            if (PART_LocalizationSelection.SelectedIndex == -1)
            {
                PART_LocalizationAdd.IsEnabled = false;
            }
        }
    }
}
