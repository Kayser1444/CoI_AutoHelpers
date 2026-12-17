using System;
using Mafi;
using Mafi.Core.Syncers;
using Mafi.Localization;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using Mafi.Unity.UiToolkit.Library.FloatingPanel;
using UnityEngine;

namespace CoI.AutoHelpers.Preferences;

internal static class PreferenceUi
{
    // Use on the Unity thread. Simulation and save callbacks should read cached values.
    internal static PreferenceStore ForPlayer(string modId) => new PreferenceStore(modId,
        key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null,
        (key, value) =>
        {
            if (value == null) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, value);
        }, PlayerPrefs.Save);

    internal static void AddReset(Row row, Func<bool> changed, Func<LocStrFormatted> tooltip, Action reset)
    {
        var button = new ButtonIcon(Button.IconOnly, "Assets/Unity/UserInterface/General/Reset.svg")
            .Compact().IconSize(14.px());
        button.OnClick(reset);
        button.Floater(() => new Label(tooltip()));
        // Observe on the row, which remains visible when its reset button is hidden.
        row.Observe(changed).Do(visible => button.Visible(visible));
        row.Add(button);
    }

    internal static Row ConfirmReset(LocStrFormatted label, LocStrFormatted confirm,
        LocStrFormatted cancel, Action reset, Func<bool>? changed = null)
    {
        var row = new Row(2.pt()).AlignItemsCenter();
        var confirmation = new Row(2.pt());
        var request = new ButtonText(Button.General, label, () => confirmation.Visible(true));
        confirmation.Add(new ButtonText(Button.Primary, confirm, () =>
        {
            confirmation.Visible(false);
            if (changed == null || changed()) reset();
        }));
        confirmation.Add(new ButtonText(Button.General, cancel, () => confirmation.Visible(false)));
        row.Add(request);
        row.Add(confirmation.Visible(false));
        if (changed != null)
        {
            void Refresh(bool enabled)
            {
                request.Enabled(enabled);
                if (!enabled) confirmation.Visible(false);
            }
            Refresh(changed());
            row.Observe(changed).Do(Refresh);
        }
        return row;
    }
}
