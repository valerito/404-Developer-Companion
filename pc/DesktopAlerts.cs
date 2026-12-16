using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

// Permission cards in desktop apps are independent of CLI PermissionRequest.
// This observer has no reference to the permission pipe or the button handler.
internal sealed class DesktopAlerts {
    internal const int Codex=1, Claude=2;
    readonly string pref;
    volatile int selected;
    volatile bool scanning;
    readonly Stopwatch clock=Stopwatch.StartNew();
    long codexSeen=-20000,claudeSeen=-20000;
    volatile string summary="Esperando USB";
    volatile int windows;
    delegate bool Callback(IntPtr window,IntPtr parameter);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr parameter);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    static string Normalize(string s){
        if(String.IsNullOrEmpty(s) || s.Length>140)return "";
        var text=new StringBuilder();
        bool space=false;
        foreach(char ch in s.Normalize(NormalizationForm.FormD)){
            if(CharUnicodeInfo.GetUnicodeCategory(ch)==UnicodeCategory.NonSpacingMark)continue;
            if(Char.IsLetterOrDigit(ch)){
                if(space && text.Length!=0)text.Append(' ');
                text.Append(Char.ToLowerInvariant(ch));space=false;
            }else space=true;
        }
        return text.ToString();
    }
    static bool IsLabel(string name,string label){
        if(name==label)return true;
        if(!name.StartsWith(label,StringComparison.Ordinal))return false;
        string suffix=name.Substring(label.Length).TrimStart();
        return suffix=="esc" || suffix=="escape" || suffix=="enter" || suffix=="intro" ||
            suffix=="ctrl" || suffix=="ctrl enter" || suffix=="ctrl intro" || suffix=="return" ||
            suffix=="control enter" || suffix=="cmd enter" || suffix=="command enter";
    }
    internal static bool Matches(IEnumerable<string> names){
        bool no=false,session=false,always=false,allow=false;
        foreach(string value in names){
            string s=Normalize(value);
            no |= IsLabel(s,"rechazar") || IsLabel(s,"denegar") || IsLabel(s,"deny") || IsLabel(s,"reject") || IsLabel(s,"decline");
            session |= IsLabel(s,"permitir en esta sesion") || IsLabel(s,"permitir esta sesion") ||
                IsLabel(s,"permitir esta conversacion") || IsLabel(s,"permitir en esta conversacion") ||
                IsLabel(s,"allow this session") || IsLabel(s,"allow for this session") ||
                IsLabel(s,"allow in this session") || IsLabel(s,"allow this conversation") ||
                IsLabel(s,"allow for this conversation") || IsLabel(s,"allow in this conversation") ||
                IsLabel(s,"allow this chat") || IsLabel(s,"allow for this chat");
            always |= IsLabel(s,"permitir siempre") || IsLabel(s,"always allow");
            allow |= IsLabel(s,"permitir") || IsLabel(s,"allow");
            if(no && (session || (always && allow)))return true;
        }
        return false;
    }
    internal static bool Test(){
        return CodexCard(new[]{"Denegar","Permitir una vez"}) &&
               CodexCard(new[]{"Reject","Approve"}) && !CodexCard(new[]{"Aprobar","Cancelar"}) &&
               Matches(new[]{"Rechazar Esc","Permitir en esta sesión Ctrl ↵"}) &&
               Matches(new[]{"RechazarEsc","Permitir en esta sesiónCtrl ↵"}) &&
               Matches(new[]{"Permitir siempre","Denegar","Permitir esta conversación"}) &&
               Matches(new[]{"Allow for this session Ctrl+Enter","Deny"}) &&
               Matches(new[]{"Reject Esc","Allow this conversation"}) &&
               !Matches(new[]{"Rechazar","Permitir"}) &&
               !Matches(new[]{"Permitir esta conversación"}) &&
               !Matches(new[]{"Rechazar","Permitir en esta sesión un cambio"}) &&
               !Matches(new[]{"Copiar","Enviar","Detener"});
    }
    internal static bool CodexCard(IEnumerable<string> names){
        bool no=false,yes=false;
        foreach(string value in names){
            string s=Normalize(value);
            no |= IsLabel(s,"denegar") || IsLabel(s,"rechazar") || IsLabel(s,"no permitir") ||
                IsLabel(s,"deny") || IsLabel(s,"reject") || IsLabel(s,"decline");
            yes |= IsLabel(s,"permitir") || IsLabel(s,"permitir una vez") || IsLabel(s,"permitir esta vez") ||
                IsLabel(s,"permitir solo esta vez") || IsLabel(s,"aprobar") || IsLabel(s,"aprobar una vez") ||
                IsLabel(s,"allow") || IsLabel(s,"allow once") || IsLabel(s,"allow this time") ||
                IsLabel(s,"approve") || IsLabel(s,"approve once");
        }
        return yes && no;
    }
    static IEnumerable<string> Labels(AutomationElementCollection buttons){
        foreach(AutomationElement button in buttons)yield return button.Cached.Name;
    }
    static bool ReadButtons(IntPtr handle,out int count){return Detect(handle,false,out count);}
    static bool Detect(IntPtr handle,bool codex,out int count){
        count=0;
        var root=AutomationElement.FromHandle(handle);
        if(root==null)return false;
        var request=new CacheRequest{AutomationElementMode=AutomationElementMode.None,TreeScope=TreeScope.Element};
        request.Add(AutomationElement.NameProperty);
        // Retrieve only button labels. Never inspect document text, edits, screenshots or URLs.
        using(request.Activate()){
            var buttons=root.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
            count=buttons.Count;
            return Matches(Labels(buttons)) || (codex && CodexCard(Labels(buttons)));
        }
    }
    static int Family(string name){
        if(name.Equals("Claude",StringComparison.OrdinalIgnoreCase))return Claude;
        if(name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase) ||
           name.Equals("Codex",StringComparison.OrdinalIgnoreCase))return Codex;
        return 0;
    }
    void Scan(int wanted){
        var handles=new List<IntPtr>();
        EnumWindows((h,arg)=>{if(IsWindowVisible(h))handles.Add(h);return true;},IntPtr.Zero);
        int visible=0,readable=0,pending=0;
        foreach(var handle in handles){
            if(wanted!=selected || Activity.Locked || !scanning)return;
            try{
                uint pid;
                if(GetWindowThreadProcessId(handle,out pid)==0 || pid==0)continue;
                int app;
                using(var p=Process.GetProcessById((int)pid))app=Family(p.ProcessName);
                if((wanted&app)==0 || (pending&app)!=0)continue;
                visible|=app;
                int count;
                bool alert=Detect(handle,app==Codex,out count);
                if(count>0)readable|=app;
                if(alert)pending|=app;
            }catch(Exception){ /* A process or accessibility provider may disappear mid-scan. */ }
        }
        if(selected!=wanted || Activity.Locked || !scanning)return;
        long stamp=clock.ElapsedMilliseconds;
        if((pending&Codex)!=0)Interlocked.Exchange(ref codexSeen,stamp);
        if((pending&Claude)!=0)Interlocked.Exchange(ref claudeSeen,stamp);
        windows=visible;
        // A one-shot local diagnostic only reports whether providers exposed buttons.
        string diagnostic=Path.Combine(Path.GetDirectoryName(pref),"desktop-check.txt");
        if(File.Exists(diagnostic) && File.ReadAllText(diagnostic)=="check")
            File.WriteAllText(diagnostic,"Windows="+visible+" Buttons="+readable);
        summary="ChatGPT/Codex "+Status(Codex,wanted,visible,readable,pending)+" · Claude "+Status(Claude,wanted,visible,readable,pending);
    }
    static string Status(int bit,int wanted,int visible,int readable,int pending){
        if((wanted&bit)==0)return "OFF";
        if((pending&bit)!=0)return "aviso";
        if((visible&bit)==0)return "sin ventana";
        return (readable&bit)!=0?"OK":"sin botones";
    }
    internal DesktopAlerts(string root){
        pref=Path.Combine(root,"desktop-alerts.txt");
        int value;
        if(File.Exists(pref) && int.TryParse(File.ReadAllText(pref),out value))selected=value&3;
    }
    internal int Selected {get{return selected;}}
    internal string Summary {get{return selected==0?"Desactivado":summary;}}
    internal void Set(int mask){
        File.WriteAllText(pref,(mask&3).ToString());
        selected=mask&3;
        windows=0;
        Interlocked.Exchange(ref codexSeen,-20000);
        Interlocked.Exchange(ref claudeSeen,-20000);
    }
    internal void Connected(bool active){scanning=active;}
    internal int Pending(){
        if(Activity.Locked || !scanning)return 0;
        long now=clock.ElapsedMilliseconds;
        return selected & windows & ((now-Interlocked.Read(ref codexSeen)<4600?Codex:0) |
            (now-Interlocked.Read(ref claudeSeen)<4600?Claude:0));
    }
    internal void Run(){
        // All UIA calls stay off the tray/serial thread.
        while(true){
            try{
                if(selected!=0 && scanning && !Activity.Locked)Scan(selected);
                else {windows=0;summary="En pausa";}
            }catch(Exception){summary="Accesibilidad no disponible";}
            Thread.Sleep(1500);
        }
    }
}
