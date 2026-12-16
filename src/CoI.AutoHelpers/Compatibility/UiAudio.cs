using System;
using System.Reflection;

namespace CoI.AutoHelpers.Compatibility;

/// <summary>Binds a named sound to the UI sound player.</summary>
public static class UiAudio
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static Action Bind(object owner, string sound)
    {
        object? player = Read(owner, "UiSounds") ?? Read(owner, "m_uiSounds");
        Type? soundType = owner.GetType().Assembly.GetType("Mafi.Unity.Audio.UiSound");
        MethodInfo? play = soundType == null || player == null
            ? null : player.GetType().GetMethod("Play", new[] { soundType });
        if (play != null && Enum.IsDefined(soundType!, sound))
        {
            object value = Enum.Parse(soundType!, sound);
            return () => play.Invoke(player, new[] { value });
        }

        return static () => { };
    }

    private static object? Read(object owner, string name) =>
        owner.GetType().GetField(name, Members)?.GetValue(owner)
        ?? owner.GetType().GetProperty(name, Members)?.GetValue(owner);
}
