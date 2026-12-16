# Shared Steam Cloud file experiment

This opt-in experiment links the same AutoHelpers source into DesignerToolkit
(BDT) and AutoForestryDesignations (AFD). The commands use CoI's Steam session.
They touch only `ah-coi-preferences-poc-v1.json`, with a test counter for each
mod. No real preferences are read, imported or published. A normal build omits
the test commands and counter file. Production sync uses a separate file.

## In-game result on 16 December 2026

Windows x64, CoI Steam build 26535502, BDT 0.15.2 and AFD 0.5.3, both Debug.
Two fresh processes loaded the same paused ATD test 2 world at tick 224779.
Each write reread the document, changed one counter, verified every byte and
compared Steam's API file count. Both mods independently read each final value.
The game was closed normally after each series without saving the world.

| Stage | BDT | AFD | API files | Auto-Cloud entries | Total indexed files |
| --- | ---: | ---: | ---: | ---: | ---: |
| Baseline | 0 | 0 | 0 | 1,017 | 1,017 |
| First exit, Steam change 1569 | 10 | 10 | 1 | 1,017 | 1,018 |
| Second exit, Steam change 1570 | 20 | 20 | 1 | 1,017 | 1,018 |

The first BDT write created the file. The next 39 writes retained one slot,
including the size changes from 82 to 83 to 84 bytes. Steam's cloud log
confirmed two successful uploads of the same name. The cache's file list
was identical after both uploads. No existing Auto-Cloud filenames disappeared
during this run. An earlier standalone experiment saw Steam forget an older
save on file creation under quota pressure. A free byte count cannot guarantee
a free file slot. The in-game experiment used the slot left after cleanup.

These results apply to serial writes. Steam's API file count excludes
Auto-Cloud entries on this build. The counter command polls the native
async write for up to two seconds. The release writer polls the game's
Steam wrapper across frames.

The owner confirmed on 16 December 2026 that the test file appeared on the
second PC. Its exact bytes and a return upload were not independently checked.

In a separate paused game, an instrumented Debug build exercised the
release writer against this marker. Both mods used the same AFD-hosted
component. It wrote one synthetic player preference and one new world
default per mod, verified all four records, restored the original 84 bytes
and verified them again. Steam confirmed the upload at change 1572.
This exercised the shared writer locally. Offline tests cover per-key
conflict resolution, resets and opt-out.

## Second PC, download only

Use a Windows PC where this test file has never existed. Sign into the same
Steam account with Steam Cloud enabled for CoI. With the first PC out of the
game, launch CoI **through Steam**, reach the main menu, exit normally and let
Steam finish syncing. No mods or loaded world are needed for this check.
Do not transfer the JSON or the Steam userdata directory yourself.

Run `Read-CloudPoc.ps1` on that PC, or open the JSON under
`Steam\userdata\<account>\1594320\remote\`. The read-only script accepts
`-SteamRoot` for custom installations. Check Steam's `logs\cloud_log.txt`
for the filename and download result. The expected revision 40 contents are

```json
{"poc":1,"DesignerToolkit":{"counter":20},"AutoForestryDesignations":{"counter":20}}
```

Expected SHA-256 before any more writes is
`FD0060389B2D574B5BBB1D74A156CF128363B12792C6CE9A1B5D515ECA3258D7`.

## Optional return trip and reproduction

An in-game write on the second PC needs the test builds. With CoI closed,
back up the two normal DLLs. From the Mods workspace, build with the installed
game assemblies and linked AutoHelpers source. These commands deploy the DLLs.

```powershell
dotnet build DesignerToolkit/DesignerToolkit.csproj -c Debug -p:SteamCloudPoc=true
dotnet build AutoForestryDesignations/AutoForestryDesignations.csproj -c Debug -p:SteamCloudPoc=true
```

In a paused world with both mods, run `ah_cloud_bdt show` and
`ah_cloud_afd show`. Only if both show revision 40, run
`ah_cloud_bdt bump 40`, then `ah_cloud_afd bump 41`. Confirm revision 42
with both counters at 21. Exit normally and wait for Steam sync. Launch
through Steam on the first PC and check for both 21s with the read-only script.
Restore normal DLLs after testing. Avoid concurrent game sessions. On any
timeout or unexpected result, inspect the log and read the state before
considering another command.

For an independent trial use a disposable Steam account with available quota.
Only `bump 0` on an absent file can create the first revision. Start with BDT.
The optional `Test-SharedFile.ps1` harness assumes a managed, paused game,
one API file and alternating writes starting with BDT. Supply the path to
the workspace's `tools/coi-game.ps1` as `-Controller`, the current revision
as `-StartRevision` and the desired number of updates as `-Updates`.
It verifies the actual game log after each console request and stops on a mismatch.
