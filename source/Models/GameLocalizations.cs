using CommonPluginsShared.Collections;
using System;
using System.Linq;

namespace CheckLocalizations.Models
{
    /// <summary>
    /// Per-game localization entry stored by CheckLocalizations (typed language list).
    /// </summary>
    public class GameLocalizations : PluginGameCollection<Localization>
    {
        /// <summary>
        /// Gets or sets a value indicating whether web data has already been merged once for an entry that only had manual languages.
        /// </summary>
        public bool HasChecked { get; set; }

        /// <summary>
        /// Indicates whether one of the languages is the native language configured in settings.
        /// </summary>
        /// <returns><c>true</c> if a native language is present; otherwise <c>false</c>.</returns>
        public bool HasNativeSupport()
        {
            return CheckLocalizations.PluginDatabase.PluginSettings.GameLanguages
                .Where(gameLanguage => gameLanguage.IsNative)
                .Any(gameLanguage => Items
                    .Any(item => string.Equals(item.Language, gameLanguage.Name, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Indicates whether the entry contains at least one manually added language.
        /// </summary>
        /// <returns><c>true</c> if a manual language exists; otherwise <c>false</c>.</returns>
        public bool HasManual()
        {
            return Items?.Count(x => x.IsManual) > 0;
        }
    }
}
