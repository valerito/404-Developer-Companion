#pragma once
// Draw at 160x86. The display driver doubles each pixel in both axes.
int petLevel(){return min(99,1+experience/20);}
void deskMonitor(String mode){
  box(9,24,44,30,DARK);box(11,26,40,25,0x214b);
  box(28,54,6,5,MUTED);box(19,59,24,2,MUTED);
  int t=now/140;
  if(mode=="sleep"){box(11,26,40,25,BG);box(47,52,2,1,GOLD);}
  else if(mode=="web"){
    box(11,26,40,4,MUTED);box(13,27,6,2,WHITE);
    box(13,32,14,16,LILAC);box(16,35,8,7,0x808f);
    for(int k=0;k<4;k++)box(29,33+k*4,20-(k+t/4)%4*3,2,k==0?GOLD:WHITE);
    box(23+t%18,43,3,5,DARK);box(24+t%18,44,2,2,WHITE);
  }else if(mode=="code"){
    for(int k=0;k<6;k++){
      int x=13+(k%3)*3;
      box(x,28+k*4,k==5?2+(t%23):26-k*3,2,k%3==0?LILAC:k%3==1?MINT:GOLD);
    }
  }else if(mode=="music"){
    for(int i=0;i<7;i++){int h=3+((i*3+t)%8)*2;box(14+i*5,49-h,3,h,i%2?MINT:LILAC);}
  }else if(mode=="git"){
    box(20,30,2,17,MUTED);box(33,34,2,10,MINT);
    screen.drawLine(21,30,34,34,MINT);screen.drawLine(21,47,34,44,MINT);
    for(int y:{30,38,46})box(19,y-1,4,4,GOLD);
    box(32,34+t%10,4,3,MINT);
  }else if(mode=="art"){
    for(int i=0;i<5;i++)box(14+i*7,29,5,4,i%2?GOLD:MINT);
    screen.fillCircle(25,41,6,LILAC);box(30,37,9,10,0xfb79);box(16+t%28,46,3,3,WHITE);
  }else if(mode=="shell"){
    label(14,29,"$ git",MINT);label(14,41,t%4<2?">_":">",WHITE);
  }else{
    label(15,30,mode=="chat"?"...":mode=="rest"?"BRB":mode=="ai"?"AI":">404",MINT);
    box(15,43,5+t%26,2,LILAC);
  }
}
void mug(int x,int y){
  box(x+11,y+2,5,7,WHITE);box(x+12,y+4,2,3,PANEL);
  box(x,y,12,12,WHITE);box(x+1,y+1,10,2,0x622c);box(x+4,y+6,4,3,RED);
  for(int i=0;i<3;i++)box(x+2+i*3,y-3-(now/190+i*2)%9,2,3,MUTED);
}
void sleepingCat(){
  int breath=(now/900)%2;
  screen.fillRoundRect(58,38-breath,54,22+breath,10,DARK);
  box(65,36,32,21,0x296a);
  for(int i=0;i<9;i++){
    box(65,28+i,i+1,1,0x296a);box(96-i,28+i,i+1,1,0x296a);
  }
  box(69,44,8,2,MINT);box(86,44,8,2,MINT);box(79,48,4,2,0xfbf4);
  screen.fillRoundRect(58,51,58,11,4,LILAC);
  for(int i=0;i<5;i++)box(64+i*11,52,3,9,0x8398);
  label(101,32-(now/250)%5,"z",WHITE);label(110,19-(now/300)%4,"Z",LILAC,2);
}
void glasses(int y){
  for(int x:{65,88}){
    screen.drawRect(x,y+13,17,11,GOLD);screen.drawRect(x+1,y+14,15,9,GOLD);
    box(x+3,y+15,2,2,WHITE);
  }
  box(81,y+16,8,2,GOLD);
}
void room(){
  String mode=online?activity:"offline";
  bool snooze=mode=="sleep";
  bool drinking=note.length() && now-noteAt<5500 && (note.startsWith("Cafe") || note.startsWith("Ahora"));
  bool done=codex=="done" || claude=="done";
  bool party=reward || done;
  bool hot=online && cpu>=85;
  bool clutter=online && ram>=90;
  int phase=(now/150)%2;
  int hour=pcTime.substring(0,2).toInt();
  bool night=online && (hour>=22 || hour<6);
  for(int i=0;i<5;i++)box(0,14+i*10,160,10,(night || snooze?0x1085:0x294e)+i*0x21);
  // Window with a sun or a crescent moon.
  box(123,18,32,28,DARK);box(125,20,28,24,night || snooze?0x1990:0x54dc);
  screen.fillCircle(144,28,5,GOLD);
  if(night || snooze){screen.fillCircle(142,26,4,0x1990);box(129,25,2,2,WHITE);}
  else box(126+(now/750)%11,36,14,3,WHITE);
  box(137,20,2,24,DARK);box(125,32,28,2,DARK);
  box(0,61,160,5,0xa431);box(0,66,160,4,0x622c);
  deskMonitor(mode);
  if(snooze && !drinking && !party && !waiting) sleepingCat();
  else{
    bool keying=mode=="code" || mode=="shell" || mode=="git";
    int y=22-((party?5:mode=="music"?3:keying?1:0)*phase);
    cat(64,y);
    if(mode=="web" || mode=="git")glasses(y);
    if(mode=="music" || mode=="chat"){
      box(65,y-3,40,4,LILAC);
      for(int x:{60,103}){box(x,y,6,18,LILAC);box(x-1,y+11,8,11,GOLD);}
      if(mode=="music"){
        for(int i=0;i<2;i++){
          int x=113+i*8,h=37-(now/150+7*i)%12;
          box(x,h,2,9,MINT);box(x-3,h+7,4,3,MINT);box(x,h,5,2,MINT);
        }
      }else{
        box(99,y+21,10,2,MUTED);box(96,y+20,4,4,WHITE);
        box(8,15,33,12,WHITE);box(18,26,4,3,WHITE);
        for(int i=0;i<3;i++)box(15+i*8,19+((now/230)%3==i?0:2),3,3,BG);
      }
    }
    if(mode=="art"){
      box(69,y-2,33,6,RED);box(78,y-5,15,4,RED);
      int x=57+(now/200)%5;
      screen.drawLine(70,56,x,36,GOLD);box(x-1,33,4,6,MINT);
    }
    if(keying){
      box(52,57,51,7,DARK);box(54,58,47,4,MUTED);
      for(int i=0;i<10;i++)box(55+i*5,58,3,2,i==(now/130)%10?MINT:PANEL);
      for(int i=0;i<2;i++){
        int h=51+((i+phase)%2)*4;
        box(63+i*22,h,11,6,0x39cc);box(65+i*22,h+4,7,2,WHITE);
      }
    }
    if(hot)for(int i=0;i<3;i++)box(55+i*3,29+(now/90+i*7)%17,2,4,BLUE);
    if(clutter)for(int i=0;i<5;i++)box(4+i%2*4,58-3*i,16,3,i%2?GOLD:WHITE);
  }
  if(drinking || mode=="rest")mug(94,42+phase*3);else mug(132,49);
  if(mode=="ai" || busy || waiting){
    robot(119,28,busy?"working":"thinking",claude!="idle"?LILAC:MINT);
    if(codex!="idle" && claude!="idle")robot(24,30,codex,MINT);
  }
  if(waiting)label(145,18,"!",GOLD,2);
  if(party)for(int i=0;i<18;i++)
    box((i*37+now/140)%158,15+(i*19+now/60)%44,3,3,i%2?GOLD:MINT);
  bool alt=now/6500%2;
  String s="Un bug salvaje aparece";
  if(mode=="offline")s=alt?"Esperando USB...":"Doble clic para cafe";
  else if(mode=="off")s="Actividad desactivada";
  else if(mode=="code")s=alt?"Solo era un div...":"Un console.log y listo";
  else if(mode=="shell")s=alt?"sudo dame cafe":"Eso compila, seguro";
  else if(mode=="web")s=alt?"Otra tab mas?":"Leyendo la doc, eh?";
  else if(mode=="chat")s=alt?"Tienes un minutito?":"Estabas en mute";
  else if(mode=="ai")s=alt?"Senior Prompt Engineer":"Consultando al oraculo";
  else if(mode=="music")s="Lo-fi para compilar";
  else if(mode=="git")s="Que nadie toque main";
  else if(mode=="art")s="Dos pixeles a la izq.";
  else if(mode=="rest")s="Pausa para cafe";
  else if(snooze)s="Zzz... sin incidencias";
  else s=alt?"Ya es viernes?":"Doble clic para cafe";
  if(!snooze){
    if(night && alt)s="A estas horas, jefe?";
    if(clutter)s="RAM llena. Otra tab?";
    if(hot)s="CPU caliente. Socorro!";
    if(busy)s="Hoy programa la IA";
    if(done)s="Turno listo. Revisalo!";
    if(failed)s="En mi maquina funciona";
  }
  if(note.length() && now-noteAt<5500)s=note;
  if(waiting)s=cxQuestion?"Codex te pregunta!":"La IA pide permiso!";
  center(74,s,failed?RED:waiting?GOLD:MINT);
  label(47,3,"LV"+String(petLevel()),GOLD);
  bar(76,4,38,(experience%20)*5,MINT);
}
