#include <Arduino.h>
#include <Adafruit_ST7789.h>
#include <ArduinoJson.h>
#include <Preferences.h>
#include <SD.h>
#include <WebServer.h>
#include <WiFi.h>
#include "assets.h"

Adafruit_ST7789 lcd(&SPI,14,15,21);
GFXcanvas16 screen(160,86);
WebServer web(80);
const uint16_t BG=0x1085, PANEL=0x2129, WHITE=0xf79e, MINT=0x67d7, LILAC=0xb47f,
 GOLD=0xfe68, RED=0xfb0d, DARK=0x0842, BLUE=0x5d1f, MUTED=0x94d6;
const char* titles[]={"NULL","AGENTS","SYSTEM","PRODUCTION","LOGROS","RULETA","FOCUS","RELOJ","GALERIA","INSTALAR","TOKENS / CLAUDE"};
enum {PET,AGENTS,SYSTEM_PC,SITE,XP,CASINO,FOCUS,CLOCK_PC,GALLERY,INSTALL,TOKENS};
int usage[3]={-1,-1,-1};
int page=0, cpu=0, ram=0, site=-1, commits=0, coffees=0, sessions=0, brightness=35;
String activity="off";
int experience=0;
uint32_t awardAt=0, activityTime=0, lastSample=0;
bool reward=false;
bool saveProgress();
void gainXP(int amount){
  int value=min(9999,experience+amount);
  if(value!=experience){experience=value;saveProgress();}
}
String codex="idle", claude="idle", pcTime="--:--", line, note, pass, ssid;
bool cxQuestion=false;
bool sd=false, online=false, portal=false, intro=true, waiting=false, busy=false, failed=false;
uint32_t startIntro, lastData, lastWeb, now, noteAt, focusAt, rollAt;
bool focusing=false, rolling=false;
const char* actions[]={"Culpa al backend","Lee el error","Pide otro cafe","Prueba con flexbox","Un console.log mas","Borra node_modules","Pregunta a Null","Hoy no hay deploy"};
int decision=0;
void say(String s) { note=s.substring(0,25);noteAt=millis(); }
#include "storage.h"
bool coffee() {
  coffees=min(coffees+1,9999);
  if(!saveProgress())return false;
  say(coffees%2 ? "Cafe HTTP 418, gracias." : "Ahora si compilo.");return true;
}
void act() {
  switch(page) {
    case FOCUS: focusing=!focusing;focusAt=now;break;
    case CASINO: rollAt=now;rolling=true;break;
    case INSTALL: break;
    default: page=PET;coffee();
  }
}
#include "alerts.h"
void parseLine(){
  JsonDocument d;
  if(deserializeJson(d,line))return;
  if(d["planReset"].is<int>() && d["boot"].is<const char*>()){
    planReset(d["boot"].as<const char*>(),d["planReset"].as<int>());return;
  }
  if(d["ask"].is<const char*>()){readAlert(d);return;}
  if(d["v"]!=1 || !d["cpu"].is<int>() || !d["ram"].is<int>())return;
  cpu=constrain(d["cpu"].as<int>(),0,100); ram=constrain(d["ram"].as<int>(),0,100);
  site=d["site"]|-1;
  int total=max(0,d["commits"]|0);
  if(game.lastTotal!=(uint32_t)total){
    bool earned=countCommits(game,total);
    commits=game.commits;
    if(earned && online){
      experience=min(9999,experience+5);reward=true;awardAt=now;say("Commit! +5 XP");
    }
    saveProgress();
  }
  String next=d["activity"]|"off";
  if(online && now-lastSample<=3000 && (activity=="code" || activity=="shell")){
    activityTime+=now-lastSample;
    if(activityTime>=60000){gainXP(1);activityTime-=60000;}
  }
  activity=next;lastSample=now;
  pcTime=String(d["clock"]|"--:--").substring(0,5);
  cxQuestion=d["cxQuestion"]|false;
  announce(0,"CODEX",d["codex"]|"idle",codex);
  announce(1,"CLAUDE",d["claude"]|"idle",claude);
  codex=d["codex"]|"idle"; claude=d["claude"]|"idle";
  for(int i=0;i<3;i++)usage[i]=d["usage"][i]|-1;
  lastData=now; online=true;
}
void usb(){
  static uint32_t hello=0;
  if(now-hello>=1000 && Serial) {Serial.print("NULL404/1\nNULL404/BUTTON2\n");progressStatus();hello=now;}
  for(int n=0;n<512 && Serial.available();n++){
    char ch=Serial.read();
    if(ch=='\n'){parseLine();line="";}
    else if(line.length()<320)line+=ch;
  }
  expireRequest();
  if(reward && now-awardAt>=5500)reward=false;
  if(online && now-lastData>5000){online=false;activity="off";codex=claude="idle";site=-1;pcTime="--:--";}
  bool ask=codex=="approval" || claude=="approval";
  // Null signals permission requests without leaving the selected screen.
  waiting=ask;
  busy=codex=="working" || claude=="working" || codex=="thinking" || claude=="thinking";
  failed=codex=="error" || claude=="error" || site==0;
}
#include "portal.h"
#include "art.h"

