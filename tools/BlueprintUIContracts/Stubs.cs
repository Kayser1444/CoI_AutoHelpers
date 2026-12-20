// Record UI requests without Unity. The validation project checks the actual game signatures.
// Layout, physical input and scaling require the consumer fixtures in game.
using Mafi.Localization;
using Mafi.Unity.UiToolkit.Component;
using UnityEngine.UIElements;

namespace Mafi
{
    public readonly record struct ColorRgba(int Value);
    public static class Units
    {
        public static int px(this int n) => n;
        public static int pt(this int n) => n;
        public static int Percent(this int n) => n;
        public static LocStrFormatted AsLoc(this string value) => new(value);
    }
}
namespace Mafi.Localization
{
    public readonly record struct LocStrFormatted(string Value)
    {
        public static LocStrFormatted Empty => new("");
    }
}
namespace UnityEngine.UIElements
{
    public class TextElement { public bool enableRichText = true; }
}
namespace Mafi.Unity.Assets.Unity.UserInterface
{
    public static class General
    {
        public const string Left_svg = "left", Right_svg = "right", Folder_svg = "folder", NavigateUp_svg = "up",
            MapBounds_svg = "bounds", HeightClearance_svg = "height";
    }
    public static class Toolbar { public const string Move128_png = "move"; }
}
namespace Mafi.Unity.UiToolkit.Component
{
    public enum TextOverflow { Ellipsis }
    public class UiComponent : IEnumerable<UiComponent>
    {
        public readonly List<UiComponent> Children = new();
        public bool Active = true;
        public int Extent;
        public LocStrFormatted Tip;
        public void Add(params UiComponent[] items) => Children.AddRange(items);
        public void Clear() => Children.Clear();
        public int Count => Children.Count;
        public IEnumerator<UiComponent> GetEnumerator() => Children.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
namespace Mafi.Unity.UiToolkit
{
    public static class Layout
    {
        public static T AlignItemsStretch<T>(this T c) => c;
        public static T AlignItemsCenter<T>(this T c) => c;
        public static T Fill<T>(this T c) => c;
        public static T FontBold<T>(this T c) => c;
        public static T NoShrink<T>(this T c) => c;
        public static T Margin<T>(this T c, int i) => c;
        public static T MarginTop<T>(this T c, int i) => c;
        public static T Padding<T>(this T c, int i) => c;
        public static T PaddingBottom<T>(this T c, int i) => c;
        public static T Gap<T>(this T c, int i) => c;
        public static T TextOverflow<T>(this T c, TextOverflow overflow) => c;
        public static T Size<T>(this T c, int n) where T : UiComponent { c.Extent = n; return c; }
        public static T Tooltip<T>(this T c, LocStrFormatted t) where T : UiComponent { c.Tip = t; return c; }
        public static T Enabled<T>(this T c, bool b) where T : UiComponent { c.Active = b; return c; }
    }
}
namespace Mafi.Unity.UiToolkit.Library
{
    public class Row : UiComponent { public Row(int gap) { } }
    public class Column : UiComponent { }
    public class ScrollColumn : Column { }
    public class Icon(string path) : UiComponent
    {
        public string Path => path;
        public ColorRgba? Tint;
        public Icon Color(ColorRgba? tint) { Tint = tint; return this; }
    }
    public class Label(LocStrFormatted text = default) : UiComponent
    {
        public object RootElement { get; } = new TextElement();
        public LocStrFormatted Text = text;
        public void Value(LocStrFormatted value) => Text = value;
    }
    public class Button : UiComponent
    {
        public const int Primary = 1, General = 2;
        protected Action? Clicked;
        public void Click() { if (Active) Clicked?.Invoke(); }
    }
    public class ButtonIcon : Button
    {
        public Icon Icon { get; }
        public ButtonIcon(string path, Action action) { Clicked = action; Add(Icon = new Icon(path)); }
    }
    public class ButtonText : Button
    {
        public ButtonText(LocStrFormatted text, Action action) { Clicked = action; }
        public ButtonText(int variant, LocStrFormatted text, Action action) : this(text, action) { }
    }
    public class ButtonIconText : Button
    {
        public Label Label { get; }
        public ButtonIconText(int variant, string path, LocStrFormatted text) { Add(Label = new Label(text)); }
        public ButtonIconText OnClick(Action action) { Clicked = action; return this; }
    }
    public class Window : Column
    {
        public Window(LocStrFormatted title) { }
        public bool IsOpen { get; private set; }
        public void Open() => IsOpen = true;
        public void Close() => IsOpen = false;
        public void CloseNoFade() => Close();
        public void WindowSize(int x, int y) { }
        public void DarkMask() { }
        public void AddBodySingle(Action<Column> setup, params UiComponent[] views) { setup(this); Add(views); }
    }
}
