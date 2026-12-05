using UnityEngine;

[DisallowMultipleComponent]
public sealed class PauseController : PngMenuScreen
{
    [Header("Button regions (0–1, measured from the PNG top-left)")]
    [SerializeField] Rect resumeRegion = new Rect(.38f, .39f, .24f, .085f);
    [SerializeField] Rect settingsRegion = new Rect(.38f, .49f, .24f, .085f);
    [SerializeField] Rect quitRegion = new Rect(.38f, .59f, .24f, .085f);

    protected override void ConfigureButtons()
    {
        Button("Resume", resumeRegion, Game.ResumeGame);
        Button("Settings", settingsRegion, Game.OpenSettings);
        Button("Quit", quitRegion, Game.OpenExit);
    }
}