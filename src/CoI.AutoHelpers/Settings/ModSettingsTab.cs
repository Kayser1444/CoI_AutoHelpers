using System;
using System.Globalization;
using Mafi.Localization;
using Mafi.Unity.UiToolkit.Component;

namespace CoI.AutoHelpers.Settings
{
    /// <summary>
    /// Describes one tab contributed by a mod to the shared AutoHelpers mod
    /// settings window.
    /// </summary>
    public sealed class ModSettingsTab
    {
        public string ModId { get; }

        /// <summary>Stable within a mod, independent of translated labels. Old callers use their unique order.</summary>
        public string TabId { get; }

        public LocStrFormatted ModName { get; }

        public LocStrFormatted Title { get; }

        public int Order { get; }

        public string? IconAssetPath { get; }

        public string? ModIconAssetPath { get; }

        public Func<UiComponent> BuildContent { get; }

        public ModSettingsTab(
            string modId,
            LocStrFormatted modName,
            LocStrFormatted title,
            int order,
            Func<UiComponent> buildContent,
            string? iconAssetPath = null,
            string? modIconAssetPath = null,
            string? tabId = null)
        {
            ModId = modId ?? string.Empty;
            TabId = tabId ?? order.ToString(CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(TabId))
                throw new ArgumentException("Tab ID must be non-empty.", nameof(tabId));
            ModName = modName;
            Title = title;
            Order = order;
            IconAssetPath = iconAssetPath;
            ModIconAssetPath = modIconAssetPath;
            BuildContent = buildContent ?? throw new ArgumentNullException(nameof(buildContent));
        }
    }
}
