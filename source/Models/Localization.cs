using CheckLocalizations.Services;
using CommonPluginsShared.Extensions;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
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

        private static readonly ConcurrentDictionary<string, byte> MissingCustomFlagWarnedLanguages =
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
        /// Gets whether this language maps to a resolvable flag (custom under user data, or shipped via Alpha2).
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

        /// <summary>Gets the Steam-style glyph for <see cref="Ui"/>.</summary>
        [DontSerialize]
        public string UiSteamGlyph => GetSteamGlyph(Ui);

        /// <summary>Gets the Steam-style glyph for <see cref="Audio"/>.</summary>
        [DontSerialize]
        public string AudioSteamGlyph => GetSteamGlyph(Audio);

        /// <summary>Gets the Steam-style glyph for <see cref="Sub"/>.</summary>
        [DontSerialize]
        public string SubSteamGlyph => GetSteamGlyph(Sub);

        /// <summary>Gets the font family for the Steam-style <see cref="Ui"/> glyph.</summary>
        [DontSerialize]
        public FontFamily UiSteamFontFamily => GetSteamFontFamily(Ui);

        /// <summary>Gets the font family for the Steam-style <see cref="Audio"/> glyph.</summary>
        [DontSerialize]
        public FontFamily AudioSteamFontFamily => GetSteamFontFamily(Audio);

        /// <summary>Gets the font family for the Steam-style <see cref="Sub"/> glyph.</summary>
        [DontSerialize]
        public FontFamily SubSteamFontFamily => GetSteamFontFamily(Sub);

        /// <summary>Gets the localized tooltip for <see cref="Ui"/>.</summary>
        [DontSerialize]
        public string UiStatusTooltip => GetStatusTooltip(Ui);

        /// <summary>Gets the localized tooltip for <see cref="Audio"/>.</summary>
        [DontSerialize]
        public string AudioStatusTooltip => GetStatusTooltip(Audio);

        /// <summary>Gets the localized tooltip for <see cref="Sub"/>.</summary>
        [DontSerialize]
        public string SubStatusTooltip => GetStatusTooltip(Sub);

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

        private static void WarnCustomFlagMissingOnce(string language, string customFlagFileName)
        {
            if (language.IsNullOrEmpty())
            {
                return;
            }

            if (!MissingCustomFlagWarnedLanguages.TryAdd(language, 0))
            {
                return;
            }

            Logger.Warn($"[Flags] custom flag missing language=\"{language}\" file=\"{customFlagFileName}\"");
        }

        /// <summary>
        /// Resolves a flag file: user custom under <c>PluginUserDataPath/Flags</c> first, then shipped Alpha2 asset.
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

            if (!PluginDatabase.PluginSettings.TryGetGameLanguage(Language, out GameLanguage gameLanguage))
            {
                return false;
            }

            if (gameLanguage.HasCustomFlag)
            {
                string customPath = CustomFlagStore.TryResolveAbsolutePath(
                    PluginDatabase.Paths.PluginUserDataPath,
                    gameLanguage.CustomFlagFileName);
                if (!customPath.IsNullOrEmpty() && FlagAssetCache.FileExists(customPath))
                {
                    flagPath = customPath;
                    return true;
                }

                WarnCustomFlagMissingOnce(Language, gameLanguage.CustomFlagFileName);
            }

            if (gameLanguage.Alpha2.IsNullOrEmpty())
            {
                return false;
            }

            string candidate = Path.Combine(GetFlagsDirectory(), $"{gameLanguage.Alpha2.ToUpperInvariant()}@3x.png");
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

        /// <summary>
        /// Steam-style glyph: CommonFont for native/hackable (plugin PUA), FontIcoFont Media codepoints otherwise.
        /// </summary>
        private static string GetSteamGlyph(SupportStatus supportStatus)
        {
            switch (supportStatus)
            {
                case SupportStatus.Native:
                    return "\uE93D";
                case SupportStatus.Hackable:
                    return "\uEA36";
                case SupportStatus.NoNative:
                    return "\uEF00";
                case SupportStatus.NotApplicable:
                    return "\uEF22";
                case SupportStatus.Unknown:
                default:
                    return "\uEF4E";
            }
        }

        private static FontFamily GetSteamFontFamily(SupportStatus supportStatus)
        {
            string resourceKey = supportStatus == SupportStatus.Native || supportStatus == SupportStatus.Hackable
                ? "CommonFont"
                : "FontIcoFont";

            if (Application.Current != null && Application.Current.Resources.Contains(resourceKey))
            {
                FontFamily family = Application.Current.Resources[resourceKey] as FontFamily;
                if (family != null)
                {
                    return family;
                }
            }

            return new FontFamily("Segoe UI Symbol");
        }

        private static string GetStatusTooltip(SupportStatus supportStatus)
        {
            string key;
            switch (supportStatus)
            {
                case SupportStatus.Native:
                    key = "LOCCheckLocalizationsSupportNative";
                    break;
                case SupportStatus.Hackable:
                    key = "LOCCheckLocalizationsSupportHackable";
                    break;
                case SupportStatus.NoNative:
                    key = "LOCCheckLocalizationsSupportNoNative";
                    break;
                case SupportStatus.NotApplicable:
                    key = "LOCCheckLocalizationsSupportNotApplicable";
                    break;
                case SupportStatus.Unknown:
                default:
                    key = "LOCCheckLocalizationsSupportUnknown";
                    break;
            }

            return ResourceProvider.GetString(key);
        }

        [DontSerialize]
        public bool UiStylePcGamingWiki => CheckLocalizations.PluginDatabase.PluginSettings.UiStylePcGamingWiki;
        [DontSerialize]
        public bool UiStyleSteam => CheckLocalizations.PluginDatabase.PluginSettings.UiStyleSteam;
    }
}
