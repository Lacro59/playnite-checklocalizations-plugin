using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared.Collections;
using CommonPluginsShared.Controls;
using CommonPluginsShared.Extensions;
using CommonPluginsShared.Interfaces;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media.Imaging;

namespace CheckLocalizations.Controls
{
    /// <summary>
    /// Theme control listing language flags for the selected game.
    /// </summary>
    public partial class PluginFlags : PluginUserControlExtend
    {
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;
        protected override IPluginDatabase pluginDatabase => PluginDatabase;

        private PluginFlagsDataContext ControlDataContext = new PluginFlagsDataContext();
        protected override IDataContext controlDataContext
        {
            get => ControlDataContext;
            set => ControlDataContext = (PluginFlagsDataContext)value;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PluginFlags"/> class.
        /// </summary>
        public PluginFlags()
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
            ControlDataContext.IsActivated = PluginDatabase.PluginSettings.EnableIntegrationFlags;
            ControlDataContext.ItemsSource = new ObservableCollection<ItemList>();
        }

        /// <inheritdoc/>
        public override void SetData(Game newContext, PluginGameEntry pluginGameData)
        {
            GameLocalizations gameLocalization = (GameLocalizations)pluginGameData;

            List<GameLanguage> taggedLanguage = PluginDatabase.PluginSettings.GameLanguages
                .FindAll(x => x.IsTag && gameLocalization.Items.Any(y => x.Name.IsEqual(y.Language)));

            ObservableCollection<ItemList> itemLists = gameLocalization.Items
                .Where(x => (!PluginDatabase.PluginSettings.OnlyDisplaySelectedFlags || taggedLanguage.Any(y => x.Language.IsEqual(y.Name)))
                        && (!PluginDatabase.PluginSettings.OnlyDisplayExistingFlags || x.IsKnowFlag))
                .Select(x => new ItemList { Name = x.DisplayName, Icon = FlagAssetCache.GetBitmap(x.FlagIconPath) }).ToObservable();

            ControlDataContext.ItemsSource = itemLists;
        }
    }

    /// <summary>
    /// Data context for <see cref="PluginFlags"/>.
    /// </summary>
    public class PluginFlagsDataContext : ObservableObject, IDataContext
    {
        private bool _isActivated;

        /// <inheritdoc/>
        public bool IsActivated { get => _isActivated; set => SetValue(ref _isActivated, value); }

        private ObservableCollection<ItemList> _itemsSource;

        /// <summary>Gets or sets the flag items.</summary>
        public ObservableCollection<ItemList> ItemsSource { get => _itemsSource; set => SetValue(ref _itemsSource, value); }
    }

    /// <summary>
    /// Flag list item for theme binding.
    /// </summary>
    public class ItemList
    {
        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets the flag image.</summary>
        public BitmapImage Icon { get; set; }
    }
}
