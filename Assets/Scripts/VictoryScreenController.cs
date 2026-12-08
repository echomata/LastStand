using UnityEngine;

[DisallowMultipleComponent]
public sealed class VictoryScreenController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect playAgainRegion = new Rect(0.35156250f, 0.49259259f, 0.29687500f, 0.10370370f);
    [SerializeField] Rect mainMenuRegion = new Rect(0.35156250f, 0.60185185f, 0.29687500f, 0.10370370f);
    [SerializeField] Rect quitRegion = new Rect(0.43229167f, 0.71759259f, 0.13541667f, 0.10648148f);

    protected override void ConfigureButtons()
    {
        Button("Play Again", playAgainRegion, Game.PlayGame);
        Button("Main Menu", mainMenuRegion, Game.ReturnToMainMenu);
        Button("Quit", quitRegion, Game.OpenExit);
    }
}