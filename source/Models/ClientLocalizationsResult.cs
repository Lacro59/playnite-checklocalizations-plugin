using System.Collections.Generic;

namespace CheckLocalizations.Models
{
    /// <summary>
    /// Self-contained result of a single localization client fetch (rows, URL, game name).
    /// </summary>
    public class ClientLocalizationsResult
    {
        /// <summary>
        /// Parsed localization rows (may be empty).
        /// </summary>
        public List<Localization> Items { get; set; }

        /// <summary>
        /// Source page or store URL for the game.
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Display name reported by the source.
        /// </summary>
        public string GameName { get; set; }

        /// <summary>
        /// Initializes an empty result.
        /// </summary>
        public ClientLocalizationsResult()
        {
            Items = new List<Localization>();
            Url = string.Empty;
            GameName = string.Empty;
        }
    }
}
