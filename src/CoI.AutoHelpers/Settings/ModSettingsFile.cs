using System;
using System.IO;

namespace CoI.AutoHelpers.Settings
{
    internal static class ModSettingsFile
    {
        internal static string GetPath(string gameDataRoot, string modId, string fileName)
            => Path.Combine(gameDataRoot, "ModConfigs", modId, fileName);

        // Leave the original in place as a backup. A settings file already at the
        // destination always wins, including one created by a concurrent startup.
        internal static bool TryMigrate(string legacyPath, string destination)
            => Write(destination, File.ReadAllText(legacyPath), overwrite: false);

        internal static bool Write(string path, string contents, bool overwrite = true)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, contents);
                try
                {
                    File.Move(temporary, path);
                }
                catch (IOException) when (File.Exists(path))
                {
                    if (!overwrite)
                        return false;
                    File.Replace(temporary, path, null);
                }
                return true;
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
