using System;
using System.IO;
using System.IO.Ports;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Net;
using System.Linq;

partial class Companion : ApplicationContext {
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Null404");
    static readonly string Installed = Path.Combine(Root,"Null404.exe");
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
    [StructLayout(LayoutKind.Sequential)] struct Memory {
        public uint size, load;
        public ulong total, free, page, freePage, virtualSize, freeVirtual, extended;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memory m);
    ulong lastTotal, lastIdle;
    int Cpu() {
        ulong i,k,u;
        if(!GetSystemTimes(out i,out k,out u)) return 0;
        ulong dt=k+u-lastTotal, di=i-lastIdle;
        lastIdle=i; lastTotal=k+u;
        return dt>di ? (int)((dt-di)*100/dt) : 0;
    }
    static string EventState(string name) {
        switch(name) {
            case "UserPromptSubmit": return "thinking";
            case "PermissionRequest": return "approval";
            case "PreToolUse": return "working";
            case "PostToolUse": return "thinking";
            case "PostToolUseFailure": case "StopFailure": return "error";
            case "Stop": case "SessionEnd": return "done";
            default: return "";
        }
    }
    static int Number(object value, params string[] keys) {
        foreach(string key in keys) {
            var d=value as Dictionary<string,object>;
            if(d==null || !d.TryGetValue(key,out value)) return -1;
        }
        return value==null?-1:Convert.ToInt32(value);
    }
    static int[] Usage(object data) {
        return new[]{Number(data,"context_window","total_input_tokens"),
            Number(data,"context_window","total_output_tokens"),
            Number(data,"rate_limits","five_hour","used_percentage")};
    }
    static int[] ReadUsage() {
        string file=Path.Combine(Root,"usage.json");
        if(File.Exists(file) && (DateTime.UtcNow-File.GetLastWriteTimeUtc(file)).TotalMinutes<30) {
            try {var u=Json.Deserialize<int[]>(File.ReadAllText(file));if(u.Length==3)return u;} catch {}
        }
        return new[]{-1,-1,-1};
    }
    static void Hook(string agent) {
        if(agent!="codex" && agent!="claude") return;
        var data=Json.Deserialize<Dictionary<string,object>>(Console.In.ReadToEnd());
        string state=EventState((string)data["hook_event_name"]);
        if(state=="") return;
        string id=data.ContainsKey("session_id") ? Convert.ToString(data["session_id"]) : "default";
        using(var sha=SHA256.Create()) {
            string key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(id)),0,10);
            string file=Path.Combine(Root,agent+"-"+key+".evt");
            File.WriteAllText(file,state);
            if(state=="approval"){
                string decision=AskButton(agent,data);
                if(decision!=""){
                    Console.Write(decision);
                    if(File.ReadAllText(file)=="approval")File.WriteAllText(file,"idle");
                }
            }
        }
    }
    static string State(string agent) {
        string result="idle";
        string[] rank={"idle","done","error","thinking","working","approval"};
        foreach(string file in Directory.GetFiles(Root,agent+"-*.evt")) {
            double age=(DateTime.UtcNow-File.GetLastWriteTimeUtc(file)).TotalSeconds;
            if(age>86400) { File.Delete(file); continue; }
            if(age>600) continue;
            string state=File.ReadAllText(file);
            if(state=="approval" && age>35)continue;
            if((state=="done" || state=="error") && age>15) continue;
            if(Array.IndexOf(rank,state)>Array.IndexOf(rank,result)) result=state;
        }
        return result;
    }
    volatile int site=-1;
    volatile bool checking;
    void CheckSite() {
        if(checking) return;
        checking=true;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string path=Path.Combine(Root,"url.txt");
                if(!File.Exists(path)) {site=-1;return;}
                var uri=new Uri(File.ReadAllText(path).Trim());
                if(uri.Scheme!="https" && uri.Scheme!="http") {site=-1;return;}
                var req=(HttpWebRequest)WebRequest.Create(uri);
                req.Timeout=5000;
                req.UserAgent="Null404/1";
                using(req.GetResponse()) site=1;
            } catch { site=0; } finally {checking=false;}
        });
    }
    static readonly string CodexPref=Path.Combine(Root,"codex-sessions.txt");
    readonly CodexSessions sessions;
    bool localCodex;
    readonly DesktopAlerts desktop=new DesktopAlerts(Root);
    readonly NotifyIcon icon=new NotifyIcon();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    SerialPort port;
    string chosen="", buffer="";
    bool ready, autoFind=true;
    readonly string portFile=Path.Combine(Root,"port.txt");
    int ticks, attempts;
    readonly UsbWatch link=new UsbWatch();
    string usbMessage="Buscando a Null";
    void UsbMessage(string message){
        if(usbMessage==message)return;
        usbMessage=message;
        // Only a status and port. Never store telemetry, challenges or the boot token.
        try{File.WriteAllText(Path.Combine(Root,"usb-status.txt"),message);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void LostPort(string reason){
        ClosePort();
        UsbMessage(reason+" "+chosen);
        icon.Text="404 | "+usbMessage;
        bool present=true;
        try{present=SerialPort.GetPortNames().Contains(chosen);}catch(IOException){}
        if(autoFind || !present){
            autoFind=true;chosen="";
        }
    }
    static readonly string PrivateMode=Path.Combine(Root,"activity-off");
    bool detect=!File.Exists(PrivateMode);
    int demo=-1;
    readonly string[] scenes={"code","web","shell","ai","chat","music","art","git","rest","sleep","desk"};
    string Scene() {
        if(demo<0) return detect ? Activity.Current() : "off";
        string current=scenes[demo/4];
        if(++demo==scenes.Length*4) demo=-1;
        return current;
    }
    void ClosePort() {
        if(port!=null) {try {port.Dispose();}catch{} port=null;}
        progress=null;link.Clear();
        if(planBoot!=null)PlanResult("Se perdió la conexión. Comprueba el estado al reconectar.",false);
        desktop.Connected(false);
        if(sessions!=null)sessions.Enable(false);
        ready=false; boardV2=false; buffer="";lock(gate){enabled=false;}
        Finish(shown,"");
    }
    void Tick() {
        if(planBoot!=null && DateTime.UtcNow>=deadline)
            PlanResult("Sin confirmación. Revisa el menú antes de reiniciar.",false);
        if(ticks++%60==0) CheckSite();
        if(chosen=="" && autoFind && ticks%5==1)chosen=Integrations.FindPort();
        if(chosen==""){if(autoFind)UsbMessage("Buscando a Null");return;}
        try {
            if(port==null) {
                if(ticks%3!=1) return;
                port=new SerialPort(chosen,115200){ReadTimeout=150,WriteTimeout=250,DtrEnable=true};
                port.Open();attempts=0;
                UsbMessage("Sincronizando "+chosen);
            }
            Receive();
            if(!ready) {
                if(++attempts>5)LostPort("Sin respuesta en");
                return;
            }
            if(link.Expired()){
                LostPort("Sin respuesta en");return;
            }
            if(autoFind && link.Verified) {
                File.WriteAllText(portFile,chosen);
                autoFind=false;
            }
            var mem=new Memory{size=(uint)Marshal.SizeOf(typeof(Memory))};
            GlobalMemoryStatusEx(ref mem);
            string a=State("codex"), b=State("claude");
            desktop.Connected(true);
            if(sessions!=null)sessions.Enable(localCodex && !Activity.Locked);
            string local=sessions==null?"idle":sessions.Status;
            a=CodexSessions.Merge(a,local);
            int attention=desktop.Pending();
            // The desktop card only changes the advisory state. It cannot issue a BOOT request.
            if((attention&DesktopAlerts.Codex)!=0)a="approval";
            if((attention&DesktopAlerts.Claude)!=0)b="approval";
            int cpu=Cpu();
            int[] usage=ReadUsage();
            bool sceneDemo=demo>=0;
            string scene=Scene();
            bool canRespond=link.Verified && boardV2 && !Activity.Locked && File.Exists(ButtonPath) && File.ReadAllText(ButtonPath).Trim()==chosen;
            lock(gate){enabled=canRespond;}
            ServiceButton();
            port.WriteLine(Json.Serialize(new {v=1,cpu=cpu,ram=mem.load,clock=DateTime.Now.ToString("HH':'mm"),
                codex=a,cxQuestion=local=="question",claude=b,site=site,commits=CommitCount(),usage=usage,activity=scene,sceneDemo=sceneDemo,sync=link.Send()}));
            UsbMessage(!link.Verified?"Sincronizando "+chosen:CurrentSave()?
                (link.HasEcho?"USB verificado · ":"USB conectado · ")+chosen:"Sin ficha en "+chosen);
            icon.Text=String.Format("404 | {0} | CPU {1}% | RAM {2}% | {3}",chosen,cpu,mem.load,scene);
        } catch(UnauthorizedAccessException){LostPort("Sin acceso a");}
          catch(TimeoutException){LostPort("Sin respuesta en");}
          catch(Exception){LostPort("Reintentando en");}
    }
    static int CommitCount() {
        string path=Path.Combine(Root,"commits.txt");
        return File.Exists(path) ? File.ReadAllLines(path).Length : 0;
    }
    Companion() {
        try{
            localCodex=File.Exists(CodexPref) && File.ReadAllText(CodexPref).Trim()=="1";
            sessions=new CodexSessions(Path.Combine(Integrations.Home("CODEX_HOME",".codex"),"sessions"));
            new Thread(sessions.Run){IsBackground=true}.Start();
        }catch(Exception){sessions=null;}
        if(File.Exists(portFile))chosen=File.ReadAllText(portFile).Trim();
        if(chosen!="" && SerialPort.GetPortNames().Contains(chosen))autoFind=false;
        else chosen=Integrations.FindPort();
        Microsoft.Win32.SystemEvents.SessionSwitch+=Activity.Session;
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        new Thread(Listen){IsBackground=true}.Start();
        var observer=new Thread(desktop.Run){IsBackground=true};
        observer.SetApartmentState(ApartmentState.MTA);
        observer.Start();
        icon.Text="404 | Elige el puerto USB";
        var menu=new ContextMenuStrip();
        menu.Opening+=(s,e)=>{
            menu.Items.Clear();
            menu.Items.Add("404   /   Puerto de Null").Enabled=false;
            foreach(string item in SerialPort.GetPortNames()) {
                string name=item;
                menu.Items.Add((chosen==name?"●  ":"    ")+name,null,(o,args)=>{
                    ClosePort();autoFind=false;chosen=name;File.WriteAllText(portFile,name);icon.Text="404 | Esperando "+name;
                });
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Ficha de Null…",null,(o,args)=>OpenGuild(false));
            menu.Items.Add("Guía de XP…",null,(o,args)=>OpenGuild(true));
            menu.Items.Add(new ToolStripSeparator());
            var toggle=new ToolStripMenuItem("Devagotchi · detectar actividad"){Checked=detect};
            toggle.Click+=(o,args)=>{
                if(detect) File.WriteAllText(PrivateMode,"off"); else File.Delete(PrivateMode);
                detect=!detect;demo=-1;
            };
            menu.Items.Add(toggle);
            menu.Items.Add(demo<0?"Probar animaciones (44 s)":"Detener prueba",null,(o,args)=>{demo=demo<0?0:-1;});
            var alerts=new ToolStripMenuItem("Avisos de escritorio");
            var chat=new ToolStripMenuItem("ChatGPT y Codex"){Checked=(desktop.Selected&DesktopAlerts.Codex)!=0};
            var claudeDesktop=new ToolStripMenuItem("Claude"){Checked=(desktop.Selected&DesktopAlerts.Claude)!=0};
            chat.Click+=(o,args)=>desktop.Set(desktop.Selected^DesktopAlerts.Codex);
            claudeDesktop.Click+=(o,args)=>desktop.Set(desktop.Selected^DesktopAlerts.Claude);
            alerts.DropDownItems.Add(chat);alerts.DropDownItems.Add(claudeDesktop);
            alerts.DropDownItems.Add(desktop.Summary).Enabled=false;
            alerts.DropDownItems.Add("Solo aviso · decide en el PC").Enabled=false;
            menu.Items.Add(alerts);
            var events=new ToolStripMenuItem("Actividad local de Codex"){Checked=localCodex,Enabled=sessions!=null};
            events.Click+=(o,args)=>{
                try{
                    File.WriteAllText(CodexPref,localCodex?"0":"1");
                    localCodex=!localCodex;
                    if(!localCodex)sessions.Enable(false);
                }catch(Exception ex){MessageBox.Show(ex.Message,"404");}
            };
            menu.Items.Add(events);
            if(localCodex && sessions!=null)menu.Items.Add("Sesiones de Codex · "+sessions.Status).Enabled=false;
            menu.Items.Add("Probar permiso con BOOT",null,(o,args)=>BeginTest());
            var button=new ToolStripMenuItem("Permisos reales con BOOT"){Checked=File.Exists(ButtonPath)};
            button.Click+=(o,args)=>SetButton(!button.Checked);
            menu.Items.Add(button);
            menu.Items.Add("Conectar agentes…",null,(o,args)=>{
                bool codex,claude,usage,observe;
                if(Integrations.Prompt(false,out codex,out claude,out usage,out observe))
                    Integrations.Connect(Installed,codex,claude,usage);
            });
            ProgressMenu(menu);
            menu.Items.Add("Buscar a Null por USB",null,(o,args)=>{
                ClosePort();autoFind=true;chosen=Integrations.FindPort();
                icon.Text="404 | Buscando a Null";
            });
            menu.Items.Add("Desconectar",null,(o,args)=>{ClosePort();chosen="";autoFind=false;UsbMessage("Desconectado");File.Delete(portFile);icon.Text="404 | Desconectado";});
            menu.Items.Add("Abrir carpeta de configuración",null,(o,args)=>Process.Start("explorer.exe","\""+Root+"\""));
            menu.Items.Add("Salir",null,(o,args)=>ExitThread());
        };
        menu.Items.Add("404");
        icon.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)OpenGuild(false);};
        icon.ContextMenuStrip=menu;icon.Visible=true;
        if(chosen=="") icon.ShowBalloonTip(10000,"Null ha llegado","Buscando a Null por USB. Si hay varias placas, elige el COM con el botón derecho.",ToolTipIcon.Info);
        timer.Interval=1000;timer.Tick+=(s,e)=>{Tick();UpdateGuild();};timer.Start();
    }
    protected override void ExitThreadCore() {
        Microsoft.Win32.SystemEvents.SessionSwitch-=Activity.Session;
        timer.Stop();UsbMessage("404 cerrado");if(guild!=null)guild.Dispose(); ClosePort();icon.Visible=false;icon.Dispose();base.ExitThreadCore();
    }
    [STAThread] static int Main(string[] args) {
        if(args.Length==1 && args[0]=="--test")
            return GuildWindow.CheckLooks() && UsbWatch.Test() && ProgressTests() && Decision("")=="" && Decision("allow").Contains("allow") && Decision("deny").Contains("deny") && !ValidPress("BTN other allow","current") && ValidPress("BTN current deny","current") && DesktopAlerts.Test() && Activity.Test() && EventState("PermissionRequest")=="approval" && EventState("Stop")=="done" && EventState("ignored")=="" &&
                Usage(Json.DeserializeObject("{\"context_window\":{\"total_input_tokens\":123},\"rate_limits\":{\"five_hour\":{\"used_percentage\":40}}}")).SequenceEqual(new[]{123,-1,40}) ? 0 : 1;
        Directory.CreateDirectory(Root);
        if(args.Length>0) {
            try {
                if(args.Length==2 && args[0]=="--hook") Hook(args[1]);
                if(args[0]=="--usage") {
                    int[] u=Usage(Json.DeserializeObject(Console.In.ReadToEnd()));
                    File.WriteAllText(Path.Combine(Root,"usage.json"),Json.Serialize(u));
                    Console.Write("404 | IN "+(u[0]<0?"--":u[0].ToString())+" OUT "+(u[1]<0?"--":u[1].ToString())+
                        (u[2]<0?"":" | 5h "+u[2]+"%"));
                }
                if(args[0]=="--commit") File.AppendAllText(Path.Combine(Root,"commits.txt"),"+\n");
            } catch {} // No bloquear Git ni al agente por un fallo del accesorio.
            return 0;
        }
        Application.EnableVisualStyles();
        bool first;
        using(var mutex=new Mutex(true,@"Local\Null404.Tray",out first)) {
            if(!first) { MessageBox.Show("Null ya está en la bandeja. Sal de la aplicación antes de actualizar.");return 0;}
            if(!Application.ExecutablePath.Equals(Installed,StringComparison.OrdinalIgnoreCase)) {
                bool codex,claude,usage,observe;
                if(!Integrations.Prompt(true,out codex,out claude,out usage,out observe))return 0;
                try {
                    File.Copy(Application.ExecutablePath,Installed,true);
                    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic link=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"404 Developer Companion.lnk"));
                    link.TargetPath=Installed;link.IconLocation=Installed+",0";link.Save();
                    var observer=new DesktopAlerts(Root);
                    if(!File.Exists(Path.Combine(Root,"desktop-alerts.txt")))observer.Set(observe?3:0);
                    Integrations.Connect(Installed,codex,claude,usage);
                } catch(Exception ex) {MessageBox.Show(ex.Message);return 1;}
            }
            Application.Run(new Companion());
        }
        return 0;
    }
}
