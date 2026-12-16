using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CoI.AutoHelpers.Preferences;

/// <summary>Separate personal values from overrides that seed newly created worlds.</summary>
internal sealed partial class PreferenceStore
{
    private readonly string m_prefix;
    private readonly Func<string, string?> m_read;
    private readonly Action<string, string?> m_write;
    private readonly Action m_flush;
    private bool m_dirty;
    private readonly string m_session;

    // CoI reuses the loaded mod assembly when switching worlds, but creates a new store.
    private static readonly string s_launchId = CreateLaunchId();

    private static string CreateLaunchId()
    {
        try { return Guid.NewGuid().ToString("N"); }
        catch (Exception) { return ""; } // No reliable restart check. Never delete in this case.
    }

    private readonly List<string> m_importKeys = new();
    private string? m_fileHash;
    private string? m_receipt;
    private bool m_invalidImport;
    private bool m_collecting;

    private string ReceiptKey => m_prefix + "LegacyImport";

    internal bool NeedsLegacyImport => m_read(ReceiptKey) != "done";

    private static string Digest(string text)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }

    // Only the external ModConfigs file is eligible. Keep it until a separate game
    // process has observed the exact values, including intentional factory resets.
    internal void BeginLegacyImport(string json)
    {
        m_fileHash = Digest(json);
        m_receipt = m_read(ReceiptKey);
        m_collecting = true;
    }

    private string Snapshot()
    {
        var sb = new StringBuilder();
        foreach (string key in m_importKeys)
        {
            string? value = m_read(key);
            sb.Append(key).Append('=').Append(value?.Length ?? -1).Append(':').Append(value)
                .Append('/').Append(m_read(key + ".migrated")).AppendLine();
        }
        return Digest(sb.ToString());
    }

    internal void FinishLegacyImport(string path, Action<string> warn)
    {
        m_collecting = false;
        if (m_fileHash == null) return;
        if (m_invalidImport || m_importKeys.Count == 0 || m_session.Length == 0)
        {
            warn("Incomplete legacy settings migration. Retaining " + path);
            m_fileHash = null;
            return;
        }
        if (m_receipt != null)
        {
            if (m_receipt == "done") { m_fileHash = null; return; }
            var parts = m_receipt.Split('|');
            if (parts.Length != 3 || string.IsNullOrEmpty(parts[0]) || parts[1] != m_fileHash || parts[2] != Snapshot())
            {
                warn("Legacy file or imported preferences changed unexpectedly. Retaining " + path);
                m_fileHash = null;
                return;
            }
            if (parts[0] == m_session) return;
            try
            {
                if (Digest(File.ReadAllText(path)) != m_fileHash) return;
                File.Delete(path);
                Write(ReceiptKey, "done");
            }
            catch (Exception ex) { warn("Could not remove migrated settings: " + ex.Message); }
            finally { m_fileHash = null; }
            return;
        }
        SaveReceipt();
    }

    private void SaveReceipt() => Write(ReceiptKey, m_session + "|" + m_fileHash + "|" + Snapshot());

    internal PreferenceStore(string modId, Func<string, string?> read, Action<string, string?> write, Action flush, string? session = null)
    {
        m_session = session ?? s_launchId;
        m_prefix = modId + ".";
        m_read = read;
        m_write = write;
        m_flush = flush;
    }

    private string Key(string name, bool worldDefault) =>
        m_prefix + (worldDefault ? "NewWorld." : "Player.") + name;

    // Mark imports per key. A reset must survive reopening a legacy save or settings file.
    internal object Import(string name, bool worldDefault, object factory, Func<object, bool> valid,
        object? legacy, object? saved, bool existingWorld, bool markMissing = true)
    {
        var local = ImportLocal(name, worldDefault, factory, valid, legacy, saved, existingWorld, markMissing);
        return MergePreference(Key(name, worldDefault), local, factory, valid);
    }

    private object ImportLocal(string name, bool worldDefault, object factory, Func<object, bool> valid,
        object? legacy, object? saved, bool existingWorld, bool markMissing)
    {
        string key = Key(name, worldDefault);
        object? stored = Decode(m_read(key), factory);
        if (m_collecting && legacy != null)
        {
            m_importKeys.Add(key);
            if (Normalize(legacy, factory) is not object old || !valid(old) ||
                (m_receipt != null && m_read(key + ".migrated") != "1") ||
                (m_read(key) != null && (stored == null || !valid(stored))))
                m_invalidImport = true;
        }
        if (stored != null && valid(stored))
        {
            if (m_collecting && legacy != null && m_receipt == null) Write(key + ".migrated", "1");
            return stored;
        }
        if (m_read(key + ".migrated") != null)
            return factory;

        object? candidate = Normalize(legacy, factory);
        if (candidate == null || !valid(candidate))
            candidate = !worldDefault && existingWorld ? Normalize(saved, factory) : null;

        if (candidate != null && valid(candidate))
        {
            Store(key, candidate, factory);
            return candidate;
        }
        // Starting a fresh game first must not preempt a later import from an existing save.
        if (markMissing && (worldDefault || existingWorld))
            Store(key, factory, factory);
        return factory;
    }

    internal static object SeedWorld(object configured, object factory, object preferred, bool loaded) =>
        loaded || !Equals(configured, factory) ? configured : preferred;

    internal void Set(string name, bool worldDefault, object value, object factory)
    {
        string key = Key(name, worldDefault);
        string? previous = m_read(key);
        Store(key, value, factory);
        if (previous != m_read(key)) RecordEdit(key);
    }

    private void Store(string key, object value, object factory)
    {
        if (value is float number && !Finite(number))
            throw new ArgumentOutOfRangeException(nameof(value));
        string? text = Equals(factory, value) ? null :
            value is float f ? f.ToString("R", CultureInfo.InvariantCulture) :
            Convert.ToString(value, CultureInfo.InvariantCulture);
        Write(key, text);
        if (m_read(key) != text) return;
        Write(key + ".migrated", "1");
    }

    private void Write(string key, string? value)
    {
        if (m_read(key) == value) return;
        m_write(key, value);
        if (m_fileHash != null && m_read(key) != value)
        {
            // A partial write must never produce a valid cleanup receipt.
            m_invalidImport = true;
            if (!m_collecting) m_fileHash = null;
        }
        m_dirty = true;
    }

    internal void Flush()
    {
        if (!m_dirty) return;
        // User edits and resets made between import and exit supersede original values.
        if (m_fileHash != null && !m_collecting) SaveReceipt();
        m_flush();
        m_dirty = false;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    internal static object? Normalize(object? value, object factory)
    {
        if (factory is float)
        {
            if (value is not (int or long or float or double)) return null;
            float number = Convert.ToSingle(value, CultureInfo.InvariantCulture);
            return Finite(number) ? number : null;
        }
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
        if (factory is float && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) && Finite(f)) return f;
        if (factory is bool && bool.TryParse(text, out bool b)) return b;
        if (factory is int && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)) return i;
        return null;
    }
}
