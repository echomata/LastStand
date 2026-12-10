using UnityEngine;

public partial class LastStandGame
{
    MainMenuController mainScreen;
    PauseController pauseScreen;
    VictoryScreenController victoryScreen;
    GameOverController loseScreen;
    ExitConfirmationController exitScreen;
    PlayerHealthHUD healthHud;
    KitSelectionController kitScreen;
    UpgradeSelectionController upgradeScreen;
    HowToPlayController helpScreen;

    void InitializeMenus()
    {
        mainScreen = GetMenu<MainMenuController>();
        pauseScreen = GetMenu<PauseController>();
        victoryScreen = GetMenu<VictoryScreenController>();
        loseScreen = GetMenu<GameOverController>();
        exitScreen = GetMenu<ExitConfirmationController>();
        GetMenu<UIHitboxDebugger>();
        healthHud = GetMenu<PlayerHealthHUD>();
        kitScreen = GetMenu<KitSelectionController>();
        upgradeScreen = GetMenu<UpgradeSelectionController>();
        helpScreen = GetMenu<HowToPlayController>();
    }

    T GetMenu<T>() where T : Component
    {
        return TryGetComponent<T>(out var component) ? component : gameObject.AddComponent<T>();
    }

    void UpdateMenuScreens()
    {
        helpScreen.SetVisible((page == Page.GeneralControls || page == Page.KitMechanics) && !IsScreenshotMode, page == Page.KitMechanics);
        mainScreen.SetVisible(page == Page.Main && !IsScreenshotMode, mainMenu);
        pauseScreen.SetVisible(page == Page.Pause && !IsScreenshotMode, pauseMenu);
        victoryScreen.SetVisible(page == Page.Victory && !IsScreenshotMode, victory);
        loseScreen.SetVisible(page == Page.Defeat && !IsScreenshotMode, defeat);
        exitScreen.SetVisible(page == Page.Exit && !IsScreenshotMode, exitConfirmation);
        kitScreen.SetVisible(page == Page.KitSelection && !IsScreenshotMode, null);
        upgradeScreen.SetVisible(page == Page.UpgradeSelection && !IsScreenshotMode, upgradeScreen.KitArtwork);
    }

    bool HasPngMenu => page switch
    {
        Page.Main => mainScreen && mainScreen.HasArtwork,
        Page.Pause => pauseScreen && pauseScreen.HasArtwork,
        Page.Victory => victoryScreen && victoryScreen.HasArtwork,
        Page.Defeat => loseScreen && loseScreen.HasArtwork,
        Page.Exit => exitScreen && exitScreen.HasArtwork,
        Page.KitSelection => kitScreen && kitScreen.HasArtwork,
        Page.UpgradeSelection => upgradeScreen && upgradeScreen.HasArtwork,
        Page.GeneralControls or Page.KitMechanics => helpScreen && helpScreen.HasArtwork,
        _ => false
    };

    public void PlayGame()
    {
        if (page == Page.Main || page == Page.Victory || page == Page.Defeat) Begin();
    }

    public void ResumeGame()
    {
        if (page == Page.Pause) Show(Page.Play);
    }

    public void ReturnToMainMenu()
    {
        if (page != Page.Victory && page != Page.Defeat && page != Page.Pause) return;
        ClearEnemies();
        ResetLightningPower();
        ResetPose();
        Show(Page.Main);
    }

    public void CancelExit()
    {
        if (page == Page.Exit) Show(exitReturn);
    }

    public void ConfirmExit()
    {
        if (page != Page.Exit) return;
        SaveSettings();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}