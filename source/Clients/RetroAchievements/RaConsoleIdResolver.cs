using Playnite.SDK.Models;
using System;

namespace CheckLocalizations.Clients.RetroAchievements
{
    /// <summary>
    /// Resolves Playnite platforms to RetroAchievements console IDs via <see cref="ConsoleMappingRegistry"/>.
    /// </summary>
    internal static class RaConsoleIdResolver
    {
        private static readonly ConsoleMappingRegistry Registry = ConsoleMappingRegistry.Instance;

        /// <summary>
        /// Attempts to resolve a game's platforms to a RetroAchievements console ID.
        /// </summary>
        /// <param name="game">Playnite game.</param>
        /// <param name="consoleId">Resolved console ID, or 0 when unmatched.</param>
        /// <returns><c>true</c> when a console was matched.</returns>
        public static bool TryResolve(Game game, out int consoleId)
        {
            consoleId = 0;
            if (game?.Platforms == null || game.Platforms.Count == 0)
            {
                return false;
            }

            foreach (Platform platform in game.Platforms)
            {
                if (platform == null)
                {
                    continue;
                }

                if (TryResolveFromString(platform.SpecificationId, out consoleId))
                {
                    return true;
                }

                // Custom / non-standard platforms often lack a usable SpecificationId.
                if (TryResolveFromString(platform.Name, out consoleId))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryResolveFromString(string value, out int consoleId)
        {
            return Registry.TryResolve(value, out consoleId);
        }
    }
}
