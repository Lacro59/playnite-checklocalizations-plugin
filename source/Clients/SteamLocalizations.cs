using CheckLocalizations.Models;
using CommonPluginsShared;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using CheckLocalizations.Services;
using CommonPluginsStores.Steam;
using CommonPluginsStores.Models;
using static CommonPluginsShared.PlayniteTools;

namespace CheckLocalizations.Clients
{
    /// <summary>
    /// Fetches localization support data from the Steam store.
    /// </summary>
    public class SteamLocalizations
    {
        private static ILogger Logger => LogManager.GetLogger();

        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private SteamApi SteamApi { get; set; }


        /// <summary>
        /// Initializes a new instance of the <see cref="SteamLocalizations"/> class.
        /// </summary>
        public SteamLocalizations()
        {
            SteamApi = new SteamApi(PluginDatabase.PluginName, ExternalPlugin.CheckLocalizations);
        }


        /// <summary>
        /// Downloads localization rows for <paramref name="game"/> from Steam.
        /// </summary>
        /// <param name="game">Playnite game.</param>
        /// <returns>Self-contained result (rows, URL, game name).</returns>
        public ClientLocalizationsResult GetLocalizations(Game game)
        {
            ClientLocalizationsResult result = new ClientLocalizationsResult();
            uint appId = 0;

            try
            {
                appId = SteamApi.GetAppId(game);
                if (appId != 0)
                {
                    result.Url = $"https://store.steampowered.com/app/{appId}/";
                    result.GameName = SteamApi.GetGameName(appId) ?? string.Empty;

                    GameInfos gameInfos = SteamApi.GetGameInfos(appId.ToString(), null);
                    if (gameInfos == null)
                    {
                        Logger.Warn($"[Steam] retrieve failed game=\"{game.Name}\" appId={appId}");
                        return result;
                    }

                    if (gameInfos.Languages.IsNullOrEmpty())
                    {
                        Logger.Warn($"[Steam] Languages empty game=\"{game.Name}\" appId={appId}");
                        return result;
                    }

                    string[] dataSplited = gameInfos.Languages.Split(new string[] { "<br>" }, StringSplitOptions.None);
                    string[] listLocalizations = dataSplited[0].Split(',');

                    foreach (string localization in listLocalizations)
                    {
                        string language = string.Empty;
                        SupportStatus ui = SupportStatus.Native;
                        SupportStatus audio = SupportStatus.Unknown;
                        SupportStatus sub = SupportStatus.Unknown;

                        if (localization.Contains("<strong>*</strong>"))
                        {
                            audio = SupportStatus.Native;
                            sub = SupportStatus.Native;
                        }

                        string languageRaw = localization.Replace("<strong>*</strong>", string.Empty).Trim();
                        language = languageRaw;
                        switch (language)
                        {
                            case "Portuguese - Brazil":
                                language = "Brazilian Portuguese";
                                break;
                            case "Spanish - Spain":
                                language = "Spanish";
                                break;
                            case "Spanish - Latam":
                            case "Latin American Spanish":
                                language = "Spanish - Latin America";
                                break;
                            case "Chinese Simplified":
                                language = "Simplified Chinese";
                                break;
                            case "Chinese Traditional":
                                language = "Traditional Chinese";
                                break;
                            case "French - Canada":
                            case "French (Canada)":
                                language = "Canadian French";
                                break;
                            default:
                                break;
                        }

                        if (!language.Equals(languageRaw, StringComparison.Ordinal))
                        {
                            Common.LogDebug($"[Steam] language remapped from=\"{languageRaw}\" to=\"{language}\"");
                        }

                        result.Items.Add(new Localization
                        {
                            Language = language,
                            Ui = ui,
                            Audio = audio,
                            Sub = sub,
                            Notes = string.Empty,
                            IsManual = false
                        });
                    }
                }
                else
                {
                    Logger.Warn($"[Steam] appId not found game=\"{game.Name}\"");
                }
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[Steam] get localizations failed game=\"{game.Name}\" appId={appId}", true, PluginDatabase.PluginName);
            }

            return result;
        }
    }
}
