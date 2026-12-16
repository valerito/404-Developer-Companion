#pragma once
uint16_t tierColor(int tier){return tier==3?GOLD:tier==2?LILAC:tier==1?MINT:MUTED;}
void glint(int x,int y,int r,uint16_t c){
  box(x-r,y,r*2+1,1,c);box(x,y-r,1,2*r+1,c);
  if(r>2)box(x-1,y-1,3,3,WHITE);
}
void crown(int x,int y){
  box(x,y+3,17,5,DARK);box(x+1,y+4,15,3,GOLD);
  for(int i:{1,7,13})box(x+i,y+(i==7?0:2),3,4,GOLD);
  box(x+7,y+4,3,2,RED);
}
void trophies(int earned){
  if(earned>=3){
    // A sprout and the gold cup sit on opposite sides of the keyboard.
    box(4,55,7,6,0xc389);box(3,54,9,2,0xfb73);
    box(7,48,1,6,MINT);box(3,47,4,3,0x350f);box(8,45,4,4,MINT);
  }
  if(earned>=6){
    screen.drawRect(146,49,13,6,GOLD);
    box(149,48,7,8,GOLD);box(150,49,2,4,WHITE);
    box(151,56,3,3,GOLD);box(148,59,9,2,GOLD);
    if(now%2300<650)glint(154,44,2,WHITE);
  }
}
void meter(int x,int y,int w,int part,int total,uint16_t color){
  box(x,y,w,6,0x39ce);
  if(part>0)box(x,y,min(part,total)*w/total,6,color);
  if(part>0 && part<total)box(x+part*w/total-1,y,1,6,WHITE);
}
void characterPage(){
  int lvl=petLevel(),rank=Guild::rank(lvl);
  box(5,18,53,49,0x29ac);box(7,20,49,45,0x1930);
  glint(49,26,2,GOLD);glint(13,50,2,MINT);
  cat(9,24,rank);if(badgeCount()==9)crown(22,18);
  label(65,19,"NV "+String(lvl),GOLD,2);
  label(65,38,Guild::Titles[rank],MINT);
  label(65,50,String(experience)+" XP",WHITE);
  meter(65,61,89,lvl==99?20:experience%20,20,MINT);
  if(lvl==99)center(74,"Nivel maximo",GOLD);
  else center(74,"Faltan "+String(20-experience%20)+" XP para NV "+String(lvl+1),WHITE);
}
void badgePage(){
  label(76,3,String(badgeCount())+"/9",GOLD);
  int counts[]={coffees,sessions,commits};
  const char *names[]={"Cafes","Foco","Git"};
  for(int i=0;i<3;i++){
    int y=19+i*17,n=counts[i],t=Guild::tier(i,n),goal=Guild::target(i,n);
    label(6,y,names[i],WHITE);
    label(43,y,String(n)+(goal?"/"+String(goal):n>99999?"":" MAX"),t==3?GOLD:MINT);
    for(int k=0;k<3;k++){
      int x=114+k*15;
      uint16_t c=k<t?tierColor(k+1):0x422f;
      box(x-3,y+1,7,7,c);box(x-5,y+3,11,3,c);box(x-1,y-1,3,11,c);
      if(k<t)box(x-1,y+2,3,3,WHITE);
    }
    meter(6,y+10,92,goal?n:1,goal?goal:1,t==3?GOLD:LILAC);
  }
  int m=badgeCount();
  center(74,m<3?"3 medallas > planta":m<6?"6 medallas > copa":m<9?"9 medallas > corona":"Set completo!",GOLD);
}
void guidePage(){
  const char* names[]={"1 min editor/terminal","Commit conectado","Foco de 25 min","Nueva medalla"};
  const char* points[]={"+1","+5","+10","+5"};
  for(int i=0;i<4;i++){label(5,18+i*12,names[i],WHITE);label(136,18+i*12,points[i],MINT);}
  box(0,68,160,18,0x296a);
  center(73,"Doble clic: demo nivel",GOLD);
}
String xpSource(const Guild::Award &a){
  if(a.source==Guild::Coffee)return "Cafe";
  if(a.source==Guild::Focus)return "Pomodoro";
  if(a.source==Guild::Commit)return "Commit";
  return "Codigo";
}
void drawAward(const Guild::Award &a,uint32_t t){
  int lvl=Guild::level(a.after);
  String delta="+"+String(a.after-a.before)+" XP";
  if(a.promoted()){
    screen.fillScreen(0x10a6);
    // A night sky, a jumping Null and a gold platform.
    for(int i=0;i<24;i++){
      int x=(i*41+8)%159,y=14+(i*29+int(t/70))%58;
      if(x<69 || y<21 || y>63)glint(x,y,i%4==0?2:1,i%3==0?GOLD:i%3==1?MINT:LILAC);
    }
    box(0,0,160,13,GOLD);
    center(3,a.demo?"DEMO / SUBES DE NIVEL":"SUBES DE NIVEL!",DARK);
    box(8,65,58,4,0x9b2b);box(12,63,50,3,GOLD);box(16,63,41,1,WHITE);
    int jump=abs(6-int(t/65%12));
    bool evolved=Guild::rank(lvl)!=Guild::rank(Guild::level(a.before));
    cat(12,24-jump,Guild::rank(lvl));crown(25,19-jump);
    label(78,22,"NV "+String(lvl),GOLD,2);
    label(78,42,Guild::Titles[Guild::rank(lvl)],MINT);
    label(78,54,delta,WHITE);
    box(0,70,160,16,PANEL);
    if(evolved && t<2200)center(74,"NUEVO ASPECTO!",GOLD);
    else if(a.demo)center(74,"Prueba sin guardar",LILAC);
    else if(a.badge>=0 && t>=3000)center(74,Guild::Badges[a.track][a.badge],GOLD);
    else center(74,xpSource(a)+(a.bonus?" + medalla":"")+" / "+delta,MINT);
    return;
  }
  if(a.badge>=0){
    box(0,48,160,38,DARK);box(0,48,160,2,GOLD);
    glint(10,58,3,GOLD);glint(149,58,3,GOLD);
    center(54,"MEDALLA CONSEGUIDA",GOLD);
    center(65,Guild::Badges[a.track][a.badge],WHITE);
    center(76,xpSource(a)+" / "+delta+" total",MINT);
  }else{
    box(0,66,160,20,DARK);
    int part=lvl==99?20:a.after%20;
    meter(5,68,150,part,20,MINT);
    label(5,77,delta+" "+xpSource(a),MINT);
    label(124,77,lvl==99?String("MAX"):String(part)+"/20",WHITE);
  }
}
