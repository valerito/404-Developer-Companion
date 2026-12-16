using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal static partial class Integrations {
    static bool OwnCommand(object value,string expected){
        var h=value as Map;
        object cmd,type;
        return h!=null && h.TryGetValue("type",out type) && "command".Equals(type)
            && h.TryGetValue("command",out cmd) && Same(cmd as string,expected);
    }
    internal static void RemoveJson(string file,string exe,bool codex){
        if(!File.Exists(file))return;
        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("No se modificó el enlace "+file);
        byte[] before=File.ReadAllBytes(file);
        var config=Json.DeserializeObject(Utf8.GetString(before).TrimStart('\uFEFF')) as Map;
        if(config==null)throw new IOException("No se reconoce "+file);
        string cmd=Command(exe,codex?"--hook codex":"--hook claude");
        bool changed=false;
        if(config.ContainsKey("hooks")){
            var hooks=config["hooks"] as Map;
            if(hooks==null)throw new IOException("No se reconoce hooks en "+file);
            foreach(string name in Events){
                if(!hooks.ContainsKey(name))continue;
                var groups=hooks[name] as object[];
                if(groups==null)throw new IOException("No se reconoce "+name);
                var kept=new List<object>();
                bool edited=false;
                foreach(var obj in groups){
                    var group=obj as Map;
                    var entries=group!=null && group.ContainsKey("hooks")?group["hooks"] as object[]:null;
                    if(entries==null){kept.Add(obj);continue;}
                    var remaining=entries.Where(x=>!OwnCommand(x,cmd)).ToArray();
                    if(remaining.Length==entries.Length){kept.Add(obj);continue;}
                    changed=edited=true;
                    if(remaining.Length!=0){group["hooks"]=remaining;kept.Add(group);}
                }
                if(edited){if(kept.Count==0)hooks.Remove(name);else hooks[name]=kept.ToArray();}
            }
            if(changed && hooks.Count==0)config.Remove("hooks");
        }
        if(!codex && config.ContainsKey("statusLine") && OwnCommand(config["statusLine"],Command(exe,"--usage"))){
            config.Remove("statusLine");changed=true;
        }
        if(changed)Save(file,before,config);
    }
    // Only the exact blocks written by the original 404 setup are eligible.
    internal static void RemoveLegacy(string file,string exe){
        if(!File.Exists(file))return;
        string command=Command(exe,"--hook codex");
        if(ExistingToml(file,command).Count==0)return;
        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new IOException("Enlace en "+file);
        var before=File.ReadAllBytes(file);
        string source=Utf8.GetString(before);
        const string marker="# Null404 - actividad local por USB";
        int pos=source.IndexOf(marker,StringComparison.Ordinal);
        if(pos<0)throw new IOException("Revisa las entradas manuales de Null404 en "+file);
        string prefix=source.Substring(0,pos), section=source.Substring(pos);
        foreach(string name in Events){
            string eventKey=Regex.Escape(name);
            string pattern=@"(?m)^\[\[hooks\."+eventKey+@"\]\]\r?\n\[\[hooks\."+eventKey+
                @"\.hooks\]\]\r?\ntype = 'command'\r?\ncommand = '"+Regex.Escape(command)+
                @"'\r?\ntimeout = (?:5|40)(?:\r?\n|$)(?=(?:[ \t]*\r?\n)*(?:\[|\z))";
            section=Regex.Replace(section,pattern,"");
        }
        string updated=prefix+section.Substring(marker.Length).TrimStart('\r','\n');
        if(updated.IndexOf(command,StringComparison.OrdinalIgnoreCase)>=0 ||
           updated.IndexOf("Null404.exe\" --hook codex",StringComparison.OrdinalIgnoreCase)>=0)
            throw new IOException("Hay entradas de Null404 personalizadas. Revísalas en "+file);
        if(section==source.Substring(pos))throw new IOException("Revisa "+file);
        ReplaceSettings(file,before,updated);
    }
    internal static void RemoveAgents(string exe){
        string codex=Home("CODEX_HOME",".codex");
        RemoveLegacy(Path.Combine(codex,"config.toml"),exe);
        RemoveJson(Path.Combine(codex,"hooks.json"),exe,true);
        RemoveJson(Path.Combine(Home("CLAUDE_CONFIG_DIR",".claude"),"settings.json"),exe,false);
    }
}
