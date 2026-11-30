using Playnite.SDK.Data;

namespace CheckLocalizations.Models
{
    /// <summary>
    /// Catalogue language entry (shipped via <c>lang.json</c> and/or user-defined), with optional custom flag file.
    /// </summary>
    public class GameLanguage
    {
        /// <summary>Canonical language key (store / PCGW / manual).</summary>
        public string Name { get; set; }

        /// <summary>Display label shown in UI.</summary>
        public string DisplayName { get; set; }

        /// <summary>Gets or sets whether this language is selected for tagging.</summary>
        public bool IsTag { get; set; }

        /// <summary>Gets or sets whether this language is treated as native for tagging.</summary>
        public bool IsNative { get; set; }

        /// <summary>ISO-style Alpha-2 code used to resolve shipped flag assets.</summary>
        public string Alpha2 { get; set; }

        /// <summary>ISO-style Alpha-3 code.</summary>
        public string Alpha3 { get; set; }

        /// <summary>ISO 639-1 code when known.</summary>
        public string ISO_639_1 { get; set; }

        /// <summary>ISO 639-2 code when known.</summary>
        public string ISO_639_2 { get; set; }

        /// <summary>
        /// Gets or sets whether the user added this language (absent from shipped <c>lang.json</c>).
        /// Survives settings reload; Alpha2/Alpha3 are not overwritten from the catalogue when true and missing from <c>lang.json</c>.
        /// </summary>
        public bool IsUserDefined { get; set; }

        /// <summary>
        /// File name only of a user-provided flag under <c>PluginUserDataPath/Flags</c> (empty = use shipped asset / fallback).
        /// </summary>
        public string CustomFlagFileName { get; set; }

        /// <summary>Gets whether a custom flag file name is set.</summary>
        [DontSerialize]
        public bool HasCustomFlag => !string.IsNullOrEmpty(CustomFlagFileName);
    }
}
