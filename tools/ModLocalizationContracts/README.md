# Mod localization contracts

Exercises the actual game localization engine and a compiled mod's static string
fields. Derived from AFD's native-localization pilot fixture; the pilot is retained.

```powershell
dotnet run --project tools/ModLocalizationContracts -- '<Managed directory>' '<mod DLL>' '<mod root>' AutoTerrainDesignations AutoTerrainDesignations.AtdLocalization
dotnet run --project tools/ModLocalizationContracts -- '<Managed directory>' '<mod DLL>' '<mod root>' DesignerToolkit CoIDesignerToolkit.BdtLocalization
```

For a DLL compiled against 0.8.7d and its matching Managed references, append a
locale filename such as `sv.json`, `pt_BR.json` or `zh_Hans.json`. Run each old-game
locale in a fresh process. The fixture resolves Harmony from the mod root even
when testing a DLL retained elsewhere.

Checks complete bundle keys and format tokens, native IDs, English fallback,
typed/untyped strings, early copies, language changes and captured versus deferred
text. BDT also exercises native shortcut handles and the older runtime Kb_ aliases.
Native payloads must exclude the private legacy localization adapter. Locale texts
are tested as supplied; this is not a translation-quality review or visual UI test.

Translation bundles and mod state are not edited. Temporary missing-key/native
authoring-export fixtures are created and cleaned up by the runner.
