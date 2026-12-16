using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

class TestCodex {
    static DateTime now=DateTime.UtcNow;
    static string Line(string type,string rest=""){
        return "{\"timestamp\":\""+now.ToString("o")+"\",\"ordinal\":123,\"type\":\""+
            (type.StartsWith("task_") || type.StartsWith("turn_")?"event_msg":"response_item")+
            "\",\"payload\":{\"type\":\""+type+"\""+rest+"}}\n";
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
    static void Main(string[] args){
        if(args.Length==1 && args[0]=="--local"){
            string folder=Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE"),".codex","sessions");
            Console.WriteLine("Local status: "+new CodexSessions(folder).Poll(DateTime.UtcNow));
            return;
        }
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"404-codex-"+Guid.NewGuid().ToString("N"))).FullName;
        string file=Path.Combine(root,"rollout-test.jsonl");
        try{
            var watch=new CodexSessions(root);
            Action<string,string> test=(line,state)=>{
                File.AppendAllText(file,line,new UTF8Encoding(false));
                string actual=watch.Poll(now);
                Check(actual==state,"expected "+state+" / received "+actual);
            };
            test(Line("task_started"),"thinking");
            test(Line("custom_tool_call",",\"name\":\"exec\",\"input\":\"test\""),"working");
            test(Line("custom_tool_call_output",",\"output\":\""+new string('x',110000)+"\""),"thinking");
            test(Line("function_call",",\"name\":\"request_user_input_async\",\"arguments\":\"{}\""),"question");
            test(Line("function_call_output"),"question");
            test(Line("custom_tool_call"),"question");
            test(Line("message",",\"role\":\"user\",\"content\":[{\"text\":\"<send_user_message_question_reply>\"}]"),"thinking");
            test(Line("custom_tool_call",",\"call_id\":\"call_a\",\"name\":\"exec\",\"input\":\"text(await tools.permissions__request_permissions({}))\""),"approval");
            test(Line("custom_tool_call_output",",\"call_id\":\"call_b\""),"approval");
            test(Line("custom_tool_call_output",",\"call_id\":\"call_a\""),"thinking");
            test(Line("task_complete").TrimEnd(),"thinking");
            test("\n","done");
            Check(watch.Poll(now.AddSeconds(16))=="idle","done expires");
            test(Line("task_started")+Line("turn_aborted"),"idle");
            test(Line("message",",\"role\":\"assistant\",\"content\":[{\"text\":\"request_user_input_async\"}]"),"idle");
            test(Line("task_started"),"thinking");
            Check(new CodexSessions(root).Poll(now)=="thinking","recover after restart");
            Check(watch.Poll(now.AddMinutes(11))=="idle","stale session");
            Check(CodexSessions.Merge("approval","working")=="approval","hook priority");
        }finally{
            File.Delete(file);Directory.Delete(root);
        }
    }
}
