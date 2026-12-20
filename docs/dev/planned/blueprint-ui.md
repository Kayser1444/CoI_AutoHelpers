# Blueprint book controls

Phase 1 is complete in AutoHelpers. ATD and BDT will adopt these controls
separately. ATD tracks the sequence in
`docs/dev/planned/blueprint-book-migration.md`.

## Phase 1. Source and build

- [x] Add `src/CoI.AutoHelpers/BlueprintUI/` with internal types in
  `CoI.AutoHelpers.BlueprintUI`. Include `BlueprintUI\**\*.cs` explicitly
  in [the validation project](../../../src/CoI.AutoHelpers/CoI.AutoHelpers.csproj).
  Its default compile items are disabled.
- [x] Keep the folder out of shared targets and startup paths. BDT and
  ATD opt in from their own projects. AFD stays unchanged. Each consumer
  compiles a private copy. No helper DLL is distributed.
- [x] Use public game UI types and caller-supplied localized text.
  The validation project uses ordinary game references. The prototype
  accesses a protected `Label.Element` through publicized references.
  Use the public `RootElement` as a UI Toolkit `TextElement` to disable
  rich text for user-entered folder names. Test names with markup.
- [x] Keep the controls free of Harmony patches, registration, mod
  discovery, static UI instances, translation IDs, storage and imports.
  The caller owns the window and selection lifetime.

## Interface and checks

| Control | Caller provides | Shared behavior to verify |
| --- | --- | --- |
| Horizontal icon and value | Icon path, formatted value, tooltip and optional tint | Center the pair, show the tooltip on the icon and reset tint on reuse. Vertical cost tiles stay in BDT. |
| Dimensions | Optional X and Y in tiles and vertical span in levels, localized heading and tooltips | Render Map Bounds and Height Clearance using the horizontal control. Show zero for a flat pattern and dashes for unavailable geometry. Refresh in place. |
| Move row | Zero-based position, sibling count within the ordering group, localized hints and actions | Move opens the picker. Earlier and Later request the adjacent **final** position. Disable invalid directions, keep Move available for a single item. Preserve the three equal buttons and centered icons. |
| Destination picker | Source folder, optional moving folder, stable identity, parent, child folders, display names, labels and confirmation action | Browse from the source, omit the moving subtree, disable confirmation in the source, return the chosen identity once. Cancel and close cause no write. |

Keep navigation read-only. Check duplicate folder names, a nested source,
the root, an empty destination and returning to the source. Callers perform
their own validation, mutation, failure reporting and reselection.

## Offline verification

Run `dotnet run --project tools/BlueprintUIContracts -c Release` from
the helper root. The [runner](../../../tools/BlueprintUIContracts/Program.cs)
links the four production files against UI test doubles. It checks display
updates, ordering requests, navigation and confirmation. The validation
project compiles the same controls against public game references.

At the end of Phase 1, all 17 offline checks passed. Both helper builds
contained the four internal controls. ATD, BDT and AFD included none in
Debug or Release. ATD Replay Lab also included none.

## Verification during consumer adoption

1. Build the validation project from the helper root in Debug and Release.
   `dotnet build src/CoI.AutoHelpers/CoI.AutoHelpers.csproj -c Debug`
   checks that the new UI compiles without a consuming mod.
2. Inspect evaluated `Compile` items for the same four source files in
   each opted-in mod and zero in AFD. Check ATD's existing build guards.
3. Exercise layout in both consumers at 80% UI scale. Verify icon bounds
   as well as button bounds and the lower strokes above the description.
   Inspect the actual four-way arrow. A rectangle check alone cannot
   establish legibility.
4. Record the helper revision used for both consumer builds. Release any
   consumer from a checkout containing those sources. The local Windows
   junctions point to a live checkout and do not pin a revision.
