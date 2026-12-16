#pragma once
void overlay(){
  if(requestId.length()){
    screen.fillScreen(BG);
    box(0,0,160,14,GOLD);
    String who=demoRequest?"PRUEBA":requestAgent=="claude"?"CLAUDE":"CODEX";
    label(4,3,who+" / "+requestId.substring(0,6),DARK);
    label(133,3,String(max(0,remaining-(int)((now-seenAt)/1000)))+"s",DARK);
    center(19,requestTool,WHITE);
    center(32,demoRequest?"Sin acciones reales":"Revisa detalles en PC",GOLD);
    center(47,"Toque corto: RECHAZAR",RED);
    center(60,holding && now-heldAt>=2000?"Suelta para ACEPTAR":"Manten 2 s: ACEPTAR",MINT);
    bar(9,74,142,holding?min(100,(int)((now-heldAt)/20)):0,MINT);
    return;
  }
  if(flashText.length() && now-flashAt<3200){
    box(0,70,160,16,MINT);center(74,flashText,DARK);return;
  }
  if(waiting){
    String who=codex=="approval" && claude=="approval"?"AMBOS":codex=="approval"?"CODEX":"CLAUDE";
    box(0,70,160,16,GOLD);center(74,who+(cxQuestion && who=="CODEX"?" / Pregunta en PC":" / Revisa el PC"),DARK);return;
  }
  int y=70;
  for(auto &b:banners)if(b.text.length() && now-b.at<3600){
    box(0,y,160,16,b.color);center(y+4,b.text,DARK);y-=16;
  }
}
