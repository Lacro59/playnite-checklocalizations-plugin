using CheckLocalizations.Clients.RetroAchievements.Models;
using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using Playnite.SDK;
using Playnite.SDK.Data;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using static CommonPluginsShared.PlayniteTools;

namespace CheckLocalizations.Clients.RetroAchievements
{
    /// <summary>
    /// Infers localization rows for emulated games from RetroAchievements Web API hashes / patches.
    /// </summary>
    public class RetroAchievementsLocalizations
    {
        private const string BaseUrl = "https://retroachievements.org/API/";
        private const int GameListCacheDays = 5;
        private const string BadConfigNotificationId = "CheckLocalizations-RetroAchievements-BadConfig";

        private static readonly Regex ParentheticalTagRegex =
            new Regex(@"\(([^)]+)\)", RegexOptions.Compiled);

        private static readonly Regex TranslationPathRegex =
            new Regex(@"Translation/([^/]+)/", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Dictionary<string, string> TagToLanguage =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Ru", "Russian" },
                { "Russian", "Russian" },
                { "Fr", "French" },
                { "French", "French" },
                { "De", "German" },
                { "German", "German" },
                { "Es", "Spanish" },
                { "Spanish", "Spanish" },
                { "It", "Italian" },
                { "Italian", "Italian" },
                { "Pt", "Portuguese" },
                { "Br", "Brazilian Portuguese" },
                { "Brazilian", "Brazilian Portuguese" },
                { "Portuguese", "Portuguese" },
                { "J", "Japanese" },
                { "Japan", "Japanese" },
                { "Japanese", "Japanese" },
                { "Ko", "Korean" },
                { "Korean", "Korean" },
                { "Zh", "Chinese Simplified" },
                { "Ch", "Chinese Simplified" },
                { "Chinese", "Chinese Simplified" },
                { "Pl", "Polish" },
                { "Polish", "Polish" },
                { "Nl", "Dutch" },
                { "Dutch", "Dutch" },
                { "Sv", "Swedish" },
                { "Swedish", "Swedish" },
                { "No", "Norwegian" },
                { "Norwegian", "Norwegian" },
                { "Fi", "Finnish" },
                { "Finnish", "Finnish" },
                { "Da", "Danish" },
                { "Danish", "Danish" },
                { "Hu", "Hungarian" },
                { "Hungarian", "Hungarian" },
                { "Cs", "Czech" },
                { "Czech", "Czech" },
                { "Tr", "Turkish" },
                { "Turkish", "Turkish" },
                { "El", "Greek" },
                { "Greek", "Greek" },
                { "He", "Hebrew" },
                { "Hebrew", "Hebrew" },
                { "Ar", "Arabic" },
                { "Arabic", "Arabic" },
                { "Th", "Thai" },
                { "Thai", "Thai" },
                { "Vi", "Vietnamese" },
                { "Vietnamese", "Vietnamese" },
                { "En", "English" },
                { "Eng", "English" },
                { "English", "English" },
                { "USA", "English" },
                { "Europe", "English" },
                { "World", "English" },
                { "UE", "English" },
                { "U", "English" },
                { "E", "English" },
            };

        private static ILogger Logger => LogManager.GetLogger();

        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private static bool _badConfigNotified;

        /// <summary>
        /// Downloads inferred localization rows for <paramref name="game"/> from RetroAchievements.
        /// </summary>
        /// <param name="game">Playnite game.</param>
        /// <returns>Self-contained result (rows, URL, game name).</returns>
        public ClientLocalizationsResult GetLocalizations(Game game)
        {
            ClientLocalizationsResult result = new ClientLocalizationsResult();
            CheckLocalizationsSettings settings = PluginDatabase?.PluginSettings;
            if (settings == null || !settings.EnableRetroAchievements)
            {
                return result;
            }

            if (!settings.IsRetroAchievementsConfigured())
            {
                NotifyBadConfigOnce();
                return result;
            }

            if (game == null)
            {
                return result;
            }

            try
            {
                if (!RaConsoleIdResolver.TryResolve(game, out int consoleId) || consoleId <= 0)
                {
                    Common.LogDebug($"[RA] No consoleId for game=\"{game.Name}\"");
                    return result;
                }

                int gameId = FindGameIdByTitle(game, consoleId, settings.RetroAchievementsKey);
                if (gameId <= 0)
                {
                    Common.LogDebug($"[RA] No game match for game=\"{game.Name}\" consoleId={consoleId}");
                    return result;
                }

                List<RaGameHash> hashes = GetGameHashes(gameId, settings.RetroAchievementsKey);
                if (hashes == null || hashes.Count == 0)
                {
                    Logger.Warn($"[RA] GetGameHashes empty gameId={gameId} game=\"{game.Name}\"");
                    return result;
                }

                string raTitle = FindMatchedTitle(consoleId, settings.RetroAchievementsKey, gameId);
                result.GameName = raTitle.IsNullOrEmpty() ? game.Name : raTitle;
                result.Url = $"https://retroachievements.org/game/{gameId}";
                result.Items = InferLocalizations(hashes);
                Logger.Info($"[RA] inferred game=\"{game.Name}\" gameId={gameId} languages={result.Items.Count}");
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[RA] GetLocalizations failed for \"{game.Name}\"", true, PluginDatabase.PluginName);
            }

