using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExitConfirmationController : PngMenuScreen
{
    [Header("Button regions")]
    [SerializeField] Rect cancelRegion = new Rect(.38f, .39f, .24f, .085f);
    [SerializeField] Rect confirmRegion = new Rect(.38f, .59f, .24f, .085f);

    protected override void ConfigureButtons()
    {
        Button("No", cancelRegion, Game.CancelExit);
        Button("Yes", confirmRegion, Game.ConfirmExit);
    }
}