using UnityEngine;

public sealed partial class SessionMenu
{
    void Credits()
    {
        var root=Page("CREDITS",638,676);
        Line("UNTITLED PROJECT     /     "+Application.version,197,true);
        Paragraph("Project and design\nflamingodoom65-oss",120);
        Paragraph("Development assistance\nOpenAI Codex",44);
        Paragraph("Built with Unity and TextMesh Pro\nLiberation Sans by the Liberation Fonts contributors\nSIL Open Font License 1.1", -54,false,98);
        Line("Language    /    English",-142,true);
        ButtonAt(root,"DIAGNOSTICS",-136,-227,250,Diagnostics);
        ButtonAt(root,"BACK",136,-227,250,SettingsBack);
    }

    void Diagnostics()
    {
        var root=Page("DIAGNOSTICS",642,694);
        Line($"Build {Application.version}     /     Unity {Application.unityVersion}",191,true);
        Line($"{Run.Home.Mode}    /    Seed {Run.Seed}    /    Day {Day}    /    {Minutes(Run.Clock.SecondsToday)}",136);
        Line($"{Screen.width} x {Screen.height}    /    "+(Screen.fullScreen?"Fullscreen":"Windowed")+
            "    /    "+DisplayChoice.Rates[session.Video.Pace],89);
        Line(session.Frames.Summary,47,true);
        Paragraph("For a bug report, note the last action you took and\nwhich menu or floor you were on. Include the details above.",-9,false,65);
        Paragraph("Local saves and player log\n"+Application.persistentDataPath,-96,true,110);
        Line("Review logs for private details before sharing.",-181);
        ButtonAt(root,"BACK",0,-244,334,Credits);
    }
}
