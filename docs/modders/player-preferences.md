# Player preferences

Link the Preferences source directory alongside the existing Settings helpers.
Use PreferenceUi.ForPlayer with the manifest ID on the Unity thread. Call
Import for each declared key with a typed factory value (bool, int or string),
a validator, the optional legacy value and the corresponding saved value.
A valid stored preference wins. Only personal settings import from saves.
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
requires a second click before applying a bulk reset. Keep game-specific
validation, text, defaults and state serialization in the consuming mod.

Run `dotnet run --project tools/PreferenceContracts` for offline checks.
