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

internal static partial class Integrations {
    internal static readonly string[] Events={"UserPromptSubmit","PreToolUse","PermissionRequest","PostToolUse","Stop"};
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    internal static string Home(string variable,string folder) {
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
    // Older versions may have registered Null in TOML. Setup leaves config.toml untouched.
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
        ReplaceSettings(file,before,content);
    }
    static void ReplaceSettings(string file,byte[] before,string content){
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
}
