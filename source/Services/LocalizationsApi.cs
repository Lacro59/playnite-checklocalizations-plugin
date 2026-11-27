using CheckLocalizations.Clients;
using CheckLocalizations.Models;
using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using CommonPluginsShared.Models;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CheckLocalizations.Services
{
    /// <summary>
    /// Orchestrates localization download from PCGamingWiki and Steam.
    /// </summary>
    public class LocalizationsApi : IDisposable
    {
        private PCGamingWikiLocalizations PCGamingWikiLocalizations { get; set; }
        private SteamLocalizations SteamLocalizations { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalizationsApi"/> class.
        /// </summary>
        public LocalizationsApi()
        {
            PCGamingWikiLocalizations = new PCGamingWikiLocalizations();
            SteamLocalizations = new SteamLocalizations();
        }

        /// <summary>
        /// Gets localizations for a game by identifier.
        /// </summary>
        /// <param name="Id">Playnite game id.</param>
        /// <returns>Merged localization entry.</returns>
        public GameLocalizations GetLocalizations(Guid Id)
        {
            return GetLocalizations(API.Instance.Database.Games.Get(Id));
        }

        /// <summary>
        /// Gets localizations for a game, preferring the richer of PCGamingWiki or Steam sources.
        /// </summary>
        /// <param name="game">Playnite game.</param>
        /// <returns>Merged localization entry.</returns>
        public GameLocalizations GetLocalizations(Game game)
        {
            Thread.Sleep(1000);

            GameLocalizations gameLocalizations = CheckLocalizations.PluginDatabase.GetDefault(game);

            ClientLocalizationsResult wikiResult = null;
            ClientLocalizationsResult steamResult = null;

            Task[] tasks = new Task[2];
            tasks[0] = Task.Run(() => { wikiResult = PCGamingWikiLocalizations.GetLocalizations(game); });
            tasks[1] = Task.Run(() => { steamResult = SteamLocalizations.GetLocalizations(game); });

            Task.WaitAll(tasks);

            List<Localization> localizationsGamingWiki = wikiResult?.Items ?? new List<Localization>();
            List<Localization> localizationsSteam = steamResult?.Items ?? new List<Localization>();

            List<Localization> localizations = new List<Localization>();
            if (localizationsGamingWiki.Count >= localizationsSteam.Count)
            {
                localizations = localizationsGamingWiki;
                Common.LogDebug($"[LocalizationsApi] source=PCGamingWiki game=\"{game.Name}\" count={localizations.Count}");

                gameLocalizations.SourcesLink = new SourceLink
                {
                    Name = "PCGamingWiki",
                    GameName = wikiResult?.GameName,
                    Url = wikiResult?.Url
                };
            }
            else
            {
                // Merged PCGamingWikiLocalizations with SteamLocalizations
                localizations = localizationsSteam.Select(x =>
                {
                    Localization wiki = localizationsGamingWiki.Find(y => y.Language.IsEqual(x.Language));
                    return new Localization
                    {
                        Language = x.Language,
                        Audio = wiki != null ? wiki.Audio : x.Audio,
                        Notes = wiki != null ? wiki.Notes : x.Notes,
                        Sub = wiki != null ? wiki.Sub : x.Sub,
                        Ui = wiki != null ? wiki.Ui : x.Ui,
                        IsManual = x.IsManual
                    };
                }).ToList();
                Common.LogDebug($"[LocalizationsApi] source=Steam game=\"{game.Name}\" count={localizations.Count}");

                gameLocalizations.SourcesLink = new SourceLink
                {
                    Name = "Steam",
                    GameName = steamResult?.GameName,
                    Url = steamResult?.Url
                };
            }

            gameLocalizations.Items = localizations;

            return gameLocalizations;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            PCGamingWikiLocalizations = null;
            SteamLocalizations = null;
        }
    }
}
