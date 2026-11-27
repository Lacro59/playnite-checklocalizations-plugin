using CheckLocalizations.Services;
using CommonPluginsShared.Extensions;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace CheckLocalizations.Models
{
    public enum SupportStatus
    {
        Native,
        NoNative,
        Hackable,
        NotApplicable,
        Unknown
    }


    public class Localization : ObservableObject
    {
        private static ILogger Logger => LogManager.GetLogger();
        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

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
                string pathResourcesFlags = GetFlagsDirectory();
                if (TryGetFlagFilePath(out string flagPath))
                {
                    return flagPath;
                }

                string alpha2 = PluginDatabase.PluginSettings.GameLanguages
                    .FirstOrDefault(x => x.Name.IsEqual(Language))?.Alpha2;
                Logger.Warn($"[Flags] No flag find language=\"{Language}\" alpha2=\"{alpha2}\"");
                return Path.Combine(pathResourcesFlags, "__.png");
            }
        }

        [DontSerialize]
        public BitmapImage FlagIcon => BitmapExtensions.BitmapFromFile(FlagIconPath);

        [DontSerialize]
        public string DisplayName
        {
            get
            {
                GameLanguage gameLanguage = CheckLocalizations.PluginDatabase.PluginSettings.GameLanguages
                    .FirstOrDefault(x => x.Name.Equals(Language, StringComparison.OrdinalIgnoreCase));

                return gameLanguage?.DisplayName ?? Language;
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
            return Path.Combine(PluginDatabase.Paths.PluginPath, "Resources", "Flags");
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

            string alpha2 = PluginDatabase.PluginSettings.GameLanguages
                .FirstOrDefault(x => x.Name.IsEqual(Language))?.Alpha2;
            if (alpha2.IsNullOrEmpty())
            {
                return false;
            }

            string candidate = Path.Combine(GetFlagsDirectory(), $"{alpha2.ToUpperInvariant()}@3x.png");
            if (!File.Exists(candidate))
            {
                return false;
            }

            flagPath = candidate;
            return true;
        }

        private string GetImage(SupportStatus supportStatus)
        {
            string pluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            switch (supportStatus)
            {
                case SupportStatus.Hackable:
                    return $"{pluginFolder}\\Resources\\hackable.png";
                case SupportStatus.Native:
                    return $"{pluginFolder}\\Resources\\native.png";
                case SupportStatus.NoNative:
                    return $"{pluginFolder}\\Resources\\nonative.png";
                case SupportStatus.NotApplicable:
                    return $"{pluginFolder}\\Resources\\notapplicable.png";
                case SupportStatus.Unknown:
                    return $"{pluginFolder}\\Resources\\unknown.png";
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
