# Update 4.3 API compatibility

The maintained mods require Update 4.3. The manifest loads the mod assembly
from its root directory after Harmony. The game discovers the original
entry point directly. Each project builds against the selected game assemblies
and rejects assembly versions earlier than 0.8.8.0.

To build against another installed/reference assembly set:

```powershell
dotnet build <mod>.sln -c Debug '-p:CaptainIndustryManagedPath=C:\path\to\Managed'
```

Use the complete assembly set for the game version you are targeting.

## Shared adapters

- `UiAudio` binds the current `UiSoundsPlayer.Play(UiSound)` API by reflection.
  Its returned action remains owned by the consuming world's runtime state.
- `PlainProductBufferAdapter` supplies the current plain-buffer interface for
  transient logistics wrappers. These wrappers do not own overflow storage;
  attempts to push positive overflow into them fail explicitly. Their existing
  owner remains responsible for physical product removal and accounting.
- `CustomKeybindsInjector` uses native mod shortcut handles on the current API.
  It registers those handles for each game, imports the previous preference IDs,
  preserves existing translation IDs, and keeps the existing `KeyBindings`
  properties synchronized with native controls changes. Native preference migration follows the game's
  migration behavior.

The standalone helper project checks the common adapters. The shortcut injector
is verified by the consuming ATD, BDT and KPIE builds, which include its source.

## Verification

The original Update 4.3 migration included these checks:

- `tools/CompatibilityContracts`: native UI audio, exact metadata checks
  for the original flagged members, and resolution of the compiled mods' game
  method/field references.
- BDT `tools/Update43Contracts`: real game mixed piles and the compiled removal
  adapter, covering selected-member removal, preserved order and scope,
  all four native transport buffer shapes, quick removal and quantity conservation.
- ATD `tools/DefaultMineFixtureRunner`: zone fixtures, native IL guards and
  Harmony hook installation.
- KPIE `tools/Update43Contracts`: six worker Harmony patch groups, the native
  tree-harvest call signature and all seven worker sound prototypes/tuning indices.

These checks do not replace in-game checks of sound playback, shortcut UI and
migration, save/load, worker animation timing, or every dynamic reflection path.
