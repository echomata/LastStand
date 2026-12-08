using UnityEngine;

[DisallowMultipleComponent]
public sealed class UpgradeSelectionController : PngMenuScreen
{
    [Header("Optional upgrade PNG for each kit")]
    [SerializeField] Texture2D brawlerArtwork, balancedArtwork, parryGodArtwork;
    [Header("Card regions (0–1, measured from PNG top-left)")]
    [SerializeField] Rect firstUpgradeRegion = new Rect(.13f, .25f, .33f, .55f);
    [SerializeField] Rect secondUpgradeRegion = new Rect(.54f, .25f, .33f, .55f);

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