#pragma once
#include <mbedtls/base64.h>

// One request, one line. The host can retry any block without side effects.
// Never interpret the offset as a flash address, or accept a path or a write.
constexpr size_t SetupBlock=1536;
size_t sentSetup=0;
uint32_t setupAt=0;
bool sendingSetup(){return sentSetup>0 && now-setupAt<3500;}

void readInstaller(JsonDocument &d){
  if(!d["read404"].is<const char*>() || strcmp(d["read404"].as<const char*>(),bootToken)
     || !d["offset"].is<int>() || requestId.length())return;
  int off=d["offset"].as<int>();
  if(off==-1){
    Serial.printf("\nSETUP1 %s %u %s\n",bootToken,(unsigned)sizeof(setupExe),setupSha);
    return;
  }
  if(off<0 || size_t(off)>=sizeof(setupExe) || size_t(off)%SetupBlock)return;
  size_t len=min(SetupBlock,sizeof(setupExe)-size_t(off));
  const uint8_t *src=setupExe+off;
  static uint8_t row[SetupBlock*4/3+64];
  unsigned long crc=~nullCrc(src,len,0xffffffff);
  int prefix=snprintf((char*)row,64,"\nPART1 %d %08lx ",off,crc);
  size_t encoded=0;
  if(mbedtls_base64_encode(row+prefix,sizeof(row)-prefix-1,&encoded,src,len)!=0)return;
  size_t n=size_t(prefix)+encoded;
  row[n++]='\n';
  if(Serial.availableForWrite()>=int(n) && Serial.write(row,n)==n){
    sentSetup=off+len;setupAt=now;
  }
}
