using UnityEngine;

public partial class LastStandGame
{
    readonly Color paper = new Color(.9f,.94f,.93f);
    readonly Color signal = new Color(.98f,.61f,.27f);
    GUIStyle type, action;
    float width, height;
    bool full;

    void ReadSettings()
    {
        master = Mathf.Clamp01(PlayerPrefs.GetFloat("LS.Master",.8f));
        effects = Mathf.Clamp01(PlayerPrefs.GetFloat("LS.Effects",.85f));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LS.Music",1f));
        sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("LS.Look",1),.2f,3);
        full = PlayerPrefs.GetInt("LS.Full",Screen.fullScreen?1:0) != 0;
        ApplyDisplayMode();
        ApplyVolume();
    }

    void SaveSettings()
    {
        PlayerPrefs.SetFloat("LS.Master",master);
        PlayerPrefs.SetFloat("LS.Effects",effects);
        PlayerPrefs.SetFloat("LS.Music",musicVolume);
        PlayerPrefs.SetFloat("LS.Look",sensitivity);
        PlayerPrefs.SetInt("LS.Full",full?1:0);
        PlayerPrefs.Save();
    }

    public void OpenExit() { exitReturn = page; Show(Page.Exit); }
    public void OpenSettings() { settingsReturn = page; Show(Page.Settings); }

    void ToggleFullscreen()
    {
        full = !full;
        ApplyDisplayMode();
        SaveSettings();
    }

    void ApplyDisplayMode()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        Screen.SetResolution(1920, 1080, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#else
        if (Screen.fullScreen != full) Screen.fullScreen = full;
#endif
    }

    void Panel(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Label(Rect rect,string value,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        type.fontSize = size;
        type.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        type.alignment = align;
        type.normal.textColor = color;
        GUI.Label(rect,value,type);
    }

    bool Button(float x,float y,string text,float buttonWidth=310)
    {
        Rect r = new Rect(x,y,buttonWidth,40);
        bool hover = r.Contains(Event.current.mousePosition);
        Panel(r,hover?new Color(.24f,.31f,.32f):new Color(.11f,.16f,.18f));
        Panel(new Rect(x,y,3,40),hover?signal:new Color(.32f,.43f,.45f));
        Label(new Rect(x+14,y,buttonWidth-28,40),text,17,paper);
        return GUI.Button(r,GUIContent.none,action);
    }

    bool PlainButton(Rect rect,string text)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Panel(rect,hover?new Color(.24f,.31f,.32f):new Color(.11f,.16f,.18f));
        Label(rect,text,17,paper,false,TextAnchor.MiddleCenter);
        return GUI.Button(rect,GUIContent.none,action);
    }

    void OnGUI()
    {
        if (!eye || IsScreenshotMode) return;
        type ??= new GUIStyle(GUI.skin.label);
        action ??= new GUIStyle(GUIStyle.none);
        float scale = Mathf.Min(Screen.width/1024f,Screen.height/640f);
        if (scale<=0) return;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        width = Screen.width/scale;
        height = Screen.height/scale;
        if (page == Page.Play) Hud();
        else Menu();
        GUI.matrix = old;
    }

    void Menu()
    {
        if (HasPngMenu || (page != Page.Settings && page != Page.Exit)) return;
        if (page == Page.Exit)
        {
            float left = width / 2 - 120, top = height / 2 - 52;
            Panel(new Rect(left,top,240,104),new Color(.022f,.04f,.054f,.97f));
            Label(new Rect(left+12,top+10,216,30),"Quit the game?",22,paper,true,TextAnchor.MiddleCenter);
            if (PlainButton(new Rect(left+20,top+58,94,32),"Yes")) ConfirmExit();
            else if (PlainButton(new Rect(left+126,top+58,94,32),"No")) CancelExit();
            return;
        }
        Rect panel = new Rect(width/2-183,height/2-200,366,400);
        float x = panel.x + 28, y = panel.y + 24;
        Panel(panel,new Color(.022f,.04f,.054f,.97f));
        Label(new Rect(x,y,310,44),"Settings",36,paper,true);
        SettingsPanel(x,y+60);
    }

    float Slider(float x,float y,string label,float value,float min,float max,string display)
    {
        Label(new Rect(x,y,310,24),label,16,paper);
        Label(new Rect(x,y,310,24),display,16,signal,false,TextAnchor.MiddleRight);
        return GUI.HorizontalSlider(new Rect(x,y+28,310,17),value,min,max);
    }

    void SettingsPanel(float x,float y)
    {
        float m = Slider(x,y,"Master volume",master,0,1,$"{master:P0}");
        float s = Slider(x,y+50,"Sound effects",effects,0,1,$"{effects:P0}");
        float bgm = Slider(x,y+100,"Music volume",musicVolume,0,1,$"{musicVolume:P0}");
        float look = Slider(x,y+150,"Mouse sensitivity",sensitivity,.2f,3,$"{sensitivity:F2}x");
        if (m!=master || s!=effects || bgm!=musicVolume || look!=sensitivity)
        {
            master=m; effects=s; musicVolume=bgm; sensitivity=look;
            ApplyVolume(); SaveSettings();
        }
        if (Button(x,y+205,"Fullscreen   /   "+(full?"On":"Off"))) ToggleFullscreen();
        if (Button(x,y+252,"Back")) Show(settingsReturn);
    }

    static string Clock(float seconds) => $"{(int)seconds/60:00}:{(int)seconds%60:00}";

    void Hud()
    {
        float cx = width/2, cy = height/2;
        Color cyan = new Color(.4f,.93f,.95f);
        if (elapsed-lastDamage<.22f) Panel(new Rect(0,0,width,height),new Color(.8f,.04f,.02f,.18f));
        Label(new Rect(cx-150,24,300,32),$"ROUND {round} / 5",21,paper,true,TextAnchor.MiddleCenter);
        int seconds = Mathf.CeilToInt(Mathf.Max(0,RoundDuration-elapsed+roundStart));
        string remaining = round == 5 ? "Defeat the boss" : finalSniper || seconds == 0 ? "Clear the street" : $"Survive for: {seconds}s";
        Label(new Rect(26,24,300,32),remaining,21,paper,true);
        Label(new Rect(width-180,24,150,32),Clock(elapsed),21,paper,true,TextAnchor.MiddleRight);
        Panel(new Rect(cx-2,cy-2,4,4),elapsed<=guardUntil?cyan:paper);
        if (elapsed<noticeUntil)
            Label(new Rect(cx-240,cy+48,480,40),notice,20,cyan,true,TextAnchor.MiddleCenter);
        if (godMode) Label(new Rect(26,height-100,204,25),"GOD MODE",15,cyan,true);
        string kitStatus = SelectedUpgrade == Upgrade.None ? KitName : KitName + " / " +
            (SelectedUpgrade == Upgrade.EliteSlayer ? "Elite Slayer" : SelectedUpgrade.ToString());
        Label(new Rect(cx-270,height-42,540,26),kitStatus,15,paper,true,TextAnchor.MiddleCenter);
        if (HasLightningPower)
            Label(new Rect(cx-300,height-78,600,30),"LIGHTNING AWAKENED    /    LEFT CLICK TO STRIKE",18,cyan,true,TextAnchor.MiddleCenter);
        else if (SelectedKit == Kit.ParryGod)
        {
            string mode = ActiveDeflectionMode == DeflectionMode.AutoReturn ? "AUTO-RETURN" : "CROSSHAIR AIM";
            Label(new Rect(cx-270,height-78,540,30),$"{mode}    /    {deflectionToggleKey} TO SWITCH",18,cyan,true,TextAnchor.MiddleCenter);
        }
        if (!HasLightningPower && SelectedKit == Kit.Brawler)
        {
            float remainingBreak = Mathf.Max(0,brawlerGuardBreakReadyAt-elapsed);
            string state = remainingBreak > 0 ? $"GUARD BREAK: {remainingBreak:F1}s" : "GUARD BREAK READY";
            Label(new Rect(cx-270,height-78,540,30),state,18,cyan,true,TextAnchor.MiddleCenter);
        }
        if (!HasLightningPower && round<=3 && elapsed-roundStart<9)
        {
            string help = SelectedKit switch
            {
                Kit.Brawler => "LMB breaks guard, then strikes. Hold RMB to block sniper bullets.",
                Kit.ParryGod => $"RMB parries. Crosshair Aim targets ground enemies. {deflectionToggleKey} switches modes.",
                _ => HasLeap ? "Space leaps over ground attacks. RMB parries; LMB counters." :
                    "RMB parries on impact. LMB counters after breaking a sword guard."
            };
            Label(new Rect(cx-390,height-135,780,42),help,17,paper,true,TextAnchor.MiddleCenter);
        }
        foreach (var f in fighters)
        {
            if (!f.boss) continue;
            float w=width*.5f;
            string flow = FlowActive
                ? $"FLOW STATE    2× DAMAGE    {Mathf.CeilToInt(flowUntil - elapsed)}s"
                : $"FLOW    {flowParries}/{sniperParriesForFlow} SNIPER PARRIES";
            if (HasFlow && !HasLightningPower)
                Label(new Rect(cx-w/2,height-78,w,30),flow,16,FlowActive ? cyan : paper,true,TextAnchor.MiddleCenter);
            Label(new Rect(cx-w/2,68,w,32),"THE WARDEN",21,paper,true,TextAnchor.MiddleCenter);
            Panel(new Rect(cx-w/2-2,104,w+4,15),brass.color);
            Panel(new Rect(cx-w/2,106,w,11),new Color(.13f,.06f,.06f));
            Panel(new Rect(cx-w/2,106,w*f.hp/f.maxHp,11),new Color(.7f,.16f,.12f));
        }
    }
}