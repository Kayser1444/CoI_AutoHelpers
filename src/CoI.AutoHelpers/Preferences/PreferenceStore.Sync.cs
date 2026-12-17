using System;
using System.Collections.Generic;
using System.Globalization;

namespace CoI.AutoHelpers.Preferences;

internal sealed partial class PreferenceStore
{
    // One writer per game, shared between mod assemblies. Null cancels pending
    // writes for this mod. Only explicitly imported keys participate.
    private Action<string, string?>? m_queue;
    private Dictionary<string, string>? m_cloud;
    private readonly HashSet<string> m_localOnly = new(StringComparer.Ordinal);
    private string EnabledKey => m_prefix + "SteamCloud";
    internal bool CloudEnabled => m_read(EnabledKey) != "0";

    internal void ConnectCloud(Dictionary<string, string>? snapshot, Action<string, string?> queue,
        params string[] localOnly)
    {
        m_localOnly.Clear();
        foreach (string name in localOnly) m_localOnly.Add(Key(name, false));
        m_queue = queue;
        m_cloud = CloudEnabled ? snapshot : null;
    }

    internal void SetCloudEnabled(bool enabled)
    {
        Write(EnabledKey, enabled ? null : "0");
        Flush();
        if (!enabled)
        {
            m_cloud = null;
            m_queue?.Invoke(m_prefix, null);
        }
        // Re-enable on the next load, before world defaults are seeded.
    }

    // Ticks use a fixed width so ordinal comparison also gives a deterministic
    // tie break on the payload. A '-' is an explicit reset, '+' can hold "".
    private static string Entry(long ticks, string? text) =>
        ticks.ToString("D19", CultureInfo.InvariantCulture) + (text == null ? "-" : "+" + text);

    internal static bool ValidEntry(string value) =>
        value.Length >= 20 && (value[19] == '+' || (value[19] == '-' && value.Length == 20)) &&
        long.TryParse(value.Substring(0, 19), NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) &&
        ticks > 0 && ticks <= DateTime.MaxValue.Ticks;

    private long ChangedAt(string key) =>
        long.TryParse(m_read(key + ".changed"), NumberStyles.None, CultureInfo.InvariantCulture, out var time)
        && time > 0 && time <= DateTime.MaxValue.Ticks ? time : 0;

    private void RecordEdit(string key)
    {
        if (m_queue == null || m_localOnly.Contains(key)) return;
        long ticks = Math.Max(DateTime.UtcNow.Ticks, ChangedAt(key) + 1);
        Write(key + ".changed", ticks.ToString(CultureInfo.InvariantCulture));
        if (m_cloud != null) m_queue(key, Entry(ticks, m_read(key)));
    }

    private object MergePreference(string key, object local, object factory, Func<object, bool> valid)
    {
        if (m_cloud == null || m_localOnly.Contains(key)) return local;
        long ticks = ChangedAt(key);
        // Existing preferences have no timestamp. A cloud value takes precedence
        // on first import. Never synthesize a reset from a missing preference.
        string? entry = ticks == 0 && Equals(local, factory) ? null : Entry(Math.Max(ticks, 1), m_read(key));
        if (m_cloud.TryGetValue(key, out string? remote))
        {
            if (!ValidEntry(remote)) return local;
            if (ticks == 0 || string.CompareOrdinal(remote, entry) > 0)
            {
                object? value = remote[19] == '-' ? factory : Decode(remote.Substring(20), factory);
                if (value == null || !valid(value)) return local;
                Store(key, value, factory);
                Write(key + ".changed", remote.Substring(0, 19));
                return value;
            }
            if (remote == entry) return local;
        }
        if (entry != null) m_queue!(key, entry);
        return local;
    }
}
