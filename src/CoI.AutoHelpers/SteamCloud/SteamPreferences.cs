using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Mafi;
using Steamworks;
using UnityEngine;

namespace CoI.AutoHelpers.Preferences;

/// <summary>One persistent, main-thread writer across all source-linked mod assemblies.</summary>
internal sealed class SteamPreferences : MonoBehaviour
{
    private const string Host = "CoI.AutoHelpers.SteamPreferences.v1";
    private const string FileName = "coi-autohelpers-preferences-v1.json";
    private readonly Dictionary<string, string> m_pending = new(StringComparer.Ordinal);
    private float m_due;
    private object? m_write;
    private byte[]? m_expected;
    private float m_deadline;

    internal static void Attach(PreferenceStore store, params string[] localOnly)
    {
#if CLOUD_POC_BDT || CLOUD_POC_AFD
        // The separate counter experiment must never upload actual settings.
        return;
#else
        // Keep tracking local edit times even if Steam is missing or offline.
        store.ConnectCloud(null, (_, _) => { }, localOnly);
        if (!store.CloudEnabled) return;
        try
        {
            if (!Available()) return;
            var snapshot = Read();
            var go = GameObject.Find(Host);
            if (go == null)
            {
                go = new GameObject(Host);
                DontDestroyOnLoad(go);
                go.AddComponent<SteamPreferences>();
            }
            // Source-linked copies have distinct CLR types. Only pass BCL types across this boundary.
            var owner = go.GetComponents<MonoBehaviour>().First(c => c != null && c.GetType().FullName == typeof(SteamPreferences).FullName);
            var queue = (Action<string, string?>)Delegate.CreateDelegate(typeof(Action<string, string>), owner,
                owner.GetType().GetMethod(nameof(Queue))!);
            store.ConnectCloud(snapshot, queue, localOnly);
        }
        catch (Exception ex) { Warn(ex); }
#endif
    }

    private static bool Available() => SteamClient.IsValid && (uint)SteamClient.AppId == 1594320 &&
        SteamClient.IsLoggedOn && SteamRemoteStorage.IsCloudEnabledForAccount && SteamRemoteStorage.IsCloudEnabledForApp;

    private static Dictionary<string, string> Read()
    {
        if (!SteamRemoteStorage.FileExists(FileName)) return new Dictionary<string, string>(StringComparer.Ordinal);
        int size = SteamRemoteStorage.FileSize(FileName);
        if (size <= 0 || size > PreferenceFile.Limit) throw new InvalidDataException("Invalid preference file size.");
        var data = SteamRemoteStorage.FileRead(FileName);
        if (data == null || data.Length != size) throw new IOException("Incomplete Steam Cloud read.");
        return PreferenceFile.Decode(data);
    }

    public void Queue(string key, string? entry)
    {
        if (entry == null)
        {
            foreach (var name in m_pending.Keys.Where(k => k.StartsWith(key, StringComparison.Ordinal)).ToArray())
                m_pending.Remove(name);
            return;
        }
        m_pending[key] = entry;
        m_due = Time.realtimeSinceStartup + 0.75f;
    }

    private void Update()
    {
        if (m_write == null && m_pending.Count == 0) return;
        try
        {
            float now = Time.realtimeSinceStartup;
            if (m_write != null)
            {
                if (!Available()) throw new IOException("Steam Cloud unavailable during write.");
                if (!Completed(m_write))
                {
                    if (now > m_deadline) throw new TimeoutException("Steam Cloud write result unknown.");
                    return;
                }
                m_write = null;
                if (!m_expected!.SequenceEqual(SteamRemoteStorage.FileRead(FileName) ?? Array.Empty<byte>()))
                    throw new IOException("Steam Cloud readback failed.");
                m_expected = null;
#if DEBUG
                Log.Info("[AutoHelpers] Steam Cloud preference file verified.");
#endif
            }
            if (m_pending.Count == 0 || now < m_due) return;
            if (!Available()) throw new IOException("Steam Cloud unavailable.");
            // Preserve settings owned by absent mods and by newer builds.
            var current = Read();
            if (PreferenceFile.Merge(current, m_pending))
            {
                var data = PreferenceFile.Encode(current);
                if (SteamRemoteStorage.QuotaRemainingBytes < (ulong)data.Length)
                    throw new IOException("Steam Cloud quota exceeded.");
                m_write = BeginWrite(data);
                m_expected = data;
                m_deadline = now + 15;
            }
            m_pending.Clear();
        }
        catch (Exception ex)
        {
            // Local values and timestamps remain durable. Merge again at the next world load.
            m_write = null;
            m_expected = null;
            m_pending.Clear();
            Warn(ex);
        }
    }

    // The bundled wrapper only exposes synchronous writes publicly. Use its existing
    // async interface and poll the call result across frames without driving Steam callbacks.
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static object BeginWrite(byte[] data)
    {
        object storage = typeof(SteamRemoteStorage).GetProperty("Internal", BindingFlags.Static | BindingFlags.NonPublic)
            ?.GetValue(null) ?? throw new NotSupportedException("Steam storage interface unavailable.");
        var write = storage.GetType().GetMethod("FileWriteAsync", Internal)
            ?? throw new NotSupportedException("Steam asynchronous write unavailable.");
        var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            return write.Invoke(storage, new object[] { FileName, pin.AddrOfPinnedObject(), (uint)data.Length })
                ?? throw new IOException("Steam rejected the write.");
        }
        finally { pin.Free(); }
    }

    private static bool Completed(object call)
    {
        if (!(bool)call.GetType().GetProperty("IsCompleted")!.GetValue(call)) return false;
        object? response = call.GetType().GetMethod("GetResult")!.Invoke(call, null);
        if (response?.GetType().GetField("Result", Internal)?.GetValue(response) is not Result.OK)
            throw new IOException("Steam declined the preference write.");
        return true;
    }

    private static void Warn(Exception ex) =>
        Log.Warning("[AutoHelpers] Preferences kept locally. Steam Cloud sync skipped. " + ex.GetBaseException().Message);
}
