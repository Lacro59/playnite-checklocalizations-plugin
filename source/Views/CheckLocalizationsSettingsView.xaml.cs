using Playnite.SDK;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace CheckLocalizations.Views
{
    /// <summary>
    /// Settings UI for CheckLocalizations (DataContext = settings view-model).
    /// </summary>
    public partial class CheckLocalizationsSettingsView : UserControl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CheckLocalizationsSettingsView"/> class.
        /// </summary>
        public CheckLocalizationsSettingsView()
        {
            InitializeComponent();
            Loaded += OnLoaded;

            string pluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            imgNative.Source = new BitmapImage(new Uri($"{pluginFolder}\\Resources\\native.png"));
            imgNoNative.Source = new BitmapImage(new Uri($"{pluginFolder}\\Resources\\nonative.png"));
            imgNotApplicable.Source = new BitmapImage(new Uri($"{pluginFolder}\\Resources\\notapplicable.png"));
            imgUnknown.Source = new BitmapImage(new Uri($"{pluginFolder}\\Resources\\unknown.png"));
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnLoaded;
            if (DataContext is CheckLocalizationsSettingsViewModel viewModel && viewModel.Settings?.GameLanguages != null)
            {
                lbGameLanguages.ItemsSource = viewModel.Settings.GameLanguages.OrderBy(x => x.Name).ToList();
            }
        }

        private void ButtonAddTag_Click(object sender, RoutedEventArgs e)
        {
            CheckLocalizations.PluginDatabase.AddTagAllGames();
        }

        private void ButtonRemoveTag_Click(object sender, RoutedEventArgs e)
        {
            CheckLocalizations.PluginDatabase.RemoveTagAllGames();
        }

        private void ButtonCheck_Click(object sender, RoutedEventArgs e)
        {
            CheckLocalizations.PluginDatabase.GetSelectData();
        }

        private void ButtonClear_Click(object sender, RoutedEventArgs e)
        {
            if (CheckLocalizations.PluginDatabase.ClearDatabase())
            {
                _ = API.Instance.Dialogs.ShowMessage(ResourceProvider.GetString("LOCCommonDataRemove"), "CheckLocalizations");
            }
            else
            {
                _ = API.Instance.Dialogs.ShowErrorMessage(ResourceProvider.GetString("LOCCommonDataErrorRemove"), "CheckLocalizations");
            }
        }

        private void RbSteam_Click(object sender, RoutedEventArgs e)
        {
            rbPcGamingWiki.IsChecked = !rbSteam.IsChecked;
        }

        private void RbPcGamingWiki_Click(object sender, RoutedEventArgs e)
        {
            rbSteam.IsChecked = !rbPcGamingWiki.IsChecked;
        }
    }
}
