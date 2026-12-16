using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

internal static class Activity {
    [StructLayout(LayoutKind.Sequential)] struct LastInput {
        public uint Size, Tick;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput input);
    static volatile bool locked;
    internal static bool Locked {get{return locked;}}
    public static void Session(object sender, SessionSwitchEventArgs e) {
        if(e.Reason==SessionSwitchReason.SessionLock) locked=true;
        if(e.Reason==SessionSwitchReason.SessionUnlock) locked=false;
    }
    internal static string Category(string name,uint idle,bool isLocked) {
        if(isLocked || idle>=120) return "sleep";
        if(idle>=30) return "rest";
        switch(name.ToLowerInvariant()) {
            case "phpstorm64": case "webstorm64": case "idea64": case "rider64":
            case "pycharm64": case "clion64": case "goland64": case "datagrip64":
            case "code": case "code - insiders": case "devenv": case "cursor":
            case "sublime_text": case "notepad++": case "windsurf": case "zed":
            case "arduino ide": case "antigravity": return "code";
            case "chrome": case "firefox": case "msedge": case "brave": case "opera":
            case "vivaldi": case "arc": case "zen": return "web";
            case "windowsterminal": case "powershell": case "pwsh": case "cmd":
            case "mintty": case "conhost": case "wezterm-gui": case "alacritty":
            case "wsl": return "shell";
            case "codex": case "claude": case "chatgpt": return "ai";
            case "teams": case "ms-teams": case "discord": case "slack":
            case "telegram": case "whatsapp": case "zoom": case "outlook": return "chat";
            case "spotify": case "vlc": case "music.ui": case "wmplayer": return "music";
            case "figma": case "photoshop": case "illustrator": case "mspaint": return "art";
            case "gitkraken": case "sourcetree": case "githubdesktop": return "git";
            case "logonui": case "lockapp": return "sleep";
            default: return "desk";
        }
    }
    internal static string Current() {
        var input=new LastInput{Size=(uint)Marshal.SizeOf(typeof(LastInput))};
        uint seconds=GetLastInputInfo(ref input)?unchecked((uint)Environment.TickCount-input.Tick)/1000:0;
        if(locked || seconds>=30) return Category("",seconds,locked);
        uint pid;
        if(GetWindowThreadProcessId(GetForegroundWindow(),out pid)==0 || pid==0) return "desk";
        try {
            using(var app=Process.GetProcessById((int)pid))
                return Category(app.ProcessName,seconds,locked);
        } catch {return "desk";}
    }
    internal static bool Test() {
        return Category("phpstorm64",0,false)=="code" && Category("Code",29,false)=="code"
            && Category("msedge",0,false)=="web" && Category("WindowsTerminal",0,false)=="shell"
            && Category("Code",30,false)=="rest" && Category("Code",120,false)=="sleep"
            && Category("discord",0,true)=="sleep" && Category("Claude",0,false)=="ai"
            && Category("Spotify",0,false)=="music" && Category("unknown",0,false)=="desk";
    }
}
