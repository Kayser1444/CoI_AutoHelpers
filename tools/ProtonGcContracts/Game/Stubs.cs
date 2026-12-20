// Shared by two independently loaded assemblies containing the watchdog.
namespace Mafi
{
    public enum RegistrationMode { AsSelf }
    public sealed class GlobalDependencyAttribute : Attribute
    {
        public GlobalDependencyAttribute(RegistrationMode mode, bool debug, bool dev)
        {
            if (mode != RegistrationMode.AsSelf || debug || dev) throw new Exception("Release registration required.");
        }
    }

    public static class Log
    {
        public static readonly List<string> Lines = [];
        public static void Info(string text) => Lines.Add(text);
        public static void Warning(string text) => Lines.Add(text);
    }
}
namespace Mafi.Utils
{
    public static class HostPlatform { public static string Description = "Windows"; }
}
namespace Mafi.Unity
{
    public interface IMain { bool IsInitializingScene { get; } }
    public sealed class Main : IMain { public bool IsInitializingScene { get; set; } }
}
namespace Mafi.Core.SaveGame
{
    public sealed class SaveManager { public bool IsSavePending; }
}
namespace Mafi.Core
{
    public sealed class GameTime { }
}
namespace Mafi.Core.GameLoop
{
    public sealed class Callbacks<T> where T : Delegate
    {
        public readonly List<T> Handlers = [];
        public void AddNonSaveable(object owner, T action) => Handlers.Add(action);
        public void RemoveNonSaveable(object owner, T action)
        {
            if (!Handlers.Remove(action)) throw new Exception("Unregistered callback.");
        }
    }

    public interface IGameLoopEvents
    {
        void RegisterRendererInitState(object owner, Action callback);
        Callbacks<Action<GameTime>> RenderUpdateEnd { get; }
        Callbacks<Action> Terminate { get; }
    }

    public sealed class Events : IGameLoopEvents
    {
        public List<Action> Init = [];
        public void RegisterRendererInitState(object owner, Action callback) => Init.Add(callback);
        public Callbacks<Action<GameTime>> RenderUpdateEnd { get; } = new();
        public Callbacks<Action> Terminate { get; } = new();
    }
}
namespace UnityEngine
{
    public static class Time { public static double realtimeSinceStartupAsDouble; }
}
namespace UnityEngine.Scripting
{
    public static class GarbageCollector
    {
        public enum Mode { Enabled, Disabled, Manual }
        public static Mode GCMode = Mode.Enabled;
        public static bool isIncremental = true;
        public static int Slices;
        public static bool More;
        public static bool Fail;
        public static bool CollectIncremental(ulong nanoseconds)
        {
            Slices++;
            if (nanoseconds != 1_000_000) throw new Exception("Unexpected slice budget.");
            if (Fail) throw new NotSupportedException("No slices.");
            return More;
        }
    }
}
namespace TestGame
{
    public static class ManagedMemory
    {
        public static int Count, Full, Reads;
        public static long MiB;
        public static Action? OnCollect;
        public static int CollectionCount(int generation) => Count;
        public static long GetTotalMemory(bool forceFullCollection)
        {
            if (forceFullCollection) throw new Exception("Sampling must not collect.");
            Reads++;
            return MiB << 20;
        }
        public static void Collect()
        {
            Full++;
            OnCollect?.Invoke();
        }
    }
}
