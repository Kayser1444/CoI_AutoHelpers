using CoI.AutoHelpers.Preferences;
using System.Text;

var a = new Dictionary<string, string>();
var b = new Dictionary<string, string>();
var cloud = new Dictionary<string, string>();
var changes = new Dictionary<string, string>();
int checks = 0;
void Check(bool ok, string description)
{
    if (!ok) throw new Exception(description);
    checks++;
}
PreferenceStore Start(Dictionary<string,string> pc, string mod, bool online = true)
{
    var store = new PreferenceStore(mod, pc.GetValueOrDefault, (key, value) =>
    {
        if (value == null) pc.Remove(key);
        else pc[key] = value;
    }, () => {});
    store.ConnectCloud(online ? new(cloud) : null, (key, value) =>
    {
        if (value == null)
        {
            foreach (string k in changes.Keys.Where(k => k.StartsWith(key, StringComparison.Ordinal)).ToArray())
                changes.Remove(k);
        }
        else changes[key] = value;
    }, "diagnosticLevel", "memoryLimit");
    return store;
}
int Load(PreferenceStore s, bool world = false) => (int)s.Import("x", world, 1, x => (int)x is >= 1 and <= 99, null, null, true);
void Upload()
{
    PreferenceFile.Merge(cloud, changes);
    cloud = PreferenceFile.Decode(PreferenceFile.Encode(cloud));
    changes.Clear();
}
var first = Start(a, "BDT");
var other = Start(a, "AFD");
Check(first.CloudEnabled && Load(first) == 1 && changes.Count == 0, "fresh defaults must not allocate a slot");
first.Set("x", false, 5, 1);
first.Set("x", true, 6, 1);
other.Set("x", false, 9, 1);
other.Set("diagnosticLevel", false, "Debug", "Default");
other.Set("memoryLimit", false, 2048, 1024);
Check(!a.ContainsKey("AFD.Player.memoryLimit.changed") && !a.ContainsKey("AFD.Player.diagnosticLevel.changed"),
    "local-only settings do not record sync timestamps");
string folder = "日本語/åäö \"{}[]\"\\\n";
first.Set("folder", false, folder, "");
Upload();
Check(cloud.Count == 4, "scoped changes only");
var isolated = new PreferenceStore("ATD", b.GetValueOrDefault, (key, value) => b[key] = value!, () => {});
isolated.ConnectCloud(new() { ["ATD.Player.diagnosticLevel"] = "0000000000000000001+Trace",
    ["ATD.Player.memoryLimit"] = "0000000000000000001+4096" },
    (_, _) => throw new Exception("local-only setting queued"), "diagnosticLevel", "memoryLimit");
Check(Equals(isolated.Import("diagnosticLevel", false, "Default", _=>true, "Debug", null, false), "Debug") &&
    Equals(isolated.Import("memoryLimit", false, 1024, _=>true, 2048, null, false), 2048), "local-only imports ignore cloud");
var second = Start(b, "BDT");
Check(Load(second) == 5 && Load(second,true) == 6, "separate player and new-world values");
Check(Equals(second.Import("folder", false, "", _=>true, null, null, true),folder), "Unicode and escaped text");
Check(Load(Start(b,"AFD")) == 9 && changes.Count == 0, "second mod and no writeback loop");
Check(Equals(PreferenceStore.SeedWorld(1,1,6,true),1), "existing world unchanged");
var stale = new Dictionary<string,string>(cloud);
Start(a,"BDT", false).Set("x", false, 11, 1);
Start(b,"BDT", false).Set("x", true, 17, 1);
Check(changes.Count == 0, "offline");
Check(Load(Start(a,"BDT")) == 11, "offline edit queued on reconnect");
Upload();
var sync = Start(b,"BDT");
Check(Load(sync) == 11 && Load(sync,true) == 17, "independent offline changes");
Upload();
Check(Load(Start(a,"BDT"),true) == 17, "round trip");
Check(!PreferenceFile.Merge(cloud, stale), "stale writes rejected");
sync.Set("x",false,1,1);
Upload();
Check(Load(Start(a,"BDT")) == 1 && !a.ContainsKey("BDT.Player.x"), "reset propagated");
Check(!PreferenceFile.Merge(cloud, stale), "old override cannot undo reset");
sync.Set("x",false,23,1);
other.Set("x",false,12,1);
sync.SetCloudEnabled(false);
Check(changes.Count == 1 && changes.ContainsKey("AFD.Player.x"), "opt-out cancels only this mod");
Upload();
Check(!Start(b,"BDT").CloudEnabled && Load(Start(b,"BDT")) == 23 && changes.Count == 0, "local opt-out");
sync.SetCloudEnabled(true);
Check(Load(Start(b,"BDT")) == 23 && changes.Count == 1, "resume on load");
Upload();
Check(Load(Start(a,"BDT")) == 23 && Load(Start(a,"AFD")) == 12, "one shared file");
var optedOut = new Dictionary<string,string> { ["BDT.SteamCloud"]="0" };
Check(Load(Start(optedOut,"BDT")) == 1 && Load(Start(optedOut,"BDT"),true) == 1,
    "opt-out prevents importing both preference scopes");
Check(Load(Start(optedOut,"AFD")) == 12 && changes.Count == 0, "opt-out is per device and per mod");
var before = cloud["BDT.Player.x"];
var unchanged = Start(a, "BDT");
unchanged.Set("x", false, 23, 1);
Check(changes.Count == 0 && cloud["BDT.Player.x"] == before, "same value must not advance the clock");
var tied = new Dictionary<string,string> { ["key"] = before };
var reset = new Dictionary<string,string> { ["key"] = before.Substring(0,19) + "-" };
Check(PreferenceFile.Merge(tied, reset) && !PreferenceFile.Merge(tied, new() { ["key"] = before }),
    "equal timestamps converge regardless of arrival order");
var future = new Dictionary<string,string> { ["future.setting"] = before };
PreferenceFile.Merge(future, cloud);
Check(PreferenceFile.Decode(PreferenceFile.Encode(future))["future.setting"] == before,
    "updates preserve unknown settings");
var old = new Dictionary<string,string> { ["BDT.Player.x"]="3", ["AFD.NewWorld.x"]="8" };
Check(Load(Start(old,"BDT")) == 23, "cloud preferred to unstamped value");
Check(Load(Start(old,"AFD"),true) == 8 && changes.Count == 1, "seed missing legacy value");
Upload();
cloud["BDT.Player.x"] = DateTime.MaxValue.Ticks.ToString("D19") + "+7777";
Check(Load(Start(a,"BDT")) == 23, "invalid cloud range");
foreach (string malformed in new[] { "{}", "[]", "{\"version\":\"2\"}", "{\"version\":\"1\",\"bad\":\"x\"}", "{\"version\":\"1\",\"bad\":[]}" })
{
    try { PreferenceFile.Decode(Encoding.UTF8.GetBytes(malformed)); throw new Exception("accepted " + malformed); }
    catch (InvalidDataException) { checks++; }
}
Console.WriteLine($"PASS: {checks} Steam preference merge and game JSON checks.");
