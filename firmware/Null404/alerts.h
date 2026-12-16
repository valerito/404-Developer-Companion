#pragma once
// USB only. No button or permission endpoint is exposed to WiFi.
String requestId,actedId,requestAgent,requestTool;
uint32_t seenAt,shownAt,heldAt;
int remaining=0;
bool demoRequest=false,holding=false,armed=false;
String flashText,previousNotice;
uint32_t flashAt;
struct AgentAlert {
  String text;
  uint16_t color;
  uint32_t at;
};
AgentAlert banners[2];
void announce(int index,String agent,String state,String old){
  if(old==state || state=="idle")return;
  bool end=state=="done" || state=="error";
  auto &b=banners[index];
  if(!end && (state=="approval" || (now-b.at<3000 && b.text.length())))return;
  if(!end && (old=="working" || old=="thinking"))return;
  b.text=agent+" / "+(state=="done"?"Turno listo":state=="error"?"Error":state=="working"?"En marcha":"Pensando");
  b.color=state=="error"?RED:end?MINT:LILAC;
  b.at=now;
}
void clearRequest(){
  requestId="";holding=armed=false;
}
void readAlert(JsonDocument &d){
  String id=d["ask"]|"";
  if(!id.length()){
    clearRequest();
    String msg=d["notice"]|"";
    if(msg.length() && msg!=previousNotice){flashText=msg.substring(0,25);flashAt=now;}
    previousNotice=msg;
    return;
  }
  if(id.length()!=32 || actedId==id)return;
  for(char c:id)if(!isxdigit(c))return;
  if(id!=requestId){
    requestId=id;requestAgent=d["who"]|"";
    requestTool=String(d["tool"]|"").substring(0,22);
    demoRequest=d["demo"]|false;
    holding=armed=false;shownAt=now;
  }
  remaining=constrain(d["seconds"]|0,0,30);
  seenAt=now;
}
void expireRequest(){
  if(requestId.length() && (now-seenAt>2400 || now-seenAt>=remaining*1000UL || now-shownAt>=30500))
    clearRequest();
}
void sendChoice(uint32_t duration){
  if(duration<65 || (duration>650 && duration<2000) || duration>6000)return;
  if(!requestId.length() || !Serial)return;
  String result=duration>=2000?"allow":"deny";
  Serial.print("BTN "+requestId+" "+result+"\n");
  actedId=requestId;
  clearRequest();
  flashText="Respuesta enviada";flashAt=now;
}
