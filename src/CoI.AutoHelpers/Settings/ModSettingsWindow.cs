using System.Collections.Generic;
using System.Linq;
using Mafi;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;

namespace CoI.AutoHelpers.Settings
{
    internal sealed class ModSettingsWindow : Window
    {
        private readonly Column m_tabsSlot;
        private readonly ModSettingsSelection m_selection;

        public ModSettingsWindow(ModSettingsSelection selection)
            : base(ModSettings.Loc("Title", "Mod Settings"), false)
        {
            m_selection = selection;
            WindowSize(new Px(760f), new Px(720f));
            CloseOnClickOutside();

            m_tabsSlot = new Column().FlexGrow(1f).AlignItemsStretch();
            Body.Add(m_tabsSlot);
        }

        public void RebuildTabs(IReadOnlyList<ModSettingsTab> tabs)
        {
            m_tabsSlot.Clear();

            if (tabs.Count == 0)
            {
                m_tabsSlot.Add(new Label(ModSettings.Loc("NoTabs", "No mod settings registered.")));
                return;
            }

            TabContainer modTabs = new TabContainer();
            var modIdByContent = new Dictionary<UiComponent, string>();
            modTabs.OnTabActivate(() =>
            {
                UiComponent? activeTab = modTabs.ActiveTab.ValueOrNull;
                if (activeTab != null && modIdByContent.TryGetValue(activeTab, out string modId))
                    m_selection.ActiveModId = modId;
            });

            string? requestedActiveModId = m_selection.ActiveModId;
            bool selectedTabExists = !string.IsNullOrWhiteSpace(requestedActiveModId)
                && tabs.Any(tab => tab.ModId == requestedActiveModId);
            foreach (var group in tabs.GroupBy(tab => tab.ModId).OrderBy(g => g.Min(tab => tab.Order)))
            {
                List<ModSettingsTab> modTabEntries = group.OrderBy(tab => tab.Order).ThenBy(tab => tab.TabId, System.StringComparer.Ordinal).ToList();
                if (modTabEntries.Count == 0)
                    continue;

                ModSettingsTab first = modTabEntries[0];
                UiComponent modContent = modTabEntries.Count == 1
                    ? BuildTabContent(first)
                    : BuildNestedTabs(modTabEntries);

                modIdByContent[modContent] = first.ModId;
                modTabs.AddTab(
                    first.ModName,
                    modContent,
                    first.ModIconAssetPath ?? first.IconAssetPath,
                    null,
                    selectedTabExists && first.ModId == requestedActiveModId,
                    true);
            }

            m_tabsSlot.Add(modTabs);
        }

        private UiComponent BuildNestedTabs(IReadOnlyList<ModSettingsTab> tabs)
        {
            TabContainer nestedTabs = new TabContainer();
            var idByContent = new Dictionary<UiComponent, string>();
            nestedTabs.OnTabActivate(() =>
            {
                UiComponent? activeTab = nestedTabs.ActiveTab.ValueOrNull;
                if (activeTab != null && idByContent.TryGetValue(activeTab, out string tabId))
                    m_selection.ActiveTabIdByModId[tabs[0].ModId] = tabId;
            });

            bool hasRememberedTab = m_selection.ActiveTabIdByModId.TryGetValue(
                tabs[0].ModId, out string rememberedId)
                && tabs.Any(tab => tab.TabId == rememberedId);
            foreach (ModSettingsTab tab in tabs)
            {
                UiComponent content = BuildTabContent(tab);
                idByContent[content] = tab.TabId;
                nestedTabs.AddTab(
                    tab.Title,
                    content,
                    tab.IconAssetPath,
                    null,
                    hasRememberedTab && tab.TabId == rememberedId,
                    false);
            }
            return nestedTabs;
        }

        private static UiComponent BuildTabContent(ModSettingsTab tab)
        {
            try
            {
                return tab.BuildContent();
            }
            catch
            {
                return new Label(ModSettings.Loc("TabError", "This settings tab failed to load."));
            }
        }
    }
}
