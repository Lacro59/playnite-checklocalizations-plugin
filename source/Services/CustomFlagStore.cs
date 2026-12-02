using CommonPluginsShared;
using CommonPluginsShared.Extensions;
using Playnite.SDK;
using System;
using System.IO;

namespace CheckLocalizations.Services
{
    /// <summary>
    /// Copies and resolves user flag images under <c>PluginUserDataPath/Flags</c> (survives plugin updates).
    /// </summary>
    public static class CustomFlagStore
    {
        /// <summary>Subfolder name under the plugin user data path.</summary>
        public const string FlagsFolderName = "Flags";

        private static ILogger Logger => LogManager.GetLogger();

        /// <summary>
        /// Ensures <c>PluginUserDataPath/Flags</c> exists and returns its absolute path.
        /// </summary>
        /// <param name="pluginUserDataPath">Plugin user data root.</param>
        /// <returns>Absolute Flags directory path, or <c>null</c> when the root is missing.</returns>
        public static string GetOrCreateFlagsDirectory(string pluginUserDataPath)
        {
            if (pluginUserDataPath.IsNullOrEmpty())
            {
                Logger.Warn("[CustomFlag] GetOrCreateFlagsDirectory skipped: PluginUserDataPath empty");
                return null;
            }

            string directory = Path.Combine(pluginUserDataPath, FlagsFolderName);
            try
            {
                _ = Directory.CreateDirectory(directory);
                return directory;
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[CustomFlag] create dir failed path=\"{directory}\"", false, "CheckLocalizations");
                return null;
            }
        }

        /// <summary>
        /// Resolves an absolute path for a stored custom flag file name when the file exists.
        /// </summary>
        /// <param name="pluginUserDataPath">Plugin user data root.</param>
        /// <param name="customFlagFileName">File name only (no directory).</param>
        /// <returns>Absolute path, or <c>null</c> when missing.</returns>
        public static string TryResolveAbsolutePath(string pluginUserDataPath, string customFlagFileName)
        {
            if (pluginUserDataPath.IsNullOrEmpty() || customFlagFileName.IsNullOrEmpty())
            {
                return null;
            }

            if (customFlagFileName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0
                || customFlagFileName.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                Logger.Warn($"[CustomFlag] reject unsafe fileName=\"{customFlagFileName}\"");
                return null;
            }

            string directory = GetOrCreateFlagsDirectory(pluginUserDataPath);
            if (directory.IsNullOrEmpty())
            {
                return null;
            }

            string absolutePath = Path.Combine(directory, customFlagFileName);
            if (!File.Exists(absolutePath))
            {
                return null;
            }

            return absolutePath;
        }

        /// <summary>
        /// Copies <paramref name="sourceImagePath"/> into <c>Flags</c> under a stable name derived from <paramref name="languageName"/>.
        /// </summary>
        /// <param name="pluginUserDataPath">Plugin user data root.</param>
        /// <param name="languageName">Canonical language name (used for the destination file name).</param>
        /// <param name="sourceImagePath">Absolute path of the image chosen by the user.</param>
        /// <returns>Stored file name only, or <c>null</c> on failure.</returns>
        public static string CopyFlagImage(string pluginUserDataPath, string languageName, string sourceImagePath)
        {
            if (pluginUserDataPath.IsNullOrEmpty() || languageName.IsNullOrEmpty() || sourceImagePath.IsNullOrEmpty())
            {
                Logger.Warn("[CustomFlag] CopyFlagImage skipped: missing argument");
                return null;
            }

            if (!File.Exists(sourceImagePath))
            {
                Logger.Warn($"[CustomFlag] CopyFlagImage source missing path=\"{sourceImagePath}\"");
                return null;
            }

            string directory = GetOrCreateFlagsDirectory(pluginUserDataPath);
            if (directory.IsNullOrEmpty())
            {
                return null;
            }

            string extension = Path.GetExtension(sourceImagePath);
            if (extension.IsNullOrEmpty())
            {
                extension = ".png";
            }

            string fileName = BuildSafeFileName(languageName, extension);
            string destinationPath = Path.Combine(directory, fileName);

            try
            {
                File.Copy(sourceImagePath, destinationPath, overwrite: true);
                FlagAssetCache.Invalidate(destinationPath);
                Common.LogDebug($"[CustomFlag] copied language=\"{languageName}\" file=\"{fileName}\"");
                return fileName;
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[CustomFlag] copy failed language=\"{languageName}\" dest=\"{destinationPath}\"", false, "CheckLocalizations");
                return null;
            }
        }

        /// <summary>
        /// Deletes a previously stored custom flag file when present.
        /// </summary>
        /// <param name="pluginUserDataPath">Plugin user data root.</param>
        /// <param name="customFlagFileName">File name only.</param>
        /// <returns><c>true</c> when deleted or already absent; <c>false</c> on error.</returns>
        public static bool DeleteFlagImage(string pluginUserDataPath, string customFlagFileName)
        {
            if (pluginUserDataPath.IsNullOrEmpty() || customFlagFileName.IsNullOrEmpty())
            {
                return true;
            }

            if (customFlagFileName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0
                || customFlagFileName.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                Logger.Warn($"[CustomFlag] DeleteFlagImage reject unsafe fileName=\"{customFlagFileName}\"");
                return false;
            }

            string directory = Path.Combine(pluginUserDataPath, FlagsFolderName);
            string absolutePath = Path.Combine(directory, customFlagFileName);
            if (!File.Exists(absolutePath))
            {
                return true;
            }

            try
            {
                File.Delete(absolutePath);
                FlagAssetCache.Invalidate(absolutePath);
                Common.LogDebug($"[CustomFlag] deleted file=\"{customFlagFileName}\"");
                return true;
            }
            catch (Exception ex)
            {
                Common.LogError(ex, false, $"[CustomFlag] delete failed file=\"{customFlagFileName}\"", false, "CheckLocalizations");
                return false;
            }
        }

        private static string BuildSafeFileName(string languageName, string extension)
        {
            string safe = languageName.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                safe = safe.Replace(invalid, '_');
            }

            if (safe.IsNullOrEmpty())
            {
                safe = "flag";
            }

            if (extension.IsNullOrEmpty())
            {
                extension = ".png";
            }
            else if (extension[0] != '.')
            {
                extension = "." + extension;
            }

            return safe + extension;
        }
    }
}
