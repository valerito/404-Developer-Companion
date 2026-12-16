using System;

// A HELLO proves traffic from the board. Current firmware also echoes the
// sequence number of the last telemetry packet it actually parsed. Sequence
// numbers are for liveness only and have no authority over BOOT or a reset.
internal sealed class UsbWatch {
    int sequence=Environment.TickCount & 0x3fffffff, sent, lastHello, lastEcho;
    internal bool HasEcho {get;private set;}
    internal bool Verified {get{return !HasEcho || (lastEcho>0 && sent-lastEcho<4);}}
    internal void Clear(){
        sent=lastHello=lastEcho=0;HasEcho=false;
    }
    internal void Hello(){lastHello=sent;}
    internal int Send(){
        if(sequence==int.MaxValue){sequence=0;Clear();}
        sent++;return ++sequence;
    }
    internal void Echo(string s){
        int n;
        if(!int.TryParse(s,out n) || n<0)return;
        HasEcho=true;
        // An old reply must not keep an otherwise dead connection alive.
        int lag=sequence-n;
        if(n>0 && lag>=0 && lag<4 && lag<sent)lastEcho=Math.Max(lastEcho,sent-lag);
    }
    internal bool Expired(){return sent-lastHello>=5 || (HasEcho && sent-lastEcho>=5);}
    internal static bool Test(){
        var w=new UsbWatch();
        w.Hello();w.Echo("0");if(w.Verified)return false;
        int n=w.Send();
        w.Echo(n.ToString());if(!w.Verified)return false;
        for(int i=0;i<5;i++){w.Send();w.Hello();w.Echo(n.ToString());}
        if(!w.Expired() || w.Verified)return false;
        w.Clear();w.Echo(n.ToString());if(w.Verified)return false;
        w.Echo(w.Send().ToString());if(!w.Verified)return false;
        for(int i=0;i<5;i++)w.Echo(w.Send().ToString());
        if(!w.Expired())return false;
        w.Clear();
        for(int i=0;i<10;i++){w.Hello();w.Send();}
        return w.Verified && !w.Expired() && !w.HasEcho;
    }
}
