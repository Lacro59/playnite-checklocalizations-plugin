using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace CheckLocalizations.Clients.RetroAchievements
{
    /// <summary>
    /// One RetroAchievements console entry used for Playnite platform matching.
    /// </summary>
    public class ConsoleMapping
    {
        /// <summary>Gets or sets the RetroAchievements console ID.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the human-readable console name.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets keywords and aliases used for platform matching.</summary>
        public List<string> Keywords { get; set; }

        /// <summary>Gets or sets an optional category (e.g. nintendo, sega).</summary>
        public string Category { get; set; }

        /// <summary>Gets or sets match priority (higher values are checked first).</summary>
        public int Priority { get; set; }

        /// <summary>
        /// Gets or sets whether a more specific console must be preferred when keywords overlap
        /// (e.g. Cassette Vision vs Super Cassette Vision).
        /// </summary>
        public bool RequiresExclusionCheck { get; set; }
    }

    /// <summary>
    /// Root container for console mappings loaded from embedded JSON.
    /// </summary>
    public class ConsoleMappingConfig
    {
        /// <summary>Gets or sets all console mappings.</summary>
        public List<ConsoleMapping> Consoles { get; set; }

        /// <summary>Gets or sets modern platforms excluded from RetroAchievements matching.</summary>
        public List<string> ExcludedPlatforms { get; set; }
    }

    /// <summary>
    /// Loads and queries console mappings from the embedded <c>console-mappings.json</c> resource.
    /// </summary>
    public sealed class ConsoleMappingRegistry
    {
        private const string ResourceName = "CheckLocalizations.Clients.RetroAchievements.PlatformMapping.console-mappings.json";

        private static readonly Lazy<ConsoleMappingRegistry> _instance =
            new Lazy<ConsoleMappingRegistry>(() => new ConsoleMappingRegistry());

        private static ILogger Logger => LogManager.GetLogger();

        private readonly ConsoleMappingConfig _config;
        private readonly List<ConsoleMapping> _sortedConsoles;
        private readonly HashSet<string> _excludedPlatforms;

        private ConsoleMappingRegistry()
        {
            _config = LoadConfiguration();
            List<ConsoleMapping> consoles = _config.Consoles ?? new List<ConsoleMapping>();
            _sortedConsoles = SortConsolesByPriority(consoles);
            _excludedPlatforms = new HashSet<string>(
                _config.ExcludedPlatforms ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Gets the singleton registry instance.</summary>
        public static ConsoleMappingRegistry Instance
        {
            get { return _instance.Value; }
        }

        /// <summary>
        /// Attempts to resolve a platform string to a RetroAchievements console ID.
        /// </summary>
        /// <param name="value">Platform specification ID or display name.</param>
        /// <param name="consoleId">Resolved console ID, or 0 when unmatched.</param>
        /// <returns><c>true</c> when a console was matched.</returns>
        public bool TryResolve(string value, out int consoleId)
        {
            consoleId = 0;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string normalized = Normalize(value);
            List<string> tokens = Tokenize(value);

            if (IsExcluded(normalized, tokens))
            {
                return false;
            }

            foreach (ConsoleMapping console in _sortedConsoles)
            {
                if (MatchesConsole(normalized, tokens, console))
                {
                    consoleId = console.Id;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets all registered console mappings (priority order).</summary>
        public IReadOnlyList<ConsoleMapping> GetAllConsoles()
        {
            return _sortedConsoles;
        }

        /// <summary>
        /// Gets a console mapping by RetroAchievements ID.
        /// </summary>
        /// <param name="id">Console ID.</param>
        /// <returns>The mapping, or <c>null</c>.</returns>
        public ConsoleMapping GetConsoleById(int id)
        {
            return _config.Consoles == null
                ? null
                : _config.Consoles.FirstOrDefault(c => c.Id == id);
        }

        private static ConsoleMappingConfig LoadConfiguration()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream stream = assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                {
                    Logger.Error($"[RA] Failed to load console mappings embedded resource: {ResourceName}");
                    return new ConsoleMappingConfig
                    {
                        Consoles = new List<ConsoleMapping>(),
                        ExcludedPlatforms = new List<string>()
                    };
                }

                using (StreamReader reader = new StreamReader(stream))
                {
                    string json = reader.ReadToEnd();
                    if (!Serialization.TryFromJson(json, out ConsoleMappingConfig config, out Exception ex) ||
                        config?.Consoles == null ||
                        config.Consoles.Count == 0)
                    {
                        Logger.Error(ex, "[RA] Failed to parse console-mappings.json");
                        return new ConsoleMappingConfig
                        {
                            Consoles = new List<ConsoleMapping>(),
                            ExcludedPlatforms = new List<string>()
                        };
                    }

                    Logger.Info($"[RA] Loaded console mappings count={config.Consoles.Count}");
                    return config;
                }
            }
        }

        private static List<ConsoleMapping> SortConsolesByPriority(List<ConsoleMapping> consoles)
        {
            return consoles.OrderByDescending(c => c.Priority).ToList();
        }

        private bool IsExcluded(string normalized, IReadOnlyList<string> tokens)
        {
            foreach (string excluded in _excludedPlatforms)
            {
                string normalizedExcluded = Normalize(excluded);
                if (string.IsNullOrWhiteSpace(normalizedExcluded))
                {
                    continue;
                }

                if (string.Equals(normalized, normalizedExcluded, StringComparison.Ordinal))
                {
                    return true;
                }

                if (ContainsToken(tokens, normalizedExcluded))
                {
                    return true;
                }

                if (normalizedExcluded.Length >= 4 && normalized.Contains(normalizedExcluded))
                {
                    return true;
                }
            }

            return false;
        }

        private bool MatchesConsole(string normalized, IReadOnlyList<string> tokens, ConsoleMapping console)
        {
            if (console.Keywords == null || console.Keywords.Count == 0)
            {
                return false;
            }

            foreach (string keyword in console.Keywords)
            {
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    continue;
                }

                string normalizedKeyword = Normalize(keyword);
                if (string.IsNullOrWhiteSpace(normalizedKeyword))
                {
                    continue;
                }

                bool isMatch =
                    string.Equals(normalized, normalizedKeyword, StringComparison.Ordinal) ||
                    ContainsToken(tokens, normalizedKeyword) ||
                    (normalizedKeyword.Length >= 4 && normalized.Contains(normalizedKeyword));

                if (!isMatch)
                {
                    continue;
                }

                if (console.RequiresExclusionCheck)
                {
                    List<ConsoleMapping> moreSpecificConsoles = _sortedConsoles
                        .Where(c => c.Id != console.Id && c.Priority > console.Priority)
                        .ToList();

                    foreach (ConsoleMapping specific in moreSpecificConsoles)
                    {
                        if (MatchesConsole(normalized, tokens, specific))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            return false;
        }

        private static bool ContainsToken(IReadOnlyList<string> tokens, string keyword)
        {
            if (tokens == null || tokens.Count == 0 || string.IsNullOrWhiteSpace(keyword))
            {
                return false;
            }

            for (int i = 0; i < tokens.Count; i++)
            {
                if (string.Equals(tokens[i], keyword, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static List<string> Tokenize(string input)
        {
            List<string> tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(input))
            {
                return tokens;
            }

            string normalized = input.Trim().ToLowerInvariant();
            StringBuilder current = new StringBuilder(normalized.Length);

            foreach (char c in normalized)
            {
                if (char.IsLetterOrDigit(c))
                {
                    current.Append(c);
                }
                else if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
            }

            return tokens;
        }

        private static string Normalize(string input)
        {
            string s = input.Trim().ToLowerInvariant();
            List<char> chars = new List<char>(s.Length);

            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c))
                {
                    chars.Add(c);
                }
            }

            return new string(chars.ToArray());
        }
    }
}
