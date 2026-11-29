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
        /// Gets localizations for a game by union of PCGamingWiki and Steam rows (PCGamingWiki fields win on overlap).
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

            // Union by language: keep every PCGamingWiki row; add Steam-only languages.
            List<Localization> localizations = new List<Localization>(localizationsGamingWiki);
            int addedFromSteam = 0;
            foreach (Localization steam in localizationsSteam)
            {
                if (localizations.Any(existing => existing.Language.IsEqual(steam.Language)))
                {
                    continue;
                }

                localizations.Add(steam);
                addedFromSteam++;
            }

            // Displayed source: PCGamingWiki whenever it contributed at least one row.
            if (localizationsGamingWiki.Count > 0)
            {
                gameLocalizations.SourcesLink = new SourceLink
                {
                    Name = "PCGamingWiki",
                    GameName = wikiResult?.GameName,
                    Url = wikiResult?.Url
                };
            }
            else
            {
                gameLocalizations.SourcesLink = new SourceLink
                {
                    Name = "Steam",
                    GameName = steamResult?.GameName,
                    Url = steamResult?.Url
                };
            }

            Common.LogDebug($"[LocalizationsApi] merge game=\"{game.Name}\" wiki={localizationsGamingWiki.Count} steam={localizationsSteam.Count} addedFromSteam={addedFromSteam} total={localizations.Count} sourceLink={gameLocalizations.SourcesLink.Name}");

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
