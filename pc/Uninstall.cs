using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

// Standalone uninstaller for the released per-user installation. No elevation.
internal static class Uninstall {
    const string Title="Desinstalar 404 Developer Companion";
    const string ShortcutName="404 Developer Companion.lnk";
    internal static void RemoveLink(string file,string exe){
        if(!File.Exists(file))return;
        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(file);
        if(String.Equals((string)link.TargetPath,exe,StringComparison.OrdinalIgnoreCase) &&
           String.IsNullOrEmpty((string)link.Arguments))File.Delete(file);
    }
    internal static void RemoveFiles(string root,string desktop,string startup,string programs){
        if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("La carpeta de 404 es un enlace. Comprueba su destino.");
        string exe=Path.Combine(root,"Null404.exe");
        if(!String.IsNullOrEmpty(desktop))RemoveLink(Path.Combine(desktop,ShortcutName),exe);
        if(!String.IsNullOrEmpty(startup))RemoveLink(Path.Combine(startup,ShortcutName),exe);
        if(!String.IsNullOrEmpty(programs))RemoveLink(Path.Combine(programs,"Desinstalar "+ShortcutName),Path.Combine(root,"Desinstalar-404.exe"));
        File.Delete(exe);
        foreach(string name in new[]{"port.txt","usb-status.txt","codex-sessions.txt","button-port.txt","desktop-alerts.txt","desktop-check.txt",
            "activity-off","usage.json","claude.example.json","codex.example.json","usage.example.json"}){
            string file=Path.Combine(root,name);
            if(File.Exists(file))File.Delete(file);
        }
        foreach(string file in Directory.GetFiles(root,"*.evt")){
            if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(file),
                @"^(codex|claude)-[A-F0-9]{2}(-[A-F0-9]{2}){9}\.evt$"))File.Delete(file);
        }
        if(Directory.GetFileSystemEntries(root).Length==0)Directory.Delete(root,false);
    }
    [STAThread] static int Main(){
        Application.EnableVisualStyles();
        try{
            string folder=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if(String.IsNullOrEmpty(folder))throw new IOException("Falta la carpeta local del usuario.");
            string root=Path.Combine(folder,"Null404");
            string exe=Path.Combine(root,"Null404.exe");
            if(!File.Exists(exe)){MessageBox.Show("No se encontró la aplicación en "+root,Title);return 0;}
            if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("La carpeta es un enlace.");
            if(MessageBox.Show("¿Quitar 404 de tu usuario de Windows?\n\nSe eliminarán "+exe+
                ", sus accesos, los ajustes de 404 y sus integraciones de Codex y Claude Code.\n\nSe conservarán los demás ajustes, las copias de seguridad, url.txt, el contador de commits y el contenido de la placa.",
                Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 0;
            using(var mutex=new Mutex(false,@"Local\Null404.Tray")){
                for(;;){
                    try{if(mutex.WaitOne(0))break;}catch(AbandonedMutexException){break;}
                    if(MessageBox.Show("Cierra 404 con clic derecho en el gato → Salir y pulsa Reintentar.",
                        Title,MessageBoxButtons.RetryCancel,MessageBoxIcon.Information)!=DialogResult.Retry)return 0;
                }
                Integrations.RemoveAgents(exe);
                RemoveFiles(root,Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),Environment.GetFolderPath(Environment.SpecialFolder.Programs));
                mutex.ReleaseMutex();
            }
            MessageBox.Show("404 se ha desinstalado. Reinicia los agentes abiertos. Puedes borrar este desinstalador.",Title);
            return 0;
        }catch(Exception e){
            MessageBox.Show("No se pudo completar la desinstalación.\n"+e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
