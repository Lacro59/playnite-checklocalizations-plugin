using CommonPluginsShared.Extensions;
using System;
using System.Collections.Concurrent;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

namespace CheckLocalizations.Services
{
    /// <summary>
    /// Session cache for flag file existence checks and decoded <see cref="BitmapImage"/> instances.
    /// </summary>
    public static class FlagAssetCache
    {
        /// <summary>Decode width for theme flag thumbnails (avoids full @3x decode on the UI thread).</summary>
        private const int FlagDecodePixelWidth = 128;

        private static readonly BitmapLoadProperties FlagLoadProperties = new BitmapLoadProperties(FlagDecodePixelWidth, 0);
        private static readonly ConcurrentDictionary<string, bool> ExistsByPath =
            new ConcurrentDictionary<string, bool>(System.StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, BitmapImage> ImageByPath =
            new ConcurrentDictionary<string, BitmapImage>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Returns whether <paramref name="path"/> exists on disk, caching the result for the session.
        /// </summary>
        /// <param name="path">Absolute file path.</param>
        /// <returns><c>true</c> when the file exists.</returns>
        public static bool FileExists(string path)
        {
            if (path.IsNullOrEmpty())
            {
                return false;
            }

            return ExistsByPath.GetOrAdd(path, p => File.Exists(p));
        }

        /// <summary>
        /// Loads a flag image once per path for the session (frozen, decode-width limited).
        /// </summary>
        /// <param name="path">Absolute image path.</param>
        /// <returns>Cached <see cref="BitmapImage"/>, or <c>null</c> when loading fails.</returns>
        public static BitmapImage GetBitmap(string path)
        {
            if (path.IsNullOrEmpty())
            {
                return null;
            }

            return ImageByPath.GetOrAdd(path, p => BitmapExtensions.BitmapFromFile(p, FlagLoadProperties));
        }
    }
}
