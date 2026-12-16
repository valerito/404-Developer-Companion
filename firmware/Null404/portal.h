#pragma once
constexpr int FRAME=160*86*2;
File uploadFile;
bool validUpload=false;
size_t received=0;
void startAP(){
  ssid="Null404-"+String((uint32_t)ESP.getEfuseMac()&65535,HEX);
  WiFi.mode(WIFI_AP);
  char key[12];snprintf(key,sizeof(key),"%08lX",(unsigned long)esp_random());
  pass=key;
  if(!WiFi.softAP(ssid.c_str(),pass.c_str(),1,false,1)){
    WiFi.mode(WIFI_OFF);page=PET;say("Error WiFi");return;
  }
  web.begin();portal=true;lastWeb=millis();
}
void stopAP(){
  web.stop();WiFi.softAPdisconnect(true);WiFi.mode(WIFI_OFF);portal=false;
}
bool local(){
  return (web.hostHeader()=="192.168.4.1" || web.hostHeader()=="192.168.4.1:80")
    && web.header("X-Null")=="404";
}
bool allowed(){
  if(!local()){web.send(403,"text/plain","Local only");return false;}
  lastWeb=millis();return true;
}
void download(){
  lastWeb=millis();
  web.sendHeader("Content-Disposition","attachment; filename=Null404-Setup.exe");
  // Only serve the SD executable if every byte matches the bundled build.
  if(sd && SD.exists("/Null404-Setup.exe")){
    File f=SD.open("/Null404-Setup.exe");
    size_t pos=0;uint8_t buf[512];
    if(f && f.size()==sizeof(setupExe)){
      while(pos<sizeof(setupExe)){
        size_t n=f.read(buf,min(sizeof(buf),sizeof(setupExe)-pos));
        if(!n || memcmp(buf,setupExe+pos,n))break;
        pos+=n;
      }
      if(pos==sizeof(setupExe) && f.seek(0)){
        web.streamFile(f,"application/octet-stream");f.close();return;
      }
    }
    f.close();
  }
  web.send_P(200,"application/octet-stream",(const char*)setupExe,sizeof(setupExe));
}
void receiveGallery(){
  if(!sd || !local())return;
  auto &u=web.upload();
  if(u.status==UPLOAD_FILE_START){
    received=0;validUpload=false;
    uploadFile=SD.open("/null.tmp",FILE_WRITE);
  }else if(u.status==UPLOAD_FILE_WRITE && uploadFile){
    if(received+u.currentSize>FRAME*60 || uploadFile.write(u.buf,u.currentSize)!=u.currentSize)
      uploadFile.close();
    else received+=u.currentSize;
  }else if(u.status==UPLOAD_FILE_END && uploadFile){
    uploadFile.close();validUpload=received>0 && received%FRAME==0;
  }else if(u.status==UPLOAD_FILE_ABORTED){uploadFile.close();validUpload=false;}
}
void routes(){
  const char* headers[]={"X-Null"};
  web.collectHeaders(headers,1);
  web.on("/",HTTP_GET,[]{lastWeb=millis();web.send_P(200,"text/html; charset=utf-8",panelHtml);});
  web.on("/setup",HTTP_GET,download);
  web.on("/api/status",HTTP_GET,[]{
    if(!allowed())return;
    JsonDocument d; d["sd"]=sd;d["usb"]=online;d["light"]=brightness;
    d["cups"]=coffees;d["codex"]=codex;d["claude"]=claude;
    String result;serializeJson(d,result);web.send(200,"application/json",result);
  });
  web.on("/api/settings",HTTP_POST,[]{
    if(!allowed())return;
    brightness=constrain(web.arg("light").toInt(),5L,50L);
    prefs.putInt("light",brightness);ledcWrite(22,brightness*255/100);
    web.send(200,"text/plain","OK");
  });
  web.on("/api/coffee",HTTP_POST,[]{if(allowed()){coffee();web.send(200,"text/plain","OK");}});
  web.on("/api/replay",HTTP_POST,[]{if(allowed()){
    prefs.putBool("welcomed",false);web.send(200,"text/plain","OK");
  }});
  web.on("/api/gallery",HTTP_POST,[]{
    if(!allowed())return;
    bool ok=sd && validUpload;
    validUpload=false;
    if(ok){
      bool slot=!prefs.getBool("slot",false);
      const char* dest=slot?"/null1.rgb":"/null0.rgb";
      if(SD.exists(dest))SD.remove(dest);
      ok=SD.rename("/null.tmp",dest) && prefs.putBool("slot",slot);
      if(ok)page=GALLERY;
    }
    web.send(ok?200:400,"text/plain",ok?"OK":"Revisa la microSD y el formato");
  },receiveGallery);
}
