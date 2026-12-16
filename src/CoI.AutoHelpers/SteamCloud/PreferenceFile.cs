using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mafi.Collections;
using Mafi.Serialization;

namespace CoI.AutoHelpers.Preferences;

internal static class PreferenceFile
{
    internal const int Limit = 256 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static Dictionary<string, string> Decode(byte[] data)
    {
        if (data.Length == 0 || data.Length > Limit) throw new InvalidDataException("Invalid preference file size.");
        string text = Utf8.GetString(data);
        // Only a flat string map is supported. Reject nested input before invoking the recursive parser.
        bool quoted = false;
        for (int i = 1; i < text.Length - 1; i++)
        {
            char c = text[i];
            if (quoted && c == '\\') { i++; continue; }
            if (c == '"') quoted = !quoted;
            if (!quoted && (c == '{' || c == '[')) throw new InvalidDataException("Unexpected nested preference data.");
        }
        if (text[0] != '{' || text[text.Length - 1] != '}' ||
            new JsonParser().Parse(new StringReader(text)) is not Dict<string, object> fields ||
            !fields.TryGetValue("version", out var version) || !Equals(version, "1"))
            throw new InvalidDataException("Unsupported preference format.");
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (field.Key == "version") continue;
            if (field.Value is not string value || !PreferenceStore.ValidEntry(value))
                throw new InvalidDataException("Invalid preference record.");
            result.Add(field.Key, value);
        }
        return result;
    }

    internal static byte[] Encode(Dictionary<string, string> data)
    {
        var json = new JsonWriter(4096);
        json.BeginObject().Field("version", "1");
        foreach (var item in new SortedDictionary<string, string>(data, StringComparer.Ordinal))
            json.Field(item.Key, item.Value);
        json.EndObject();
        var bytes = Utf8.GetBytes(json.GetJsonAndClear());
        if (bytes.Length > Limit) throw new InvalidDataException("Preference file is too large.");
        return bytes;
    }

    internal static bool Merge(Dictionary<string, string> target, Dictionary<string, string> changes)
    {
        bool changed = false;
        foreach (var item in changes)
        {
            if (target.TryGetValue(item.Key, out var current) && string.CompareOrdinal(current, item.Value) >= 0)
                continue;
            target[item.Key] = item.Value;
            changed = true;
        }
        return changed;
    }
}
