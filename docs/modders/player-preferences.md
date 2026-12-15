# Player preferences

Link the Preferences source directory alongside the existing Settings helpers.
Use PreferenceUi.ForPlayer with the manifest ID on the Unity thread. Call
Import for each declared key with a typed factory value (bool, int or string),
a validator, the optional legacy value and the corresponding saved value.
A valid stored preference wins. Only personal settings import from saves.
World defaults use a separate namespace and seed new worlds through SeedWorld.
Use Set for user changes and Flush after a batch. Reset by setting the factory
value. The migration flag prevents reimport from an old file after reset.

Register a ModSettingsTab for each scope under the same mod ID. AddReset
observes a row and obtains its current reset target when hovered. ConfirmReset
requires a second click before applying a bulk reset. Keep game-specific
validation, text, defaults and state serialization in the consuming mod.

Run `dotnet run --project tools/PreferenceContracts` for offline checks.
