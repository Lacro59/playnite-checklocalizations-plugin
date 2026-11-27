using CheckLocalizations.Models;
using CommonPluginsShared;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using CheckLocalizations.Services;
using CommonPluginsStores.Steam;
using CommonPluginsStores.Models;
using static CommonPluginsShared.PlayniteTools;

namespace CheckLocalizations.Clients
{
    public class SteamLocalizations
    {
        private static ILogger Logger => LogManager.GetLogger();

        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private SteamApi SteamApi { get; set; }
        private uint AppId { get; set; }


        public SteamLocalizations()
        {
            SteamApi = new SteamApi(PluginDatabase.PluginName, ExternalPlugin.CheckLocalizations);
        }


        public string GetUrl()
        {
            return $"https://store.steampowered.com/app/{AppId}/";
        }

        public string GetGameName()
        {
            return SteamApi.GetGameName(AppId);
        }


        public List<Localization> GetLocalizations(Game game)
        {
            List<Localization> localizations = new List<Localization>();

            try
            {
                AppId = SteamApi.GetAppId(game);
                if (AppId != 0)
                {
                    GameInfos gameInfos = SteamApi.GetGameInfos(AppId.ToString(), null);
                    if (gameInfos == null)
                    {
                        Logger.Warn($"Error retrieving Steam data from {game.Name} - {AppId}");
                        return localizations;
                    }

                    if (gameInfos.Languages.IsNullOrEmpty())
                    {
                        Logger.Warn($"[Steam] Languages empty game=\"{game.Name}\" appId={AppId}");
                        return localizations;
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

                        localizations.Add(new Localization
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
                    Logger.Warn($"Not find for {game.Name}");
                }
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"Error with {game.Name} - {AppId}", true, PluginDatabase.PluginName);
            }

            return localizations;
        }
    }
}
