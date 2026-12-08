using UnityEngine;

[DisallowMultipleComponent]
public sealed class KitSelectionController : PngMenuScreen
{
    [Header("Card regions (0–1, measured from PNG top-left)")]
    [SerializeField] Rect brawlerRegion = new Rect(0.07187500f, 0.30648148f, 0.24479167f, 0.56203704f);
    [SerializeField] Rect balancedRegion = new Rect(0.37760417f, 0.30648148f, 0.24479167f, 0.56203704f);
    [SerializeField] Rect parryGodRegion = new Rect(0.68281250f, 0.30648148f, 0.24479167f, 0.56203704f);

    protected override void ConfigureButtons()
    {
        Button("Brawler", brawlerRegion, Game.SelectBrawler);
        Button("Balanced", balancedRegion, Game.SelectBalanced);
        Button("Parry God", parryGodRegion, Game.SelectParryGod);
    }
}