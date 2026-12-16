using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

class InstallerTests {
    static JavaScriptSerializer json=new JavaScriptSerializer();
    static void Check(bool ok,string name) {
        if(!ok)throw new Exception(name);
        Console.WriteLine("OK  "+name);
    }
    static Map Read(string file){return (Map)json.DeserializeObject(File.ReadAllText(file));}
    static void Main(string[] args) {
        if(args.Length==1 && args[0]=="--port"){Console.WriteLine(Integrations.FindPort());return;}
        string root=Path.Combine(Path.GetTempPath(),"null404-tests-"+Guid.NewGuid().ToString("N"));
        string exe=@"C:\Users\Test Name\AppData\Local\Null404\Null404.exe";
        Directory.CreateDirectory(root);
        try {
            string codex=Path.Combine(root,"codex");
            string cf=Path.Combine(codex,"hooks.json");
            Integrations.Configure(codex,exe,true,false);
            var events=(Map)Read(cf)["hooks"];
            Check(events.Count==5,"fresh Codex");
            foreach(string k in Integrations.Events){
                var handler=(Map)((object[])((Map)((object[])events[k])[0])["hooks"])[0];
                Check((int)handler["timeout"]==(k=="PermissionRequest"?40:5),k+" timeout");
                Check((string)handler["command"]=="\""+exe.Replace('\\','/')+"\" --hook codex",k+" path with spaces");
            }
            byte[] initial=File.ReadAllBytes(cf);
            Integrations.Configure(codex,exe,true,false);
            Check(File.ReadAllBytes(cf).SequenceEqual(initial) && !Directory.GetFiles(codex,"*.bak").Any(),"Codex reinstall");
            File.WriteAllText(cf,File.ReadAllText(cf).Replace("\"timeout\": 40","\"timeout\": 5"));
            Integrations.Configure(codex,exe,true,false);
            Check(File.ReadAllBytes(cf).SequenceEqual(initial),"migrate permission timeout without duplicates");
            string cl=Path.Combine(root,"claude");
            string sf=Path.Combine(cl,"settings.json");
            Directory.CreateDirectory(cl);
            string prior=@"{""statusLine"":{""type"":""command"",""command"":""other""},""env"":{""K"":""a{b}:c, d\""""},""hooks"":{""PreToolUse"":[{""matcher"":""Bash"",""hooks"":[{""type"":""command"",""command"":""old""}]}]}}";
            File.WriteAllText(sf,prior,Encoding.UTF8);
            Integrations.Configure(cl,exe,false,true);
            var cfg=Read(sf);
            var groups=(object[])((Map)cfg["hooks"])["PreToolUse"];
            Check(groups.Length==2 && (string)((Map)groups[0])["matcher"]=="Bash","existing Claude hook preserved");
            Check((string)((Map)cfg["statusLine"])["command"]=="other" && (string)((Map)cfg["env"])["K"]=="a{b}:c, d\"","unrelated settings and statusLine preserved");
            Check(File.ReadAllText(Directory.GetFiles(cl,"*.bak").Single())==prior,"backup");
            Integrations.Configure(cl,exe,false,true);
            Check(Directory.GetFiles(cl,"*.bak").Length==1,"Claude reinstall");
            string fresh=Path.Combine(root,"fresh");
            Integrations.Configure(fresh,exe,false,true);
            Check(Read(Path.Combine(fresh,"settings.json")).ContainsKey("statusLine"),"new Claude usage");
            Integrations.RemoveJson(Path.Combine(fresh,"settings.json"),exe,false);
            Check(Read(Path.Combine(fresh,"settings.json")).Count==0,"remove own hooks and statusLine");
            Integrations.RemoveJson(sf,exe,false);
            Check(json.Serialize(Read(sf))==json.Serialize(json.DeserializeObject(prior)),"preserve unrelated Claude settings");
            Integrations.RemoveJson(cf,exe,true);
            Check(Read(cf).Count==0,"remove own Codex hooks");
            string noUsage=Path.Combine(root,"noUsage");
            Integrations.Configure(noUsage,exe,false,false);
            Check(!Read(Path.Combine(noUsage,"settings.json")).ContainsKey("statusLine"),"optional usage");
            string toml=Path.Combine(root,"config.toml");
            string oldexe="C:/Users/test/AppData/Local/Null404/Null404.exe";
            File.WriteAllText(toml,String.Join("\n",Integrations.Events.Select(x=>"[[hooks."+x+"]]\n[[hooks."+x+".hooks]]\ntype = 'command'\ncommand = '"+oldexe+" --hook codex'")));
            Integrations.Configure(root,oldexe,true,false);
            Check(!File.Exists(Path.Combine(root,"hooks.json")),"existing TOML not duplicated");
            string legacy="model = 'test'\n# Null404 - actividad local por USB\n\n";
            foreach(var name in Integrations.Events)legacy+="[[hooks."+name+"]]\n[[hooks."+name+".hooks]]\ntype = 'command'\ncommand = '"+oldexe+" --hook codex'\ntimeout = 5\n\n";
            File.WriteAllText(toml,legacy+"[other]\nvalue = 42\n");
            Integrations.RemoveLegacy(toml,oldexe);
            Check(File.ReadAllText(toml)=="model = 'test'\n[other]\nvalue = 42\n","legacy TOML cleanup");
            string app=Path.Combine(root,"app");Directory.CreateDirectory(app);
            File.WriteAllText(Path.Combine(app,"port.txt"),"COM7");
            File.WriteAllText(Path.Combine(app,"notes.txt"),"private");
            File.WriteAllText(Path.Combine(app,"settings.bak"),"backup");
            string installed=Path.Combine(app,"Null404.exe");
            File.WriteAllText(installed,"fixture");
            string desktop=Path.Combine(root,"desktop"),startup=Path.Combine(root,"startup");
            Directory.CreateDirectory(desktop);Directory.CreateDirectory(startup);
            string shortcut=Path.Combine(desktop,"404 Developer Companion.lnk");
            string other=Path.Combine(startup,"404 Developer Companion.lnk");
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic mine=shell.CreateShortcut(shortcut);
            mine.TargetPath=installed;mine.Save();
            dynamic theirs=shell.CreateShortcut(other);
            theirs.TargetPath=System.Windows.Forms.Application.ExecutablePath;theirs.Save();
            Uninstall.RemoveFiles(app,desktop,startup,root);
            Check(!File.Exists(installed) && !File.Exists(shortcut) && File.Exists(other),"remove app and only its shortcut");
            Check(File.Exists(Path.Combine(app,"notes.txt")) && File.Exists(Path.Combine(app,"settings.bak")) &&
                Directory.GetFiles(app).Length==2,"retain user files and backups");
            File.Delete(other);
            Setup.Install(app,desktop,startup,root,true,true);
            string removeLink=Path.Combine(root,"Desinstalar 404 Developer Companion.lnk");
            string removeExe=Path.Combine(app,"Desinstalar-404.exe");
            Check(File.Exists(shortcut) && File.Exists(other) && File.Exists(removeLink),"desktop, logon and uninstall shortcuts");
            Check(File.ReadAllBytes(installed).SequenceEqual(File.ReadAllBytes(@"build\Null404.exe")) &&
                File.ReadAllBytes(removeExe).SequenceEqual(File.ReadAllBytes(@"dist\Desinstalar-404.exe")),"exact release payloads");
            Setup.Install(app,desktop,startup,root,false,false);
            Check(!File.Exists(other) && File.ReadAllText(Path.Combine(app,"desktop-alerts.txt"))=="3","disable logon and preserve existing preferences");
            Setup.Install(app,desktop,startup,root,true,false);
            Uninstall.RemoveFiles(app,desktop,startup,root);
            Check(!File.Exists(shortcut) && !File.Exists(other) && !File.Exists(removeLink) && !File.Exists(installed),"remove all three owned links and tray app");
            File.WriteAllText(sf,"{\"disableAllHooks\":true}");
            Integrations.Configure(cl,exe,false,true);
            Check(Read(sf).Count==1,"disabled hooks respected");
            foreach(string invalid in new[]{"{broken","{\"hooks\":false}","{\"hooks\":{\"Stop\":true}}"}) {
                File.WriteAllText(sf,invalid);
                bool threw=false;
                try {Integrations.Configure(cl,exe,false,true);} catch(Exception){threw=true;}
                Check(threw && File.ReadAllText(sf)==invalid,"invalid settings untouched");
            }
        }finally{
            // The test owns this unique temporary directory and creates only test fixture files.
            foreach(var dir in Directory.GetDirectories(root).Concat(new[]{root})){
                foreach(var file in Directory.GetFiles(dir))File.Delete(file);
                Directory.Delete(dir);
            }
        }
    }
}
