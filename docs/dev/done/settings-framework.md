# Settings Framework

The files under `src/CoI.AutoHelpers/Settings/` provide a shared Mod Settings
window that any number of consuming mods can contribute tabs to without
creating duplicate windows or runtime DLL conflicts.

## Current implementation

The current implementation is focused on a single shared settings host and a
single shared window for all AutoHelpers-consuming mods.

- `ModSettings.EnsureInitialized(...)` creates or adopts the shared host object,
  then registers the HUD button.
- `ModSettings.RegisterTab(...)` queues tabs until initialization completes and
  forwards them to the shared host once it exists.
- `ModSettingsHostMb` injects the HUD button into the calendar area and retries
  once after 2 seconds if the vanilla HUD container was not ready on the first
  pass.
- The shared window remembers the last active top-level mod tab for the current
  runtime session.

## Components

### `ModSettings` (public static)

The single public entry point for consuming mods.

**`EnsureInitialized(hudController, uiRoot, escapeManager)`**

Must be called once per mod during renderer initialization (e.g. inside a
`RegisterRendererInitState` callback). It creates or adopts the shared host
object and adds the HUD button.

```csharp
using CoI.AutoHelpers.Settings;

gameLoopEvents.RegisterRendererInitState(this, () =>
{
   ModSettings.EnsureInitialized(
       resolver.Resolve<HudController>(),
       resolver.Resolve<UiRoot>(),
       resolver.Resolve<IRootEscapeManager>());

   ModSettings.RegisterTab(MyMod.BuildSettingsTab());
});
```

If another mod's assembly has already created the shared host
(`ModSettingsHostMb` on the `CoI.AutoHelpers.ModSettingsHost` game object),
`EnsureInitialized` delegates initialization to that host via reflection so
only one window and one HUD button ever exist.

**`RegisterTab(ModSettingsTab tab)`**

Registers a settings tab. Can be called before or after `EnsureInitialized`;
tabs queued before initialization are flushed once the host is ready.

If an external host is already present, the tab is handed off to it through
`RegisterExternalTab` via reflection, ensuring tabs land in the single shared
window regardless of which mod owns the host.

---

### `ModSettingsTab` (public sealed)

Describes one tab contributed to the shared window.

```csharp
new ModSettingsTab(
   modId:            "my-mod",
   modName:          MyLocalization.ModName.AsFormatted,
   title:            MyLocalization.SettingsTabTitle.AsFormatted,
   order:            100,
   buildContent:     BuildMySettingsContent,
   iconAssetPath:    "Assets/Unity/UserInterface/Toolbar/Stats.svg",
   modIconAssetPath: "Assets/Unity/UserInterface/Toolbar/Stats.svg");
```

The constructor accepts `modIconAssetPath` for the top-level mod icon and an
optional `tabId` for stable identity. Prefer an explicit ID such as `defaults`;
it must not depend on translated text. Older callers use their invariant numeric
`order` as the ID, so each tab within a mod must have a distinct order unless it
supplies an explicit ID. Registration replaces the same `(modId, tabId)`, even
when its title, display order, or factory changes.

| Parameter | Type | Description |
|---|---|---|
| `modId` | `string` | Groups tabs under one top-level entry. All tabs with the same `modId` share a top-level tab labelled with `modName`. |
| `modName` | `LocStrFormatted` | Label for the top-level mod tab. |
| `title` | `LocStrFormatted` | Label for the nested tab (shown only when a mod registers more than one tab). |
| `order` | `int` | Sort order across mods and within nested tabs. Lower values appear first. Also the stable identity fallback for callers without `tabId`. |
| `tabId` | `string?` | Optional stable ID within the mod. Never use translated text. |
| `buildContent` | `Func<UiComponent>` | Factory called each time the window is opened to build the settings panel content. |
| `iconAssetPath` | `string?` | Optional in-game asset path for the tab icon. |
| `modIconAssetPath` | `string?` | Optional in-game asset path for the top-level mod-tab icon. |

**Single vs multiple tabs per mod**

