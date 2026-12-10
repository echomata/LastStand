using UnityEngine;

[DisallowMultipleComponent]
public sealed class HowToPlayController : PngMenuScreen
{
    [Header("Instruction screens")]
    [SerializeField] Texture2D generalArtwork;
    [SerializeField] Texture2D brawlerArtwork;
    [SerializeField] Texture2D balancedArtwork;
    [SerializeField] Texture2D parryGodArtwork;
    [Header("Button region")]
    [Tooltip("Image-relative coordinates from the top-left, between 0 and 1.")]
    [SerializeField] Rect understandRegion = new Rect(0.81666667f, 0.9f, 0.17291667f, 0.075f);

    public void SetVisible(bool visible, bool kitPage)
    {
        Texture2D kitArtwork = Game.SelectedKit switch
        {
            LastStandGame.Kit.Brawler => brawlerArtwork,
            LastStandGame.Kit.Balanced => balancedArtwork,
            _ => parryGodArtwork
        };
        base.SetVisible(visible, kitPage ? kitArtwork : generalArtwork);
    }

    protected override void ConfigureButtons()
    {
        Button("I Understand", understandRegion, Game.ContinueHowToPlay);
    }
}