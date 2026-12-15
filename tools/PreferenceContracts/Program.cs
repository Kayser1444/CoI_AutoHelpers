using System;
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
