# Save-loading console command runtime verification

Game: Captain of Industry 0.8.8d, build 633, on 2026-11-12 (Europe/Stockholm).
API: `http://127.0.0.1:3073`, launched with
`--exec-command 0 "web_api_start 3073 false"`.

Fixture: `Fitovec/Save 2026-11-11, 18-25-50.save`, 9,290,604 bytes,
last written 2026-11-12 14:19:38.7226418 UTC. Expected tick: 1,402,878;
game ID: `7713287195911792200`. The world was paused for command tests.

The initial fresh process loaded all four rebuilt consuming mods (AFD, ATD,
BDT, KPIE), with startup DLL banners dated 2026-11-12 22:54. No duplicate
`ah_load_game` registration errors appeared.

## Initial run

Log: `26-11-12_23-04-34_8341.log`.
Initial ready session: `410802761073740904`.

All requests used `POST /command`, type `GameConsoleCmd`, with the following
`args.command` values:

| Command | Observed outcome |
| --- | --- |
| `ah_load_game "__AH_MISSING_SAVE_TEST__"` | Console/log reported save not found in Fitovec; session retained |
| `ah_load_game "../Save 2026-11-11, 18-25-50"` | Console/log rejected the path; session retained |
| `ah_load_game "Save 2026-11-11, 18-25-50" "../Fitovec"` | Console/log rejected the world path; session retained |
| `ah_load_game "Save 2026-11-11, 18-25-50.SAVE" "fitovec"` | Correct actual save selected; native load began |

The positive request exercised native console parsing of spaces and a comma,
the optional `.save` extension, case-insensitive matching, and explicit world
selection. The log recorded the exact save selected and native loading started
at 23:07:36. A new session ID (`1702981209271054183`) was allocated during
initialization, but the process received a normal application-quit request at
23:08:46 before readiness. No new crash report was found; the user confirmed
they had not closed it. This interrupted run does not prove full reload success.

An unrelated MinerStatueMOD English translation parsing error appeared during
initial startup and reload. No save-loading command exception appeared.

## Repeat run

Log: `26-11-12_23-10-25_3783.log`, process 58184. A single live PowerShell
controller remained active throughout startup and the cross-world load.

The API and `Loaded game` marker became available shortly before
`Game was initialized ...` was logged. Requests made in that interval correctly
returned `A scene transition is already in progress.` in the console/log. This
also exercised the transition guard live. Wait for the final initialization
marker before sending load commands; API reachability alone is insufficient.

The user supplied a smaller fixture during testing:
`Strategic Marina/Save 2026-10-25, 11-25-37.save` (832,676 bytes,
last written 2026-10-25 10:25:38.8925707 UTC).
After the initial scene finished, sent:

```json
{"type":"GameConsoleCmd","args":{"command":"ah_load_game \"Save 2026-10-25, 11-25-37.save\" \"Strategic Marina\""}}
```

Observed successful end-to-end cross-world loading:

- 23:14:08: command selected the exact Strategic Marina save.
- 23:14:19: native loader opened `Save 2026-10-25, 11-25-37`.
- 23:15:37: `Loaded game` marker.
- 23:15:40: `Game was initialized in 134 steps and took 81.1 seconds to complete.`
- Web API returned date `2-4-17`, tick `9341`, paused `true`, speed `1`,
  game ID `2983648954427638228`, session ID `9085647488161007993`.
  Both IDs differ from the outgoing Fitovec session
  (`7713287195911792200` / `5691391257015606779`).
- Normal managed shutdown completed without force termination. The source save
  timestamp and size remained unchanged.

The original local harness still asserted a same-world Fitovec reload and
therefore reported `Reloaded an unexpected playthrough.` after the deliberate
switch to the user's Strategic Marina fixture. The independent API observation
above and native log markers verify the requested cross-world result; this
harness assertion was stale, not a loading failure.

The first run's unexplained shutdown did not recur with the controller kept
alive. This does not establish its cause. No product-code change was needed
during runtime testing.

## Scope

Offline validation previously passed 20 contracts and all five Debug builds.
The pending-save guard, legacy root saves, and recovery-save rejection have
offline coverage; they were not exercised live. Command availability after the
cross-world load was not separately invoked before normal shutdown.
