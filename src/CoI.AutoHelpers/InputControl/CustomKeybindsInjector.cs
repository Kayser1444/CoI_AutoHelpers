using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mafi;
using Mafi.Core.Mods;
using Mafi.Unity.InputControl;
using UnityEngine;
using System.Reflection.Emit;

namespace CoI.AutoHelpers.InputControl;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ModKeybindAttribute : Attribute
{
    public readonly string Id, Title, Tooltip;
    public readonly bool IgnoreConflicts;
    public ModKeybindAttribute(string id, string title, string tooltip, bool ignoreConflicts = false)
    {
        Id = id; Title = title; Tooltip = tooltip; IgnoreConflicts = ignoreConflicts;
    }
}

/// <summary>Registers native mod shortcuts in 4.3 while keeping the legacy property-facing contract.</summary>
public static class CustomKeybindsInjector
{
    private static Type? s_bindingsType;
    private static readonly Dictionary<PropertyInfo, KeyBindings> s_defaults = new();
    private static readonly Dictionary<PropertyInfo, KbHandle> s_handles = new();
    private static ShortcutsManager? s_manager;

    public static void ApplyPatches(Harmony harmony, string modName, Type keybindsType, bool persistInitialBindings = false)
    {
        s_bindingsType = keybindsType;
        foreach (var property in keybindsType.GetProperties(BindingFlags.Static | BindingFlags.Public))
            if (property.GetCustomAttribute<ModKeybindAttribute>() != null)
            {
                s_defaults[property] = (KeyBindings)property.GetValue(null);
                s_handles[property] = BuildHandle(modName, property, s_defaults[property]);
            }
        harmony.Patch(AccessTools.Method(typeof(ShortcutsStorage), nameof(ShortcutsStorage.ApplyChanges)),
            postfix: new HarmonyMethod(typeof(CustomKeybindsInjector), nameof(SyncBindings)));
        PatchControlsLayout(harmony);
    }

    private static void PatchControlsLayout(Harmony harmony)
    {
        Type? controls = AccessTools.TypeByName("Mafi.Unity.InputControl.GameMenu.Settings.ControlsTab");
        MethodInfo? buildOwnerBlock = controls == null ? null : AccessTools.Method(controls, "buildOwnerBlock");
        if (buildOwnerBlock == null)
        {
            Log.Warning("[AutoHelpers] Controls layout method was not found; shortcut registration is unaffected.");
            return;
        }

        // Each mod compiles its own copy of this helper. Apply the shared native
        // UI correction once, even when several mods register shortcuts.
        if (Harmony.GetPatchInfo(buildOwnerBlock)?.Transpilers.Any(p =>
            p.PatchMethod.DeclaringType?.FullName == typeof(CustomKeybindsInjector).FullName &&
            p.PatchMethod.Name == nameof(ControlsLayout_Transpiler)) == true) return;

        try
        {
            harmony.Patch(buildOwnerBlock,
                transpiler: new HarmonyMethod(typeof(CustomKeybindsInjector), nameof(ControlsLayout_Transpiler)));
        }
        catch (Exception error)
        {
            Log.Warning($"[AutoHelpers] Controls layout correction could not be applied: {error.Message}");
        }
    }

    private static IEnumerable<CodeInstruction> ControlsLayout_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var divisions = Enumerable.Range(1, Math.Max(0, code.Count - 2)).Where(i =>
            code[i - 1].opcode == OpCodes.Ldc_I4_2 && code[i].opcode == OpCodes.Div &&
            code[i + 1].opcode.Name.StartsWith("stloc", StringComparison.Ordinal)).ToArray();
        if (divisions.Length != 1)
        {
            Log.Warning("[AutoHelpers] Controls column threshold was not recognized; keeping the native layout.");
            return code;
        }

