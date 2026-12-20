using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Mafi.Localization;
using Mafi.Unity;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using UnityEngine;

namespace CoI.AutoHelpers.Settings
{
    internal sealed class ModSettingsHostMb : MonoBehaviour, IRootEscapeHandler
    {
        private readonly ModSettingsTabs m_tabs = new ModSettingsTabs();
        private readonly ModSettingsSelection m_selection = new ModSettingsSelection();

        private HudController? m_hudController;
        private UiRoot? m_uiRoot;
        private IRootEscapeManager? m_escapeManager;
        private ModSettingsWindow? m_window;
        private bool m_initialized;
        private bool m_buttonAdded;
        private bool m_windowOpen;
        private bool m_escapeRegistered;
        private int m_openFrame;

        public void Initialize(
            HudController hudController,
            UiRoot uiRoot,
            IRootEscapeManager escapeManager)
        {
            if (m_hudController != hudController || m_uiRoot != uiRoot || m_escapeManager != escapeManager)
            {
                // This host survives scene loads, but its window and factories do not.
                // Detach using the OLD escape manager before changing scene references.
                ClearEscapeHandler();
                m_window?.CloseNoFade();
                m_window?.Clear();
                m_window = null;
                m_tabs.Clear();
                StopAllCoroutines();
                m_hudController = hudController;
                m_uiRoot = uiRoot;
                m_escapeManager = escapeManager;

                m_buttonAdded = false;
                m_windowOpen = false;
                m_escapeRegistered = false;
                m_initialized = false;
            }

            if (m_window == null)
            {
                m_window = new ModSettingsWindow(m_selection);
                m_window.OnCloseStart += _ =>
                {
                    m_windowOpen = false;
                    ClearEscapeHandler();
                };
            }

            if (!m_initialized)
            {
                m_initialized = true;
                StartCoroutine(AddHudButtonDeferred());
            }
        }

        public void RegisterTab(ModSettingsTab tab)
        {
            if (tab == null)
                return;

            m_tabs.Register(tab);
            m_window?.RebuildTabs(m_tabs.Items);
        }

        // Primitive arguments cross the private source-included helper assemblies.
        public void RegisterExternalTab(
            string modId, string tabId, LocStrFormatted modName, LocStrFormatted title,
            int order, Func<UiComponent> buildContent, string? iconAssetPath, string? modIconAssetPath)
        {
            RegisterTab(new ModSettingsTab(modId, modName, title, order, buildContent, iconAssetPath, modIconAssetPath, tabId));
        }

        public void RegisterExternalTab(
            string modId,
            LocStrFormatted modName,
            LocStrFormatted title,
            int order,
            Func<UiComponent> buildContent,
            string? iconAssetPath,
            string? modIconAssetPath)
        {
            RegisterTab(new ModSettingsTab(modId, modName, title, order, buildContent, iconAssetPath, modIconAssetPath));
        }

        public void RegisterExternalTab(
            string modId,
            LocStrFormatted modName,
            LocStrFormatted title,
            int order,
            Func<UiComponent> buildContent,
            string? iconAssetPath)
        {
            RegisterTab(new ModSettingsTab(modId, modName, title, order, buildContent, iconAssetPath));
        }

        public void RegisterExternalTab(
            string modId,
            LocStrFormatted modName,
            LocStrFormatted title,
            int order,
            Func<UiComponent> buildContent)
        {
            RegisterTab(new ModSettingsTab(modId, modName, title, order, buildContent));
        }

        public void ToggleWindow()
        {
            if (m_window == null || m_uiRoot == null || m_escapeManager == null)
                return;

            if (m_windowOpen)
            {
                m_window.Close();
                m_windowOpen = false;
                ClearEscapeHandler();
                return;
            }

            m_window.RebuildTabs(m_tabs.Items);
            m_window.Open(m_uiRoot);
            m_window.MakeMovable();
            m_windowOpen = true;
            m_openFrame = Time.frameCount;
            m_escapeManager.AddRootEscapeHandler(this);
            m_escapeRegistered = true;
        }

        public bool OnEscape()
        {
            if (!m_windowOpen || Time.frameCount <= m_openFrame)
                return false;

            m_window?.Close();
            m_windowOpen = false;
            ClearEscapeHandler();
            return true;
        }

#if DEBUG
        public string DebugInspect(bool open) => DebugInspect(open, string.Empty);