- One tab per `modId`: content is displayed directly; `title` is not shown.
- Multiple tabs per `modId`: a nested `TabContainer` is created inside the
  top-level mod tab; each entry shows as an inner tab labelled with `title`.

---

### `ModSettingsWindow` (internal)

Manages the window shell and tab layout. Window dimensions are 760 × 720 px.
Movable; closes on Escape or the window's close button.

Tab layout:
- Top-level `TabContainer` groups tabs by `modId`.
- Within each mod group, tabs are ordered by `order` then stable `tabId` (ordinal).
- Content build failures are caught and show an error label rather than crashing.

---

### `ModSettingsHostMb` (internal MonoBehaviour)

Attached to a persistent `DontDestroyOnLoad` game object named
`CoI.AutoHelpers.ModSettingsHost`.

Responsibilities:
- Opens / closes the window.
- Adds a HUD button after initialization, then retries once after 2 seconds if
  the vanilla HUD container was not ready on the first pass.
- Handles `Alt+M` keyboard shortcut.
- Implements `IRootEscapeHandler` so pressing Escape closes the window.
- Exposes `RegisterExternalTab(...)` for cross-assembly tab registration.

## Multi-mod coordination

Each consuming mod compiles its own copy of `ModSettings` (source inclusion).
The framework handles the case where multiple mods are loaded simultaneously:

1. The first mod to call `EnsureInitialized` creates the `ModSettingsHostMb`
   component on the shared game object.
2. Subsequent mods detect the existing component by its type name
   (`CoI.AutoHelpers.Settings.ModSettingsHostMb`) from a different assembly and
   delegate all calls to it via reflection.
3. Because `RegisterExternalTab` uses primitive / `Func<UiComponent>` arguments,
   no shared type references are needed across assembly boundaries.

The result is exactly one window and one HUD button regardless of how many
AutoHelpers-consuming mods are installed.

## HUD button

The button sits in the top-right HUD calendar area. UI Toolkit draws the `M`
directly in the button's icon area using the current HUD tint. This keeps the
letter visible after the game unloads terrain decals. Clicking the button
toggles the Mod Settings window.

## Keyboard shortcut

`Alt+M` (left or right Alt) toggles the window. Handled in `MonoBehaviour.Update`.

## Scene reloads and language changes

Only the shared host and stable selection IDs survive a world change. On a new
HUD/UI root/escape manager, initialization detaches the previous escape handler,
closes the old window without fading, clears its content and tab factories,
cancels pending HUD-button coroutines, then builds a fresh window. Each enabled
mod registers its new-world tabs again. The selected mod and nested tab are kept
by stable IDs, without retaining translated text or references to the old world.

The native 4.3 language picker applies an in-game preference at the next scene
start. This reset allows freshly built settings text to use that language without
restarting the application. It does not live-repaint a window in the outgoing
world. Other mods still require their own localization migration; this change
fixes shared settings identity/lifetime, not their translation pipelines.

Cross-assembly forwarding prefers the overload carrying `tabId`. The previous
5/6/7-argument overloads remain for source-included older helper copies, and
outgoing calls retain their older-host fallback. Rebuild the maintained mod set
to ensure that whichever mod owns the host contains the fix.

`tools/SettingsContracts` executes production registration code with framework
value types stubbed: replacement across language changes, explicit IDs versus
legacy order IDs, same-order explicit tabs, and dropping old-world factories.
AFD Debug/4.3 builds also provide `afd_localization_inspect [open]` to inspect
the actual shared window's registrations and built UI text. Its
`afd_localization_reload <culture> <base64-save-name>` command changes the same
language preference as the game picker and reloads a save from the current world,
discarding unsaved changes. These development commands are absent from Release
and pre-4.3 builds; they do not introduce saved state.


The 2026-10-31 AFD live regression passed English -> Swedish -> English through
two native world reloads in one process. A DesignerToolkit-owned host kept seven
unique registrations, one AFD tab, fresh windows and translated AFD controls.
See AFD's `docs/test/native-localization-pilot.md` for evidence and test scope.
