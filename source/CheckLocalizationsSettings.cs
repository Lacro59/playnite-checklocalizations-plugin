using CheckLocalizations.Models;
using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using CommonPluginsShared.Interfaces;
using CommonPluginsShared.Plugins;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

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
        private CheckLocalizations Plugin { get; }
        private CheckLocalizationsSettings EditingClone { get; set; }

        private CheckLocalizationsSettings _settings;

        /// <summary>Gets or sets the editable settings model.</summary>
        public CheckLocalizationsSettings Settings { get => _settings; set => SetValue(ref _settings, value); }

        /// <inheritdoc/>
        IPluginSettings IPluginSettingsViewModel.Settings => Settings;

        /// <summary>
        /// Initializes a new instance of the <see cref="CheckLocalizationsSettingsViewModel"/> class.
        /// </summary>
        /// <param name="plugin">Owning plugin instance.</param>
        public CheckLocalizationsSettingsViewModel(CheckLocalizations plugin)
        {
            Plugin = plugin;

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

            // Merge newly shipped languages and refresh Alpha2/Alpha3 codes from lang.json.
            List<GameLanguage> missingLanguages = gameLanguages
                .Where(fl => !Settings.GameLanguages.Any(gl => gl.Name == fl.Name))
                .ToList();
            Settings.GameLanguages.AddRange(missingLanguages);
            foreach (GameLanguage gameLanguage in Settings.GameLanguages)
            {
                gameLanguage.Alpha2 = gameLanguages.FirstOrDefault(x => x.Name.IsEqual(gameLanguage.Name))?.Alpha2 ?? string.Empty;
                gameLanguage.Alpha3 = gameLanguages.FirstOrDefault(x => x.Name.IsEqual(gameLanguage.Name))?.Alpha3 ?? string.Empty;
            }

            Settings.RebuildGameLanguagesIndex();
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
    }
}
