using System;
using System.IO.Ports;
using System.Windows.Forms;
using System.Text.RegularExpressions;

partial class Companion {
    // A boot-specific token prevents a confirmation left open on one device
    // from applying to the next boot or to a different device on the same COM.
    sealed class SaveStatus {
        internal string Boot;
        internal bool OK,Pending;
        internal int Cups,Focus,XP,Commits;
        internal DateTime Seen;
        internal static SaveStatus Parse(string line){
            string[] a=line.Split(' ');
            if(a.Length!=9 || a[0]!="SAVE1" || !Regex.IsMatch(a[1],"^[0-9a-f]{16}$"))return null;
            var s=new SaveStatus{Boot=a[1],OK=a[2]=="1",Pending=a[3]=="1",Seen=DateTime.UtcNow};
            if(!s.OK && a[2]!="0" || !s.Pending && a[3]!="0" || (a[8]!="0" && a[8]!="1"))return null;
            if(!int.TryParse(a[4],out s.Cups) || s.Cups<0 || s.Cups>9999 ||
               !int.TryParse(a[5],out s.Focus) || s.Focus<0 ||
               !int.TryParse(a[6],out s.XP) || s.XP<0 || s.XP>9999 ||
               !int.TryParse(a[7],out s.Commits) || s.Commits<0)return null;
            return s;
        }
        internal string Counts {
            get{return Cups+" cafés · "+Focus+" Pomodoros · "+XP+" XP · "+Commits+" commits";}
        }
    }
    SaveStatus progress;
    string planBoot;
    bool desiredPlan;
    DateTime deadline;
    const string ProgressTitle="404 · Progreso de Null";
    bool CurrentSave(){
        return ready && link.Verified && progress!=null && (DateTime.UtcNow-progress.Seen).TotalSeconds<4;
    }
    void PlanResult(string text,bool success){
        planBoot=null;
        icon.ShowBalloonTip(7000,ProgressTitle,text,success?ToolTipIcon.Info:ToolTipIcon.Warning);
    }
    void SaveReceived(string line){
        SaveStatus next=SaveStatus.Parse(line);
        if(next==null)return;
        progress=next;
        if(planBoot==null)return;
        if(progress.Boot!=planBoot || !progress.OK){
            PlanResult("No se pudo confirmar el cambio. Revisa el menú de 404.",false);
        }else if(progress.Pending==desiredPlan){
            PlanResult(desiredPlan?"Borrado programado para el próximo encendido. Puedes cancelarlo desde la bandeja.":
                "Borrado cancelado. Se conserva el progreso.",true);
        }
    }
    void ProgressMenu(ContextMenuStrip menu){
        menu.Items.Add(new ToolStripSeparator());
        bool connected=CurrentSave();
        menu.Items.Add(usbMessage).Enabled=false;
        if(connected)menu.Items.Add(progress.Counts).Enabled=false;
        if(connected && !progress.OK)menu.Items.Add("No se pudo guardar en la placa").Enabled=false;
        if(connected && progress.Pending)menu.Items.Add("Borrado pendiente al reiniciar").Enabled=false;
        var item=new ToolStripMenuItem(planBoot!=null?"Esperando confirmación de Null…":
            connected && progress.Pending?"Cancelar borrado…":"Borrar progreso al reiniciar…");
        item.Enabled=connected && progress.OK && planBoot==null;
        item.Click+=(o,args)=>ConfirmPlan();
        menu.Items.Add(item);
        menu.Items.Add(new ToolStripSeparator());
    }
    void ConfirmPlan(){
        if(!CurrentSave() || !progress.OK || planBoot!=null)return;
        var before=progress;
        var connection=port;
        string text=before.Pending?"¿Cancelar el borrado y conservar tu progreso?":
            "¿Empezar de cero al volver a encender Null?\n\n"+before.Counts+
            "\n\nSe reiniciarán los contadores de la mascota, el nivel y el brillo. Verás la presentación una vez. "+
            "Se conservan la microSD, el historial de Git y los ajustes de Windows.\n\nPuedes cancelarlo desde este menú antes de reiniciar.";
        if(MessageBox.Show(text,ProgressTitle+" · "+chosen,MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        if(!CurrentSave() || !progress.OK || port!=connection || progress.Boot!=before.Boot ||
           progress.Pending!=before.Pending || planBoot!=null || Activity.Locked){
            MessageBox.Show("Ha cambiado la conexión o el estado de Null. Vuelve a abrir el menú.",ProgressTitle);return;
        }
        try{
            planBoot=before.Boot;desiredPlan=!before.Pending;deadline=DateTime.UtcNow.AddSeconds(5);
            port.WriteLine(Json.Serialize(new {boot=planBoot,planReset=desiredPlan?1:0}));
        }catch(Exception){PlanResult("No se pudo confirmar la operación por USB.",false);}
    }
    static bool ProgressTests(){
        var status=SaveStatus.Parse("SAVE1 0123456789abcdef 1 1 8 3 12 4 0");
        return status!=null && status.Pending && status.OK && status.Cups==8 &&
            SaveStatus.Parse("SAVE1 wrong 1 1 8 3 12 4 0")==null &&
            SaveStatus.Parse("SAVE1 0123456789abcdef 1 3 8 3 12 4 0")==null;
    }
}
