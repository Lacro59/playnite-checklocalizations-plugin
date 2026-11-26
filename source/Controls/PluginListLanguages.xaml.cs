using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared.Collections;
using CommonPluginsShared.Controls;
using CommonPluginsShared.Interfaces;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;

namespace CheckLocalizations.Controls
{
    /// <summary>
    /// Theme control listing localization languages for the selected game.
    /// </summary>
    public partial class PluginListLanguages : PluginUserControlExtend
    {
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;
        protected override IPluginDatabase pluginDatabase => PluginDatabase;

        private PluginListLanguagesDataContext ControlDataContext = new PluginListLanguagesDataContext();
        protected override IDataContext controlDataContext
        {
            get => ControlDataContext;
            set => ControlDataContext = (PluginListLanguagesDataContext)value;
        }

        /// <summary>Gets or sets whether the notes column is forced on/off (overrides settings when set).</summary>
        public bool? WithColNotes { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PluginListLanguages"/> class.
        /// </summary>
        public PluginListLanguages()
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
            bool IsActivated = PluginDatabase.PluginSettings.EnableIntegrationListLanguages;
            double ListLanguagesHeight = PluginDatabase.PluginSettings.ListLanguagesHeight;
            if (IgnoreSettings)
            {
                IsActivated = true;
                ListLanguagesHeight = double.NaN;
            }

            ControlDataContext.IsActivated = IsActivated;
            ControlDataContext.ListLanguagesHeight = ListLanguagesHeight;
            ControlDataContext.ListLanguagesVisibleEmpty = PluginDatabase.PluginSettings.ListLanguagesVisibleEmpty;
            ControlDataContext.ItemsSource = new ObservableCollection<Models.Localization>();

            PART_GridContener_SizeChanged(null, null);
        }

        /// <inheritdoc/>
        public override void SetData(Game newContext, PluginGameEntry pluginGameData)
        {
            GameLocalizations gameLocalization = (GameLocalizations)pluginGameData;

            MustDisplay = IgnoreSettings || ControlDataContext.ListLanguagesVisibleEmpty || gameLocalization.HasData;

            if (MustDisplay)
            {
                ControlDataContext.ItemsSource = gameLocalization.Items.ToObservable();
            }
        }

        private void PART_GridContener_Loaded(object sender, RoutedEventArgs e)
        {
            PART_GridContener_SizeChanged(null, null);
        }

        private void PART_GridContener_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool WithColNotes = this.WithColNotes != null ? (bool)this.WithColNotes : PluginDatabase.PluginSettings.ListLanguagesWithColNote;
            if (WithColNotes)
            {
                PART_ColNotes.Width = 100;
                if (!double.IsNaN(PART_ListViewLanguages.ActualWidth))
                {
                    double Width = PART_ListViewLanguages.ActualWidth - PART_Name.ActualWidth
                        - PART_Ui.ActualWidth - PART_Audio.ActualWidth - PART_Sub.ActualWidth
                        - 30 - 25;

                    PART_ColNotes.Width = Width > 50 ? Width : 50;
                }
            }
            else
            {
                PART_ColNotes.Width = 0;
            }
        }
    }

    /// <summary>
    /// Data context for <see cref="PluginListLanguages"/>.
    /// </summary>
    public class PluginListLanguagesDataContext : ObservableObject, IDataContext
    {
        private bool _isActivated;

        /// <inheritdoc/>
        public bool IsActivated { get => _isActivated; set => SetValue(ref _isActivated, value); }

        private double _listLanguagesHeight = 120;

        /// <summary>Gets or sets the list height.</summary>
        public double ListLanguagesHeight { get => _listLanguagesHeight; set => SetValue(ref _listLanguagesHeight, value); }

        private bool _listLanguagesVisibleEmpty;

        /// <summary>Gets or sets whether the list stays visible when empty.</summary>
        public bool ListLanguagesVisibleEmpty { get => _listLanguagesVisibleEmpty; set => SetValue(ref _listLanguagesVisibleEmpty, value); }

        private ObservableCollection<Models.Localization> _itemsSource;

        /// <summary>Gets or sets the language rows.</summary>
        public ObservableCollection<Models.Localization> ItemsSource { get => _itemsSource; set => SetValue(ref _itemsSource, value); }
    }
}
