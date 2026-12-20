using System;
using System.Collections.Generic;
using Mafi;
using Mafi.Localization;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using TextElement = UnityEngine.UIElements.TextElement;
using UiAssets = Mafi.Unity.Assets.Unity.UserInterface;

namespace CoI.AutoHelpers.BlueprintUI
{
    /// <summary>
    /// Browses a folder tree without modifying it. Supply the containing folder as source,
    /// null for movingFolder when moving a leaf, and an identity comparison independent of names.
    /// The caller validates and applies the move after the picker closes.
    /// </summary>
    internal sealed class MovePicker<T> : Window where T : class
    {
        internal readonly ScrollColumn Folders = new ScrollColumn().Fill().AlignItemsStretch();
        internal readonly ButtonText Confirm;

        internal MovePicker(T source, T? movingFolder,
            Func<T, T?> parent, Func<T, IEnumerable<T>> children, Func<T, string> name,
            Func<T, T, bool> sameFolder,
            (LocStrFormatted Title, LocStrFormatted MoveHere, LocStrFormatted Cancel) labels,
            Action<T> onConfirm) : base(labels.Title)
        {
            WindowSize(490.px(), 460.px());
            DarkMask();
            var current = new Label().FontBold().TextOverflow(TextOverflow.Ellipsis);
            var destination = source;
            Confirm = new ButtonText(Button.Primary, labels.MoveHere, () =>
            {
                if (!IsOpen || sameFolder(destination, source)) return;
                CloseNoFade();
                onConfirm(destination);
            });
            Browse(source);
            AddBodySingle(c => c.Fill().AlignItemsStretch().Padding(3.pt()).Gap(2.pt()),
                current, Folders, new Row(2.pt()) { new ButtonText(labels.Cancel, Close), Confirm });

            void Browse(T folder)
            {
                destination = folder;
                SetName(current, name(folder));
                Folders.Clear();
                if (parent(folder) is { } up)
                    Folders.Add(new ButtonIcon(UiAssets.General.NavigateUp_svg, () => Browse(up)));
                foreach (var child in children(folder))
                {
                    // The only path to a descendant is through the moving folder itself.
                    if (movingFolder != null && sameFolder(child, movingFolder)) continue;
                    var button = new ButtonIconText(Button.General, UiAssets.General.Folder_svg, LocStrFormatted.Empty);
                    SetName(button.Label, name(child));
                    Folders.Add(button.OnClick(() => Browse(child)).TextOverflow(TextOverflow.Ellipsis));
                }
                Confirm.Enabled(!sameFolder(folder, source));
            }
        }

        private static void SetName(Label label, string name)
        {
            ((TextElement)label.RootElement).enableRichText = false;
            label.Value(name.AsLoc());
        }
    }
}
