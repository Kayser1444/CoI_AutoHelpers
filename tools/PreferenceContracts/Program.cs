using System;
using System.IO;
using System.Collections.Generic;
using CoI.AutoHelpers.Preferences;

var data = new Dictionary<string, string>();
int flushes = 0;
var prefs = new PreferenceStore("Test", data.GetValueOrDefault,
    (key, value) => { if (value == null) data.Remove(key); else data[key] = value; }, () => flushes++);
object Read(object? file, object? save, bool loaded = true, bool world = false) =>
    prefs.Import("days", world, 30, x => (int)x >= 1 && (int)x <= 360, file, save, loaded);
void Check(object expected, object actual)
{
    if (!Equals(expected, actual)) throw new Exception($"Expected {expected}, got {actual}");
}

Check(30, Read(null, null, false));
Check(12, Read(0, 12L));
Check(12, Read(8, 24));
Check(9, Read(9.0, 15, world: true));
prefs.Set("days", false, 30, 30);
Check(30, Read(8, 24));
prefs.Set("days", true, 30, 30);
Check(30, Read(8, 24, world: true));
// ATD may see a partial legacy file first. A repaired field is still eligible.
Check(30, prefs.Import("retry", true, 30, _ => true, null, null, false, markMissing: false));
Check(false, data.ContainsKey("Test.NewWorld.retry.migrated"));
Check(12, prefs.Import("retry", true, 30, _ => true, 12, null, false, markMissing: false));
Check(22, prefs.Import("priority", false, 30, _ => true, 22, 33, true));
Check(true, prefs.Import("bool", false, false, _ => true, "bad", true, true));
Check("text", prefs.Import("str", false, "", _ => true, "text", null, false));
Check(6, PreferenceStore.SeedWorld(6, 6, 8, true));
Check(8, PreferenceStore.SeedWorld(6, 6, 8, false));
Check(5, PreferenceStore.SeedWorld(5, 6, 8, false));
prefs.Flush();
prefs.Flush();
Check(1, flushes);
Console.WriteLine("Preference migration, validation, scope, reset and world precedence checks passed.");

var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
try
{
    System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("sv-SE");
    Check(0.85f, prefs.Import("factor", false, 1f, _ => true, 0.85d, null, false));
    Check("0.85", data["Test.Player.factor"]);
    Check(0.85f, prefs.Import("factor", false, 1f, _ => true, 0.5d, null, true));
    foreach (object bad in new object[] { double.NaN, double.PositiveInfinity, double.MaxValue, float.NegativeInfinity })
        Check(true, PreferenceStore.Normalize(bad, 0f) == null);
    data["Test.Player.factor"] = "NaN";
    Check(1f, prefs.Import("factor", false, 1f, _ => true, null, null, true));
    prefs.Set("factor", false, 1.2345678f, 1f);
    Check(1.2345678f, prefs.Import("factor", false, 1f, _ => true, null, null, true));
    prefs.Set("factor", false, 1f, 1f);
    Check(1f, prefs.Import("factor", false, 1f, _ => true, 0.85d, null, true));
}
finally { System.Globalization.CultureInfo.CurrentCulture = originalCulture; }

// Recreate the store for each world. Inject a different ID only to simulate restarting the game.
foreach (string scenario in new[] { "normal", "oldReceipt", "edit", "reset", "lost", "marker", "modified", "invalid", "empty", "droppedValue", "writeFailure" })
{
    string file = Path.GetTempFileName();
    try
    {
        File.WriteAllText(file, "{}");
        data.Clear();
        PreferenceStore Start(string? session = null)
        {
            var store = new PreferenceStore("Test", data.GetValueOrDefault,
                (key, value) =>
                {
                    if (scenario == "droppedValue" && key == "Test.NewWorld.days") return;
                    if (value == null) data.Remove(key); else data[key] = value;
                }, () => {}, session);
            store.BeginLegacyImport(File.ReadAllText(file));
            if (scenario != "empty")
            {
                store.Import("days", true, 30, v => (int)v > 0, scenario == "invalid" ? -1 : 8, null, false);
                store.Import("glow", false, false, _ => true, true, null, false);
            }
            store.FinishLegacyImport(file, _ => {});
            store.Flush();
            return store;
        }
        var first = Start();
        Check(true, File.Exists(file));
        if (scenario == "normal")
            Check(true, Guid.TryParseExact(data["Test.LegacyImport"].Split('|')[0], "N", out _));
        if (scenario == "edit") first.Set("days", true, 24, 30);
        if (scenario == "reset") first.Set("days", true, 30, 30);
        first.Flush();
        Start();
        Check(true, File.Exists(file));
        if (scenario == "oldReceipt")
        {
            // BDT 0.15.0 recorded the game process ID and start time.
            string receipt = data["Test.LegacyImport"];
            data["Test.LegacyImport"] = "1234-638950000000000000" + receipt.Substring(receipt.IndexOf('|'));
        }
        if (scenario == "lost") data.Remove("Test.NewWorld.days");
        if (scenario == "marker") data.Remove("Test.Player.glow.migrated");
        if (scenario == "modified") File.WriteAllText(file, "{ }");
        if (scenario == "writeFailure") data.Clear();
        var second = scenario == "oldReceipt" ? Start() : Start("next");
        Check(scenario is not ("normal" or "oldReceipt" or "edit" or "reset"), File.Exists(file));
        if (scenario == "reset") Check(30, second.Import("days", true, 30, _ => true, 8, null, false));
        if (scenario == "edit") Check("24", data["Test.NewWorld.days"]);
    }
    finally { File.Delete(file); }
}
Console.WriteLine("Deferred cleanup and recovery checks passed.");
