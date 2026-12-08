using UnityEngine;

[DisallowMultipleComponent]
public sealed class MainMenuController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect playRegion = new Rect(0.01458333f, 0.45555556f, 0.13281250f, 0.10185185f);
    [SerializeField] Rect settingsRegion = new Rect(0.01458333f, 0.56944444f, 0.24218750f, 0.09722222f);
    [SerializeField] Rect quitRegion = new Rect(0.01458333f, 0.68055556f, 0.13020833f, 0.10648148f);

    protected override void ConfigureButtons()
    {
        Button("Play", playRegion, Game.PlayGame);
        Button("Settings", settingsRegion, Game.OpenSettings);
        Button("Quit", quitRegion, Game.OpenExit);
    }
}