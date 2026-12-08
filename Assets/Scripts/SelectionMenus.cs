using UnityEngine;

public partial class LastStandGame
{
    string KitName => SelectedKit == Kit.ParryGod ? "Parry God" : SelectedKit.ToString();

    bool SelectionCard(float x, float y, float cardWidth, string title, string description)
    {
        var area = new Rect(x, y, cardWidth, 340);
        bool hover = area.Contains(Event.current.mousePosition);
        Panel(area, hover ? new Color(.13f, .23f, .27f, .98f) : new Color(.04f, .09f, .13f, .98f));
        Panel(new Rect(x, y, cardWidth, 3), signal);
        Label(new Rect(x + 20, y + 22, cardWidth - 40, 48), title, 27, paper, true);
        type.wordWrap = true;
        Label(new Rect(x + 20, y + 83, cardWidth - 40, 192), description, 17, paper,
            false, TextAnchor.UpperLeft);
        type.wordWrap = false;
        Label(new Rect(x + 20, y + 290, cardWidth - 40, 30), "SELECT", 16, signal, true);
        return GUI.Button(area, GUIContent.none, action);
    }

    void SelectionMenu()
    {
        Panel(new Rect(0, 0, width, height), new Color(.01f, .025f, .04f, .94f));
        bool kitChoice = page == Page.KitSelection;
        string title = kitChoice ? "CHOOSE YOUR KIT" : KitName.ToUpperInvariant() + " / CHOOSE AN UPGRADE";
        float top = height / 2 - 200;
        Label(new Rect(0, top - 72, width, 48), title, 30, paper, true, TextAnchor.MiddleCenter);
        if (kitChoice)
        {
            float left = width / 2 - 440;
            if (SelectionCard(left, top, 280, "Brawler",
                "Cleave multiple enemies without breaking their guard.\n\nHold RMB to block bullets without reflecting them. Melee-heavy waves; snipers become hazards."))
                SelectBrawler();
            if (SelectionCard(left + 300, top, 280, "Balanced",
                "Parry bullets back to their snipers.\n\nParry sword attacks to break guard, then left-click to counter. Standard waves."))
                SelectBalanced();
            if (SelectionCard(left + 600, top, 280, "Parry God",
                "Fight through deflections. Sword attacks are disabled.\n\nPress R to switch between Auto-Return and Crosshair Aim. Extra snipers provide ammunition."))
                SelectParryGod();
            return;
        }

        string firstTitle, firstText, secondTitle, secondText;
        switch (SelectedKit)
        {
            case Kit.Brawler:
                firstTitle = "Lifesteal";
                firstText = $"Each landed sword hit restores {lifestealPerHit} vitality. Cleaving several enemies heals for each hit.";
                secondTitle = "Elite Slayer";
                secondText = $"Your sword deals {eliteSlayerBossDamage} damage per hit to the Warden.";
                break;
            case Kit.Balanced:
                firstTitle = "Leap";
                firstText = "Press Space to jump. Clear low sword sweeps and line up deflections in mid-air.";
                secondTitle = "Flow";
                secondText = $"During the boss fight, {sniperParriesForFlow} sniper deflections grant {flowDurationSeconds:0.#} seconds of double sword damage and a break from sniper fire.";
                break;
            default:
                firstTitle = "Ricochet";
                firstText = "Crosshair-aimed deflections bounce from their first target to up to two more nearby ground enemies.";
                secondTitle = "Multitasker";
                secondText = "Every sniper parry sends one bullet back to the sniper and a second toward your crosshair, in either mode.";
                break;
        }
        if (SelectionCard(width / 2 - 360, top, 340, firstTitle, firstText)) SelectFirstUpgrade();
        if (SelectionCard(width / 2 + 20, top, 340, secondTitle, secondText)) SelectSecondUpgrade();
    }
}