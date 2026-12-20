using Mafi;
using Mafi.Localization;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;

namespace CoI.AutoHelpers.BlueprintUI
{
    /// <summary>A horizontal icon and value. The caller supplies the formatted text and any tint.</summary>
    internal sealed class BookStat : Row
    {
        private readonly Icon m_icon;
        private readonly Label m_value = new Label().FontBold();

        internal BookStat(string iconPath, int iconSize = 24) : base(1.pt())
        {
            this.AlignItemsCenter();
            m_icon = new Icon(iconPath).Size(iconSize.px());
            Add(m_icon, m_value);
        }

        internal BookStat Set(LocStrFormatted value, LocStrFormatted tooltip, ColorRgba? tint = null)
        {
            // Passing null restores the theme color when reusing a previously tinted stat.
            m_icon.Color(tint).Tooltip(tooltip);
            m_value.Value(value);
            return this;
        }
    }
}
