using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExitConfirmationController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect cancelRegion = new Rect(.38f, .39f, .24f, .085f);
    [SerializeField] Rect settingsRegion = new Rect(.38f, .49f, .24f, .085f);
    [SerializeField] Rect confirmRegion = new Rect(.38f, .59f, .24f, .085f);

    protected override void ConfigureButtons()
    {
        Button("Cancel", cancelRegion, Game.CancelExit);
        Button("Settings", settingsRegion, Game.OpenSettings);
        Button("Confirm Exit", confirmRegion, Game.ConfirmExit);
    }
}