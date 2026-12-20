using Mafi;
using Mafi.Localization;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UiAssets = Mafi.Unity.Assets.Unity.UserInterface;

namespace CoI.AutoHelpers.BlueprintUI
{
    /// <summary>Displays the saved footprint in tiles and vertical span in levels.</summary>
    internal sealed class BlueprintSizeSection : Column
    {
        // At 80% scale these icons occupy exactly 20 screen pixels.
        private readonly BookStat m_footprint = new BookStat(UiAssets.General.MapBounds_svg, 25);
        private readonly BookStat m_height = new BookStat(UiAssets.General.HeightClearance_svg, 25);

        internal BlueprintSizeSection(LocStrFormatted heading)
        {
            this.NoShrink().MarginTop(2.pt()).PaddingBottom(4.px());
            var values = new Row(5.pt()).AlignItemsCenter().MarginTop(1.pt());
            values.Add(m_footprint, m_height);
            Add(new Label(heading).FontBold(), values);
        }

        /// <summary>Pass null when the full measurement is unavailable. A zero span is valid.</summary>
        internal void SetSize((int X, int Y, int Height)? size,
            LocStrFormatted footprintTooltip, LocStrFormatted heightTooltip)
        {
            m_footprint.Set((size is { } s ? $"{s.X} × {s.Y}" : "—").AsLoc(), footprintTooltip);
            m_height.Set((size?.Height.ToString() ?? "—").AsLoc(), heightTooltip);
        }
    }
}
