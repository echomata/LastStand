using UnityEngine;

[DisallowMultipleComponent]
public sealed class PauseController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect resumeRegion = new Rect(0.39322917f, 0.32592593f, 0.21354167f, 0.10370370f);
    [SerializeField] Rect mainMenuRegion = new Rect(0.35156250f, 0.43981481f, 0.29687500f, 0.10185185f);
    [SerializeField] Rect quitRegion = new Rect(0.43229167f, 0.55092593f, 0.13541667f, 0.11111111f);
    [SerializeField] Rect settingsRegion = new Rect(0.84010417f, 0.90000000f, 0.13020833f, 0.07037037f);

    protected override void ConfigureButtons()
    {
        Button("Resume", resumeRegion, Game.ResumeGame);
        Button("Main Menu", mainMenuRegion, Game.ReturnToMainMenu);
        Button("Quit", quitRegion, Game.OpenExit);
        LabeledButton("Settings", settingsRegion, Game.OpenSettings);
    }
}