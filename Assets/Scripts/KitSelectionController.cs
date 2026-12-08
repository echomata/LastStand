using UnityEngine;

[DisallowMultipleComponent]
public sealed class KitSelectionController : PngMenuScreen
{
    [Header("Card regions (0–1, measured from PNG top-left)")]
    [SerializeField] Rect brawlerRegion = new Rect(.06f, .25f, .27f, .55f);
    [SerializeField] Rect balancedRegion = new Rect(.365f, .25f, .27f, .55f);
    [SerializeField] Rect parryGodRegion = new Rect(.67f, .25f, .27f, .55f);

    protected override void ConfigureButtons()
    {
        Button("Brawler", brawlerRegion, Game.SelectBrawler);
        Button("Balanced", balancedRegion, Game.SelectBalanced);
        Button("Parry God", parryGodRegion, Game.SelectParryGod);
    }
}