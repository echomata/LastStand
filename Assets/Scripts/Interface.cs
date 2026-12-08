using UnityEngine;

public partial class LastStandGame
{
    readonly Color paper = new Color(.9f,.94f,.93f);
    readonly Color signal = new Color(.98f,.61f,.27f);
    GUIStyle type, action;
    float width, height;
    bool full;
    int quality;

    void ReadSettings()
    {
        master = Mathf.Clamp01(PlayerPrefs.GetFloat("LS.Master",.8f));
        effects = Mathf.Clamp01(PlayerPrefs.GetFloat("LS.Effects",.85f));
        sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("LS.Look",1),.2f,3);
        quality = Mathf.Clamp(PlayerPrefs.GetInt("LS.Quality",QualitySettings.GetQualityLevel()),0,QualitySettings.names.Length-1);
        full = PlayerPrefs.GetInt("LS.Full",Screen.fullScreen?1:0) != 0;
        QualitySettings.SetQualityLevel(quality);
        if (Screen.fullScreen!=full) Screen.fullScreen = full;
        ApplyVolume();
    }

    void SaveSettings()
    {
        PlayerPrefs.SetFloat("LS.Master",master);
        PlayerPrefs.SetFloat("LS.Effects",effects);
        PlayerPrefs.SetFloat("LS.Look",sensitivity);
        PlayerPrefs.SetInt("LS.Quality",quality);
        PlayerPrefs.SetInt("LS.Full",full?1:0);
        PlayerPrefs.Save();
    }

    public void OpenExit() { exitReturn = page; Show(Page.Exit); }
    public void OpenSettings() { settingsReturn = page; Show(Page.Settings); }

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

    bool Button(float x,float y,string text)
    {
        Rect r = new Rect(x,y,310,40);
        bool hover = r.Contains(Event.current.mousePosition);
        Panel(r,hover?new Color(.24f,.31f,.32f):new Color(.11f,.16f,.18f));
        Panel(new Rect(x,y,3,40),hover?signal:new Color(.32f,.43f,.45f));
        Label(new Rect(x+14,y,290,40),text,17,paper);
        return GUI.Button(r,GUIContent.none,action);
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
        if (HasPngMenu) return;
        if (page == Page.KitSelection || page == Page.UpgradeSelection)
        {
            SelectionMenu();
            return;
        }
        Texture2D art = page switch { Page.Main=>mainMenu, Page.Pause=>pauseMenu, Page.Exit=>exitConfirmation,
            Page.Victory=>victory, Page.Defeat=>defeat, _=>null };
        if (art) GUI.DrawTexture(new Rect(0,0,width,height),art,ScaleMode.ScaleToFit);
        float x = 54, y = height/2-200;
        Panel(new Rect(28,y-18,367,448),new Color(.022f,.04f,.054f,.94f));
        Label(new Rect(x,y,320,26),"MERCER STREET   /   NIGHT SHIFT",14,signal,true);
        string title = page switch { Page.Main=>"LAST STAND", Page.Pause=>"Paused", Page.Settings=>"Settings",
            Page.Exit=>"Leave the street?", Page.Victory=>"Street secured", _=>"You fell" };
        Label(new Rect(x,y+24,332,64),title,page==Page.Main?48:36,paper,true);
        float top = y+104;
        if (page == Page.Settings) { SettingsPanel(x,top); return; }
        if (page == Page.Main || page == Page.Pause)
        {
            Label(new Rect(x,top,324,72),page == Page.Main ?
                "WASD   Move       Mouse   Look\nChoose your kit before round one.\nEach kit has its own combat rules." : KitControls,16,paper);
            top += 94;
            if (Button(x,top,page==Page.Main?"Enter the street":"Resume"))
            { if (page==Page.Main) Begin(); else Show(Page.Play); }
            if (Button(x,top+47,"Settings")) OpenSettings();
            if (Button(x,top+94,"Exit game")) OpenExit();
        }
        else if (page == Page.Exit)
        {
            Label(new Rect(x,top,320,60),"Quit Last Stand and close the game?",17,paper);
            if (Button(x,top+65,"Keep playing")) Show(exitReturn);
            if (Button(x,top+112,"Settings")) OpenSettings();
            if (Button(x,top+159,"Confirm exit"))
                ConfirmExit();
        }
        else
        {
            Label(new Rect(x,top,320,65),$"Round {round} of 5    /    {Clock(elapsed)}\n{deflections} shots returned",18,paper);
            if (Button(x,top+78,"Play again")) Begin();
            if (Button(x,top+125,"Main menu")) ReturnToMainMenu();
            if (Button(x,top+172,"Exit game")) OpenExit();
        }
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
        float look = Slider(x,y+100,"Mouse sensitivity",sensitivity,.2f,3,$"{sensitivity:F2}x");
        if (m!=master || s!=effects || look!=sensitivity)
        {
            master=m; effects=s; sensitivity=look;
            ApplyVolume(); SaveSettings();
        }
        if (Button(x,y+155,"Quality   /   "+QualitySettings.names[quality]))
        {
            quality = (quality+1)%QualitySettings.names.Length;
            QualitySettings.SetQualityLevel(quality); SaveSettings();
        }
        if (Button(x,y+202,"Fullscreen   /   "+(full?"On":"Off")))
        {
            full = !full; Screen.fullScreen = full; SaveSettings();
        }
        if (Button(x,y+249,"Back")) Show(settingsReturn);
    }

    static string Clock(float seconds) => $"{(int)seconds/60:00}:{(int)seconds%60:00}";

    void Hud()
    {
        float cx = width/2, cy = height/2;
        Color cyan = new Color(.4f,.93f,.95f);
        if (elapsed-lastDamage<.22f) Panel(new Rect(0,0,width,height),new Color(.8f,.04f,.02f,.18f));
        Panel(new Rect(24,20,270,70),new Color(.02f,.04f,.06f,.86f));
        Label(new Rect(38,24,255,27),$"ROUND  {round} / 5     {titles[round-1].ToUpperInvariant()}",16,signal,true);
        string remaining = finalSniper ? "Clear the street" : "Hold the line   "+Clock(Mathf.Ceil(Mathf.Max(0,RoundDuration-elapsed+roundStart)));
        Label(new Rect(38,54,250,23),remaining,16,paper);
        Label(new Rect(width-180,24,150,32),Clock(elapsed),21,paper,true,TextAnchor.MiddleRight);
        Panel(new Rect(cx-2,cy-2,4,4),elapsed<=guardUntil?cyan:paper);
        if (elapsed<noticeUntil)
            Label(new Rect(cx-240,cy+48,480,40),notice,20,cyan,true,TextAnchor.MiddleCenter);
        if (godMode) Label(new Rect(26,height-100,204,25),"GOD MODE",15,cyan,true);
        string kitStatus = SelectedUpgrade == Upgrade.None ? KitName : KitName + " / " +
            (SelectedUpgrade == Upgrade.EliteSlayer ? "Elite Slayer" : SelectedUpgrade.ToString());
        Label(new Rect(width-350,height-42,325,26),kitStatus,15,paper,true,TextAnchor.MiddleRight);
        if (SelectedKit == Kit.ParryGod)
        {
            string mode = ActiveDeflectionMode == DeflectionMode.AutoReturn ? "AUTO-RETURN" : "CROSSHAIR AIM";
            Label(new Rect(cx-270,96,540,30),$"{mode}    /    {deflectionToggleKey} TO SWITCH",18,cyan,true,TextAnchor.MiddleCenter);
        }
        if (round<=3 && elapsed-roundStart<9)
        {
            string help = SelectedKit switch
            {
                Kit.Brawler => "LMB cleaves enemies. Hold RMB to block sniper bullets.",
                Kit.ParryGod => $"RMB parries. Crosshair Aim targets ground enemies. {deflectionToggleKey} switches modes.",
                _ => HasLeap ? "Space jumps over low sweeps. RMB parries; LMB counters." :
                    "RMB parries on impact. LMB counters after breaking a sword guard."
            };
            Label(new Rect(cx-390,height-131,780,42),help,17,paper,true,TextAnchor.MiddleCenter);
        }
        foreach (var f in fighters)
        {
            if (!f.boss) continue;
            float w=width*.5f;
            string flow = FlowActive
                ? $"FLOW STATE    2× DAMAGE    {Mathf.CeilToInt(flowUntil - elapsed)}s"
                : $"FLOW    {flowParries}/{sniperParriesForFlow} SNIPER PARRIES";
            if (HasFlow)
                Label(new Rect(cx-w/2,height-114,w,26),flow,16,FlowActive ? cyan : paper,true,TextAnchor.MiddleCenter);
            Label(new Rect(cx-w/2,height-88,w,32),"THE WARDEN",21,paper,true,TextAnchor.MiddleCenter);
            Panel(new Rect(cx-w/2-2,height-52,w+4,15),brass.color);
            Panel(new Rect(cx-w/2,height-50,w,11),new Color(.13f,.06f,.06f));
            Panel(new Rect(cx-w/2,height-50,w*f.hp/f.maxHp,11),new Color(.7f,.16f,.12f));
        }
    }
}