using System;
using System.Diagnostics;
using Mafi;
using Mafi.Core;
using Mafi.Core.GameLoop;
using Mafi.Core.SaveGame;
using Mafi.Unity;
using Mafi.Utils;
using UnityEngine.Scripting;

namespace CoI.AutoHelpers.Compatibility;

/// <summary>
/// Temporary workaround for ValveSoftware/Proton#9430 and CoI_AutoTerrainDesignations#42.
/// Leave Unity's GC mode alone. Only intervene if collections stop AND managed memory grows.
/// </summary>
[GlobalDependency(RegistrationMode.AsSelf, false, false)]
internal sealed class ProtonGcWatchdog
{
    private const string OwnerKey = "CoI.AutoHelpers.ProtonGcWatchdog";
    private const string Tag = "[AutoHelpers] Proton GC watchdog";
    private const int SampleSeconds = 5;
    private const int StallSeconds = 120;
    private const long IncrementalThreshold = 1024L << 20;
    private const long FullThreshold = 1536L << 20;
    private const ulong SliceNanoseconds = 1_000_000;
    private const int MaxSlices = 600;

    private readonly IMain m_main;
    private readonly SaveManager m_saves;
    private readonly IGameLoopEvents m_events;
    private double m_nextSample;
    private double m_baselineTime;
    private long m_baselineBytes;
    private int m_baselineCount;
    private bool m_tracking;
    private bool m_slicing;
    private int m_slices;
    private long m_longestSlice;

    public ProtonGcWatchdog(IMain main, SaveManager saves, IGameLoopEvents events)
    {
        m_main = main;
        m_saves = saves;
        m_events = events;
        events.RegisterRendererInitState(this, Attach);
    }

    private void Attach()
    {
        // Renderer initialization is serialized on the main thread. All mod assemblies
        // share this game loop, but each has its own copy of AutoHelpers' static fields.
        // A weak reference cannot keep an unloaded world alive.
        var domain = AppDomain.CurrentDomain;
        if (domain.GetData(OwnerKey) is WeakReference owner && ReferenceEquals(owner.Target, m_events))
            return;
        domain.SetData(OwnerKey, new WeakReference(m_events));

        string platform = HostPlatform.Description;
        bool enabled = platform is "Linux-Proton" or "Linux-SteamDeck";
        Log.Info($"{Tag} platform={platform} enabled={enabled} owner={GetType().Assembly.GetName().Name}");
        if (!enabled) return;

        m_events.RenderUpdateEnd.AddNonSaveable(this, OnFrame);
        m_events.Terminate.AddNonSaveable(this, Detach);
    }

    private void Detach()
    {
        m_events.RenderUpdateEnd.RemoveNonSaveable(this, OnFrame);
        m_events.Terminate.RemoveNonSaveable(this, Detach);
    }

    private void OnFrame(GameTime _)
    {
        double now = UnityEngine.Time.realtimeSinceStartupAsDouble;
        if (now < m_nextSample && !m_slicing) return;
        try
        {
            if (GarbageCollector.GCMode != GarbageCollector.Mode.Enabled)
            {
                m_tracking = false;
                m_slicing = false;
                m_nextSample = now + SampleSeconds;
                return;
            }
            if (m_main.IsInitializingScene || m_saves.IsSavePending) return;

            int count = GC.CollectionCount(0);
            if (now >= m_nextSample || count != m_baselineCount)
                Sample(now, count, GC.GetTotalMemory(false));

            if (m_slicing) CollectSlice();
        }
        catch (Exception ex)
        {
            Detach();
            Log.Warning($"{Tag} disabled for this world after an error: {ex.Message}");
        }
    }

    private void Sample(double now, int count, long bytes)
    {
        m_nextSample = now + SampleSeconds;
        if (!m_tracking || count != m_baselineCount)
        {
            if (m_tracking && m_slices > 0)
                Log.Info($"{Tag} collection observed gcCount={count} managedMiB={bytes >> 20} " +
                    $"slices={m_slices} peakMs={Milliseconds(m_longestSlice):F2}");
            Reset(now, count, bytes);
            return;
        }

        long growth = bytes - m_baselineBytes;
        if (now - m_baselineTime < StallSeconds || growth < IncrementalThreshold)
        {
            m_slicing = false;
            return;
        }

        // Give incremental GC the first chance even if one sample crossed both
        // thresholds. A collector that keeps reporting work cannot veto the fallback.
        if (m_slices == 0 && GarbageCollector.isIncremental)
        {
            m_slicing = true;
            Log.Info($"{Tag} starting incremental recovery gcCount={count} growthMiB={growth >> 20}");
        }
        else if (growth >= FullThreshold)
        {
            CollectFull(bytes);
        }
    }

    private void CollectSlice()
    {
        m_slices++;
        try
        {
            long start = Stopwatch.GetTimestamp();
            bool more = GarbageCollector.CollectIncremental(SliceNanoseconds);
            m_longestSlice = Math.Max(m_longestSlice, Stopwatch.GetTimestamp() - start);
            if (more && m_slices < MaxSlices) return;
        }
        catch (Exception ex)
        {
            Log.Warning($"{Tag} incremental collection failed: {ex.Message}");
        }
        // False can also mean unsupported. Verify recovery on the next frame.
        m_slicing = false;
        m_nextSample = 0;
    }

    private void CollectFull(long before)
    {
        long start = Stopwatch.GetTimestamp();
        GC.Collect();
        double elapsedMs = Milliseconds(Stopwatch.GetTimestamp() - start);
        long after = GC.GetTotalMemory(false);
        int count = GC.CollectionCount(0);
        // Re-arm from the post-collection reading even if the request had no effect.
        // A failed attempt must never turn into a blocking collection every frame.
        Log.Info($"{Tag} full collection ms={elapsedMs:F1} beforeMiB={before >> 20} afterMiB={after >> 20} " +
            $"reclaimedMiB={(before - after) >> 20} gcCount={count} slices={m_slices} peakMs={Milliseconds(m_longestSlice):F2}");
        Reset(UnityEngine.Time.realtimeSinceStartupAsDouble, count, after);
    }

    private static double Milliseconds(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private void Reset(double now, int count, long bytes)
    {
        m_tracking = true;
        m_baselineTime = now;
        m_baselineBytes = bytes;
        m_baselineCount = count;
        m_slicing = false;
        m_slices = 0;
        m_longestSlice = 0;
        m_nextSample = now + SampleSeconds;
    }
}
