"""Build the Windows icon from Null's 16-pixel sprite. No external tools."""
from pathlib import Path
from struct import pack

sprite = [
    "................",
    ".PP..........PP.",
    ".PNP........PNP.",
    ".PRNPPPPPPPPNRP.",
    ".PRRNNNNNNNNRRP.",
    ".PNNNNNNNNNNNNP.",
    ".PNNNNNNNNNNNNP.",
    ".PNMMNNNNNNMMNP.",
    ".PNMMNNNNNNMMNP.",
    ".PNMMNNRRNNMMNP.",
    ".PNNNNNNNNNNNNP.",
    "..PNNNNNNNNNNP..",
    "...PPNNNNNNPP...",
    ".....PPPPPP.....",
    "................",
    "................",
]
colors = {".":(0,0,0,0),"P":(188,165,255,255),"R":(255,144,177,255),
          "M":(101,255,208,255),"N":(25,21,45,255)}

def bitmap(n):
    pixels=bytearray()
    mask=bytearray()
    for y in reversed(range(n)):
        row=bytearray((n+31)//32*4)
        for x in range(n):
            key=sprite[y*16//n][x*16//n]
            r,g,b,a=colors[key]
            pixels.extend((b,g,r,a))
            if not a: row[x//8] |= 128>>(x%8)
        mask.extend(row)
    return pack('<IiiHHIIiiII',40,n,2*n,1,32,0,len(pixels),0,0,0,0)+pixels+mask

sizes=[16,24,32,48,64]
header=pack('<HHH',0,1,len(sizes))
body=bytearray()
for n in sizes:
    image=bitmap(n)
    header+=pack('<BBBBHHII',n,n,0,0,1,32,len(image),6+16*len(sizes)+len(body))
    body+=image
(Path(__file__).resolve().parents[1]/'pc'/'Null.ico').write_bytes(header+body)
