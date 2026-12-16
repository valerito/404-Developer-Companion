using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

partial class Companion {
    // All details stay in memory. Only the tool name and a one-time ID go to USB.
    const string PipeName="Null404.Permissions.v1";
    static readonly string ButtonPath=Path.Combine(Root,"button-port.txt");
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint process);
    static bool TrustedServer(NamedPipeClientStream pipe) {
        uint pid;
        if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out pid))return false;
        using(var p=Process.GetProcessById((int)pid)){
            string path=p.MainModule.FileName;
            if(String.Equals(path,Installed,StringComparison.OrdinalIgnoreCase))return true;
            if(new FileInfo(path).Length!=new FileInfo(Installed).Length)return false;
            using(var sha=System.Security.Cryptography.SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)))==
                    Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(Installed)));
        }
    }
    static string Decision(string answer) {
        if(answer!="allow" && answer!="deny")return "";
        return new JavaScriptSerializer().Serialize(new {
            hookSpecificOutput=new {hookEventName="PermissionRequest",decision=new {behavior=answer}}
        });
    }
    static string AskButton(string agent,Dictionary<string,object> data) {
        if(!File.Exists(ButtonPath) || !data.ContainsKey("tool_name") || !data.ContainsKey("tool_input"))return "";
        string tool=data["tool_name"] as string;
        if(String.IsNullOrEmpty(tool) || tool=="AskUserQuestion" || tool=="ExitPlanMode" || data["tool_input"]==null)return "";
        var serializer=new JavaScriptSerializer();
        string input=serializer.Serialize(data["tool_input"]);
        if(input=="{}" || input.Length>16000)return "";
        string id=Guid.NewGuid().ToString("N");
        string cwd=data.ContainsKey("cwd")?Convert.ToString(data["cwd"]):"";
        var message=new {id=id,agent=agent,tool=tool,detail=serializer.Serialize(new {cwd=cwd,tool=tool,input=data["tool_input"]})};
        using(var pipe=new NamedPipeClientStream(".",PipeName,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification)){
            pipe.Connect(300);
            if(!TrustedServer(pipe))return "";
            using(var limit=new System.Threading.Timer(o=>pipe.Dispose(),null,33000,Timeout.Infinite)){
                var writer=new StreamWriter(pipe,new UTF8Encoding(false)){AutoFlush=true};
                writer.WriteLine(serializer.Serialize(message));
                string response=new StreamReader(pipe).ReadLine();
                if(response==id+" allow" || response==id+" deny")
                    return Decision(response.Substring(id.Length+1));
                return "";
            }
        }
    }

    sealed class Request {
        public string id {get;set;}
        public string agent {get;set;}
        public string tool {get;set;}
        public string detail {get;set;}
        public bool test;
        internal readonly Stopwatch elapsed=Stopwatch.StartNew();
        internal readonly ManualResetEvent signal=new ManualResetEvent(false);
        public string result="";
        public int Seconds {get{return 30-(int)elapsed.Elapsed.TotalSeconds;}}
    }
    readonly object gate=new object();
    Request live,shown;
    Form popup;
    bool enabled;
    bool boardV2;
    string notice="";
    DateTime noticeUntil;
    void Listen() {
        var security=new PipeSecurity();
        security.SetAccessRuleProtection(true,false);
        security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
        while(true){
            try{
                using(var pipe=new NamedPipeServerStream(PipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous,8192,8192,security)){
                    pipe.WaitForConnection();
                    using(var limit=new System.Threading.Timer(o=>pipe.Dispose(),null,32500,Timeout.Infinite)){
                        var req=new JavaScriptSerializer().Deserialize<Request>(new StreamReader(pipe).ReadLine());
                        if(req==null || req.test || (req.agent!="codex" && req.agent!="claude") ||
                            !Regex.IsMatch(req.id??"","^[0-9a-f]{32}$") || String.IsNullOrEmpty(req.detail) ||
                            String.IsNullOrEmpty(req.tool) || req.detail.Length>24000) continue;
                        lock(gate){
                            if(live!=null || !enabled)continue;
                            live=req;
                        }
                        req.signal.WaitOne(30000);
                        lock(gate){if(live==req)live=null;}
                        new StreamWriter(pipe,new UTF8Encoding(false)){AutoFlush=true}.WriteLine(req.id+" "+req.result);
                        req.signal.Dispose();
                    }
                }
            }catch(Exception){Thread.Sleep(250);}
        }
    }
    static bool ValidPress(string line,string id){
        return line=="BTN "+id+" allow" || line=="BTN "+id+" deny";
    }
    void Finish(Request req,string decision){
        lock(gate){
            if(req==null || req!=live)return;
            if(req.Seconds<=0 || Activity.Locked || !ready || !boardV2 || (!req.test && !enabled))decision="";
            req.result=decision;live=null;req.signal.Set();
            if(req.test)req.signal.Dispose();
        }
        if(popup!=null){var f=popup;popup=null;f.Dispose();}
        shown=null;
        notice=(req.test?"PRUEBA ":"")+(decision=="allow"?"Aceptado":decision=="deny"?"Rechazado":"Decide en PC");
        noticeUntil=DateTime.UtcNow.AddSeconds(3);
        if(req.test)icon.ShowBalloonTip(4000,"404 · Prueba sin acciones",notice,ToolTipIcon.Info);
    }
    void BeginTest(){
        if(!ready || !boardV2){MessageBox.Show("Conecta Null con el firmware actualizado.");return;}
        lock(gate){
            if(live!=null)return;
            live=new Request{id=Guid.NewGuid().ToString("N"),agent="codex",tool="Mostrar hola",test=true,
                detail="PRUEBA LOCAL. Mostrar «Hola, Null». No se ejecutará ningún comando ni se concederán permisos."};
        }
    }
    void ShowRequest(Request req){
        var f=new Form{Text="404  /  "+(req.test?"PRUEBA":req.agent.ToUpperInvariant())+"  /  "+req.id.Substring(0,6),
            Icon=icon.Icon,StartPosition=FormStartPosition.CenterScreen,TopMost=true,ClientSize=new Size(590,280),MinimumSize=new Size(460,300)};
        var info=new Label{Dock=DockStyle.Top,Height=63,Padding=new Padding(12),Text=
            "Comprueba el código "+req.id.Substring(0,6)+" en Null y revisa la solicitud completa.\r\nBOOT breve rechaza. Mantener 2 s y soltar acepta una vez."};
        var details=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
            BackColor=Color.FromArgb(25,21,45),ForeColor=Color.White,Font=new Font(FontFamily.GenericMonospace,10),
            Text=Regex.Replace(req.detail,@"[\u202A-\u202E\u2066-\u2069]",m=>"\\u"+((int)m.Value[0]).ToString("X4"))};
        var skip=new Button{Text=req.test?"Cancelar prueba":"Continuar en el agente",Dock=DockStyle.Bottom,Height=42};
        skip.Click+=(s,e)=>Finish(req,"");
        f.FormClosed+=(s,e)=>{if(shown==req){popup=null;Finish(req,"");}};
        f.Controls.Add(details);f.Controls.Add(info);f.Controls.Add(skip);
        popup=f;shown=req;f.Show();
    }
    void ServiceButton(){
        Request req;lock(gate){req=live;}
        if(shown!=null && shown!=req){
            var old=popup;popup=null;shown=null;if(old!=null)old.Dispose();
        }
        if(req!=null){
            if(!ready || !boardV2 || req.Seconds<=0 || Activity.Locked || (!req.test && !enabled)){
                Finish(req,"");return;
            }
            if(shown!=req)ShowRequest(req);
            string tool=Regex.Replace(req.tool,@"[^A-Za-z0-9_. -]","?");
            if(tool.Length>22)tool=tool.Substring(0,19)+"...";
            port.WriteLine(Json.Serialize(new {ask=req.id,who=req.agent,tool=tool,seconds=req.Seconds,demo=req.test}));
        }else if(ready && boardV2){
            port.WriteLine(Json.Serialize(new {ask="",notice=DateTime.UtcNow<noticeUntil?notice:""}));
        }
    }
    void Receive(){
        buffer+=port.ReadExisting();
        int n;
        while((n=buffer.IndexOf('\n'))>=0){
            string msg=buffer.Substring(0,n).TrimEnd('\r');buffer=buffer.Substring(n+1);
            if(msg.StartsWith("SAVE1 ",StringComparison.Ordinal))SaveReceived(msg);
            if(msg=="NULL404/1"){ready=true;link.Hello();}
            if(msg.StartsWith("LINK1 ",StringComparison.Ordinal))link.Echo(msg.Substring(6));
            if(msg=="NULL404/BUTTON2")boardV2=true;
            if(shown!=null && popup!=null && popup.Visible && popup.WindowState!=FormWindowState.Minimized &&
                ValidPress(msg,shown.id))Finish(shown,msg.EndsWith(" allow")?"allow":"deny");
        }
        if(buffer.Length>1024)buffer="";
    }
    void SetButton(bool active){
        if(!active){
            if(File.Exists(ButtonPath))File.Delete(ButtonPath);
            lock(gate){enabled=false;}
            Finish(shown,"");return;
        }
        if(!ready || !boardV2 || chosen!=Integrations.FindPort()){
            MessageBox.Show("Conecta una sola placa Null actualizada por USB.");return;
        }
        if(MessageBox.Show("¿Permitir a la placa de confianza en "+chosen+" responder a Codex y Claude Code?\n\n"+
            "Revisa siempre la operación en Windows. El puerto USB no autentica el dispositivo. Desactiva esta opción antes de conectar otro equipo al mismo puerto.",
            "404 · Permisos con BOOT",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
            File.WriteAllText(ButtonPath,chosen);
        }
    }
}
