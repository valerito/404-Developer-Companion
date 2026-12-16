#pragma once
void box(int x,int y,int w,int h,uint16_t c){screen.fillRect(x,y,w,h,c);}
void label(int x,int y,String s,uint16_t color=WHITE,int size=1){
  screen.setCursor(x,y);screen.setTextSize(size);screen.setTextColor(color);screen.print(s);
}
void center(int y,String s,uint16_t color=WHITE,int size=1){
  label((160-s.length()*6*size)/2,y,s,color,size);
}
void header(){
  box(0,0,160,14,PANEL);box(4,4,5,5,online?MINT:GOLD);
  label(14,3,titles[page],WHITE);label(124,3,pcTime,MINT);
}
void bar(int x,int y,int w,int pct,uint16_t c){
  box(x,y,w,5,PANEL);box(x,y,w*pct/100,5,c);
}
#include "looks.h"
uint16_t furColor(char code,int rank){
  const uint16_t colors[]={0,DARK,0x296a,0xfbf4,uint16_t(failed?RED:rank==6?0x4011:MINT),
      LILAC,GOLD,WHITE,0xf209,0x3e9f,0xfba2,0x1990,0xb7bf};
  return colors[Looks::index(code)];
}
void cat(int x,int y,int rank){
  const auto &sprite=Looks::sprites[rank];
  int dy=(now/(busy?170:650))%2;
  for(int j=0;j<13;j++)for(int i=0;i<14;i++){
    char k=sprite[j][i];if(k=='.')continue;
    if(j==5 && now%3800<170 && k=='4')k=rank==6?'c':rank==3?'b':'2';
    box(x+i*3,y+j*3+(j<9?dy:0),3,3,furColor(k,rank));
  }
  box(x+34,y+33,18,5,DARK);box(x+49,y+24+dy*3,5,12,DARK);
  box(x+49,y+23+dy*3,5,3,furColor(Looks::tails[rank],rank));
  if(rank>=5){
    int sx=x+44,sy=y+4+(now/200)%10;
    box(sx,sy-2,1,5,WHITE);box(sx-2,sy,5,1,rank==6?MINT:GOLD);
  }
}
void robot(int x,int y,String state,uint16_t c){
  bool active=state=="working" || state=="thinking";
  y+=active?(now/160)%3:0;
  box(x+11,y-5,2,6,MUTED);box(x+10,y-6,4,3,c);
  box(x,y,24,16,c);box(x+3,y+3,18,9,DARK);
  for(int i:{6,15})box(x+i,y+6,3,state=="idle"?1:4,c);
  box(x+5,y+16,14,4,MUTED);
  if(state=="approval")label(x+28,y-3,"!",GOLD,2);
}
#include "guildArt.h"
#include "pet.h"
void welcome(){
  uint32_t t=now-startIntro;
  if(t<16000){
    label(5,5,"404 / DIAGNOSTICO",MINT);
    const char* lines[]={"> Detectando programador","> JavaScript       OK","> CSS         WARNING","> IA              98%","> Natural          2%","> Claude     CRITICAL","> Bajando becario..."};
    for(int i=0;i<7;i++)if(t>600+i*2000)label(5,17+i*9,lines[i],i==5?RED:i==2?GOLD:WHITE);
    bar(5,81,150,t*100/16000,MINT);
  }else if(t<18600){
    int x=80+(t>17200?(int)(now/90%5)-2:0);
    screen.fillCircle(x,41,17,WHITE);screen.fillCircle(x,33,14,WHITE);
    if(t>16900)for(int i=0;i<16;i++)box(x-15+i*2,36+abs(i%6-3)*2,3,3,BG);
    center(68,"Instalando becario...",GOLD);
  }else if(t<24200){
    cat(56,7,0);center(52,"Soy Null.",MINT);
    center(64,"Alguien tendra");center(74,"que trabajar.");
  }else if(t<28000){
    center(13,"FELIZ",GOLD,2);center(37,"AMIGO INVISIBLE",WHITE);center(55,"2026",MINT,2);
  }else {
    intro=false;
    if(online)page=PET;
    else showInstallHint();
  }
}
void gallery(){
  if(!sd){center(40,"Inserta SD y reinicia");return;}
  static size_t frame=0;
  File f=SD.open(game.slot?"/null1.rgb":"/null0.rgb");
  if(!f || f.size()<FRAME){center(40,"Sube una imagen por WiFi");return;}
  frame%=f.size()/FRAME;
  f.seek(frame++*FRAME);
  if(f.read((uint8_t*)screen.getBuffer(),FRAME)!=FRAME)center(40,"Error SD",RED);
  f.close();
}
void drawPage(){
  header();
  switch(page){
    case PET:room();break;
    case AGENTS:
      robot(27,29,codex,MINT);robot(107,29,claude,LILAC);
      label(23,56,"CODEX",MINT);label(101,56,"CLAUDE",LILAC);
      label(40-codex.length()*3,70,codex);label(120-claude.length()*3,70,claude);break;
    case SYSTEM_PC:
      if(!online){center(41,"Esperando USB...");break;}
      label(7,22,"CPU   "+String(cpu)+"%");bar(7,34,146,cpu,cpu>80?RED:MINT);
      label(7,49,"RAM   "+String(ram)+"%");bar(7,61,146,ram,LILAC);break;
    case SITE:
      if(site<0){center(34,"Configura url.txt");center(49,"en Windows",MUTED);}
      else{center(25,site?"ONLINE":"FUEGO",site?MINT:RED,2);center(58,site?"HTTP correcto":"Era la cache?");}break;
    case SHEET:characterPage();break;
    case XP:badgePage();break;
    case GUIDE:guidePage();break;
    case CASINO:center(27,actions[decision],GOLD);center(60,"Doble clic para girar",MUTED);break;
    case FOCUS:{
      int left=focusing?1500-(now-focusAt)/1000:1500;
      char time[10];snprintf(time,sizeof(time),"%02d:%02d",left/60,left%60);
      center(28,time,MINT,3);center(66,focusing?"Doble clic para cancelar":"Doble clic para empezar");break;
    }
    case CLOCK_PC:center(30,pcTime,LILAC,4);center(71,"Hora del PC",MUTED);break;
    case GALLERY:gallery();break;
    case TOKENS:
      if(!online || usage[0]<0){center(38,"Activa statusLine");center(54,"en Claude Code",MUTED);break;}
      label(7,22,"IN    "+String(usage[0]),MINT);label(7,36,"OUT   "+String(usage[1]),LILAC);
      label(7,51,"Cuota 5h usada  "+(usage[2]<0?String("--"):String(usage[2])+"%"));
      if(usage[2]>=0)bar(7,65,146,min(usage[2],100),GOLD);
      break;
    case INSTALL:
      center(18,"Abre en Chrome o Edge",WHITE);
      box(8,29,144,36,PANEL);
      label(26,32,"https://nullusb.",MINT);
      label(26,43,"compsaonline-3283.",MINT);
      label(26,54,"chatgpt.site",MINT);
      center(71,"Doble clic para WiFi",GOLD);
      break;
  }
}
#include "overlay.h"
void render(){
  screen.fillScreen(BG);
  if(intro)welcome();
  else if(sendingSetup()){
    int percent=100*sentSetup/sizeof(setupExe);
    center(7,"404 / USB",MINT);cat(16,25,0);
    label(80,30,String(percent)+"%",GOLD,2);
    label(80,52,"Enviando",WHITE);
    bar(9,74,142,percent,MINT);
  }else if(portal){
    center(3,"404 / CONECTA TU PC",MINT);
    center(18,"WiFi "+ssid);center(31,"Clave "+pass,GOLD);
    center(47,"http://192.168.4.1",MINT);
    center(63,"BOOT para salir");
    center(75,"Cierre tras 10 min",MUTED);
  }else drawPage();
  bool pause=intro || sendingSetup() || portal || !saveOK || waiting || requestId.length() ||
             (flashText.length() && now-flashAt<3200);
  for(auto &b:banners)if(b.text.length() && now-b.at<3600)pause=true;
  const auto *event=feed.tick(now,pause);
  if(event)drawAward(*event,feed.elapsed);
  overlay();
  if(!saveOK && !requestId.length()){
    box(0,70,160,16,RED);center(74,"Error al guardar",WHITE);
  }
  uint32_t color=(waiting || requestId.length())?(now/400%2?0x301900:0):failed?0x350004:
    event && event->promoted()?(now/320%2?0x281600:0x100924):event?0x002410:busy?0x040828:
    (codex=="done" || claude=="done")?0x002810:portal?0x120320:0x020204;
  static uint32_t prev=0xffffff;
  if(prev!=color){rgbLedWrite(8,color>>16,(color>>8)&255,color&255);prev=color;}
  uint16_t rows[640];
  lcd.startWrite();lcd.setAddrWindow(0,0,320,172);
  for(int y=0;y<86;y++){
    for(int x=0;x<160;x++)rows[x*2]=rows[x*2+1]=screen.getBuffer()[y*160+x];
    memcpy(rows+320,rows,640);lcd.writePixels(rows,640);
  }
  lcd.endWrite();
}