        // Native count / 2 is zero for one shortcut, so it creates an empty left
        // column before placing the first section. Require at least one row
        // before splitting, preserving native balancing for counts of 2 or more.
        code.InsertRange(divisions[0] + 1, new[]
        {
            new CodeInstruction(OpCodes.Ldc_I4_1),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Math), nameof(Math.Max), new[] { typeof(int), typeof(int) }))
        });
        return code;
    }

    // Must run once per game, before the registration session closes.
    public static void Register(DependencyResolver resolver, IMod owner)
    {
        if (s_bindingsType == null) return;
        s_manager = resolver.Resolve<ShortcutsManager>();
        IShortcutsRegistry registry = resolver.Resolve<IShortcutsRegistry>();
        foreach (var handle in s_handles.Values) registry.Add(owner, handle);
        SyncBindings();
    }

    private static KbHandle BuildHandle(string modId, PropertyInfo property, KeyBindings keys)
    {
        ModKeybindAttribute attr = property.GetCustomAttribute<ModKeybindAttribute>()!;
        var title = Mafi.Localization.LocalizationManager.GetLocalizedString0Arg(modId + ".Kb_" + attr.Id + "__label", attr.Title, "Mod shortcut label", ignoreDuplicates: true);
        var tooltip = Mafi.Localization.LocalizationManager.GetLocalizedString0Arg(modId + ".Kb_" + attr.Id + "__tooltip", attr.Tooltip, "Mod shortcut tooltip", ignoreDuplicates: true);
        KbHandleBuilder builder = KbHandleBuilder.Start(modId + "." + attr.Id, title)
            .SetPrimary(keys.Primary).SetSecondary(keys.Secondary).SetTooltip(tooltip)
            .SetSupersededIds(attr.Id);
        if (attr.IgnoreConflicts) builder.SetFlags(KbFlags.IgnoreConflicts);
        return builder.Build();
    }

    public static KbHandle GetHandle(string propertyName) =>
        s_handles.First(p => p.Key.Name == propertyName).Value;

    public static void SetBindings(string propertyName, KeyBindings keys)
    {
        var entry = s_handles.FirstOrDefault(p => p.Key.Name == propertyName);
        if (entry.Value == null || !entry.Value.IsRegistered) return;
        var changes = new Mafi.Collections.Lyst<KeyValuePair<KbHandle, KeyBindings>>(1);
        changes.Add(new KeyValuePair<KbHandle, KeyBindings>(entry.Value, keys));
        ShortcutsStorage.ApplyChanges(changes);
    }

    private static void SyncBindings()
    {
        foreach (var entry in s_handles)
            entry.Key.SetValue(null, entry.Value.Current);
    }

    public static bool IsPressed(KeyBindings keys) => s_manager != null
        && s_handles.Values.Any(h => h.Current == keys && s_manager.IsDown(h));
    public static bool IsHeld(KeyBindings keys) => s_manager != null
        && s_handles.Values.Any(h => h.Current == keys && s_manager.IsOn(h));
    public static KeyBindings FromPrimaryKeys(params KeyCode[] keys)
    {
        if (!KbChord.TryParsePrefsString(string.Join(" + ", keys.Select(k => k.ToString())), out KbChord chord))
            throw new ArgumentException("A shortcut must contain modifiers and at most one trigger key.", nameof(keys));
        return new KeyBindings(chord, KbChord.Empty);
    }
    public static int RefreshRegisteredLocalizations() => s_handles.Count;

    public static bool IsLogicalKeyDown(KeyCode key)
    {
        if (key == KeyCode.AltGr)
            return false;

        if (key == KeyCode.LeftControl && UnityEngine.Input.GetKey(KeyCode.AltGr))
            return false;

        return UnityEngine.Input.GetKey(key);
    }

    public static bool IsLogicalKeyDownThisFrame(KeyCode key)
    {
        if (key == KeyCode.AltGr)
            return false;

        if (key == KeyCode.LeftControl && UnityEngine.Input.GetKey(KeyCode.AltGr))
            return false;

        return UnityEngine.Input.GetKeyDown(key);
    }

}
