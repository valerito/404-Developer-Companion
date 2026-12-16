using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Companion {
    GuildWindow guild;
    void OpenGuild(bool guide){
        if(guild==null || guild.IsDisposed){
            guild=new GuildWindow();
            guild.Icon=icon.Icon;
            guild.Preview+=()=>{
                if(!CurrentSave())return;
                try{port.WriteLine(Json.Serialize(new {levelDemo=progress.Boot}));}
                catch(Exception){MessageBox.Show("No se pudo enviar la prueba por USB.","404");}
            };
        }
        guild.SelectPage(guide);
        guild.RefreshSave(CurrentSave()?progress:null,usbMessage);
        if(!guild.Visible)guild.Show();
        if(guild.WindowState==FormWindowState.Minimized)guild.WindowState=FormWindowState.Normal;
        guild.Activate();
    }
    void UpdateGuild(){
        if(guild!=null && !guild.IsDisposed)guild.RefreshSave(CurrentSave()?progress:null,usbMessage);
    }
    sealed class GuildWindow:Form {
        internal event Action Preview;
        static readonly Color Ink=Color.FromArgb(19,17,34),Panel=Color.FromArgb(36,32,58),
            TextColor=Color.FromArgb(250,248,255),Muted=Color.FromArgb(189,182,214),
            Mint=Color.FromArgb(122,243,203),Gold=Color.FromArgb(255,208,112),
            Lilac=Color.FromArgb(196,166,255),Track=Color.FromArgb(65,57,90);
        static readonly int[] Levels={1,5,15,30,50,75,99};
        static readonly string[] Ranks={"Becario","Junior","Senior","Arquitecto","Maestro","Leyenda","Gato mítico"};
        static readonly int[,] Goals={{3,10,30},{1,5,20},{1,10,50}};
        static readonly string[,] Badges={{"Barista","Doble carga","Café infinito"},
            {"Sin distracciones","Modo monje","Maestro zen"},{"Primera rama","Revisor","Guardián de main"}};
        static readonly string[] Tracks={"Cafés","Pomodoros","Commits"};
        readonly Button medals,guide,evolution,preview;
        bool reading,connected,looks;
        SaveStatus data;
        string linkText;
        internal GuildWindow(){
            Text="404  /  Ficha de Null";
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(636,552);
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            BackColor=Ink;DoubleBuffered=true;
            medals=Tab("Medallas",24,224,112);
            guide=Tab("Guía de XP",145,224,120);
            evolution=Tab("Evolución",274,224,124);
            evolution.Click+=(s,e)=>SelectLooks();
            preview=Tab("Probar subida en Null",414,224,198);
            medals.Click+=(s,e)=>SelectPage(false);guide.Click+=(s,e)=>SelectPage(true);
            preview.Enabled=false;
            preview.Click+=(s,e)=>{if(connected && Preview!=null)Preview();};
            SelectPage(false);
        }
        Button Tab(string text,int x,int y,int w){
            var b=new Button{Text=text,Left=x,Top=y,Width=w,Height=35,FlatStyle=FlatStyle.Flat,
                ForeColor=Mint,BackColor=Panel,Cursor=Cursors.Hand,
                Font=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel)};
            b.FlatAppearance.BorderSize=0;
            Controls.Add(b);return b;
        }
        internal void SelectPage(bool help){
            reading=help;looks=false;
            evolution.BackColor=Panel;evolution.ForeColor=Muted;
            medals.BackColor=help?Panel:Lilac;guide.BackColor=help?Lilac:Panel;
            medals.ForeColor=help?Muted:Ink;guide.ForeColor=help?Ink:Muted;
            Invalidate();
        }
        internal void SelectLooks(){
            SelectPage(false);looks=true;
            medals.BackColor=Panel;medals.ForeColor=Muted;
            evolution.BackColor=Lilac;evolution.ForeColor=Ink;
            Invalidate();
        }
        internal void RefreshSave(SaveStatus s,string state){
            if(linkText==state && connected==(s!=null) && (s==null || (data.Counts==s.Counts && data.OK==s.OK && data.Pending==s.Pending)))return;
            linkText=state;connected=s!=null;preview.Enabled=connected;
            if(connected)data=s;
            Invalidate();
        }
        static void Rect(Graphics g,Color c,int x,int y,int w,int h){
            if(w<=0 || h<=0)return;
            using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
        }
        static void Word(Graphics g,string s,int x,int y,float size,Color c,bool bold=false,bool mono=false){
            using(var font=new Font(mono?"Consolas":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(c))g.DrawString(s,font,brush,x,y,StringFormat.GenericTypographic);
        }
        static void Star(Graphics g,int x,int y,int r,Color c){
            Rect(g,c,x-r,y,2*r+2,2);Rect(g,c,x,y-r,2,2*r+2);
            if(r>4)Rect(g,TextColor,x-1,y-1,4,4);
        }
        static readonly string[] Outfits={"Credencial","Pañuelo","Pajarita","Traje de planos","Capa lunar","Manto de fuego","Aura astral"};
        static readonly string[] Pixels=new string[91];
        static readonly string Tails;
        static readonly Color[] Palette={Ink,Ink,Color.FromArgb(65,62,99),Color.FromArgb(251,156,157),Mint,Lilac,Gold,
            TextColor,Color.FromArgb(248,66,79),Color.FromArgb(69,211,255),Color.FromArgb(255,136,51),
            Color.FromArgb(37,76,138),Color.FromArgb(183,246,255)};
        static GuildWindow(){
            using(var file=typeof(GuildWindow).Assembly.GetManifestResourceStream("looks.h"))
            using(var reader=new StreamReader(file)){
                string source=reader.ReadToEnd();
                var rows=Regex.Matches(source,"\"([.0-9a-c]{14})\"");
                Tails=Regex.Match(source,"\"([0-9a-c]{7})\"").Groups[1].Value;
                if(rows.Count!=Pixels.Length || Tails.Length!=7)throw new InvalidDataException("Null artwork");
                for(int n=0;n<rows.Count;n++)Pixels[n]=rows[n].Groups[1].Value;
            }
        }
        internal static bool CheckLooks(){
            return Pixels.Length==Ranks.Length*13 && Tails.Length==Ranks.Length;
        }
        static Color Pixel(char c,int rank){
            if(rank==6 && c=='4')return Ink;
            return Palette[c<='9'?c-'0':c-'a'+10];
        }
        static void Sprite(Graphics g,int rank,int x,int y,int z){
            Rect(g,Ink,x+11*z,y+11*z,6*z,2*z);
            Rect(g,Ink,x+16*z,y+8*z,2*z,5*z);
            Rect(g,Pixel(Tails[rank],rank),x+16*z,y+8*z,2*z,z);
            for(int i=0;i<13;i++)for(int j=0;j<14;j++){
                char c=Pixels[rank*13+i][j];
                if(c!='.')Rect(g,Pixel(c,rank),x+z*j,y+i*z,z,z);
            }
            if(rank>=5)Star(g,x+15*z,y+4*z,z-1,rank==6?Mint:Gold);
        }
        static void Portrait(Graphics g,int earned,int rank){
            using(var bg=new LinearGradientBrush(new Point(24,56),new Point(166,202),
                Color.FromArgb(53,45,104),Color.FromArgb(37,71,91)))g.FillRectangle(bg,24,56,148,148);
            for(int i=0;i<36;i++)Rect(g,i%2==0?Lilac:Mint,30+i*53%132,62+i*43%99,2,2);
            Star(g,44,86,5,Gold);Star(g,130,73,3,Lilac);Star(g,152,125,4,Mint);
            Rect(g,Ink,24,177,148,27);Rect(g,Track,24,175,148,4);
            Rect(g,Lilac,48,175,96,3);
            Sprite(g,rank,49,97,6);
            if(earned>=3){Rect(g,Gold,33,160,14,15);Rect(g,Mint,39,144,3,16);Rect(g,Mint,32,146,8,7);Rect(g,Mint,42,141,7,9);}
            if(earned>=6){Rect(g,Gold,147,151,15,13);Rect(g,Gold,153,163,4,10);Rect(g,Gold,149,172,13,3);}
            if(earned==9){Rect(g,Gold,73,92,36,9);for(int i=0;i<3;i++)Rect(g,Gold,73+15*i,82,6,12);}
        }
        static void Medal(Graphics g,int x,int y,Color color,bool unlocked){
            var c=unlocked?color:Track;
            Rect(g,c,x+2,y,7,10);Rect(g,c,x+13,y,7,10);
            Rect(g,c,x+4,y+7,14,17);Rect(g,c,x+1,y+10,20,11);
            Rect(g,Panel,x+6,y+11,10,9);
            if(unlocked)Star(g,x+10,y+15,3,c);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            Graphics g=e.Graphics;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            int[] n=data==null?new int[3]:new[]{data.Cups,data.Focus,data.Commits};
            int xp=data==null?0:data.XP,lvl=Math.Min(99,1+xp/20),rank=0,earned=0;
            while(rank<6 && lvl>=Levels[rank+1])rank++;
            for(int i=0;i<3;i++)for(int j=0;j<3;j++)if(n[i]>=Goals[i,j])earned++;
            Star(g,31,27,6,Mint);
            Word(g,"404   /   GREMIO DE NULL",49,19,15,Muted,true,true);
            string status=connected && !data.OK?"Error al guardar":connected && data.Pending?"Borrado pendiente":linkText;
            Word(g,status,397,17,14,connected && data.OK && !data.Pending?Mint:Gold,true);
            Rect(g,Panel,24,56,588,148);
            Portrait(g,earned,rank);
            if(data!=null){
                Word(g,earned+" / 9 MEDALLAS",46,184,13,Lilac,true,true);
                Word(g,connected?"Null":"Última ficha",194,67,30,TextColor,true);
                Word(g,Ranks[rank],connected?268:385,78,17,Lilac,true);
                Word(g,"NV "+lvl.ToString("00"),509,75,22,Gold,true,true);
                Word(g,xp+" XP en total",195,115,15,TextColor,true);
                Word(g,lvl==99?"Nivel máximo":(20-xp%20)+" XP para subir",451,115,15,Mint,true);
                for(int i=0;i<20;i++)Rect(g,i<xp%20 || lvl==99?Mint:Track,196+i*19,143,16,10);
                Word(g,rank==6?"Has alcanzado el último rango.":"Siguiente rango   /   "+Ranks[rank+1]+" en el nivel "+Levels[rank+1],195,167,14,Muted);
            }else{
                Word(g,"Null está de viaje",195,89,25,TextColor,true);
                Word(g,linkText.StartsWith("Sin respuesta")?"Reconecta el cable si el aviso persiste.":
                    linkText.StartsWith("Sin acceso")?"Cierra otros programas que usen el puerto.":
                    linkText.StartsWith("Sin ficha")?"Actualiza el firmware de Null.":
                    "Conecta la placa para consultar su ficha.",195,134,15,Muted);
            }
            if(looks){
                for(int i=0;i<7;i++){
                    int x=24+(i%4)*149,y=277+(i/4)*124;
                    bool here=data!=null && i==rank;
                    Rect(g,here?Track:Panel,x,y,141,116);
                    if(here)Rect(g,Mint,x,y,141,3);
                    Word(g,"NV "+Levels[i],x+9,y+9,12,here?Mint:Gold,true,true);
                    if(data!=null && i<=rank)Star(g,x+125,y+15,4,Mint);
                    Sprite(g,i,x+49,y+24,3);
                    Word(g,Ranks[i],x+10,y+69,15,TextColor,true);
                    Word(g,Outfits[i],x+10,y+91,13,Muted);
                }
                Star(g,480,425,5,Mint);
                Word(g,"Desbloqueado",495,416,13,Mint,true);
                Word(g,"Null cambia al",476,451,14,Muted);
                Word(g,"subir de rango.",476,470,14,Muted);
                Word(g,"La corona se gana con las 9 medallas y se conserva al cambiar de aspecto.",24,526,13,Muted);
            }else if(reading){
                string[] titles={"Editor o terminal","Commit","Pomodoro","Medalla nueva"};
                string[] hints={"Por minuto acumulado con detección activa.","Al aumentar el contador Git con Null conectado.","Al terminar 25 minutos en la pantalla FOCUS.","Una vez por objetivo alcanzado desde la actualización."};
                int[] amounts={1,5,10,5};
                for(int i=0;i<4;i++){
                    int y=277+i*41;
                    Rect(g,Panel,24,y,588,37);
                    Word(g,"+"+amounts[i],36,y+10,15,Mint,true,true);
                    Word(g,titles[i],79,y+9,14,TextColor,true);
                    Word(g,hints[i],222,y+10,13,Muted);
                }
                Word(g,"20 XP por nivel   /   99 niveles",24,454,16,Gold,true);
                Word(g,"1 Becario  ·  5 Junior  ·  15 Senior  ·  30 Arquitecto  ·  50 Maestro  ·  75 Leyenda  ·  99 Gato mítico",24,482,13,TextColor);
                Word(g,"Doble pulsación en NULL para dar café. La prueba de subida no modifica tu ficha.",24,516,14,Muted);
            }else{
                Word(g,"OBJETIVOS",24,279,14,Muted,true,true);
                Word(g,data==null?"— / 9":earned+" / 9",548,279,15,Gold,true,true);
                for(int i=0;i<3;i++){
                    int y=307+i*62;
                    Rect(g,Panel,24,y,588,56);
                    Word(g,Tracks[i],36,y+7,14,Muted,true);
                    Word(g,data==null?"—":n[i].ToString(),36,y+26,17,TextColor,true,true);
                    for(int j=0;j<3;j++){
                        int x=148+j*154;bool owned=n[i]>=Goals[i,j];
                        Color tint=j==0?Mint:j==1?Lilac:Gold;
                        Medal(g,x,y+14,tint,owned);
                        Word(g,Badges[i,j],x+28,y+9,13,owned?tint:TextColor,true);
                        Word(g,owned?"Conseguida":(data==null?"—":n[i].ToString())+" / "+Goals[i,j],x+28,y+29,13,Muted);
                    }
                }
                Word(g,"Decoración de la habitación",24,505,14,Lilac,true);
                Word(g,"3  Planta         6  Copa         9  Corona",251,504,15,TextColor,true,true);
            }
        }
    }
}
