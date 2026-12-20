# Proton GC watchdog

This temporary workaround addresses the stalled collections reported in
[ATD issue #42](https://github.com/Kayser1444/CoI_AutoTerrainDesignations/issues/42).
Revisit it when [Proton issue #9430](https://github.com/ValveSoftware/Proton/issues/9430)
is resolved and affected players have tested the fix.

## Integration and scope

Mods importing `build/CoI.Compatibility.targets` automatically include
[`ProtonGcWatchdog.cs`](../../src/CoI.AutoHelpers/Compatibility/ProtonGcWatchdog.cs)
in Debug and Release. No mod-specific registration is needed.

Each assembly contains a separate copy. During serialized renderer initialization,
the first copy records a weak reference to the current game loop in the shared
AppDomain. Other copies see the same loop and skip registration. The first copy
logs the game’s `HostPlatform.Description`, enabled flag and owning assembly once
per world. Only `Linux-Proton` and `Linux-SteamDeck` get an end-of-frame callback.
The callbacks are non-saveable and detach on termination. A new world gets a
fresh baseline, even if a different mod initializes first.

## Recovery

The watchdog samples real time, `GC.CollectionCount(0)` and managed memory every
five seconds on the main thread. A change in the collection count starts a new
baseline. It skips pending saves and scene transitions. It leaves Unity's GC
mode unchanged and resets tracking when it observes manual or disabled mode.

After at least 120 seconds without a change in the count, both stages use
growth relative to the same baseline.

1. At 1 GiB of growth, request one incremental slice per frame with a 1 ms
   budget when supported. Stop when Unity reports no more work, the collection
   count changes, or 600 slices have run. The time budget is a request.
2. At 1.5 GiB of growth, if the count is still stuck, request one blocking
   `GC.Collect()`. If one sample crosses both thresholds, give incremental
   collection the first attempt when available. Start a fresh 120-second window
   from the post-collection reading even if the request reclaimed nothing.

Look for `[AutoHelpers] Proton GC watchdog` in the game log. Recovery logs
include the slice count and longest measured slice. A full collection can
pause gameplay. Its log records the duration of the call and managed memory
before and after. Process RAM and swap may remain high after memory becomes
available for reuse.

## Verification

Run `dotnet run --project tools/ProtonGcContracts -c Release` from AutoHelpers.
The tests load two copies of the watchdog against one simulated game and GC.
They check ownership across reloads, timing, recovery, failed attempts, and
platform and mode exclusions.

For a live check, load a save with two updated mods and verify a single startup
line per world. On Proton, use the same save and workload that previously
triggered the stall. Compare the intervention timestamps, subsequent collection
counts, managed memory, RAM and swap. Keep automatic GC enabled. Stop if memory
pressure becomes unsafe. A single successful collection does not establish
that automatic collections have resumed.
