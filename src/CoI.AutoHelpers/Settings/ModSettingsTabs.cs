using System;
using System.Collections.Generic;

namespace CoI.AutoHelpers.Settings
{
    /// <summary>Current-world registrations, keyed independently of translated labels.</summary>
    internal sealed class ModSettingsTabs
    {
        private readonly List<ModSettingsTab> m_tabs = new List<ModSettingsTab>();
        internal IReadOnlyList<ModSettingsTab> Items => m_tabs;

        internal void Register(ModSettingsTab tab)
        {
            for (int i = m_tabs.Count - 1; i >= 0; i--)
                if (m_tabs[i].ModId == tab.ModId && m_tabs[i].TabId == tab.TabId)
                    m_tabs.RemoveAt(i);

            m_tabs.Add(tab);
            m_tabs.Sort((a, b) =>
            {
                int byOrder = a.Order.CompareTo(b.Order);
                if (byOrder != 0) return byOrder;
                int byMod = string.CompareOrdinal(a.ModId, b.ModId);
                return byMod != 0 ? byMod : string.CompareOrdinal(a.TabId, b.TabId);
            });
        }

        // Forget factories that may capture a previous world's resolver or UI.
        internal void Clear() => m_tabs.Clear();
    }

    internal sealed class ModSettingsSelection
    {
        internal string? ActiveModId = null;
        internal readonly Dictionary<string, string> ActiveTabIdByModId = new Dictionary<string, string>();
    }
}