void button(){
  static bool raw=false, down=false, pending=false;
  static uint32_t changed,pressed,released;
  static bool swallowed=false;
  bool state=!digitalRead(9);
  if(raw!=state){raw=state;changed=now;}
  if(requestId.length()){
    pending=false;
    if(!raw && !down && now-shownAt>450 && now-changed>50)armed=true;
    if(down || raw)swallowed=true;
  }
  if(raw!=down && now-changed>30){
    down=raw;
    if(requestId.length()){
      if(down && armed){holding=true;heldAt=now;armed=false;}
      if(!down){
        swallowed=false;
        if(holding){holding=false;sendChoice(now-heldAt);}
      }
      return;
    }
    if(swallowed){if(!down)swallowed=false;return;}
    if(down)pressed=now;
    else if(!intro){
      uint32_t duration=now-pressed;
      if(portal){stopAP();if(page!=GALLERY)page=PET;pending=false;}
      else if(duration>=3500 || (page==INSTALL && duration>=850)){startAP();pending=false;}
      else if(duration>=850){page=PET;pending=false;}
      else if(pending){pending=false;if(page==INSTALL)startAP();else act();}
      else {pending=true;released=now;}
    }
  }
  if(pending && !down && now-released>310){pending=false;page=(page+1)%11;}
}
void setup(){
  pinMode(9,INPUT_PULLUP);pinMode(4,OUTPUT);digitalWrite(4,HIGH);
  pinMode(14,OUTPUT);digitalWrite(14,HIGH);
  Serial.begin(115200);
  loadProgress();
  WiFi.persistent(false);
  SPI.begin(7,5,6,-1);
  sd=SD.begin(4,SPI,10000000);
  lcd.init(172,320,SPI_MODE0);lcd.setRotation(1);lcd.setSPISpeed(40000000);
  ledcAttach(22,5000,8);ledcWrite(22,brightness*255/100);
  screen.setTextWrap(false); routes();startIntro=millis();
}
void loop(){
  now=millis();
  usb();button();
  if(portal){
    web.handleClient();
    if(millis()-lastWeb>600000){stopAP();page=PET;}
  }
  if(focusing && now-focusAt>=1500000){
    focusing=false;experience=min(9999,experience+10);sessions++;saveProgress();page=PET;say("25 min! A estirar.");
  }
  if(rolling){decision=(now/80)%8;if(now-rollAt>1300){rolling=false;decision=esp_random()%8;}}
  static uint32_t lastDraw=0;
  if(now-lastDraw>=100){lastDraw=now;render();}
  delay(2);
}
