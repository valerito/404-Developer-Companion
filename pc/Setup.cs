using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

// User-facing installer. The tray app and uninstaller remain separate programs.
internal static class Setup {
    const string Title="404 Developer Companion";
    static string Folder(Environment.SpecialFolder id){
        string path=Environment.GetFolderPath(id);
        if(String.IsNullOrEmpty(path))throw new IOException("Windows no encuentra "+id);
        return path;
    }
    static byte[] Payload(string name){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            if(stream==null || stream.Length<2 || stream.Length>4194304)throw new IOException("Falta "+name);
            var bytes=new BinaryReader(stream).ReadBytes((int)stream.Length);
            if(bytes.Length!=stream.Length || bytes[0]!='M' || bytes[1]!='Z')throw new IOException("Revisa "+name);
            return bytes;
        }
    }
    static void WriteProgram(string path,byte[] data){
        if(File.Exists(path)){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Revisa el enlace "+path);
            if(File.ReadAllBytes(path).SequenceEqual(data))return;
        }
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllBytes(temp,data);
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    internal static void Shortcut(string path,string exe,bool create){
        if(!File.Exists(path) && !create)return;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        if(File.Exists(path)){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 ||
               !String.Equals((string)link.TargetPath,exe,StringComparison.OrdinalIgnoreCase) ||
               !String.IsNullOrEmpty((string)link.Arguments)){
                if(create)throw new IOException("Ya existe otro acceso en "+path);
                return;
            }
            if(!create)File.Delete(path);
            return;
        }
        link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);
        link.IconLocation=exe+",0";link.Save();
    }
    internal static void Install(string root,string desktop,string startup,string programs,bool autoStart,bool observe){
        Directory.CreateDirectory(root);
        if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Revisa el enlace "+root);
        string app=Path.Combine(root,"Null404.exe"),remover=Path.Combine(root,"Desinstalar-404.exe");
        byte[] companion=Payload("Null404.exe"),uninstall=Payload("Desinstalar-404.exe");
        WriteProgram(remover,uninstall);
        WriteProgram(app,companion);
        Shortcut(Path.Combine(programs,"Desinstalar "+Title+".lnk"),remover,true);
        Shortcut(Path.Combine(desktop,Title+".lnk"),app,true);
        Shortcut(Path.Combine(startup,Title+".lnk"),app,autoStart);
        string settings=Path.Combine(root,"desktop-alerts.txt");
        if(!File.Exists(settings))File.WriteAllText(settings,observe?"3":"0");
    }
    [STAThread] static int Main(string[] args){
        if(args.Length==1 && args[0]=="--test"){
            Payload("Null404.exe");Payload("Desinstalar-404.exe");return 0;
        }
        Application.EnableVisualStyles();
        try{
            string root=Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData),"Null404");
            string app=Path.Combine(root,"Null404.exe");
            string startup=Folder(Environment.SpecialFolder.Startup);
            bool start=!File.Exists(app) || File.Exists(Path.Combine(startup,Title+".lnk"));
            bool codex,claude,usage,observe;
            if(!Integrations.Prompt(true,out codex,out claude,out usage,out observe,ref start))return 0;
            bool first;
            using(var mutex=new Mutex(true,@"Local\Null404.Tray",out first)){
                if(!first){MessageBox.Show("Cierra 404 con clic derecho en el gato → Salir y vuelve a instalar.",Title);return 1;}
                Install(root,Folder(Environment.SpecialFolder.DesktopDirectory),startup,
                    Folder(Environment.SpecialFolder.Programs),start,observe);
                string pref=Path.Combine(root,"codex-sessions.txt");
                if(!File.Exists(pref))File.WriteAllText(pref,codex?"1":"0");
                Integrations.Connect(app,codex,claude,usage);
                mutex.ReleaseMutex();
            }
            Process.Start(new ProcessStartInfo(app){UseShellExecute=true,WorkingDirectory=root});
            return 0;
        }catch(Exception e){
            MessageBox.Show("No se pudo completar la instalación.\n"+e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
