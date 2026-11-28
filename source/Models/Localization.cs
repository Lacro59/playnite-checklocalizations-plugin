using CheckLocalizations.Services;
using CommonPluginsShared.Extensions;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace CheckLocalizations.Models
{
    /// <summary>Support level for UI, audio or subtitles.</summary>
    public enum SupportStatus
    {
        Native,
        NoNative,
        Hackable,
        NotApplicable,
        Unknown
    }


    /// <summary>
    /// One language row for a game (store / wiki / manual), with display and flag helpers for theme bindings.
    /// </summary>
    public class Localization : ObservableObject
    {
        private static ILogger Logger => LogManager.GetLogger();
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private static readonly ConcurrentDictionary<string, byte> MissingFlagWarnedLanguages =
            new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        private static string _flagsDirectory;
        private static string _fallbackFlagPath;
        private static string _iconHackable;
        private static string _iconNative;
        private static string _iconNoNative;
        private static string _iconNotApplicable;
        private static string _iconUnknown;

        public string Language { get; set; }
        public SupportStatus Ui { get; set; }
        public SupportStatus Audio { get; set; }
        public SupportStatus Sub { get; set; }
        public string Notes { get; set; }
        public bool IsManual { get; set; }

        [DontSerialize]
        public string UiIcon => GetImage(Ui);
        [DontSerialize]
        public string AudioIcon => GetImage(Audio);
        [DontSerialize]
        public string SubIcon => GetImage(Sub);

        /// <summary>
        /// Gets whether this language maps to an existing flag asset via <c>lang.json</c> Alpha2.
        /// </summary>
        [DontSerialize]
        public bool IsKnowFlag => TryGetFlagFilePath(out _);

        /// <summary>
        /// Gets the absolute path of the flag image for <see cref="Language"/>, or the fallback <c>__.png</c>.
        /// </summary>
        [DontSerialize]
        public string FlagIconPath
        {
            get
            {
                if (TryGetFlagFilePath(out string flagPath))
                {
                    return flagPath;
                }

                PluginDatabase.PluginSettings.TryGetGameLanguage(Language, out GameLanguage missingLanguage);
                string alpha2 = missingLanguage?.Alpha2;
                WarnMissingFlagOnce(Language, alpha2);
                return GetFallbackFlagPath();
            }
        }

        [DontSerialize]
        public BitmapImage FlagIcon => FlagAssetCache.GetBitmap(FlagIconPath);

        [DontSerialize]
        public string DisplayName
        {
            get
            {
                if (PluginDatabase.PluginSettings.TryGetGameLanguage(Language, out GameLanguage gameLanguage))
                {
                    return gameLanguage.DisplayName ?? Language;
                }

                return Language;
            }
        }


        [DontSerialize]
        public bool IsOkUi => Ui == SupportStatus.Native || Ui == SupportStatus.Hackable;
        [DontSerialize]
        public bool IsOkAudio => Audio == SupportStatus.Native || Audio == SupportStatus.Hackable;
        [DontSerialize]
        public bool IsOkSub => Sub == SupportStatus.Native || Sub == SupportStatus.Hackable;

        private static string GetFlagsDirectory()
        {
            if (_flagsDirectory == null)
            {
                _flagsDirectory = Path.Combine(PluginDatabase.Paths.PluginPath, "Resources", "Flags");
            }

            return _flagsDirectory;
        }

        private static string GetFallbackFlagPath()
        {
            if (_fallbackFlagPath == null)
            {
                _fallbackFlagPath = Path.Combine(GetFlagsDirectory(), "__.png");
            }

            return _fallbackFlagPath;
        }

        private static void WarnMissingFlagOnce(string language, string alpha2)
        {
            if (language.IsNullOrEmpty())
            {
                return;
            }

            if (!MissingFlagWarnedLanguages.TryAdd(language, 0))
            {
                return;
            }

            Logger.Warn($"[Flags] no flag language=\"{language}\" alpha2=\"{alpha2}\"");
        }

        /// <summary>
        /// Resolves a flag file from <see cref="Language"/> via <c>GameLanguages</c> Alpha2 when the PNG exists.
        /// </summary>
        /// <param name="flagPath">Absolute path when found.</param>
        /// <returns><c>true</c> when a concrete flag file exists.</returns>
        private bool TryGetFlagFilePath(out string flagPath)
        {
            flagPath = null;
            if (Language.IsNullOrEmpty())
            {
                return false;
            }

            if (!PluginDatabase.PluginSettings.TryGetGameLanguage(Language, out GameLanguage gameLanguage)
                || gameLanguage.Alpha2.IsNullOrEmpty())
            {
                return false;
            }

            string alpha2 = gameLanguage.Alpha2;

            string candidate = Path.Combine(GetFlagsDirectory(), $"{alpha2.ToUpperInvariant()}@3x.png");
            if (!FlagAssetCache.FileExists(candidate))
            {
                return false;
            }

            flagPath = candidate;
            return true;
        }

        private static void EnsureStatusIconPaths()
        {
            if (_iconNative != null)
            {
                return;
            }

            string pluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
            string resources = Path.Combine(pluginFolder, "Resources");
            _iconHackable = Path.Combine(resources, "hackable.png");
            _iconNative = Path.Combine(resources, "native.png");
            _iconNoNative = Path.Combine(resources, "nonative.png");
            _iconNotApplicable = Path.Combine(resources, "notapplicable.png");
            _iconUnknown = Path.Combine(resources, "unknown.png");
        }

        private static string GetImage(SupportStatus supportStatus)
        {
            EnsureStatusIconPaths();

            switch (supportStatus)
            {
                case SupportStatus.Hackable:
                    return _iconHackable;
                case SupportStatus.Native:
                    return _iconNative;
                case SupportStatus.NoNative:
                    return _iconNoNative;
                case SupportStatus.NotApplicable:
                    return _iconNotApplicable;
                case SupportStatus.Unknown:
                    return _iconUnknown;
                default:
                    return string.Empty;
            }
        }


        [DontSerialize]
        public bool UiStylePcGamingWiki => CheckLocalizations.PluginDatabase.PluginSettings.UiStylePcGamingWiki;
        [DontSerialize]
        public bool UiStyleSteam => CheckLocalizations.PluginDatabase.PluginSettings.UiStyleSteam;
    }
}
