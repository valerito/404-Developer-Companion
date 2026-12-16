// omggif exposes frame deltas. Restore the previous canvas for disposal 3.
function* gifFrames(reader, limit=60) {
  const {width:w, height:h}=reader
  if(!w || !h || w*h>4000000) throw Error('Reduce el GIF a menos de 4 megapíxeles.')
  let rgba=new Uint8ClampedArray(w*h*4), end=0, tick=0
  for(let i=0;i<reader.numFrames() && tick<limit;i++){
    const f=reader.frameInfo(i)
    if(f.x+f.width>w || f.y+f.height>h)throw Error('GIF dañado')
    const previous=f.disposal===3?rgba.slice():null
    reader.decodeAndBlitFrameRGBA(i,rgba)
    end+=f.delay || 10
    while(tick<limit && tick*10<end){
      tick++
      yield rgba
    }
    if(previous) rgba=previous
    if(f.disposal===2) for(let y=f.y;y<f.y+f.height;y++){
      const offset=4*(y*w+f.x)
      rgba.fill(0,offset,offset+4*f.width)
    }
  }
}
function rgb565(pixels){
  const data=new DataView(new ArrayBuffer(pixels.length/2))
  for(let j=0;j<pixels.length;j+=4)
    data.setUint16(j/2,((pixels[j]&248)<<8)|((pixels[j+1]&252)<<3)|(pixels[j+2]>>3),true)
  return data.buffer
}
if(typeof module!=='undefined')module.exports={gifFrames,rgb565}
