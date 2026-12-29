using System;
using UnityEngine;

// The action order and preference keys remain stable across versions.
public enum Binding { Forward, Back, Left, Right, Jump, Sprint, Crouch, Use, Pockets }

public static class GameInput
{
    const string Prefix="Untitled.Input.";
    static readonly KeyCode[] Defaults={KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.Space,
        KeyCode.LeftShift,KeyCode.LeftControl,KeyCode.E,KeyCode.I};
    static readonly KeyCode[] Keys=(KeyCode[])Defaults.Clone();
    static readonly KeyCode[] Choices=Array.FindAll((KeyCode[])Enum.GetValues(typeof(KeyCode)),Allowed);
    static bool Allowed(KeyCode key) => (key>=KeyCode.A && key<=KeyCode.Z) ||
        (key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9) ||
        key==KeyCode.UpArrow || key==KeyCode.DownArrow || key==KeyCode.LeftArrow || key==KeyCode.RightArrow ||
        key==KeyCode.Space || key==KeyCode.LeftControl || key==KeyCode.LeftShift || key==KeyCode.RightShift ||
        key==KeyCode.LeftAlt || key==KeyCode.RightAlt;

    public static void Load()
    {
        for(int i=0;i<Keys.Length;i++)
        {
            var key=(KeyCode)PlayerPrefs.GetInt(Prefix+(Binding)i,(int)Defaults[i]);
            if(!Allowed(key) || Array.IndexOf(Keys,key,0,i)>=0)
            {
                Array.Copy(Defaults,Keys,Keys.Length);
                return;
            }
            Keys[i]=key;
        }
    }

    static void Save()
    {
        for(int i=0;i<Keys.Length;i++) PlayerPrefs.SetInt(Prefix+(Binding)i,(int)Keys[i]);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        Array.Copy(Defaults,Keys,Keys.Length);
        Save();
    }

    public static bool Capture(Binding action,out string message)
    {
        message="";
        foreach(var key in Choices)
        {
            if(!Input.GetKeyDown(key) && !(key==KeyCode.LeftControl && Input.GetKeyDown(KeyCode.RightControl))) continue;
            int conflict=Array.IndexOf(Keys,key);
            if(conflict>=0 && conflict!=(int)action)
            {
                message="Already used by "+(Binding)conflict+". Choose another key.";
                return false;
            }
            Keys[(int)action]=key;
            Save();
            return true;
        }
        return false;
    }

    static KeyCode Key(Binding action)=>Keys[(int)action];
    public static string Name(Binding action)
    {
        var key=Key(action);
        if(key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9) return ((int)key-(int)KeyCode.Alpha0).ToString();
        return key switch {
            KeyCode.LeftControl=>"CTRL", KeyCode.LeftShift=>"L SHIFT", KeyCode.RightShift=>"R SHIFT",
            KeyCode.LeftAlt=>"L ALT", KeyCode.RightAlt=>"R ALT", KeyCode.UpArrow=>"UP", KeyCode.DownArrow=>"DOWN",
            KeyCode.LeftArrow=>"LEFT", KeyCode.RightArrow=>"RIGHT", _=>key.ToString().ToUpperInvariant()
        };
    }

    public static string UseName=>Name(Binding.Use);
    public static string BagName=>Name(Binding.Pockets);
    public static string CrouchName=>Name(Binding.Crouch);
    public static Binding Sign(int index)=>index==0?Binding.Left:index==1?Binding.Back:Binding.Right;
    public static string Signs=>Name(Binding.Left)+", "+Name(Binding.Back)+", "+Name(Binding.Right);
    public static string Caption(string label)
    {
        if(label.EndsWith(" /   E",StringComparison.Ordinal)) return label.Substring(0,label.Length-1)+UseName;
        if(label.EndsWith("E OR ESC",StringComparison.Ordinal)) return label.Substring(0,label.Length-8)+UseName+" OR ESC";
        if(label.EndsWith("I OR ESC",StringComparison.Ordinal)) return label.Substring(0,label.Length-8)+BagName+" OR ESC";
        return label;
    }
    public static bool Pressed(Binding action)=>Input.GetKeyDown(Key(action)) ||
        (Key(action)==KeyCode.LeftControl && Input.GetKeyDown(KeyCode.RightControl));
    static bool Held(Binding action)=>Input.GetKey(Key(action)) ||
        (Key(action)==KeyCode.LeftControl && Input.GetKey(KeyCode.RightControl));
    public static bool BagPressed => Pressed(Binding.Pockets);
    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static bool DeveloperPressed => Input.GetKeyDown(KeyCode.F1);
#endif
    public static bool Blocked => Time.timeScale == 0 ||
        (GameSession.Current && GameSession.Current.InputBlocked);

    public static Vector2 Move => new Vector2(Axis(Binding.Right,Binding.Left),
        Axis(Binding.Forward,Binding.Back)).normalized;
    public static bool Sprint => Held(Binding.Sprint);
    public static bool Crouch => Held(Binding.Crouch);
    public static bool JumpPressed => Pressed(Binding.Jump);
    public static bool UsePressed => Pressed(Binding.Use);
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));

    static int Axis(Binding positive,Binding negative)=>(Held(positive)?1:0)-(Held(negative)?1:0);
}
