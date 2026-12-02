using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using CommonPluginsShared.Interfaces;
using CommonPluginsShared.Plugins;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace CheckLocalizations
{
    /// <summary>
    /// Persisted settings model for CheckLocalizations.
    /// </summary>
    public class CheckLocalizationsSettings : PluginSettings
    {
        #region Settings variables

        /// <summary>Gets or sets whether language tags are enabled.</summary>
        public bool EnableTagSingle { get; set; } = false;

        /// <summary>Gets or sets whether audio-capable language tags are enabled.</summary>
        public bool EnableTagAudio { get; set; } = false;

        /// <summary>Gets or sets the known game languages (native / tag flags).</summary>
        public List<GameLanguage> GameLanguages { get; set; } = new List<GameLanguage>();

        /// <summary>Name → <see cref="GameLanguage"/> lookup (OrdinalIgnoreCase). Rebuilt via <see cref="RebuildGameLanguagesIndex"/>.</summary>
        [DontSerialize]
        private Dictionary<string, GameLanguage> _gameLanguagesByName;

        /// <summary>Gets or sets whether the Steam UI style is selected for localization display.</summary>
        public bool UiStyleSteam { get; set; } = false;

        /// <summary>Gets or sets whether the PCGamingWiki UI style is selected for localization display.</summary>
        public bool UiStylePcGamingWiki { get; set; } = true;

        private bool _enableIntegrationViewItem = true;

        /// <summary>Gets or sets whether the theme view item control is enabled.</summary>
        public bool EnableIntegrationViewItem { get => _enableIntegrationViewItem; set => SetValue(ref _enableIntegrationViewItem, value); }

        private bool _enableIntegrationButton = true;

        /// <summary>Gets or sets whether the theme button control is enabled.</summary>
        public bool EnableIntegrationButton { get => _enableIntegrationButton; set => SetValue(ref _enableIntegrationButton, value); }

        private bool _enableIntegrationButtonDetails = true;

        /// <summary>Gets or sets whether the theme button shows language count details.</summary>
        public bool EnableIntegrationButtonDetails { get => _enableIntegrationButtonDetails; set => SetValue(ref _enableIntegrationButtonDetails, value); }

        /// <summary>Gets or sets whether the theme button opens the context menu.</summary>
        public bool EnableIntegrationButtonContextMenu { get; set; } = false;

        private bool _enableIntegrationListLanguages = true;

        /// <summary>Gets or sets whether the theme language list control is enabled.</summary>
        public bool EnableIntegrationListLanguages { get => _enableIntegrationListLanguages; set => SetValue(ref _enableIntegrationListLanguages, value); }

        private bool _enableIntegrationFlags = true;

        /// <summary>Gets or sets whether the theme flags control is enabled.</summary>
        public bool EnableIntegrationFlags { get => _enableIntegrationFlags; set => SetValue(ref _enableIntegrationFlags, value); }

        /// <summary>Gets or sets whether flags show only selected languages.</summary>
        public bool OnlyDisplaySelectedFlags { get; set; } = false;

        /// <summary>Gets or sets whether flags show only languages with a known flag.</summary>
        public bool OnlyDisplayExistingFlags { get; set; } = false;

        /// <summary>Gets or sets the height of the language list control.</summary>
        public double ListLanguagesHeight { get; set; } = 120;

        /// <summary>Gets or sets whether the language list shows the notes column.</summary>
        public bool ListLanguagesWithColNote { get; set; } = false;

        /// <summary>Gets or sets whether the language list remains visible when empty.</summary>
        public bool ListLanguagesVisibleEmpty { get; set; } = false;

        /// <summary>Gets or sets whether refresh is allowed when the game already has manual languages.</summary>
        public bool UpdateWhenHasManual { get; set; } = true;

        /// <summary>Gets or sets whether similar web languages are kept when manual languages exist.</summary>
        public bool AddedSimilarWhenManual { get; set; } = true;

        /// <summary>Gets or sets whether the RetroAchievements localization provider is enabled.</summary>
        public bool EnableRetroAchievements { get; set; } = false;

        /// <summary>Gets or sets the RetroAchievements account username.</summary>
        public string RetroAchievementsUser { get; set; } = string.Empty;

        /// <summary>Gets or sets the RetroAchievements web API key (never log this value).</summary>
        public string RetroAchievementsKey { get; set; } = string.Empty;

        /// <summary>
        /// Returns whether RetroAchievements credentials are present (non-empty username and API key).
        /// </summary>
        /// <returns><c>true</c> when both username and key are set; otherwise <c>false</c>.</returns>
        public bool IsRetroAchievementsConfigured()
        {
            return !RetroAchievementsUser.IsNullOrEmpty() && !RetroAchievementsKey.IsNullOrEmpty();
        }

        #endregion

        /// <summary>
        /// Rebuilds the case-insensitive name index over <see cref="GameLanguages"/>.
        /// Call after load and after settings edits that change the list.
        /// </summary>
        public void RebuildGameLanguagesIndex()
        {
            Dictionary<string, GameLanguage> index = new Dictionary<string, GameLanguage>(StringComparer.OrdinalIgnoreCase);
            if (GameLanguages != null)
            {
                foreach (GameLanguage language in GameLanguages)
                {
                    if (language?.Name == null)
                    {
                        continue;
                    }

                    index[language.Name] = language;
                }
            }

            _gameLanguagesByName = index;
            Common.LogDebug($"[Settings] RebuildGameLanguagesIndex count={index.Count}");
        }

        /// <summary>
        /// Looks up a <see cref="GameLanguage"/> by canonical name (case-insensitive).
        /// </summary>
        /// <param name="name">Language name (e.g. store / PCGW key).</param>
        /// <param name="gameLanguage">Resolved entry when found.</param>
        /// <returns><c>true</c> when <paramref name="name"/> maps to a known language.</returns>
        public bool TryGetGameLanguage(string name, out GameLanguage gameLanguage)
        {
            gameLanguage = null;
            if (name.IsNullOrEmpty())
            {
                return false;
            }

            if (_gameLanguagesByName == null)
            {
                RebuildGameLanguagesIndex();
            }

            return _gameLanguagesByName.TryGetValue(name, out gameLanguage);
        }

        #region Variables exposed

        private bool _hasNativeSupport = false;

        /// <summary>Gets or sets whether the selected game has native language support (theme binding).</summary>
        [DontSerialize]
        public bool HasNativeSupport { get => _hasNativeSupport; set => SetValue(ref _hasNativeSupport, value); }

        private List<Models.Localization> _listNativeSupport = new List<Models.Localization>();

        /// <summary>Gets or sets the localization list exposed to theme bindings.</summary>
        [DontSerialize]
        public List<Models.Localization> ListNativeSupport { get => _listNativeSupport; set => SetValue(ref _listNativeSupport, value); }

        #endregion
    }

    /// <summary>
    /// Playnite settings view-model for CheckLocalizations (edit lifecycle + verbose sync).
    /// </summary>
    public class CheckLocalizationsSettingsViewModel : PluginSettingsViewModel, IPluginSettingsViewModel
    {
        private const string FlagImageFilter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp|PNG|*.png";

        private CheckLocalizations Plugin { get; }
        private CheckLocalizationsSettings EditingClone { get; set; }

        private CheckLocalizationsSettings _settings;
        private GameLanguage _selectedFlagLanguage;
        private BitmapImage _selectedFlagPreview;

        /// <summary>Gets or sets the editable settings model.</summary>
        public CheckLocalizationsSettings Settings { get => _settings; set => SetValue(ref _settings, value); }

        /// <inheritdoc/>
        IPluginSettings IPluginSettingsViewModel.Settings => Settings;

        /// <summary>Backing list shared by settings language tabs (not bound directly — each tab has its own <see cref="ICollectionView"/>).</summary>
        public ObservableCollection<GameLanguage> FlagLanguages { get; } = new ObservableCollection<GameLanguage>();

        /// <summary>Independent sort view for the plugin tags ListView (must not share the default view with Flags).</summary>
        public ICollectionView TagsLanguagesView { get; }

        /// <summary>Independent sort view for the Flags tab ListView.</summary>
        public ICollectionView FlagsLanguagesView { get; }

        /// <summary>Gets or sets the language selected in the Flags tab.</summary>
        public GameLanguage SelectedFlagLanguage
        {
            get => _selectedFlagLanguage;
            set
            {
                if (ReferenceEquals(_selectedFlagLanguage, value))
                {
                    return;
                }

                SetValue(ref _selectedFlagLanguage, value);
                RefreshSelectedFlagPreview();
            }
        }

        /// <summary>Preview image for <see cref="SelectedFlagLanguage"/>.</summary>
        public BitmapImage SelectedFlagPreview
        {
            get => _selectedFlagPreview;
            private set => SetValue(ref _selectedFlagPreview, value);
        }

        /// <summary>Opens a file picker and copies a custom flag for the selected language.</summary>
        public RelayCommand CmdChooseCustomFlag { get; }

        /// <summary>Removes the custom flag for the selected language (back to shipped / fallback).</summary>
        public RelayCommand CmdResetCustomFlag { get; }

        /// <summary>Adds a user-defined language (Name, DisplayName, optional Alpha2) and optional flag image.</summary>
        public RelayCommand CmdAddUserLanguage { get; }

        /// <summary>Removes the selected user-defined language and its custom flag file.</summary>
        public RelayCommand CmdRemoveUserLanguage { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="CheckLocalizationsSettingsViewModel"/> class.
        /// </summary>
        /// <param name="plugin">Owning plugin instance.</param>
        public CheckLocalizationsSettingsViewModel(CheckLocalizations plugin)
        {
            Plugin = plugin;

            // Separate views: GetDefaultView(FlagLanguages) is shared — two ListViewExtend would fight on sort.
            TagsLanguagesView = new ListCollectionView(FlagLanguages);
            FlagsLanguagesView = new ListCollectionView(FlagLanguages);

            CheckLocalizationsSettings savedSettings = plugin.LoadPluginSettings<CheckLocalizationsSettings>();

            string pluginPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            _ = Serialization.TryFromJsonFile(Path.Combine(pluginPath, "Data", "lang.json"), out List<GameLanguage> gameLanguages, out Exception ex);
            if (ex != null)
            {
                Common.LogError(ex, false, true, "CheckLocalizations");
            }

            if (gameLanguages == null)
            {
                gameLanguages = new List<GameLanguage>();
            }

            Settings = savedSettings ?? new CheckLocalizationsSettings { GameLanguages = gameLanguages };

            // Merge newly shipped languages; refresh Alpha2/Alpha3 only when present in lang.json.
            // User-defined languages (and CustomFlagFileName) are kept; Alpha codes are not cleared when absent from the catalogue.
            List<GameLanguage> missingLanguages = gameLanguages
                .Where(fl => !Settings.GameLanguages.Any(gl => gl.Name.IsEqual(fl.Name)))
                .ToList();
            Settings.GameLanguages.AddRange(missingLanguages);
            int userDefinedCount = 0;
            int customFlagCount = 0;
            foreach (GameLanguage gameLanguage in Settings.GameLanguages)
            {
                GameLanguage shipped = gameLanguages.FirstOrDefault(x => x.Name.IsEqual(gameLanguage.Name));
                if (shipped != null)
                {
                    gameLanguage.Alpha2 = shipped.Alpha2 ?? string.Empty;
                    gameLanguage.Alpha3 = shipped.Alpha3 ?? string.Empty;
                    gameLanguage.IsUserDefined = false;
                }

                if (gameLanguage.IsUserDefined)
                {
                    userDefinedCount++;
                }

                if (gameLanguage.HasCustomFlag)
                {
                    customFlagCount++;
                }
            }

            Common.LogDebug($"[Settings] GameLanguages merge shipped={gameLanguages.Count} total={Settings.GameLanguages.Count} userDefined={userDefinedCount} customFlags={customFlagCount}");
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages();

            CmdChooseCustomFlag = new RelayCommand(ChooseCustomFlag, () => SelectedFlagLanguage != null);
            CmdResetCustomFlag = new RelayCommand(ResetCustomFlag, () => SelectedFlagLanguage != null && SelectedFlagLanguage.HasCustomFlag);
            CmdAddUserLanguage = new RelayCommand(AddUserLanguage);
            CmdRemoveUserLanguage = new RelayCommand(RemoveUserLanguage, () => SelectedFlagLanguage != null && SelectedFlagLanguage.IsUserDefined);
        }

        /// <inheritdoc/>
        public void BeginEdit()
        {
            EditingClone = Serialization.GetClone(Settings);
        }

        /// <inheritdoc/>
        public void CancelEdit()
        {
            CopySettingsValues(EditingClone, Settings);
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages();
            OnPropertyChanged(nameof(Settings));
        }

        /// <inheritdoc/>
        public void EndEdit()
        {
            Settings.EnableTag = Settings.EnableTagAudio || Settings.EnableTagSingle;

            PersistSettings(Plugin, Settings);
            Settings.RebuildGameLanguagesIndex();
            CheckLocalizations.PluginDatabase.PluginSettings = Settings;
            OnPropertyChanged();
        }

        /// <inheritdoc/>
        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }

        private string GetPluginUserDataPath()
        {
            if (CheckLocalizations.PluginDatabase?.Paths != null
                && !CheckLocalizations.PluginDatabase.Paths.PluginUserDataPath.IsNullOrEmpty())
            {
                return CheckLocalizations.PluginDatabase.Paths.PluginUserDataPath;
            }

            return Plugin.GetPluginUserDataPath();
        }

        private string GetPluginPath()
        {
            if (CheckLocalizations.PluginDatabase?.Paths != null
                && !CheckLocalizations.PluginDatabase.Paths.PluginPath.IsNullOrEmpty())
            {
                return CheckLocalizations.PluginDatabase.Paths.PluginPath;
            }

            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        private void RefreshFlagLanguages(string selectName = null)
        {
            string keep = selectName ?? SelectedFlagLanguage?.Name;
            FlagLanguages.Clear();
            foreach (GameLanguage language in Settings.GameLanguages
                .OrderBy(x => x.DisplayName ?? x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                FlagLanguages.Add(language);
            }

            if (!keep.IsNullOrEmpty())
            {
                SelectedFlagLanguage = FlagLanguages.FirstOrDefault(x => x.Name.IsEqual(keep));
            }
            else
            {
                SelectedFlagLanguage = null;
            }
        }

        private void RefreshSelectedFlagPreview()
        {
            SelectedFlagPreview = FlagAssetCache.GetBitmap(ResolveFlagPathForPreview(SelectedFlagLanguage));
        }

        private string ResolveFlagPathForPreview(GameLanguage language)
        {
            if (language == null)
            {
                return null;
            }

            if (language.HasCustomFlag)
            {
                string customPath = CustomFlagStore.TryResolveAbsolutePath(GetPluginUserDataPath(), language.CustomFlagFileName);
                if (!customPath.IsNullOrEmpty())
                {
                    return customPath;
                }
            }

            if (!language.Alpha2.IsNullOrEmpty())
            {
                string shipped = Path.Combine(
                    GetPluginPath(),
                    "Resources",
                    "Flags",
                    $"{language.Alpha2.ToUpperInvariant()}@3x.png");
                if (FlagAssetCache.FileExists(shipped))
                {
                    return shipped;
                }
            }

            return Path.Combine(GetPluginPath(), "Resources", "Flags", "__.png");
        }

        private void ChooseCustomFlag()
        {
            if (SelectedFlagLanguage == null)
            {
                return;
            }

            string sourcePath = API.Instance.Dialogs.SelectFile(FlagImageFilter);
            if (sourcePath.IsNullOrEmpty())
            {
                return;
            }

            string previousFileName = SelectedFlagLanguage.CustomFlagFileName;
            string storedFileName = CustomFlagStore.CopyFlagImage(
                GetPluginUserDataPath(),
                SelectedFlagLanguage.Name,
                sourcePath);
            if (storedFileName.IsNullOrEmpty())
            {
                _ = API.Instance.Dialogs.ShowErrorMessage(
                    ResourceProvider.GetString("LOCCheckLocalizationsFlagCopyFailed"),
                    "CheckLocalizations");
                return;
            }

            if (!previousFileName.IsNullOrEmpty()
                && !previousFileName.Equals(storedFileName, StringComparison.OrdinalIgnoreCase))
            {
                _ = CustomFlagStore.DeleteFlagImage(GetPluginUserDataPath(), previousFileName);
            }

            SelectedFlagLanguage.CustomFlagFileName = storedFileName;
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages(SelectedFlagLanguage.Name);
            Logger.Info($"[Settings] custom flag set language=\"{SelectedFlagLanguage.Name}\" file=\"{storedFileName}\"");
        }

        private void ResetCustomFlag()
        {
            if (SelectedFlagLanguage == null || !SelectedFlagLanguage.HasCustomFlag)
            {
                return;
            }

            string fileName = SelectedFlagLanguage.CustomFlagFileName;
            _ = CustomFlagStore.DeleteFlagImage(GetPluginUserDataPath(), fileName);
            SelectedFlagLanguage.CustomFlagFileName = null;
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages(SelectedFlagLanguage.Name);
            Logger.Info($"[Settings] custom flag reset language=\"{SelectedFlagLanguage.Name}\"");
        }

        private void AddUserLanguage()
        {
            StringSelectionDialogResult nameResult = API.Instance.Dialogs.SelectString(
                ResourceProvider.GetString("LOCCheckLocalizationsLanguageNamePrompt"),
                ResourceProvider.GetString("LOCCheckLocalizationsFlagsTab"),
                string.Empty);
            if (!nameResult.Result || nameResult.SelectedString.IsNullOrEmpty())
            {
                return;
            }

            string name = nameResult.SelectedString.Trim();
            if (Settings.GameLanguages.Any(x => x.Name.IsEqual(name)))
            {
                _ = API.Instance.Dialogs.ShowMessage(
                    ResourceProvider.GetString("LOCCheckLocalizationsLanguageNameExists"),
                    "CheckLocalizations");
                return;
            }

            StringSelectionDialogResult displayResult = API.Instance.Dialogs.SelectString(
                ResourceProvider.GetString("LOCCheckLocalizationsLanguageDisplayNamePrompt"),
                ResourceProvider.GetString("LOCCheckLocalizationsFlagsTab"),
                name);
            if (!displayResult.Result || displayResult.SelectedString.IsNullOrEmpty())
            {
                return;
            }

            StringSelectionDialogResult alphaResult = API.Instance.Dialogs.SelectString(
                ResourceProvider.GetString("LOCCheckLocalizationsLanguageAlpha2Prompt"),
                ResourceProvider.GetString("LOCCheckLocalizationsFlagsTab"),
                string.Empty);
            string alpha2 = alphaResult.Result ? (alphaResult.SelectedString ?? string.Empty).Trim() : string.Empty;

            GameLanguage language = new GameLanguage
            {
                Name = name,
                DisplayName = displayResult.SelectedString.Trim(),
                Alpha2 = alpha2,
                Alpha3 = string.Empty,
                IsUserDefined = true,
                IsTag = false,
                IsNative = false
            };

            string sourcePath = API.Instance.Dialogs.SelectFile(FlagImageFilter);
            if (!sourcePath.IsNullOrEmpty())
            {
                string storedFileName = CustomFlagStore.CopyFlagImage(GetPluginUserDataPath(), language.Name, sourcePath);
                if (!storedFileName.IsNullOrEmpty())
                {
                    language.CustomFlagFileName = storedFileName;
                }
            }

            Settings.GameLanguages.Add(language);
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages(language.Name);
            Logger.Info($"[Settings] user language added name=\"{language.Name}\" customFlag={language.HasCustomFlag}");
        }

        private void RemoveUserLanguage()
        {
            if (SelectedFlagLanguage == null || !SelectedFlagLanguage.IsUserDefined)
            {
                return;
            }

            MessageBoxResult confirm = API.Instance.Dialogs.ShowMessage(
                ResourceProvider.GetString("LOCCheckLocalizationsConfirmRemoveLanguage"),
                "CheckLocalizations",
                MessageBoxButton.YesNo);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            GameLanguage language = SelectedFlagLanguage;
            if (language.HasCustomFlag)
            {
                _ = CustomFlagStore.DeleteFlagImage(GetPluginUserDataPath(), language.CustomFlagFileName);
            }

            _ = Settings.GameLanguages.Remove(language);
            Settings.RebuildGameLanguagesIndex();
            RefreshFlagLanguages();
            Logger.Info($"[Settings] user language removed name=\"{language.Name}\"");
        }
    }
}
