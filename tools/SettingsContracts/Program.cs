using CoI.AutoHelpers.Settings;
using Mafi.Localization;
using Mafi.Unity.UiToolkit.Component;

int checks = 0;
void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); checks++; }
ModSettingsTab Tab(string mod, string title, int order, string? id = null, Action? build = null) =>
    new(mod, new LocStrFormatted(mod), new LocStrFormatted(title), order,
        () => { build?.Invoke(); return new UiComponent(); }, tabId: id);

// Execute production registration code, with framework value types stubbed.
var tabs = new ModSettingsTabs();
foreach (string title in new[] { "Settings", "Inställningar", "Einstellungen", "Settings" })
{
    tabs.Register(Tab("afd", title, 100, "defaults"));
    Check(tabs.Items.Count == 1 && tabs.Items[0].Title.Value == title,
        "A language change must replace the registration, not retain both titles.");
}
tabs.Register(Tab("atd", "Settings", 100));
tabs.Register(Tab("atd", "World", 110));
tabs.Register(Tab("atd", "Welt", 110));
Check(tabs.Items.Count == 3, "Old constructors need stable identity by their unique order.");
Check(tabs.Items.Single(t => t.ModId == "atd" && t.Order == 110).Title.Value == "Welt", "Legacy title must be replaced.");
tabs.Register(Tab("afd", "Defaults", 200, "defaults"));
Check(tabs.Items.Count == 3 && tabs.Items.Last().Order == 200, "Explicit identity survives order changes.");
tabs.Register(Tab("afd", "Other", 200, "other"));
Check(tabs.Items.Count == 4, "Explicit IDs allow distinct tabs at the same display order.");
Check(tabs.Items.Select(t => (t.ModId, t.TabId)).Distinct().Count() == tabs.Items.Count,
    "Mod/tab identities must be unique across language changes.");
tabs.Clear();
Check(tabs.Items.Count == 0, "Scene change must drop previous-world factories.");
bool oldFactory = false, currentFactory = false;
tabs.Register(Tab("afd", "Old", 100, "defaults", () => oldFactory = true));
tabs.Clear();
tabs.Register(Tab("afd", "New", 100, "defaults", () => currentFactory = true));
tabs.Items.Single().BuildContent();
Check(!oldFactory && currentFactory, "Reloaded settings must use the new world's factory.");
try { Tab("afd", "Bad", 100, " "); throw new Exception("Blank ID accepted."); }
catch (ArgumentException) { checks++; }
Console.WriteLine($"PASS: {checks} production settings-registration contracts.");
