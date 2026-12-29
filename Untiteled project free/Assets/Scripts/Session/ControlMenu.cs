using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class SessionMenu
{
    Binding? listening;
    TMP_Text keyMessage;
    void SettingsBack()
    {
        if(finalNight) FinalSettings();
        else Show(options);
    }

    void Controls()
    {
        listening=null;
        var root=Page("CONTROLS",660,694);
        Line("Select an action to assign a different key.",199,true);
        for(int i=0;i<9;i++)
        {
            var action=(Binding)i;
            ButtonAt(root,action.ToString().ToUpperInvariant()+"     /     "+GameInput.Name(action),
                i%2==0?-149:149,139-55*(i/2),284,()=>Listen(action));
        }
        ButtonAt(root,"RESET KEYS",149,-81,284,()=>{GameInput.Reset();hud.UpdateBinding();Controls();});
        Paragraph("Esc pauses. Tab or the right bumper selects a button.\nUse arrows or the stick to move, Enter or Submit to select.\nDream signs use left, back and right.",-163,false,87);
        ButtonAt(root,"BACK",0,-253,346,SettingsBack);
    }

    void Listen(Binding action)
    {
        listening=action;
        Page("ASSIGN KEY",460,658);
        Line(action.ToString().ToUpperInvariant()+"    /    "+GameInput.Name(action),99,true);
        Paragraph("Press a letter, digit, arrow, Shift, Ctrl, Alt or Space.\nBoth Ctrl keys count as one. Esc cancels.",29);
        keyMessage=Line("",-50,true);
        ButtonAt(modal.transform,"CANCEL",0,-150,282,Controls);
    }

    bool HandleSettingsInput()
    {
        if(listening.HasValue)
        {
            if(GameInput.PausePressed) { Controls();return true; }
            if(GameInput.Capture(listening.Value,out string reason))
            {
                hud.UpdateBinding();
                Controls();
            }
            else if(reason!="") keyMessage.text=reason;
            return true;
        }
        if(!Run.Paused) return false;
        // First selection also works after a dynamic page has replaced its buttons.
        if((Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.JoystickButton5)) && EventSystem.current)
        {
            var buttons=overlay.GetComponentsInChildren<Button>(false);
            if(buttons.Length>0)
            {
                int i=System.Array.FindIndex(buttons,b=>b.gameObject==EventSystem.current.currentSelectedGameObject);
                buttons[(i+1)%buttons.Length].Select();
            }
        }
        return CheckDisplayPreview();
    }
}
