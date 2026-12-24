# Changelog

All notable changes to CoI AutoHelpers will be documented in this file.

The project is currently pre-release and unstable.

## [Unreleased]

- Verify the ATD and BDT release ZIP against the checked archive and record its SHA-256 alongside the tested candidate. Recheck the file before upload without starting the game again.

- Share [Blueprint book controls](docs/dev/planned/blueprint-ui.md) for icon counts, dimensions, reordering and folder selection. ATD and BDT opt in independently and own their data, ordering and move operations.

- Restore the Mod Settings HUD button's M by drawing it directly in UI Toolkit. The button no longer depends on a terrain decal that can be unloaded during startup.

- Add a temporary [Proton GC watchdog](docs/modders/proton-gc-watchdog.md) for [ATD issue #42](https://github.com/Kayser1444/CoI_AutoTerrainDesignations/issues/42). Source-including mods share one main-thread monitor per world. On Proton and Steam Deck it tries incremental recovery before requesting a blocking collection if managed memory keeps growing while automatic collection stalls.

- Allow each mod to keep multiple Player preferences local when using Steam Cloud.
- Let tabs disable their reset button and dismiss pending confirmation when no settings differ.
- Share one Steam Cloud file across participating mods. Merge validated PlayerPrefs and new world defaults per key, including resets, with a local opt-out and an offline fallback.
- Support finite floating-point preferences and optional deferred import markers.
- Include a separate development-only two-mod Steam Cloud experiment and offline sync tests.

- Use a static GUID to identify each game launch during preference migration. Existing migration receipts remain valid.

- Remove the migrated external settings file only after a later game launch verifies the file, imported preferences and reset markers.

- Add opt-in PlayerPrefs migration, new-world overrides and reset controls for mod settings.

- Add shared file storage for global mod settings under the game data root, with atomic writes and migration that preserves an existing destination.

- Added `ah_load_game <saveName> [gameName]` for console and Web API save loading, with pending-save and scene-transition guards, shared registration across consuming mods, and offline command contracts.

- Require the Update 4.3 API for maintained mods. Retire the version selector and dual-version package tooling.

- Namespace native shortcut label/tooltip IDs under the owning mod without changing shortcut binding identities. Supply old Kb_ runtime aliases for prefixed bundles on pre-4.3 games; add reusable native/legacy localization and shortcut-handle contracts.

- Give shared settings tabs stable IDs independent of translated titles; retain older forwarding overloads. Recreate the window and current-world registrations on scene changes while preserving selection by ID, preventing duplicate translated tabs and stale world factories after a language change/reload.

- Preserve C# Unicode escapes during translation extraction/sync; native loading exposed five stale AFD English symbol entries. Ignore native source/template exports as locale bundles.

- Support native translation filenames in the authoring tool and legacy runtime locale selection, retaining neutral locale files in unmigrated mods. Reject ambiguous native/legacy file pairs rather than updating the wrong file.

- Make translation preparation offline and agent-driven, with local vanilla terminology hints and French support when that locale exists. Do not apply or synchronize unfinished work automatically; preserve completed values and leave absent locales alone.

- Added an experimental shared game-version selector and dual-build/deploy script. One installed manifest loads the matching 0.8.7d/0.8.8 implementation while handing its original entry type and assembly list to native discovery. Actual native-loader proofs pass on both reference sets; all eight implementation builds and reference checks pass. The owner subsequently confirmed game/save loading on both versions; extensive playtesting remains.

- Marked pre-Update 4.3 compatibility branches and runtime fallbacks with searchable `PRE_4_3_COMPAT` retirement notes: remove after Update 5 or when older-game support ends. Added an installed-reference check that reproduces newer DLLs failing on stable and verifies matching game assembly versions/types/members after rebuilding.

- Corrected the native Update 4.3 Controls column threshold for owners with one shortcut. Apply the UI patch once across source-consuming mods; preserve native balancing for larger sets and all shortcut IDs/bindings. A regression executes the actual native arithmetic/branch before and after the production transpiler.

- Removed automatic web API startup from AutoHelpers and all four consuming mods. Test launches now use `--exec-command 0 "web_api_start"` together with `--flush-after-each-log --full-flush-logs`. Keep early `also_log_to_console` setup for manual version/DLL-timestamp checks; remove the obsolete API-startup fixtures and require the helper's absence in installed-reference contracts.

- Added assembly-version-selected Update 4.3 source paths, native mod shortcut registration, runtime UI audio fallbacks and a transient plain-buffer adapter. Added audio/metadata contracts; all five Debug builds pass against both 0.8.8 build 622 and stable 0.8.7d build 619. Full stable-game startup/gameplay remains pending.

- Added opt-in, per-mod runtime log levels (Warning/Info/Debug/Trace), atomic cross-thread publication, configured defaults and session overrides to ModLogger. Existing tag-only consumers retain their behavior.

### Fixed

- Rebound translated `LocStr2`, `LocStr3`, and `LocStr4` fields from the selected bundle directly, avoiding duplicate-ID errors when the same static keys were already registered.
- Translation extraction now recognizes `Loc.Str1` placeholder strings alongside `Loc.Str` strings.
- Normalized AltGr keyboard input so Right Alt is not recorded as synthetic Ctrl + RightAlt + AltGr in custom keybindings.
- Excluded dot-prefixed translation metadata files from runtime localization scans; they are tooling sources, not locale bundles.
- Repositioned the Mod Settings HUD button ("M") to be placed before the speed controls instead of in the middle of them.
- Fixed the Mod Settings HUD button ("M") disappearing on subsequent game loads in the same session by checking for HUD controller changes and resetting state.
- Added a fallback retry check 2 seconds after the initial attempt to register the settings HUD button (M), ensuring it gets added if the HUD is slow to initialize.

### Changed

- Verified compatibility with Captain of Industry 0.8.8 (build 622).
- Replaced Gemini/Google translation requests with offline work-order preparation for translation and contextual review in the current agent harness. `run` now stops before applying translations.

- Verified compatibility with Captain of Industry 0.8.7d (build 619).
- Simplified `ModLogger` construction to tag-only usage (`new ModLogger("TAG")`), removing the older `modId`, `manifestVersion`, and `modAssembly` parameters.
- Removed `LogStartupBanner()`. Consuming mods should now emit their own startup banner in a renderer-init callback and use `ModLogger.GetDllBuildTimestamp` when they want DLL timestamp details.
- Promoted `GetDllBuildTimestamp` to `public static`; timestamp fallbacks now report local time without a UTC suffix.
- Updated `RegisterAutoConsoleMirroring` to inspect vanilla `ConsoleUi` logging state before executing `also_log_to_console`, keeping the existing `AppDomain` one-shot guard only as a fallback.
- Updated `ModDebugHelpers.RegisterAutoConsoleMirroring` to use the same vanilla-state inspection as `ModLogger`.
- Updated the shared Mod Settings window to remember the last active top-level mod tab for the current runtime session.

### Added

- Added `CustomKeybindsInjector` utility to inject custom keybindings, persist them via `UnityEngine.PlayerPrefs`, and integrate them into the game's Shortcuts settings.
- Settings framework:
  - Added a shared **Mod Settings** window with HUD button and `Alt+M` shortcut support.
  - Added tab registration APIs so consuming mods can contribute one or more settings tabs.
- Persistence framework:
  - Added `ModSaveLifecycle`, `IModSaveLifecycleParticipant`, `IPersistedModState`, and `PersistedEntityStateMap<TState>`.
  - Added the `IRuntimeOwned` runtime cleanup contract.
  - Added save-detached vanilla attachment helpers: `IVanillaAttachment`, `ISaveDetachedVanillaAttachment`, `SaveDetachedVanillaAttachmentAttribute`, and `VanillaAttachmentManager`.
  - Added JSON state storage abstractions: `IModStateJsonStore`, `ModStateJsonStores`, `ModStateJsonSaveResult`, and vanilla `ModJsonConfig` string-backed storage.
  - Added a persistence guide covering runtime state, save-detached attachments, persisted models, and vanilla config-backed JSON storage.
- Localization framework:
  - Added the localization data model (`TranslationEntry`, `TranslationBundle`), runtime integration contract (`IModTranslationRuntime`), diagnostics with source path/item index context, and configurable duplicate-key handling (`Fail`, `FirstWins`, `LastWins`).
  - Added the JSON tuple loader/parser for `Translations/*.json`, reflection-based CoI runtime splice, static `LocStr` family rebind support with key-prefix filtering, and the `ModTranslations` orchestration pipeline.
  - Added explicit apply options/result models, `ModTranslations.ApplyAndLog(...)`, and graceful warning-based degradation when reflected CoI localization internals are unavailable.
  - Added the deterministic English tuple-template exporter, export filtering by translation key prefix and TODO/HIDE markers, localization implementation roadmap, and mod integration example documentation.
- Logging framework:
  - Added `ModLogger`, `ModConsoleLogger`, and `ModDebugHelpers`.
  - Updated `CoI.AutoHelpers.csproj` references to include `Mafi`, `Mafi.Core`, and `UnityEngine.CoreModule` for logging type resolution.
- UI helpers and project scaffolding:
  - Added `DeferredUiRefreshQueue` / `LaterTextExtensions` and deferred UI refresh documentation.
  - Added the initial repository bootstrap, buildable `CoI.AutoHelpers.csproj` scaffold, source-submodule workflow documentation, VS Code workspace guidance, and the initial helper architecture document.
  - Added planning/design notes for localization, attributes, and readonly-first metadata direction.
