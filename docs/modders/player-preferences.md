# Player preferences

Link the Preferences source directory alongside the existing Settings helpers.
Use PreferenceUi.ForPlayer with the manifest ID on the Unity thread. Call
Import for each declared key with a typed factory value (bool, int, float or string),
a validator, the optional legacy value and the corresponding saved value.
Finite floats use invariant round-trip formatting. Non-finite values are invalid.
A valid stored preference wins. Only personal settings import from saves.
For a file-only import, pass `markMissing: false` to leave absent keys
eligible if the file is later repaired. Explicit resets still take precedence.
World defaults use a separate namespace and seed new worlds through SeedWorld.
Use Set for user changes and Flush after a batch. Reset by setting the factory
value. The migration flag prevents reimport from an old file after reset.

For migration from an external ModConfigs file, check `NeedsLegacyImport`,
read the JSON once and call `BeginLegacyImport(json)` before importing its
values. Call `FinishLegacyImport(path, warn)` before flushing. Each store
represents one world load. The store records a digest of the file, the
participating values and their reset markers. Edits through `Set` and `Flush`
update the expected values. The mod assembly generates a GUID once and shares
it across world loads. Cleanup requires a later game launch with matching
preferences and an unchanged file. Failed verification retains
the original. Never pass a shipped config or a mod-root file to this API.

Register a ModSettingsTab for each scope under the same mod ID. AddReset
observes a row and obtains its current reset target when hovered. ConfirmReset
requires a second click before applying a bulk reset. Pass a change predicate
to disable it and dismiss confirmation when all visible rows match their targets. Keep game-specific
validation, text, defaults and state serialization in the consuming mod.

Run `dotnet run --project tools/PreferenceContracts` for offline checks.

## Steam Cloud

Import `build/CoI.SteamCloud.targets` for a participating mod. Call
`SteamPreferences.Attach(store)` after `ForPlayer` and before importing keys.
This opts the assembly into the feature. BDT, AFD and ATD enable it by default.
Use `CloudEnabled` and `SetCloudEnabled` for the local toggle, outside the
resettable settings list. Disabling cancels queued edits for this mod.
Already submitted writes can finish. Enabling takes effect at world load.
Pass any local-only Player key names after the store. These keys skip cloud
imports, uploads and edit timestamps. AFD excludes `diagnosticLevel`. ATD
also excludes the debris request rate and seven Pathfinder resource limits.

PlayerPrefs remains the local store. The shared Unity component batches edits
for 750 ms, reads the latest Steam cache and writes only if the merged data
changed. A single async request can run at a time. The adapter uses the
installed Facepunch wrapper and leaves Steam initialization and callback
dispatch to CoI. A missing interface, disabled Cloud, corrupt file or failed
write leaves local edits available for reconciliation at the next world load.
Steam handles file delivery between game sessions. Only settings available in
the delivered file or the local PlayerPrefs can be merged after a Steam conflict.

`coi-autohelpers-preferences-v1.json` is a flat map. The version is the string
`1`. Record keys use the manifest ID, Player or NewWorld, and the setting key.
Each value starts with 19 decimal UTC ticks, then `-` for a reset or `+` and
the stored string. Later edits win. Equal times use ordinal order for a stable
result. This assumes device clocks agree. Unstamped non-default values seed
missing entries at tick 1. A previously synced value takes precedence over
unstamped local preferences. Each mod validates its own keys on import.
Neither current-world overrides nor migration metadata enters the file.

Run `dotnet run --project tools/CloudContracts` for merge and serialization
tests against the installed game's JSON implementation. The separate
`SteamCloudPoc` Debug build uses test counters and disables normal sync.
