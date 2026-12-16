// UI Automation integration test. Only exposes synthetic button labels.
using System;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

class DesktopCards {
    [STAThread] static int Main(){
        if(!DesktopAlerts.Test())return 2;
        int result=1;
        using(var form=new Form{Text="404 | Test",Width=600,Height=140,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,Opacity=0.01}){
            var row=new FlowLayoutPanel{Dock=DockStyle.Fill};
            row.Controls.Add(new Button{AutoSize=true,Text="Rechazar Esc"});
            row.Controls.Add(new Button{AutoSize=true,Text="Permitir en esta sesión Ctrl ↵"});
            form.Controls.Add(row);
            form.Shown+=(s,e)=>{
                IntPtr handle=form.Handle;
                var worker=new Thread(()=>{
                    try {
                        var method=typeof(DesktopAlerts).GetMethod("ReadButtons",BindingFlags.NonPublic|BindingFlags.Static);
                        var args=new object[]{handle,0};
                        bool found=(bool)method.Invoke(null,args);
                        Console.WriteLine("Fixture buttons: "+args[1]+" / alert: "+found);
                        if(found && (int)args[1]==2)result=0;
                    } catch(Exception ex){Console.WriteLine(ex);}
                    finally{form.BeginInvoke((Action)form.Close);}
                });
                worker.IsBackground=true;worker.SetApartmentState(ApartmentState.MTA);worker.Start();
            };
            var timer=new System.Windows.Forms.Timer{Interval=8000};
            timer.Tick+=(s,e)=>form.Close();timer.Start();
            Application.Run(form);timer.Dispose();
        }
        return result;
    }
}
