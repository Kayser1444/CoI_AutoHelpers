// The registry only carries these framework types; it does not render UI.
namespace Mafi.Localization
{
    public readonly struct LocStrFormatted
    {
        public readonly string Value;
        public LocStrFormatted(string value) => Value = value;
    }
}
namespace Mafi.Unity.UiToolkit.Component { public class UiComponent { } }
