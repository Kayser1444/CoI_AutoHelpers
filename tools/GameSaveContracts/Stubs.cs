using System.Reflection;

namespace Mafi
{
    public enum RegistrationMode { AsSelf }
    public sealed class GlobalDependencyAttribute : Attribute
    {
        public GlobalDependencyAttribute(RegistrationMode mode, bool debug, bool dev) { }
    }
    public static class Log { public static void Info(string message) { } }
}
namespace Mafi.Core
{
    public record struct SaveFileInfo(string NameNoExtension, string GameName, bool IsRecoverySave = false);
    public record struct SaveFileGroup(string GameName, SaveFileInfo[] Saves);
    public sealed class FileSystem
    {
        public SaveFileGroup[] Groups = [];
        public SaveFileGroup[] GetAllSavesGroupedAndSorted() => Groups;
    }
}
namespace Mafi.Core.SaveGame
{
    public sealed class SaveManager
    {
        public string GameName = "Current World";
        public bool IsSavePending;
    }
}
namespace Mafi.Unity
{
    public interface IMain
    {
        bool IsInitializingScene { get; }
        Mafi.Core.FileSystem FileSystemHelper { get; }
        void LoadGame(Mafi.Core.SaveFileInfo save, object? modsListOverride);
    }
    public sealed class Main : IMain
    {
        public bool IsInitializingScene { get; set; }
        public Mafi.Core.FileSystem FileSystemHelper { get; } = new();
        public readonly List<Mafi.Core.SaveFileInfo> Loads = [];
        public void LoadGame(Mafi.Core.SaveFileInfo save, object? modsListOverride)
        {
            if (modsListOverride != null) throw new Exception("Save's mod selection must be preserved.");
            Loads.Add(save);
            IsInitializingScene = true;
        }
    }
}
namespace Mafi.Core.GameLoop
{
    public interface IGameLoopEvents { void RegisterRendererInitState(object owner, Action action); }
    public sealed class Events : IGameLoopEvents
    {
        public readonly List<Action> Init = [];
        public void RegisterRendererInitState(object owner, Action action) => Init.Add(action);
    }
}
namespace Mafi.Core.Console
{
    public sealed class ConsoleCommandAttribute(bool main, bool sync, string doc, string name) : Attribute
    {
        public bool Main = main, Sync = sync;
        public string Name = name;
        public string Documentation = doc;
    }
    public record struct GameCommandResult(bool Ok, string Message)
    {
        public static GameCommandResult Error(string value) => new(false, value);
        public static GameCommandResult Success(string value) => new(true, value);
    }
    public sealed class GameConsoleCommandsExecutor
    {
        private object? m_target;
        private MethodInfo? m_method;
        public int ScanObjectForConsoleCommands(object target, bool ignoreDuplicates = false)
        {
            foreach (var method in target.GetType().GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.GetCustomAttribute<ConsoleCommandAttribute>() is not { } attr) continue;
                if (m_method != null && !ignoreDuplicates) throw new Exception("Duplicate command registration.");
                if (!attr.Main || !attr.Sync || attr.Name != "ah_load_game") throw new Exception("Incorrect scheduling metadata.");
                m_target = target; m_method = method;
            }
            return m_method == null ? 0 : 1;
        }
        public GameCommandResult Load(string name, string? world = null) =>
            (GameCommandResult)m_method!.Invoke(m_target, [name, world])!;
    }
}