            return result;
        }

        private static void NotifyBadConfigOnce()
        {
            if (_badConfigNotified)
            {
                return;
            }

            _badConfigNotified = true;
            Logger.Warn("[RA] Enabled but username or API key is missing");
            API.Instance.Notifications.Add(new NotificationMessage(
                BadConfigNotificationId,
                $"{PluginDatabase.PluginName}\r\n{ResourceProvider.GetString("LOCCheckLocalizationsNotificationsRetroAchievementsBadConfig")}",
                NotificationType.Error,
                () => ShowPluginSettings(ExternalPlugin.CheckLocalizations)));
        }

        private int FindGameIdByTitle(Game game, int consoleId, string apiKey)
        {
            List<RaGameListItem> games = GetGameList(consoleId, apiKey);
            if (games == null || games.Count == 0)
            {
                return 0;
            }

            string playniteTitle = NormalizeGameName(game.Name, true);
            foreach (RaGameListItem raGame in games.OrderByDescending(x => x.Title))
            {
                if (raGame == null || raGame.Title.IsNullOrEmpty() || raGame.ID <= 0)
                {
                    continue;
                }

                if (TitlesMatch(playniteTitle, raGame.Title))
                {
                    Common.LogDebug($"[RA] title match game=\"{game.Name}\" gameId={raGame.ID} raTitle=\"{raGame.Title}\"");
                    return raGame.ID;
                }
            }

            return 0;
        }

        private string FindMatchedTitle(int consoleId, string apiKey, int gameId)
        {
            List<RaGameListItem> games = GetGameList(consoleId, apiKey);
            RaGameListItem match = games?.FirstOrDefault(x => x != null && x.ID == gameId);
            return match?.Title;
        }

