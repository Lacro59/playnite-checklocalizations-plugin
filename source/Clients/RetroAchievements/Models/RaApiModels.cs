using System.Collections.Generic;

namespace CheckLocalizations.Clients.RetroAchievements.Models
{
    /// <summary>
    /// One game entry from <c>API_GetGameList</c>.
    /// </summary>
    public class RaGameListItem
    {
        /// <summary>Gets or sets the RetroAchievements game title.</summary>
        public string Title { get; set; }

        /// <summary>Gets or sets the RetroAchievements game ID.</summary>
        public int ID { get; set; }

        /// <summary>Gets or sets the console ID.</summary>
        public int ConsoleID { get; set; }

        /// <summary>Gets or sets the console display name.</summary>
        public string ConsoleName { get; set; }

        /// <summary>Gets or sets ROM hashes when <c>h=1</c> was requested.</summary>
        public List<string> Hashes { get; set; }
    }

    /// <summary>
    /// Wrapper for <c>API_GetGameHashes</c> results.
    /// </summary>
    public class RaGameHashesResponse
    {
        /// <summary>Gets or sets supported file / patch hash entries.</summary>
        public List<RaGameHash> Results { get; set; }
    }

    /// <summary>
    /// One supported hash / patch entry from RetroAchievements.
    /// </summary>
    public class RaGameHash
    {
        /// <summary>Gets or sets the MD5 hash.</summary>
        public string MD5 { get; set; }

        /// <summary>Gets or sets the file / dump name (often includes region and language tags).</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets hash labels (e.g. nointro, rapatches).</summary>
        public List<string> Labels { get; set; }

        /// <summary>Gets or sets the optional patch download URL.</summary>
        public string PatchUrl { get; set; }
    }
}
