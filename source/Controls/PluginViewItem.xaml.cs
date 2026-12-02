using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared.Collections;
using CommonPluginsShared.Controls;
using CommonPluginsShared.Interfaces;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Collections.Generic;

namespace CheckLocalizations.Controls
{
    /// <summary>
    /// Theme control showing native language support status for the selected game.
    /// </summary>
    public partial class PluginViewItem : PluginUserControlExtend
    {
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;
        protected override IPluginDatabase pluginDatabase => PluginDatabase;

        private PluginViewItemDataContext ControlDataContext = new PluginViewItemDataContext();
        protected override IDataContext controlDataContext
        {
            get => ControlDataContext;
            set => ControlDataContext = (PluginViewItemDataContext)value;
        }

        private readonly string IconOk = "\uea32";
        private readonly string IconKo = "\uea31";
        private readonly string IconNone = "\uea30";

        /// <summary>
        /// Initializes a new instance of the <see cref="PluginViewItem"/> class.
        /// </summary>
        public PluginViewItem()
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
            ControlDataContext.IsActivated = PluginDatabase.PluginSettings.EnableIntegrationViewItem;
            ControlDataContext.Text = string.Empty;
        }

        /// <inheritdoc/>
        public override void SetData(Game newContext, PluginGameEntry pluginGameData)
        {
            GameLocalizations gameLocalization = (GameLocalizations)pluginGameData;

            ControlDataContext.Text = gameLocalization.Items.Count == 0
                ? IconNone
                : gameLocalization.HasNativeSupport() ? IconOk : IconKo;
        }
    }

    /// <summary>
    /// Data context for <see cref="PluginViewItem"/>.
    /// </summary>
    public class PluginViewItemDataContext : ObservableObject, IDataContext
    {
        private bool _isActivated;

        /// <inheritdoc/>
        public bool IsActivated { get => _isActivated; set => SetValue(ref _isActivated, value); }

        private string _text = "\uea30";

        /// <summary>Gets or sets the icon glyph text.</summary>
        public string Text { get => _text; set => SetValue(ref _text, value); }
    }
}
