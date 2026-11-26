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

            List<Localization> LocalizationsGamingWiki = new List<Localization>();
            List<Localization> LocalizationsSteam = new List<Localization>();

            Task[] tasks = new Task[2];
            tasks[0] = Task.Run(() => { LocalizationsGamingWiki = PCGamingWikiLocalizations.GetLocalizations(game); });
            tasks[1] = Task.Run(() => { LocalizationsSteam = SteamLocalizations.GetLocalizations(game); });

            Task.WaitAll(tasks);

            List<Localization> Localizations = new List<Localization>();
            if (LocalizationsGamingWiki.Count >= LocalizationsSteam.Count)
            {
                Localizations = LocalizationsGamingWiki;
                Common.LogDebug($"[LocalizationsApi] source=PCGamingWiki game=\"{game.Name}\" count={Localizations.Count}");

                gameLocalizations.SourcesLink = new SourceLink { Name = "PCGamingWiki", GameName = PCGamingWikiLocalizations.GetGameName(), Url = PCGamingWikiLocalizations.GetUrl() };
            }
            else
            {
                // Merged PCGamingWikiLocalizations with SteamLocalizations
                Localizations = LocalizationsSteam.Select(x =>
                {
                    Localization wiki = LocalizationsGamingWiki.Find(y => y.Language.IsEqual(x.Language));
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
                Common.LogDebug($"[LocalizationsApi] source=Steam game=\"{game.Name}\" count={Localizations.Count}");

                gameLocalizations.SourcesLink = new SourceLink { Name = "Steam", GameName = SteamLocalizations.GetGameName(), Url = SteamLocalizations.GetUrl() };
            }

            gameLocalizations.Items = Localizations;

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
