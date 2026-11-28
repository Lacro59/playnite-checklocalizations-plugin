using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared;
using CommonPluginsShared.Collections;
using CommonPluginsShared.Controls;
using CommonPluginsShared.Interfaces;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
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
        /// <remarks>
        /// Base <c>RefreshMustDisplayFromData</c> collapses when <c>HasData</c> is false.
        /// Reapply plugin rules for <see cref="PluginListLanguagesDataContext.ListLanguagesVisibleEmpty"/>
        /// and <see cref="PluginUserControlExtendBase.IgnoreSettings"/> without changing the shared control.
        /// </remarks>
        public override async Task UpdateDataAsync()
        {
            await base.UpdateDataAsync();
            ReapplyEmptyListVisibility();
        }

        /// <inheritdoc/>
        public override void SetData(Game newContext, PluginGameEntry pluginGameData)
        {
            GameLocalizations gameLocalization = (GameLocalizations)pluginGameData;

            MustDisplay = ComputeMustDisplay(gameLocalization.HasData);

            if (MustDisplay)
            {
                ControlDataContext.ItemsSource = gameLocalization.Items.ToObservable();
            }
        }

        /// <summary>
        /// Restores visibility after the base overwrite when empty list display is allowed.
        /// </summary>
        private void ReapplyEmptyListVisibility()
        {
            if (!IgnoreSettings && !ControlDataContext.ListLanguagesVisibleEmpty)
            {
                return;
            }

            if (GameContext == null || CurrentGame == null || GameContext.Id != CurrentGame.Id)
            {
                return;
            }

            if (pluginDatabase.FilterSettings != null
                && !PlayniteTools.ShouldIncludeLibraryGame(GameContext, pluginDatabase.FilterSettings)
                && !AlwaysShow)
            {
                return;
            }

            // hasData=false: ListLanguagesVisibleEmpty / IgnoreSettings alone must keep the control visible.
            MustDisplay = ComputeMustDisplay(hasData: false);
            ApplyVisibilityFromMustDisplay();
            LogControlTrace(
                "EmptyListVisibility",
                string.Format(
                    "reapplied MustDisplay={0}, ignoreSettings={1}, visibleEmpty={2}, isActivated={3}",
                    MustDisplay,
                    IgnoreSettings,
                    ControlDataContext.ListLanguagesVisibleEmpty,
                    ControlDataContext.IsActivated));
        }

        /// <summary>
        /// Plugin visibility: ignore settings, or activated and (empty allowed or has data).
        /// </summary>
        /// <param name="hasData">Whether the game has displayable localization rows.</param>
        /// <returns><c>true</c> when the control must stay visible.</returns>
        private bool ComputeMustDisplay(bool hasData)
        {
            if (IgnoreSettings)
            {
                return true;
            }

            if (!ControlDataContext.IsActivated)
            {
                return false;
            }

            return ControlDataContext.ListLanguagesVisibleEmpty || hasData;
        }

        private void PART_GridContener_Loaded(object sender, RoutedEventArgs e)
        {
            PART_GridContener_SizeChanged(null, null);
        }

        private void PART_GridContener_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool withColNotes = this.WithColNotes != null ? (bool)this.WithColNotes : PluginDatabase.PluginSettings.ListLanguagesWithColNote;
            if (withColNotes)
            {
                PART_ColNotes.Width = 100;
                if (!double.IsNaN(PART_ListViewLanguages.ActualWidth))
                {
                    // Subtract every visible column; 30 + 25 covers list chrome / scrollbar.
                    double width = PART_ListViewLanguages.ActualWidth
                        - PART_Flag.ActualWidth
                        - PART_Name.ActualWidth
                        - PART_Ui.ActualWidth
                        - PART_Audio.ActualWidth
                        - PART_Sub.ActualWidth
                        - PART_IsManual.ActualWidth
                        - 30 - 25;

                    PART_ColNotes.Width = width > 50 ? width : 50;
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
