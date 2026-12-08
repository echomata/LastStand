using UnityEngine;

[DisallowMultipleComponent]
public sealed class UpgradeSelectionController : PngMenuScreen
{
    [Header("Optional upgrade PNG for each kit")]
    [SerializeField] Texture2D brawlerArtwork, balancedArtwork, parryGodArtwork;
    [Header("Card regions (0–1, measured from PNG top-left)")]
    [SerializeField] Rect firstUpgradeRegion = new Rect(0.22447917f, 0.24537037f, 0.24479167f, 0.56203704f);
    [SerializeField] Rect secondUpgradeRegion = new Rect(0.53072917f, 0.24537037f, 0.24479167f, 0.56203704f);

    public Texture2D KitArtwork => Game.SelectedKit switch
    {
        LastStandGame.Kit.Brawler => brawlerArtwork,
        LastStandGame.Kit.Balanced => balancedArtwork,
        _ => parryGodArtwork
    };

    protected override void ConfigureButtons()
    {
        Button("First Upgrade", firstUpgradeRegion, Game.SelectFirstUpgrade);
        Button("Second Upgrade", secondUpgradeRegion, Game.SelectSecondUpgrade);
    }
}