        private static bool TitlesMatch(string normalizedPlayniteTitle, string raTitle)
        {
            string normalizedRa = NormalizeGameName(raTitle, true);
            if (normalizedPlayniteTitle.IsEqual(normalizedRa))
            {
                return true;
            }

            string[] pipeSplits = raTitle.Split('|');
            if (pipeSplits.Length > 1)
            {
                foreach (string split in pipeSplits)
                {
                    if (normalizedPlayniteTitle.IsEqual(NormalizeGameName(split.Trim(), true)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private List<RaGameListItem> GetGameList(int consoleId, string apiKey)
        {
            string cachePath = Path.Combine(
                PluginDatabase.Paths.PluginUserDataPath,
                $"RA_Games_{consoleId}.json");

            if (File.Exists(cachePath) &&
                File.GetLastWriteTime(cachePath).AddDays(GameListCacheDays) > DateTime.Now &&
                Serialization.TryFromJsonFile(cachePath, out List<RaGameListItem> cached) &&
                cached != null)
            {
                Common.LogDebug($"[RA] GameList cache hit consoleId={consoleId} count={cached.Count}");
                return cached;
            }

            string url = $"{BaseUrl}API_GetGameList.php?y={Uri.EscapeDataString(apiKey)}&i={consoleId}&h=1&f=1";
            string response = DownloadJson(url);
            if (response.IsNullOrEmpty())
            {
                return new List<RaGameListItem>();
            }

            if (response.IndexOf("Unauthenticated", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Logger.Warn("[RA] Unauthenticated response from GetGameList");
                NotifyBadConfigOnce();
                return new List<RaGameListItem>();
            }

            if (!Serialization.TryFromJson(response, out List<RaGameListItem> games, out Exception ex) || games == null)
            {
                Logger.Error(ex, $"[RA] Failed to parse GetGameList consoleId={consoleId}");
                return new List<RaGameListItem>();
            }

            Common.LogDebug($"[RA] GameList fetched consoleId={consoleId} count={games.Count}");

            try
            {
                File.WriteAllText(cachePath, Serialization.ToJson(games), Encoding.UTF8);
            }
            catch (Exception writeEx)
            {
                Logger.Warn(writeEx, $"[RA] Failed to write GameList cache consoleId={consoleId}");
            }

            return games;
        }

        private List<RaGameHash> GetGameHashes(int gameId, string apiKey)
        {
            string url = $"{BaseUrl}API_GetGameHashes.php?y={Uri.EscapeDataString(apiKey)}&i={gameId}";
            string response = DownloadJson(url);
            if (response.IsNullOrEmpty())
            {
                return new List<RaGameHash>();
            }

            if (response.IndexOf("Unauthenticated", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Logger.Warn("[RA] Unauthenticated response from GetGameHashes");
                NotifyBadConfigOnce();
                return new List<RaGameHash>();
            }

            if (!Serialization.TryFromJson(response, out RaGameHashesResponse wrapper, out Exception ex) ||
                wrapper?.Results == null)
            {
                Logger.Error(ex, $"[RA] Failed to parse GetGameHashes gameId={gameId}");
                return new List<RaGameHash>();
            }

            return wrapper.Results;
        }

        private static string DownloadJson(string url)
        {
            try
            {
                return Web.DownloadStringData(url).GetAwaiter().GetResult();
            }
            catch (WebException ex)
            {
                Common.LogError(ex, false, "[RA] HTTP failed", true, PluginDatabase.PluginName);
                return string.Empty;
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, "[RA] DownloadJson failed", true, PluginDatabase.PluginName);
                return string.Empty;
            }
        }

        /// <summary>
        /// Combination A: all hashes in the set; Ui Hackable for rapatches/Translation, else Native for region tags.
        /// </summary>
        internal static List<Localization> InferLocalizations(IEnumerable<RaGameHash> hashes)
        {
            Dictionary<string, Localization> byLanguage =
                new Dictionary<string, Localization>(StringComparer.OrdinalIgnoreCase);

            foreach (RaGameHash hash in hashes ?? Enumerable.Empty<RaGameHash>())
            {
                if (hash == null)
                {
                    continue;
                }

                bool isHackable = IsHackable(hash);
                foreach (string language in ExtractLanguages(hash))
                {
                    SupportStatus ui = isHackable ? SupportStatus.Hackable : SupportStatus.Native;
                    string notes = BuildNotes(hash);

                    if (!byLanguage.TryGetValue(language, out Localization existing))
                    {
                        byLanguage[language] = new Localization
                        {
                            Language = language,
                            Ui = ui,
                            Audio = SupportStatus.Unknown,
                            Sub = SupportStatus.Unknown,
                            Notes = notes,
                            IsManual = false
                        };
                        continue;
                    }

                    if (existing.Ui != SupportStatus.Hackable && ui == SupportStatus.Hackable)
                    {
                        existing.Ui = SupportStatus.Hackable;
                        existing.Notes = notes;
                    }
                    else if (existing.Notes.IsNullOrEmpty() && !notes.IsNullOrEmpty())
                    {
                        existing.Notes = notes;
                    }
                }
            }

            return byLanguage.Values
                .OrderBy(x => x.Language, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool IsHackable(RaGameHash hash)
        {
            if (hash.Labels != null &&
                hash.Labels.Any(l => l != null && l.Equals("rapatches", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            return !hash.PatchUrl.IsNullOrEmpty() &&
                   hash.PatchUrl.IndexOf("Translation", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static IEnumerable<string> ExtractLanguages(RaGameHash hash)
        {
            HashSet<string> languages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!hash.PatchUrl.IsNullOrEmpty())
            {
                Match translationMatch = TranslationPathRegex.Match(hash.PatchUrl);
                if (translationMatch.Success)
                {
                    TryAddLanguageTag(languages, translationMatch.Groups[1].Value);
                }
            }

            if (!hash.Name.IsNullOrEmpty())
            {
                foreach (Match match in ParentheticalTagRegex.Matches(hash.Name))
                {
                    string inner = match.Groups[1].Value;
                    string[] parts = inner.Split(new[] { ',', '/' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string part in parts)
                    {
                        TryAddLanguageTag(languages, part.Trim());
                    }
                }
            }

            return languages;
        }

        private static void TryAddLanguageTag(HashSet<string> languages, string tag)
        {
            if (tag.IsNullOrEmpty())
            {
                return;
            }

            if (TagToLanguage.TryGetValue(tag, out string language))
            {
                languages.Add(language);
                return;
            }

            string compacted = tag.Replace(" ", string.Empty);
            if (TagToLanguage.TryGetValue(compacted, out language))
            {
                languages.Add(language);
                return;
            }

            Common.LogDebug($"[RA] Unknown language tag ignored: {tag}");
        }

        private static string BuildNotes(RaGameHash hash)
        {
            StringBuilder notes = new StringBuilder();
            if (!hash.Name.IsNullOrEmpty())
            {
                notes.Append(hash.Name);
            }

            if (!hash.PatchUrl.IsNullOrEmpty())
            {
                if (notes.Length > 0)
                {
                    notes.Append(" | ");
                }

                notes.Append(hash.PatchUrl);
            }

            return notes.ToString();
        }
    }
}
