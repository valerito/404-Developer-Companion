using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

// Read-only fallback for local Codex clients that write session events without
// running hooks. Never sends a decision or copies conversation data into events.
internal sealed class CodexSessions {
    readonly string folder;
    readonly object gate=new object();
    readonly HashSet<string> changed=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,Turn> files=new Dictionary<string,Turn>(StringComparer.OrdinalIgnoreCase);
    readonly byte[] block=new byte[32768];
    volatile bool enabled;
    volatile string status="idle";
    FileSystemWatcher watcher;
    DateTime nextScan;
    internal CodexSessions(string path){folder=path;}
    internal string Status {get{return enabled?status:"idle";}}
    internal void Enable(bool value){enabled=value;if(!value)status="idle";}
    internal static string Merge(string hook,string local){
        if(hook=="approval" || local=="approval" || local=="question")return "approval";
        if(local=="idle")return hook;
        if(local=="thinking" && hook=="working")return hook;
        return local;
    }

    internal sealed class Turn {
        static readonly Regex Header=new Regex(
            "^\\{\"timestamp\":\"([0-9T.:+Z-]+)\",(?:\"ordinal\":[0-9]+,)?\"type\":\"(event_msg|response_item)\",\"payload\":\\{\"type\":\"([a-z_]+)\"");
        static readonly Regex Tool=new Regex("\"name\":\"([a-zA-Z0-9_.-]+)\"");
        static readonly Regex Id=new Regex("\"call_id\":\"([a-zA-Z0-9_-]+)\"");
        static readonly Regex Permission=new Regex(@"(?:^|[\s(])tools\.permissions__request_permissions\s*\(");
        internal long Offset;
        internal DateTime Updated;
        internal long Length;
        string state="idle",permissionId;
        DateTime stamp,askAt,permitAt;
        bool asked,permission;
        internal void Event(string line){
            var m=Header.Match(line);
            DateTime time;
            if(!m.Success || !DateTime.TryParse(m.Groups[1].Value,CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out time))return;
            string type=m.Groups[3].Value;
            if(m.Groups[2].Value=="event_msg"){
                switch(type){
                    case "task_started": case "turn_started": case "user_message":
                        asked=permission=false;state="thinking";break;
                    case "task_complete": case "task_completed": case "turn_complete": case "turn_completed":
                        asked=permission=false;state="done";break;
                    case "turn_aborted": case "task_aborted": case "shutdown_complete":
                        asked=permission=false;state="idle";break;
                    case "turn_failed": case "task_failed":
                        asked=permission=false;state="error";break;
                    case "exec_approval_request": case "apply_patch_approval_request": case "request_permissions":
                        permission=true;permitAt=time;permissionId="";break;
                    case "request_user_input":asked=true;askAt=time;break;
                    case "exec_command_begin":case "patch_apply_begin":
                        permission=false;state="working";break;
                    case "exec_command_end":case "patch_apply_end":
                        permission=false;state="thinking";break;
                    case "token_count":if(state!="working" && state!="thinking")return;break;
                    default:return;
                }
            }else{
                switch(type){
                    case "function_call":case "custom_tool_call":
                        var tool=Tool.Match(line);
                        string name=tool.Groups[1].Value;
                        if(name=="request_user_input_async" || name=="request_user_input" || name=="ask_user_question"){
                            asked=true;askAt=time;
                        }else if(name=="request_permissions" || name=="permissions__request_permissions" ||
                            (name=="exec" && Permission.IsMatch(line))){
                            permission=true;permitAt=time;permissionId=Id.Match(line).Groups[1].Value;
                        }
                        state="working";break;
                    case "function_call_output":case "custom_tool_call_output":
                        if(permission && (String.IsNullOrEmpty(permissionId) || Id.Match(line).Groups[1].Value==permissionId))
                            permission=false;
                        state="thinking";break;
                    case "reasoning":state="thinking";break;
                    case "message":
                        if(!line.Contains("\"role\":\"user\""))return;
                        if(line.Contains("\"text\":\"<send_user_message_question_reply>"))asked=false;
                        state="thinking";break;
                    default:return;
                }
            }
            stamp=time;
        }
        internal string At(DateTime now){
            if(stamp>now.AddSeconds(5) || now-stamp>TimeSpan.FromMinutes(10))return "idle";
            if(asked && now-askAt<TimeSpan.FromMinutes(10))return "question";
            if(permission && now-permitAt<TimeSpan.FromMinutes(5))return "approval";
            if((state=="done" || state=="error") && now-stamp>TimeSpan.FromSeconds(15))return "idle";
            return state;
        }
    }

