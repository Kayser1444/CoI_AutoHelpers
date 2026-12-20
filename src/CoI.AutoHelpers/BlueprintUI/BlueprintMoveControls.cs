using System;
using Mafi;
using Mafi.Localization;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UiAssets = Mafi.Unity.Assets.Unity.UserInterface;

namespace CoI.AutoHelpers.BlueprintUI
{
    /// <summary>Requests a folder change or a final zero-based position within the caller's ordering group.</summary>
    internal sealed class BlueprintMoveControls : Row
    {
        internal readonly ButtonIcon Move, Earlier, Later;

        internal BlueprintMoveControls(int index, int count,
            (LocStrFormatted Move, LocStrFormatted Earlier, LocStrFormatted Later) tooltips,
            Action chooseFolder, Action<int> reorder) : base(1.pt())
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));

            this.AlignItemsCenter().NoShrink();
            Move = Control(UiAssets.Toolbar.Move128_png, tooltips.Move, chooseFolder);
            Earlier = Control(UiAssets.General.Left_svg, tooltips.Earlier, () => reorder(index - 1)).Enabled(index > 0);
            Later = Control(UiAssets.General.Right_svg, tooltips.Later, () => reorder(index + 1)).Enabled(index + 1 < count);
            Add(Move, Earlier, Later);
        }

        private static ButtonIcon Control(string icon, LocStrFormatted tooltip, Action action)
        {
            var button = new ButtonIcon(icon, action).Size(30.px()).Padding(0.px()).Tooltip(tooltip);
            // Default button padding leaves too little room for the four arrowheads at 80% scale.
            button.Icon.Margin(0.px()).Size(100.Percent()).NoShrink();
            return button;
        }
    }
}
