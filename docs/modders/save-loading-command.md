# Load a save through the console or Web API

`ah_load_game <saveName> [gameName]` loads a regular save and discards the
current session's unsaved changes. It is available in Debug and Release builds
of mods importing `build/CoI.Compatibility.targets`. AutoHelpers remains a
source library; no separate helper DLL is deployed.

```text
ah_load_game "Before excavation"
ah_load_game "Before excavation.save" "My Island"
ah_load_game "Legacy save" ""
```

Omit `gameName` to use the current world's folder. An explicit empty string
selects legacy saves directly in the Saves directory. Names containing spaces
or commas must be quoted. The `.save` extension is optional. Matching ignores
case and retains the actual file's spelling. Paths, traversal, and recovery
saves are rejected. The command never copies, renames, overwrites, or saves a file.
Normal game autosaving remains enabled.

The selected save's recorded mods and configuration are used, without the load
menu's mod-selection step. Game loading errors use the game's normal error
handling. A successful request does not guarantee that a corrupt or incompatible
save will finish loading. To retain this command after loading, the target save
must enable at least one mod built with this helper.

Send this JSON to `POST http://127.0.0.1:3073/command`:

```json
{
  "type": "GameConsoleCmd",
  "args": {
    "command": "ah_load_game \"Before excavation\" \"My Island\""
  }
}
```

`GameConsoleCmd` acknowledges scheduling, not completion. Inspect the subsequent
console/log output for validation errors or the `[AutoHelpers] Loading save`
message. The command runs on the main thread at synchronization and refuses to
load while a manual save or autosave is pending, or a scene transition is active.
The game's scene initializer performs teardown after the callback returns.

Loading replaces the current session and its Web API server. Start the game with
`--exec-command 0 "web_api_start 3073 false"`, or enable the native persistent
server preference, to make the API return after loading. Wait for
`/api/v1/game-info` to respond with a different `sessionId`, verify its `gameId`
against the intended playthrough, and check the new `Loaded game` log entry.
Also wait for the subsequent `Game was initialized ...` log entry: the API can
answer during the final initialization frames, when the command correctly
rejects loading because a scene transition is still active.
Do not automatically retry a load request after a lost HTTP response.

Registration uses a session dependency with a separate console target, allowing
several source-including mods to register the same command without duplicate
errors. No command state is serialized into saves.

Offline validation:

```powershell
dotnet run --project tools/GameSaveContracts/GameSaveContracts.csproj
```

This runs the production command against stubbed game services. It covers
validation, save/transition guards, world selection, and duplicate registration;
it does not simulate native scene teardown or HTTP transport.

See the [runtime verification record](../test/save-loading-command-2026-11-12.md)
for the successful cross-world load through the Web API on build 633.