    // Only decode a bounded prefix. Do not deserialize tool outputs, prompts,
    // message bodies or reasoning. Leave partial lines for the next poll.
    void Read(FileInfo file,Turn turn){
        if(turn.Length==file.Length && turn.Updated==file.LastWriteTimeUtc)return;
        using(var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            long end=stream.Length;
            long start=Math.Max(turn.Offset,end-2097152);
            stream.Position=start;
            bool skip=start!=turn.Offset;
            var prefix=new byte[640];int n=0;
            while(stream.Position<end){
                int size=stream.Read(block,0,(int)Math.Min(end-stream.Position,block.Length));
                if(size==0)break;
                for(int i=0;i<size;i++){
                    if(block[i]!=10){if(!skip && n<prefix.Length)prefix[n++]=block[i];continue;}
                    if(!skip && n>0)turn.Event(Encoding.UTF8.GetString(prefix,0,n));
                    n=0;skip=false;turn.Offset=stream.Position-size+i+1;
                }
            }
            turn.Length=end;turn.Updated=file.LastWriteTimeUtc;
        }
    }
    void Change(object sender,FileSystemEventArgs e){
        lock(gate){if(changed.Count<512)changed.Add(e.FullPath);}
    }
    internal string Poll(DateTime now){
        if(!Directory.Exists(folder))return "idle";
        if(now>=nextScan){
            nextScan=now.AddSeconds(45);
            foreach(string path in Directory.EnumerateFiles(folder,"rollout-*.jsonl",SearchOption.AllDirectories)){
                if(File.GetLastWriteTimeUtc(path)>now.AddMinutes(-11) && !files.ContainsKey(path))files[path]=new Turn();
            }
        }
        lock(gate){
            foreach(string path in changed)if(!files.ContainsKey(path))files[path]=new Turn();
            changed.Clear();
        }
        string[] rank={"idle","done","error","thinking","working","approval","question"};
        int best=0;
        foreach(string path in files.Keys.ToArray()){
            try{
                var file=new FileInfo(path);
                if(!file.Exists || file.LastWriteTimeUtc<now.AddMinutes(-11) ||
                   (file.Attributes&FileAttributes.ReparsePoint)!=0){files.Remove(path);continue;}
                var turn=files[path];
                if(file.Length<turn.Length || (file.Length==turn.Length && file.LastWriteTimeUtc!=turn.Updated))
                    files[path]=turn=new Turn();
                Read(file,turn);
                best=Math.Max(best,Array.IndexOf(rank,turn.At(now)));
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        Array.Clear(block,0,block.Length);
        return rank[best];
    }
    internal void Run(){
        while(true){
            try{
                if(!enabled){
                    if(watcher!=null){watcher.Dispose();watcher=null;}
                    files.Clear();lock(gate)changed.Clear();
                    nextScan=DateTime.MinValue;status="idle";
                }else{
                    if(watcher==null && Directory.Exists(folder)){
                        watcher=new FileSystemWatcher(folder,"rollout-*.jsonl"){IncludeSubdirectories=true,
                            NotifyFilter=NotifyFilters.LastWrite|NotifyFilters.Size|NotifyFilters.FileName};
                        watcher.Created+=Change;watcher.Changed+=Change;watcher.Renamed+=Change;
                        watcher.EnableRaisingEvents=true;
                    }
                    status=Poll(DateTime.UtcNow);
                }
            }catch(Exception){status="idle";} // Session logging is optional. USB must keep working.
            Thread.Sleep(650);
        }
    }
}
