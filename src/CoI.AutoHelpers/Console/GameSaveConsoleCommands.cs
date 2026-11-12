using System;
using System.IO;
using Mafi;
using Mafi.Core;
using Mafi.Core.Console;
using Mafi.Core.GameLoop;
using Mafi.Core.SaveGame;
using Mafi.Unity;

namespace CoI.AutoHelpers.Console
{
    /// <summary>Registers session-only save loading commands in source-including mods.</summary>
    [GlobalDependency(RegistrationMode.AsSelf, false, false)]
    public sealed class GameSaveConsoleCommands
    {
        public GameSaveConsoleCommands(IMain main, SaveManager saves,
            IGameLoopEvents events, GameConsoleCommandsExecutor console)
        {
            // Each consuming assembly has its own helper copy. Only the nested target
            // carries attributes, so vanilla's automatic scan cannot register duplicates.
            var target = new Commands(main, saves);
            events.RegisterRendererInitState(this,
                () => console.ScanObjectForConsoleCommands(target, ignoreDuplicates: true));
        }

        private sealed class Commands
        {
            private readonly IMain m_main;
            private readonly SaveManager m_saves;

            public Commands(IMain main, SaveManager saves)
            {
                m_main = main;
                m_saves = saves;
            }

            [ConsoleCommand(true, true,
                "Load a save, discarding unsaved changes: ah_load_game <saveName> [gameName]. " +
                "Quote names containing spaces. Omit gameName for the current world; use an empty quoted string for legacy root saves. " +
                "Optional .save extension; paths and recovery saves are not accepted. Uses the mods recorded in the save.",
                "ah_load_game")]
            private GameCommandResult LoadGame(string saveName, string? gameName = null)
            {
                if (m_main.IsInitializingScene)
                    return GameCommandResult.Error("A scene transition is already in progress.");
                // ISaveManager.IsNonAutosaveInProgress excludes autosaves. Both kinds
                // must finish before the outgoing scene can be disposed.
                if (m_saves.IsSavePending)
                    return GameCommandResult.Error("Cannot load while a save or autosave is pending. Try again after it finishes.");

                string world = gameName ?? m_saves.GameName;
                if (!IsName(saveName, allowEmpty: false) || !IsName(world, allowEmpty: true))
                    return GameCommandResult.Error("Expected a save filename and world folder name, without paths.");

                string name = saveName.EndsWith(".save", StringComparison.OrdinalIgnoreCase)
                    ? saveName.Substring(0, saveName.Length - 5) : saveName;
                if (string.IsNullOrWhiteSpace(name) || saveName.EndsWith(".recovery", StringComparison.OrdinalIgnoreCase))
                    return GameCommandResult.Error("Expected a regular save filename, with or without .save.");

                foreach (SaveFileGroup group in m_main.FileSystemHelper.GetAllSavesGroupedAndSorted())
                {
                    if (!string.Equals(group.GameName, world, StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (SaveFileInfo save in group.Saves)
                    {
                        if (save.IsRecoverySave || !string.Equals(save.NameNoExtension, name, StringComparison.OrdinalIgnoreCase)) continue;
                        // LoadGame queues the scene initializer; teardown occurs after
                        // this sync callback returns, rather than inside the API request.
                        Log.Info("[AutoHelpers] Loading save '" + save.NameNoExtension + "' in world '" + save.GameName + "'; unsaved changes are discarded.");
                        m_main.LoadGame(save, null);
                        return GameCommandResult.Success("Load requested. Unsaved changes are discarded; wait for the new session to become ready.");
                    }
                }
                return GameCommandResult.Error("Save not found in world '" + world + "': " + saveName);
            }

            private static bool IsName(string value, bool allowEmpty)
            {
                return (allowEmpty && value.Length == 0)
                    || (!string.IsNullOrWhiteSpace(value) && value != "." && value != ".."
                        && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                        && value.IndexOf('/') < 0 && value.IndexOf('\\') < 0);
            }
        }
    }
}