        public string DebugInspect(bool open, string modId)
        {
            if (!string.IsNullOrEmpty(modId)) m_selection.ActiveModId = modId;
            if (open && !m_windowOpen) ToggleWindow();
            else if (open) m_window?.RebuildTabs(m_tabs.Items);
            var result = new System.Text.StringBuilder();
            result.AppendLine("[AH_SETTINGS] culture=" + LocalizationManager.CurrentLangInfo.CultureInfoId
                + "; host=" + GetType().Assembly.GetName().Name
                + "; window=" + (m_window == null ? "none" : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(m_window).ToString())
                + "; open=" + m_windowOpen + "; count=" + m_tabs.Items.Count);
            foreach (ModSettingsTab tab in m_tabs.Items)
                result.AppendLine("TAB " + tab.ModId + "/" + tab.TabId + " | " + tab.ModName.Value + " | " + tab.Title.Value);
            if (m_window != null) AppendText(m_window.RootElement, result);
            return result.ToString();
        }

        private static void AppendText(UnityEngine.UIElements.VisualElement element, System.Text.StringBuilder result)
        {
            if (element is UnityEngine.UIElements.TextElement text && !string.IsNullOrEmpty(text.text))
                result.AppendLine("TEXT " + text.text.Replace("\n", " ").Replace("\r", " "));
            foreach (UnityEngine.UIElements.VisualElement child in element.Children()) AppendText(child, result);
        }
#endif

        private void Update()
        {
            if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
                && Input.GetKeyDown(KeyCode.M))
            {
                ToggleWindow();
            }
        }

        private IEnumerator AddHudButtonDeferred()
        {
            yield return new WaitForSeconds(2.5f);
            AddHudButton();
            if (!m_buttonAdded)
            {
                yield return new WaitForSeconds(2.0f);
                AddHudButton();
            }
        }

        private void AddHudButton()
        {
            if (m_buttonAdded || m_hudController == null)
                return;

            try
            {
                FieldInfo? field = typeof(HudController).GetField(
                    "m_calendarControls",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null)
                    return;

                UiComponent? calendar = field.GetValue(m_hudController) as UiComponent;
                if (calendar == null)
                    return;

                UiComponent? best = null;
                int bestCount = 0;
                FindNodeWithMostChildren(calendar, ref best, ref bestCount, 0);
                if (best == null || bestCount < 3)
                    return;

                // Terrain decal textures can be unloaded before the HUD is created.
                ButtonIconGlow button = new ButtonIconGlow(null, ToggleWindow);
                button.IconSize(18); // The default auto width needs a sprite's aspect ratio.
                button.Icon.RootElement.generateVisualContent += DrawSettingsIcon;
                button.Tooltip(ModSettings.Loc("OpenTooltip", "Open mod settings (Alt+M)"));

                best.InsertAt(0, button, false);
                m_buttonAdded = true;
            }
            catch (Exception ex)
            {
                Debug.Log("[AutoHelpers] Mod settings HUD button failed: " + ex);
            }
        }

        private static void DrawSettingsIcon(UnityEngine.UIElements.MeshGenerationContext context)
        {
            // Center a block M with one unit of padding on a 14-unit grid.
            Rect bounds = context.visualElement.contentRect;
            float scale = Mathf.Min(bounds.width, bounds.height) / 14f;
            Vector2 Point(float x, float y) => bounds.center + new Vector2(x - 7, y - 7) * scale;

            var painter = context.painter2D;
            painter.fillColor = context.visualElement.resolvedStyle.unityBackgroundImageTintColor;
            painter.BeginPath();
            painter.MoveTo(Point(1, 13));
            painter.LineTo(Point(1, 1));
            painter.LineTo(Point(4, 1));
            painter.LineTo(Point(7, 7));
            painter.LineTo(Point(10, 1));
            painter.LineTo(Point(13, 1));
            painter.LineTo(Point(13, 13));
            painter.LineTo(Point(10, 13));
            painter.LineTo(Point(10, 7));
            painter.LineTo(Point(7, 13));
            painter.LineTo(Point(4, 7));
            painter.LineTo(Point(4, 13));
            painter.ClosePath();
            painter.Fill();
        }

        private static void FindNodeWithMostChildren(
            UiComponent node,
            ref UiComponent? best,
            ref int bestCount,
            int depth)
        {
            if (depth > 10)
                return;

            int count = node.ChildrenCount;
            if (count > bestCount)
            {
                best = node;
                bestCount = count;
            }

            foreach (UiComponent child in node.AllChildren)
                FindNodeWithMostChildren(child, ref best, ref bestCount, depth + 1);
        }

        private void ClearEscapeHandler()
        {
            if (!m_escapeRegistered || m_escapeManager == null)
                return;

            m_escapeManager.ClearRootEscapeHandler(this);
            m_escapeRegistered = false;
        }
    }
}
