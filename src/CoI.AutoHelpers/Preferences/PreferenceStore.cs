using System;
using System.Globalization;

namespace CoI.AutoHelpers.Preferences;

/// <summary>Separate personal values from overrides that seed newly created worlds.</summary>
internal sealed class PreferenceStore
{
    private readonly string m_prefix;
    private readonly Func<string, string?> m_read;
    private readonly Action<string, string?> m_write;
    private readonly Action m_flush;
    private bool m_dirty;

    internal PreferenceStore(string modId, Func<string, string?> read, Action<string, string?> write, Action flush)
    {
        m_prefix = modId + ".";
        m_read = read;
        m_write = write;
        m_flush = flush;
    }

    private string Key(string name, bool worldDefault) =>
        m_prefix + (worldDefault ? "NewWorld." : "Player.") + name;

    // Mark imports per key. A reset must survive reopening a legacy save or settings file.
    internal object Import(string name, bool worldDefault, object factory, Func<object, bool> valid,
        object? legacy, object? saved, bool existingWorld)
    {
        string key = Key(name, worldDefault);
        object? stored = Decode(m_read(key), factory);
        if (stored != null && valid(stored))
            return stored;
        if (m_read(key + ".migrated") != null)
            return factory;

        object? candidate = Normalize(legacy, factory);
        if (candidate == null || !valid(candidate))
            candidate = !worldDefault && existingWorld ? Normalize(saved, factory) : null;

        if (candidate != null && valid(candidate))
        {
            Set(name, worldDefault, candidate, factory);
            return candidate;
        }
        // Starting a fresh game first must not preempt a later import from an existing save.
        if (worldDefault || existingWorld)
            Set(name, worldDefault, factory, factory);
        return factory;
    }

    internal static object SeedWorld(object configured, object factory, object preferred, bool loaded) =>
        loaded || !Equals(configured, factory) ? configured : preferred;

    internal void Set(string name, bool worldDefault, object value, object factory)
    {
        string key = Key(name, worldDefault);
        Write(key, Equals(factory, value) ? null : Convert.ToString(value, CultureInfo.InvariantCulture));
        Write(key + ".migrated", "1");
    }

    private void Write(string key, string? value)
    {
        if (m_read(key) == value) return;
        m_write(key, value);
        m_dirty = true;
    }

    internal void Flush()
    {
        if (!m_dirty) return;
        m_flush();
        m_dirty = false;
    }

    internal static object? Normalize(object? value, object factory)
    {
        if (factory is int)
        {
            if (value is long l && l >= int.MinValue && l <= int.MaxValue) return (int)l;
            if (value is double d && d >= int.MinValue && d <= int.MaxValue && d == Math.Truncate(d)) return (int)d;
        }
        return value?.GetType() == factory.GetType() ? value : null;
    }

    private static object? Decode(string? text, object factory)
    {
        if (text == null) return null;
        if (factory is string) return text;
        if (factory is bool && bool.TryParse(text, out bool b)) return b;
        if (factory is int && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) return i;
        return null;
    }
}
