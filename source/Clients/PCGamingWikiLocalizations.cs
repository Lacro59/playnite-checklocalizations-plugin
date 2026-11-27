using AngleSharp.Dom;
using AngleSharp.Dom.Html;
using AngleSharp.Parser.Html;
using CheckLocalizations.Models;
using CheckLocalizations.Services;
using CommonPluginsShared;
using CommonPluginsStores.PCGamingWiki;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;
using static CommonPluginsShared.PlayniteTools;

namespace CheckLocalizations.Clients
{
    /// <summary>
    /// Fetches localization support data from PCGamingWiki.
    /// </summary>
    public class PCGamingWikiLocalizations
    {
        private static ILogger Logger => LogManager.GetLogger();

        private static LocalizationsDatabase PluginDatabase => CheckLocalizations.PluginDatabase;

        private PCGamingWikiApi _pcGamingWikiApi;

        internal PCGamingWikiApi PCGamingWikiApi
        {
            get
            {
                if (_pcGamingWikiApi == null)
                {
                    _pcGamingWikiApi = new PCGamingWikiApi(PluginDatabase.PluginName, ExternalPlugin.CheckLocalizations);
                }
                return _pcGamingWikiApi;
            }

            set => _pcGamingWikiApi = value;
        }


        private static Dictionary<string, SupportStatus> SupportStatusMap => new Dictionary<string, SupportStatus>
        {
            { "native support", SupportStatus.Native },
            { "no native support", SupportStatus.NoNative },
            { "hackable", SupportStatus.Hackable },
            { "not applicable", SupportStatus.NotApplicable }
        };


        /// <summary>
        /// Initializes a new instance of the <see cref="PCGamingWikiLocalizations"/> class.
        /// </summary>
        public PCGamingWikiLocalizations()
        {

        }


        /// <summary>
        /// Downloads localization rows for <paramref name="game"/> from PCGamingWiki.
        /// </summary>
        /// <param name="game">Playnite game.</param>
        /// <returns>Self-contained result (rows, URL, game name).</returns>
        public ClientLocalizationsResult GetLocalizations(Game game)
        {
            ClientLocalizationsResult result = new ClientLocalizationsResult();
            uint steamAppId = 0;
            bool steamAppIdLookupAttempted = false;
            string url = PCGamingWikiApi.FindGoodUrl(game, ref steamAppId, ref steamAppIdLookupAttempted);

            if (!url.IsNullOrEmpty())
            {
                result = GetLocalizations(url);
                if (result.Items.Count > 0)
                {
                    return result;
                }
            }

            Logger.Warn($"[PCGamingWiki] localizations not found game=\"{game.Name}\"");
            return result;
        }

        private ClientLocalizationsResult GetLocalizations(string url)
        {
            ClientLocalizationsResult result = new ClientLocalizationsResult();
            List<Localization> localizations = result.Items;
            string pageUrl = url;
            string gameName = string.Empty;

            try
            {
                // Prefer MediaWiki parse API: /wiki/ and appid.php HTML endpoints are Cloudflare-blocked
                // for Web.DownloadStringData (HTTP 403 challenge page, zero l10n rows).
                string displayTitle;
                string response = PCGamingWikiApi.DownloadWikiHtmlViaParseApi(url, out displayTitle);
                if (response.IsNullOrEmpty())
                {
                    // Detail already logged by PCGamingWikiApi (empty / invalid / Cloudflare / no HTML).
                    return result;
                }

                string wikiPageUrl = PCGamingWikiApi.BuildWikiPageUrl(
                    !displayTitle.IsNullOrEmpty() ? displayTitle : PCGamingWikiApi.TryGetWikiPageTitle(url));
                if (!wikiPageUrl.IsNullOrEmpty())
                {
                    pageUrl = wikiPageUrl;
                }

                HtmlParser parser = new HtmlParser();
                IHtmlDocument htmlLocalization = parser.Parse(response);

                gameName = !displayTitle.IsNullOrEmpty()
                    ? displayTitle
                    : htmlLocalization.QuerySelector("h1.article-title")?.InnerHtml;

                foreach (IElement row in htmlLocalization.QuerySelectorAll("tr.table-l10n-body-row"))
                {
                    IElement th = row.QuerySelector("th");
                    if (th == null)
                    {
                        continue;
                    }

                    string language = Regex.Replace(th.InnerHtml, "<.+?>(.*)<.+?>", "$1");
                    SupportStatus ui = SupportStatus.Unknown;
                    SupportStatus audio = SupportStatus.Unknown;
                    SupportStatus sub = SupportStatus.Unknown;
                    string notes = string.Empty;

                    int i = 1;
                    foreach (IElement td in row.QuerySelectorAll("td"))
                    {
                        IElement statusDiv = td.QuerySelector("div");
                        string statusTitle = statusDiv?.GetAttribute("title");
                        switch (i)
                        {
                            case 1:
                                ui = GetSupportStatus(statusTitle);
                                break;
                            case 2:
                                audio = GetSupportStatus(statusTitle);
                                break;
                            case 3:
                                sub = GetSupportStatus(statusTitle);
                                break;
                            case 4:
                                notes = Regex.Replace(td.InnerHtml, "<.+?>(.*)<.+?>", "$1");
                                break;
                            default:
                                break;
                        }
                        i++;
                    }

                    notes = Regex.Replace(notes, "(</[^>]*>)", string.Empty);
                    notes = Regex.Replace(notes, "(<[^>]*>)", string.Empty);

                    localizations.Add(new Localization
                    {
                        Language = language,
                        Ui = ui,
                        Audio = audio,
                        Sub = sub,
                        Notes = WebUtility.HtmlDecode(notes),
                        IsManual = false
                    });
                }

                Common.LogDebug($"[PCGamingWiki] parse ok title=\"{gameName}\" count={localizations.Count} url=\"{pageUrl}\"");
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[PCGamingWiki] parse failed url=\"{url}\"", true, PluginDatabase.PluginName);
            }

            result.Url = pageUrl ?? string.Empty;
            result.GameName = gameName ?? string.Empty;
            return result;
        }


        private SupportStatus GetSupportStatus(string title)
        {
            if (title.IsNullOrEmpty())
            {
                return SupportStatus.Unknown;
            }

            return SupportStatusMap.TryGetValue(title.ToLower(), out SupportStatus status) ? status : SupportStatus.Unknown;
        }
    }
}
