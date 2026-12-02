using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CheckLocalizations.Views;
using CommonPluginsShared;
using CommonPluginsShared.Collections;
using CommonPluginsShared.Controls;
using CommonPluginsShared.Interfaces;
using CommonPluginsShared.UI;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CheckLocalizations.Controls
{
    /// <summary>
    /// Theme button opening the localization view or an inline language context menu.
    /// </summary>
    public partial class PluginButton : PluginUserControlExtend
    {
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;
        protected override IPluginDatabase pluginDatabase => PluginDatabase;

        private PluginButtonDataContext ControlDataContext = new PluginButtonDataContext();
        protected override IDataContext controlDataContext
        {
            get => ControlDataContext;
            set => ControlDataContext = (PluginButtonDataContext)value;
        }

        private PluginListLanguages PART_ListViewLanguages;

        private readonly string IconDefault = "\uea2c";
        private readonly string IconOk = "\uea32";
        private readonly string IconKo = "\uea31";
        private readonly string IconNone = "\uea30";

        /// <summary>
        /// Initializes a new instance of the <see cref="PluginButton"/> class.
        /// </summary>
        public PluginButton()
        {
            InitializeComponent();
            DataContext = ControlDataContext;
            Loaded += OnLoaded;
        }

        /// <inheritdoc/>
        protected override void AttachStaticEvents()
        {
            base.AttachStaticEvents();

            AttachPluginEvents(PluginDatabase.PluginName, () =>
            {
                PluginDatabase.PluginSettings.PropertyChanged += CreatePluginSettingsHandler();
                PluginDatabase.DatabaseItemUpdated += CreateDatabaseItemUpdatedHandler<GameLocalizations>();
                PluginDatabase.DatabaseItemCollectionChanged += CreateDatabaseCollectionChangedHandler<GameLocalizations>();
            });
        }

        /// <inheritdoc/>
        public override void SetDefaultDataContext()
        {
            ControlDataContext.IsActivated = PluginDatabase.PluginSettings.EnableIntegrationButton;
            ControlDataContext.DisplayDetails = PluginDatabase.PluginSettings.EnableIntegrationButtonDetails;
            ControlDataContext.ButtonContextMenu = PluginDatabase.PluginSettings.EnableIntegrationButtonContextMenu;
            ControlDataContext.Text = string.Empty;
        }

        /// <inheritdoc/>
        public override void SetData(Game newContext, PluginGameEntry pluginGameData)
        {
            GameLocalizations gameLocalization = (GameLocalizations)pluginGameData;

            ControlDataContext.Text = ControlDataContext.DisplayDetails
                ? gameLocalization.Items.Count == 0
                    ? IconNone
                    : gameLocalization.HasNativeSupport() ? IconOk : IconKo
                : IconDefault;
        }

        /// <inheritdoc/>
        protected override void PluginSettings_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (ControlDataContext == null)
            {
                return;
            }

            PART_ContextMenu.Items.Clear();
            PART_ListViewLanguages = null;

            base.PluginSettings_PropertyChanged(sender, e);
        }

        private void PART_PluginButton_Click(object sender, RoutedEventArgs e)
        {
            if (!PluginDatabase.PluginSettings.EnableIntegrationButtonContextMenu)
            {
                CheckLocalizationsView ViewExtension = new CheckLocalizationsView();
                WindowOptions windowOptions = new WindowOptions
                {
                    ShowMinimizeButton = false,
                    ShowMaximizeButton = true,
                    ShowCloseButton = true,
                    WindowPersistenceKey = "CheckLocalizations.View"
                };
                Window windowExtension = PlayniteUiHelper.CreateExtensionWindow(PluginDatabase.PluginName, ViewExtension, windowOptions);
                _ = windowExtension.ShowDialog();
            }
        }

        private void PART_ContextMenu_Loaded(object sender, RoutedEventArgs e)
        {
            if (!PluginDatabase.PluginSettings.EnableIntegrationButtonContextMenu)
            {
                PART_ContextMenu.Visibility = Visibility.Collapsed;
            }
            else
            {
                if (PART_ContextMenu.Items.Count == 0)
                {
                    PART_ListViewLanguages = new PluginListLanguages
                    {
                        WithColNotes = false,
                        IgnoreSettings = true,
                        Width = 600,
                        Height = 150,
                        Margin = new Thickness(0, 5, 0, 5)
                    };
                    _ = PART_ContextMenu.Items.Add(PART_ListViewLanguages);
                }

                PART_ContextMenu.Visibility = Visibility.Visible;
                if (PART_ListViewLanguages != null)
                {
                    PART_ListViewLanguages.GameContext = GameContext;
                }
            }

            foreach (Border ui in UIHelper.FindVisualChildren<Border>((ContextMenu)sender))
            {
                if (ui.Name == "HoverBorder")
                {
                    ui.Background = new SolidColorBrush(Colors.Transparent);
                }
            }
        }
    }

    /// <summary>
    /// Data context for <see cref="PluginButton"/>.
    /// </summary>
    public class PluginButtonDataContext : ObservableObject, IDataContext
    {
        private bool _isActivated;

        /// <inheritdoc/>
        public bool IsActivated { get => _isActivated; set => SetValue(ref _isActivated, value); }

        private bool _displayDetails;

        /// <summary>Gets or sets whether the button shows detail glyphs.</summary>
        public bool DisplayDetails { get => _displayDetails; set => SetValue(ref _displayDetails, value); }

        private bool _buttonContextMenu;

        /// <summary>Gets or sets whether the button uses a context menu.</summary>
        public bool ButtonContextMenu { get => _buttonContextMenu; set => SetValue(ref _buttonContextMenu, value); }

        private string _text = "\uea2c";

        /// <summary>Gets or sets the icon glyph text.</summary>
        public string Text { get => _text; set => SetValue(ref _text, value); }
    }
}
