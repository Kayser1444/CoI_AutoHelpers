using System.Reflection;
using CoI.AutoHelpers.Compatibility;
using Mafi;
using Mafi.Core.GameLoop;
using Mafi.Core.SaveGame;
using Mafi.Unity;
using Mafi.Utils;
using UnityEngine;
using static UnityEngine.Scripting.GarbageCollector;

int checks = 0;
void Check(bool ok, string description)
{
    if (!ok) throw new Exception(description);
    checks++;
}

var first = typeof(ProtonGcWatchdog);
var second = Assembly.Load(File.ReadAllBytes(first.Assembly.Location)).GetType(first.FullName!)!;
Check(first != second && first.GetCustomAttribute<GlobalDependencyAttribute>() != null, "Separate source copies in Release");
var main = new Main();
var saves = new SaveManager();
var loop = new Events();
void Start(string platform = "Linux-Proton", bool reverse = false)
{
    foreach (var stop in loop.Terminate.Handlers.ToArray()) stop();
    Check(loop.RenderUpdateEnd.Handlers.Count == 0 && loop.Terminate.Handlers.Count == 0, "Previous world detached");
    loop = new Events();
    Log.Lines.Clear();
    HostPlatform.Description = platform;
    GC.Count = 279;
    GC.Full = GC.Reads = Slices = 0;
    GC.OnCollect = null;
    GCMode = Mode.Enabled;
    isIncremental = true;
    Fail = More = false;
    foreach (Type type in reverse ? new[] { second, first } : new[] { first, second })
        Activator.CreateInstance(type, main, saves, loop);
    foreach (var init in loop.Init) init();
    Check(Log.Lines.Count == 1 && Log.Lines[0].Contains(platform), "One startup message");
    Frame(0, 0);
}

void Frame(double seconds, long growth)
{
    Time.realtimeSinceStartupAsDouble = seconds;
    GC.MiB = 2908 + growth;
    foreach (var handler in loop.RenderUpdateEnd.Handlers.ToArray()) handler(new());
}

foreach (string platform in new[] { "Windows", "Linux-Wine", "macOS-CrossOver", "Wine", "Unknown" })
{
    Start(platform);
    Frame(180, 2048);
    Check(loop.RenderUpdateEnd.Handlers.Count == 0 && GC.Reads + Slices + GC.Full == 0, "Inactive on " + platform);
}

Start("Linux-SteamDeck", reverse: true);
Check(loop.RenderUpdateEnd.Handlers.Count == 1 && loop.RenderUpdateEnd.Handlers[0].Target!.GetType() == second,
    "First renderer owns the only callback, independent of assembly order");
Frame(4, 2400);
Check(GC.Reads == 1, "Five-second polling");
Frame(115, 1600);
Frame(120, 1023);
Check(Slices + GC.Full == 0, "Both stall time and memory growth required");
More = true;
Frame(125, 1024);
Frame(125.02, 1025);
Check(Slices == 2 && GC.Full == 0, "At most one one-millisecond slice per frame");
GC.Count++;
Frame(125.04, 100);
Frame(130, 1800);
Check(Slices == 2 && GC.Full == 0 && Log.Lines.Last().Contains("collection observed"), "Collection cancels remaining slices");

Start();
for (int t = 30; t <= 900; t += 30)
{
    GC.Count++;
    Frame(t, 2048);
}
Check(GC.Full + Slices == 0, "Healthy collector, even with high live usage");

// Issue 42 at 12:07:41, 12:10:34 and 12:11:49. The counter stayed at 279.
Start();
Frame(173.385, 1053);
Frame(174, 1060);
Frame(240, 1500);
Check(Slices == 1 && GC.Full == 0, "A false return without a collection must not start repeated slices");
GC.OnCollect = () => { GC.MiB = 2896; GC.Count++; };
Frame(247.785, 1549);
Check(GC.Full == 1 && Log.Lines.Last().Contains("reclaimedMiB=1561"), "One measured full fallback");
Frame(248, 2000);
Frame(360, 2000);
Check(Slices == 1 && GC.Full == 1, "Cooldown starts after the fallback");

Start();
More = true;
Frame(120, 1030);
Frame(125, 1536);
Check(Slices == 1 && GC.Full == 1, "Stuck incremental work cannot block the fallback");
Frame(245, 1536);
Check(Slices == 1 && GC.Full == 1, "Failed full fallback requires fresh growth");

Start();
More = true;
for (int i = 0; i < 700; i++) Frame(120 + i * 0.02, 1200);
Check(Slices == 600 && GC.Full == 0, "Incremental work is bounded during an idle stall");

Start();
isIncremental = false;
Frame(120, 1100);
Check(GC.Full == 0, "No early fallback when incremental GC is unavailable");
saves.IsSavePending = true;
Frame(125, 1600);
saves.IsSavePending = false;
main.IsInitializingScene = true;
Frame(130, 1650);
Check(GC.Full + Slices == 0, "Do not intervene during saves or scene changes");
main.IsInitializingScene = false;
Frame(135, 1700);
Check(GC.Full == 1 && Slices == 0, "Unavailable incremental GC");

foreach (Mode mode in new[] { Mode.Disabled, Mode.Manual })
{
    Start();
    More = true;
    Frame(120, 1024);
    GCMode = mode;
    Frame(121, 1600);
    Frame(400, 2048);
    Check(GCMode == mode && Slices == 1 && GC.Full == 0, "Respect " + mode);
    GCMode = Mode.Enabled;
    Frame(405, 2048);
    Check(GC.Full == 0 && Slices == 1, "Fresh baseline after re-enabling automatic GC");
}

Start();
Fail = true;
Frame(120, 1600);
Frame(121, 1610);
Check(GC.Full == 1 && Slices == 1, "An incremental exception still permits one fallback");
Console.WriteLine($"PASS {checks} Proton GC watchdog checks");
