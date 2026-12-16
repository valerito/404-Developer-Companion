// Standalone test, no device required. Compile with a C++11 or newer compiler.
#include "../firmware/Null404/progress.h"
#include <assert.h>
#include <stdio.h>
static unsigned char bytes[65536];
struct SimFlash {
  bool cut=false;
  bool unusedTail(size_t){return true;}
  bool read(size_t at,void *out,size_t n){assert(at+n<=sizeof bytes);memcpy(out,bytes+at,n);return true;}
  bool erase(size_t at,size_t n){assert(at%4096==0 && n==4096 && at+n<=sizeof bytes);memset(bytes+at,255,n);return true;}
  bool write(size_t at,const void *src,size_t n){
    for(size_t i=0;i<(cut?n/2:n);i++)bytes[at+i]&=((const uint8_t*)src)[i];
    return !cut;
  }
};
typedef ProgressLog<SimFlash> Store;
int main(){
  Store s;
  bytes[0]=42;
  assert(!s.open() && !s.store(SaveRecord()) && bytes[0]==42);
  memset(bytes,255,sizeof bytes);
  SaveRecord g;
  bool intro=true;
  assert(s.open() && s.beginBoot(g,intro) && intro);
  Store interrupted;
  assert(interrupted.open() && interrupted.beginBoot(g,intro) && !intro);
  g.xp=123;g.cups=8;g.focus=2;g.light=42;g.slot=1;
  assert(!countCommits(g,56) && countCommits(g,57) && g.commits==1);
  assert(interrupted.store(g));
  Store reboot;
  assert(reboot.open() && reboot.beginBoot(g,intro) && !intro && g.cups==8 && g.focus==2 && g.xp==123 && g.light==42);
  g.pending=1;assert(reboot.store(g));
  g.pending=0;assert(reboot.store(g));
  assert(reboot.open() && reboot.beginBoot(g,intro) && !intro && g.cups==8);
  g.pending=1;assert(reboot.store(g));
  reboot.flash.cut=true;
  assert(reboot.open() && !reboot.beginBoot(g,intro));
  Store fresh;
  assert(fresh.open() && fresh.beginBoot(g,intro) && intro);
  assert(!g.cups && !g.xp && !g.focus && !g.pending && g.slot==1 && g.light==35);
  assert(!countCommits(g,57) && !g.commits);
  assert(countCommits(g,58) && g.commits==1 && fresh.store(g));
  assert(fresh.open() && fresh.beginBoot(g,intro) && !intro && g.commits==1);
  for(unsigned i=1;i<=3600;i++){g.cups=i;assert(fresh.store(g));}
  assert(fresh.open() && fresh.beginBoot(g,intro) && !intro && g.cups==3600);
  bytes[fresh.latest*sizeof(SaveRecord)+12]^=1;
  assert(fresh.open() && fresh.beginBoot(g,intro) && !intro && g.cups==3599);
  puts("OK: foreign data, interrupted intro, counters, cancel, power loss, reset once, baseline, rotation and CRC recovery");
}
