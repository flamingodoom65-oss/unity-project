using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public struct DisplayChoice
{
    const string Key="Untitled.Video.";
    public int Width, Height, Pace, Pixels, Scale;
    public bool Full;
    public static readonly int[] Rows={0,180,240,360,480};
    public static readonly string[] Rates={"SYSTEM","V-SYNC","30 FPS","60 FPS","120 FPS","UNCAPPED"};
    public static DisplayChoice Current => new DisplayChoice {
        Width=Screen.width,Height=Screen.height,Full=Screen.fullScreen,
        Scale=Mathf.Clamp(PlayerPrefs.GetInt(Key+"Scale",100),90,120),
        Pixels=Mathf.Clamp(PlayerPrefs.GetInt(Key+"Pixels",0),0,Rows.Length-1),
        Pace=Mathf.Clamp(PlayerPrefs.GetInt(Key+"Pace",0),0,Rates.Length-1)
    };

    // The engine remembers window dimensions. A pending preview across a crash
    // should restore the previously usable window on the next launch.
    public static void RestoreWindow()
    {
        if(PlayerPrefs.GetInt(Key+"Pending",0)!=1) return;
        Screen.SetResolution(PlayerPrefs.GetInt(Key+"W",1280),PlayerPrefs.GetInt(Key+"H",720),
            PlayerPrefs.GetInt(Key+"Full",0)==1);
        ClearPending();
    }

    static void ClearPending()
    {
        PlayerPrefs.SetInt(Key+"Pending",0);
        PlayerPrefs.Save();
    }

    public void RememberWindow()
    {
        PlayerPrefs.SetInt(Key+"W",Width);
        PlayerPrefs.SetInt(Key+"H",Height);
        PlayerPrefs.SetInt(Key+"Full",Full?1:0);
        PlayerPrefs.SetInt(Key+"Pending",1);
        PlayerPrefs.Save();
    }

    public void Save()
    {
        PlayerPrefs.SetInt(Key+"Scale",Scale);
        PlayerPrefs.SetInt(Key+"Pace",Pace);
        PlayerPrefs.SetInt(Key+"Pixels",Pixels);
        ClearPending();
    }

    public void Apply(int originalSync,int originalRate)
    {
        QualitySettings.vSyncCount=Pace==0?originalSync:Pace==1?1:0;
        Application.targetFrameRate=Pace switch {0=>originalRate,2=>30,3=>60,4=>120,_=>-1};
    }
}

public sealed partial class SessionMenu
{
    DisplayChoice proposed, previous;
    readonly List<Resolution> sizes=new List<Resolution>();
    float previewLeft;
    TMP_Text remaining;
    int secondsShown;

    void ScaleMenus()
    {
        var scaler=GetComponent<CanvasScaler>();
        if(!scaler) return;
        // Keep at least 700 vertical canvas units even on very wide monitors.
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        float size=100f/session.Video.Scale;
        scaler.referenceResolution=new Vector2(1360*size,840*size);
    }

    void DisplayOptions()
    {
        proposed=previous=DisplayChoice.Current;
        sizes.Clear();
        foreach(var resolution in Screen.resolutions)
        {
            if(resolution.width<800 || resolution.height<600) continue;
            if(!sizes.Exists(r=>r.width==resolution.width && r.height==resolution.height)) sizes.Add(resolution);
        }
        if(!sizes.Exists(r=>r.width==previous.Width && r.height==previous.Height))
            sizes.Add(new Resolution{width=previous.Width,height=previous.Height});
        sizes.Sort((a,b)=>a.width!=b.width?a.width.CompareTo(b.width):a.height.CompareTo(b.height));
        EditDisplay();
    }

    void EditDisplay()
    {
        var root=Page("DISPLAY",664,668);
        int pixels=DisplayChoice.Rows[proposed.Pixels];
        Row("Resolution",proposed.Width+" x "+proposed.Height,182,n=>{
            int current=sizes.FindIndex(r=>r.width==proposed.Width && r.height==proposed.Height);
            var next=sizes[(current+n+sizes.Count)%sizes.Count];
            proposed.Width=next.width;
            proposed.Height=next.height;
        });
        Row("Window",proposed.Full?"FULLSCREEN":"WINDOWED",125,n=>proposed.Full=!proposed.Full);
        Row("Frame rate",DisplayChoice.Rates[proposed.Pace],68,n=>
            proposed.Pace=(proposed.Pace+n+DisplayChoice.Rates.Length)%DisplayChoice.Rates.Length);
        Row("World detail",pixels==0?"DEFAULT":pixels+" LINES",11,n=>
            proposed.Pixels=(proposed.Pixels+n+DisplayChoice.Rows.Length)%DisplayChoice.Rows.Length);
        Row("Interface",proposed.Scale+"%",-46,n=>proposed.Scale=Mathf.Clamp(proposed.Scale+10*n,90,120));
        Paragraph("Lower world detail for slower machines.\nChanges revert in 15 seconds unless you keep them.",-137);
        ButtonAt(root,"BACK",-136,-240,252,SettingsBack);
        ButtonAt(root,"TRY SETTINGS",136,-240,252,TestDisplay);

        void Row(string name,string value,int y,Action<int> change)
        {
            Line(name+"    /    "+value,y,true);
            StepAt(root,"-",-251,y,50,()=>{change(-1);EditDisplay();});
            StepAt(root,"+",251,y,50,()=>{change(1);EditDisplay();});
        }
    }

    void TestDisplay()
    {
        previous.RememberWindow();
        session.ApplyVideo(proposed);
        ScaleMenus();
        if(previous.Width!=proposed.Width || previous.Height!=proposed.Height || previous.Full!=proposed.Full)
            Screen.SetResolution(proposed.Width,proposed.Height,proposed.Full);
        var root=Page("KEEP DISPLAY",442,604);
        Line("Keep these settings?",89,true);
        remaining=Line("",26);
        previewLeft=15;
        secondsShown=-1;
        DisplayCountdown();
        ButtonAt(root,"REVERT",-124,-126,224,()=>FinishDisplay(false));
        ButtonAt(root,"KEEP",124,-126,224,()=>FinishDisplay(true));
    }

    void DisplayCountdown()
    {
        int seconds=(int)Math.Ceiling(previewLeft);
        if(seconds==secondsShown) return;
        secondsShown=seconds;
        remaining.text=$"{Screen.width} x {Screen.height}    /    Reverting in {seconds}s";
    }

    bool CheckDisplayPreview()
    {
        if(previewLeft<=0) return false;
        previewLeft-=Time.unscaledDeltaTime;
        if(previewLeft<=0 || GameInput.PausePressed) FinishDisplay(false);
        else DisplayCountdown();
        return true;
    }

    void FinishDisplay(bool keep)
    {
        previewLeft=0;
        if(!keep)
        {
            DisplayChoice.RestoreWindow();
            session.ApplyVideo(previous);
            ScaleMenus();
        }
        else proposed.Save();
        SettingsBack();
    }
}
