using UnityEngine;

[DisallowMultipleComponent]
public sealed class VictoryScreenController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect playAgainRegion = new Rect(.33f, .64f, .34f, .10f);
    [SerializeField] Rect mainMenuRegion = new Rect(.38f, .76f, .24f, .08f);
    [SerializeField] Rect quitRegion = new Rect(.44f, .86f, .12f, .08f);

    protected override void ConfigureButtons()
    {
        Button("Play Again", playAgainRegion, Game.PlayGame);
        Button("Main Menu", mainMenuRegion, Game.ReturnToMainMenu);
        Button("Quit", quitRegion, Game.OpenExit);
    }
}