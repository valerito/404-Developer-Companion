using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using Map = System.Collections.Generic.Dictionary<string,object>;

internal static class Integrations {
    internal static readonly string[] Events={"UserPromptSubmit","PreToolUse","PermissionRequest","PostToolUse","Stop"};
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    static string Home(string variable,string folder) {
        string custom=Environment.GetEnvironmentVariable(variable);
        string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if(String.IsNullOrWhiteSpace(custom))return Path.Combine(home,folder);
        if(custom.StartsWith("~/") || custom.StartsWith("~\\"))custom=Path.Combine(home,custom.Substring(2));
        if(!Path.IsPathRooted(custom))throw new IOException(variable+" debe ser una ruta absoluta.");
        return Path.GetFullPath(custom);
    }
    static string Command(string installed,string args) {
        string path=installed.Replace('\\','/');
        if(path.IndexOfAny(new[]{'"',(char)96,'$','%','\n','\r'})>=0)
            throw new IOException("La ruta contiene caracteres especiales de consola.");
        return (Regex.IsMatch(path,@"^[a-zA-Z0-9_:/.\-]+$")?path:"\""+path+"\"")+" "+args;
    }
    static bool Same(string a,string b) {
        return a!=null && String.Equals(a.Trim().Replace('\\','/').Replace("\"",""),
            b.Replace("\"",""),StringComparison.OrdinalIgnoreCase);
    }
    static bool Contains(object[] groups,string cmd) {
        foreach(object group in groups) {
            var g=group as Map;
            object handlers;
            if(g==null || !g.TryGetValue("hooks",out handlers) || !(handlers is object[]))
                throw new IOException("Grupo de hooks no reconocido.");
            foreach(var item in (object[])handlers){
                var handler=item as Map;
                object command;
                if(handler!=null && handler.TryGetValue("command",out command) && Same(command as string,cmd)) return true;
            }
        }
        return false;
    }
    // Older versions may have registered Null in TOML. Never rewrite config.toml.
    static HashSet<string> ExistingToml(string path,string command) {
        var found=new HashSet<string>();
        if(!File.Exists(path))return found;
        string current="";
        foreach(string raw in File.ReadLines(path)) {
            string s=raw.Trim();
            if(s.StartsWith("[")) {
                var m=Regex.Match(s,@"^\[\[\s*hooks\.(\w+)\.hooks\s*\]\]");
                current=m.Success?m.Groups[1].Value:"";
            } else if(current!=""){
                var match=Regex.Match(s,@"^command\s*=\s*['""](.+)['""]\s*(?:#.*)?$");
                if(match.Success && Same(match.Groups[1].Value,command)) found.Add(current);
            }
        }
        return found;
    }
    static string Pretty(string compact) {
        var result=new StringBuilder(); int depth=0; bool quoted=false;
        for(int i=0;i<compact.Length;i++) {
            char c=compact[i];
            if(quoted && c=='\\'){result.Append(c).Append(compact[++i]);continue;}
            if(c=='"')quoted=!quoted;
            if(!quoted && (c==']' || c=='}'))result.AppendLine().Append(' ',2*--depth);
            result.Append(c);
            if(quoted)continue;
            if(c==':')result.Append(' ');
            if(c=='{' || c=='[')depth++;
            if(c==',' || c=='{' || c=='[')result.AppendLine().Append(' ',2*depth);
        }
        return result.AppendLine().ToString();
    }
    static void Save(string file,byte[] before,Map config) {
        string content=Pretty(Json.Serialize(config));
        if(!(Json.DeserializeObject(content) is Map))throw new InvalidDataException();
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string id=Guid.NewGuid().ToString("N");
        string temp=file+".null404-"+id+".tmp";
        try {
            File.WriteAllText(temp,content,Utf8);
            if(before==null) File.Move(temp,file);
            else {
                if(!File.ReadAllBytes(file).SequenceEqual(before))
                    throw new IOException("El archivo ha cambiado. Vuelve a intentarlo.");
                File.Replace(temp,file,file+".null404-"+id+".bak");
            }
        } finally {if(File.Exists(temp))File.Delete(temp);}
    }
    internal static string Configure(string folder,string installed,bool codex,bool usage) {
        string agent=codex?"codex":"claude";
        string file=Path.Combine(folder,codex?"hooks.json":"settings.json");
        string cmd=Command(installed,"--hook "+agent);
        var existing=codex?ExistingToml(Path.Combine(folder,"config.toml"),cmd):new HashSet<string>();
        byte[] before=null;
        if(File.Exists(file)){
            if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("El archivo es un enlace. Se conserva sin modificar.");
            before=File.ReadAllBytes(file);
        }
        var config=before==null ? new Map() : Json.DeserializeObject(Utf8.GetString(before).TrimStart('\uFEFF')) as Map;
        if(config==null)throw new IOException("JSON no válido.");
        if(!codex && config.ContainsKey("disableAllHooks") && true.Equals(config["disableAllHooks"]))
            return "Hooks desactivados en Claude Code. Se conserva tu elección.";
        var hooks=config.ContainsKey("hooks")?config["hooks"] as Map:new Map();
        if(hooks==null)throw new IOException("Se esperaba un objeto hooks.");
        bool changed=false;
        foreach(string name in Events) {
            if(existing.Contains(name)) continue;
            var groups=hooks.ContainsKey(name)?hooks[name] as object[]:new object[0];
            if(groups==null)throw new IOException("Formato no reconocido en "+name);
            if(Contains(groups,cmd)){
                if(name=="PermissionRequest")foreach(Map group in groups)foreach(var entryObj in (object[])group["hooks"]){
                    var h=entryObj as Map;
                    if(h!=null && h.ContainsKey("command") && Same(h["command"] as string,cmd) &&
                        h.ContainsKey("timeout") && Object.Equals(h["timeout"],5)){
                        h["timeout"]=40;changed=true;
                    }
                }
                continue;
            }
            var entry=new {hooks=new[]{new {type="command",command=cmd,timeout=name=="PermissionRequest"?40:5}}};
            hooks[name]=groups.Concat(new object[]{entry}).ToArray();
            changed=true;
        }
        if(changed) config["hooks"]=hooks;
        string extra="";
        if(!codex && usage){
            if(!config.ContainsKey("statusLine")){
                config["statusLine"]=new {type="command",command=Command(installed,"--usage")};
                changed=true;extra=" Cuota activada si está disponible.";
            } else extra=" Línea de estado conservada.";
        }
        if(changed) Save(file,before,config);
        return (changed?"Configuración guardada.":"Ya configurado.")+extra;
    }
    static string Apply(string exe,bool codex,bool usage){
        string name=codex?"Codex":"Claude Code";
        try{
            string folder=codex?Home("CODEX_HOME",".codex"):Home("CLAUDE_CONFIG_DIR",".claude");
            return name+" — "+Configure(folder,exe,codex,usage);
        }catch(Exception e){
            return name+" — No se pudo configurar. "+(e is IOException || e is UnauthorizedAccessException?
                e.Message:"Revisa el formato del archivo de ajustes.")+" Puedes reintentarlo desde la bandeja.";
        }
    }
    internal static bool Prompt(bool setup,out bool codex,out bool claude,out bool usage,out bool observe) {
        using(var form=new Form()){
            form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            form.Text="404  /  Developer Companion";
            form.Font=SystemFonts.MessageBoxFont;
            form.FormBorderStyle=FormBorderStyle.FixedDialog;
            form.StartPosition=FormStartPosition.CenterScreen;
            form.MaximizeBox=form.MinimizeBox=false;
            form.AutoSize=true;form.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            var flow=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(18)};
            form.Controls.Add(flow);
            flow.Controls.Add(new Label{AutoSize=true,Font=new Font(form.Font.FontFamily,15,FontStyle.Bold),
                Text=setup?"Instalar 404 en este equipo":"Conectar agentes"});
            if(setup)flow.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(440,0),Margin=new Padding(3,10,3,7),
                Text="Crea un acceso directo y busca a Null por USB. Envía CPU, RAM, hora y categoría de actividad según la aplicación activa y el tiempo de inactividad. Puedes desactivar la detección en la bandeja."});
            flow.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(440,0),Margin=new Padding(3,8,3,10),
                Text="404 añadirá comandos locales a los agentes seleccionados para mostrar actividad y permisos pendientes. No guarda tus conversaciones. Se conservan tus otros hooks."});
            var a=new CheckBox{AutoSize=true,Checked=true,Text="Codex · actividad y permisos"};
            var b=new CheckBox{AutoSize=true,Checked=true,Text="Claude Code · actividad y permisos"};
            var c=new CheckBox{AutoSize=true,Checked=true,Text="Mostrar cuota si no tienes línea de estado en Claude Code"};
            b.CheckedChanged+=(s,e)=>c.Enabled=b.Checked;
            flow.Controls.AddRange(new Control[]{a,b,c});
            var observer=new CheckBox{AutoSize=true,Checked=true,Text="Avisos de escritorio de ChatGPT, Codex y Claude"};
            if(setup && !File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Null404","desktop-alerts.txt"))){
                flow.Controls.Add(observer);
                flow.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(440,0),Text="Consulta los botones accesibles de esas aplicaciones en Windows. Los avisos de escritorio se resuelven en el PC."});
            }
            var accept=new Button{Text=setup?"Instalar":"Conectar",AutoSize=true,DialogResult=DialogResult.OK};
            var cancel=new Button{Text="Cancelar",AutoSize=true,DialogResult=DialogResult.Cancel};
            var buttons=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(0,14,0,0)};
            buttons.Controls.AddRange(new Control[]{accept,cancel});flow.Controls.Add(buttons);
            form.AcceptButton=accept;form.CancelButton=cancel;
            bool ok=form.ShowDialog()==DialogResult.OK;
            codex=a.Checked;claude=b.Checked;usage=claude && c.Checked;observe=setup && observer.Checked;
            return ok;
        }
    }
    internal static void Connect(string exe,bool codex,bool claude,bool usage) {
        var result=new List<string>();
        if(codex)result.Add(Apply(exe,true,false));
        if(claude)result.Add(Apply(exe,false,usage));
        if(result.Count==0)return;
        result.Add("Vuelve a abrir los agentes que ya estaban en ejecución.");
        if(codex)result.Add("En Codex, abre /hooks en la CLI y revisa las entradas pendientes de Null404.exe. Solo se ejecutarán después de aceptarlas.");
        MessageBox.Show(String.Join("\n\n",result),"404  /  Agentes",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    internal static string FindPort(){
        try{
            var active=System.IO.Ports.SerialPort.GetPortNames();
            var matches=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using(var usb=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB\VID_303A&PID_1001&MI_00")){
                if(usb==null)return "";
                foreach(string device in usb.GetSubKeyNames())
                    using(var key=usb.OpenSubKey(device+@"\Device Parameters")){
                        string port=key==null?null:key.GetValue("PortName") as string;
                        if(active.Contains(port))matches.Add(port);
                    }
            }
            if(matches.Count==1)return matches.First();
        }catch(Exception){ /* Manual selection remains available. */ }
        return "";
    }
}
