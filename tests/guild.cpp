// Standalone C++14 tests. No USB, flash or Arduino runtime required.
#include <assert.h>
#include <stdio.h>
#include <string.h>
#include "../firmware/Null404/rpg.h"
#include "../firmware/Null404/looks.h"

uint32_t now=0;
uint32_t esp_random(){
    static uint32_t seed=1234;
    return seed=1664525u*seed+1013904223u;
}
#include "../firmware/Null404/banter.h"
using namespace Guild;
void phrases(){
    const char *all[MoodCount*Variants]={};
    int n=0;
    for(int m=0;m<MoodCount;m++){
        const char *prev=nullptr;
        for(int pass=0;pass<4;pass++){
            const char *used[Variants]={};
            for(int j=0;j<Variants;j++){
                const char *s=drawLine((Mood)m);
                assert(s && *s && strlen(s)<=25 && s!=prev);
                for(const char *p=s;*p;p++)assert(*p>=32 && *p<=126);
                for(int k=0;k<j;k++)assert(strcmp(s,used[k]));
                if(!pass){
                    for(int k=0;k<n;k++)assert(strcmp(s,all[k]));
                    all[n++]=s;
                }
                prev=used[j]=s;
            }
        }
    }
    const char *first=petLine(Editor);
    now=8499;assert(petLine(Editor)==first);
    now=8500;assert(petLine(Editor)!=first);
    printf("OK  %d unique LCD lines and shuffled cycles\n",n);
}
int main(){
    phrases();
    for(int r=0;r<7;r++){
        assert(strchr("0123456789abc",Looks::tails[r]));
        for(auto &row:Looks::sprites[r]){
            assert(strlen(row)==14 && strspn(row,".0123456789abc")==14);
        }
        for(int p=0;p<r;p++)
            assert(memcmp(Looks::sprites[p],Looks::sprites[r],sizeof Looks::sprites[r]));
    }
    puts("OK  seven different rank sprites, valid dimensions and colours");
    assert(level(0)==1 && level(19)==1 && level(20)==2 && level(1959)==98);
    assert(level(1960)==99 && level(9999)==99);
    for(int i=0;i<7;i++){
        assert(rank(Levels[i])==i);
        if(i)assert(rank(Levels[i]-1)==i-1);
    }
    assert(medals(0,0,0)==0 && medals(10,4,50)==6 && medals(30,20,50)==9);
    assert(target(0,2)==3 && target(0,3)==10 && !target(0,30));
    assert(makeAward(0,Coffee,0,1).after==0);
    assert(makeAward(0,Coffee,2,3).after==5);
    assert(makeAward(15,Coffee,9,10).promoted());
    assert(makeAward(7,Coffee,10,11).after==7);
    assert(makeAward(0,Focus,0,1).after==15);
    assert(makeAward(0,Focus,1,2).after==10);
    assert(makeAward(0,Commit,0,1).after==10);
    assert(makeAward(0,Commit,0,50).after==20);
    assert(makeAward(0,Commit,51,52).after==5);
    assert(makeAward(19,Coding).promoted());
    assert(makeAward(9997,Commit,0,1).after==9999);
    puts("OK  XP, ranks, badge thresholds and caps");
    Feed f;
    f.add(makeAward(3,Coffee,0,1));
    assert(f.count==0);
    f.add(makeAward(3,Coding));
    f.add(makeAward(75,Commit,3,4));
    assert(f.count==2 && f.tick(10,false)->source==Coding);
    assert(f.tick(2010,false)->after==4 && f.elapsed==2000);
    assert(!f.tick(2020,true) && !f.tick(20000,true));
    assert(f.tick(20100,false)->source==Coding && f.elapsed==2000);
    auto a=f.tick(21400,false);
    assert(a && a->source==Commit && a->promoted() && a->after==80 && a->duration()==6600);
    assert(f.tick(27999,false)->promoted() && !f.tick(28000,false));
    f.add(makeAward(0,Focus,0,1));
    assert(f.tick(0xfffffff0u,false)->duration()==4800);
    assert(f.tick(15,false) && f.elapsed==31);
    for(int i=0;i<12;i++)f.add(makeAward(i,Coding));
    assert(f.count==8 && f.queue[0].badge==0);
    puts("OK  promotion, alert interruption, queue bounds and timer wrap");
}
