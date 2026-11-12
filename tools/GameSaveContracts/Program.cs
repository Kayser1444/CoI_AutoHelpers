using CoI.AutoHelpers.Console;
using Mafi.Core;
using Mafi.Core.Console;
using Mafi.Core.GameLoop;
using Mafi.Core.SaveGame;
using Mafi.Unity;

int checks = 0;
void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); checks++; }
var main = new Main();
var saves = new SaveManager();
var events = new Events();
var console = new GameConsoleCommandsExecutor();
main.FileSystemHelper.Groups = [
    new("Current World", [new("Test Save", "Current World"), new("Only recovery", "Current World", true)]),
    new("Other World", [new("Test Save", "Other World")]),
    new("", [new("Legacy", "")])];
// Simulate multiple source-including assemblies and vanilla's automatic scan.
var first = new GameSaveConsoleCommands(main, saves, events, console);
Check(console.ScanObjectForConsoleCommands(first) == 0, "Automatic scanning must not register commands twice.");
_ = new GameSaveConsoleCommands(main, saves, events, console);
foreach (var init in events.Init) init();

foreach (string invalid in new[] { "", " ", ".", "..", "../Test Save", "C:\\Test Save", "Test/Save", "Test\\Save", "*.save", "Test Save.recovery" })
    Check(!console.Load(invalid).Ok && main.Loads.Count == 0, "Invalid target must leave current world intact: " + invalid);
Check(!console.Load("Missing").Ok, "Missing save must fail.");
Check(!console.Load("Test Save", "../Other World").Ok, "World traversal must fail.");
Check(!console.Load("Only recovery").Ok, "Recovery saves must not be selected as regular saves.");
saves.IsSavePending = true;
Check(!console.Load("Test Save").Ok && main.Loads.Count == 0, "Manual saves and autosaves must block loading.");
saves.IsSavePending = false;
main.IsInitializingScene = true;
Check(!console.Load("Test Save").Ok && main.Loads.Count == 0, "Overlapping transitions must be rejected.");
main.IsInitializingScene = false;
Check(console.Load("test save.SAVE").Ok && main.Loads.Last().GameName == "Current World", "Default world and optional extension/case handling.");
Check(!console.Load("Test Save").Ok && main.Loads.Count == 1, "A second request during transition must not queue another load.");
main.IsInitializingScene = false;
Check(console.Load("Test Save", "other world").Ok && main.Loads.Last().GameName == "Other World", "Explicit world must select the correct duplicate name.");
main.IsInitializingScene = false;
Check(console.Load("Legacy", "").Ok && main.Loads.Last().GameName == "", "Explicit empty world selects legacy root saves.");
System.Console.WriteLine($"PASS: {checks} save-loading contracts (production command, stubbed game services).");
