// Run the exact client embedded in the release HTML. Node >= 22.
// Optional hardware test: node tests/usb.js --port COM10
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm')
const {crc32}=require('node:zlib'),assert=require('node:assert/strict')
const {Readable,Writable}=require('node:stream')
const {spawn}=require('node:child_process')
const dist=path.resolve(__dirname,'../dist')
const exe=fs.readFileSync(path.join(dist,'Null404-Setup.exe'))
const html=fs.readFileSync(path.join(dist,'Instalar-404.html'),'utf8')
const script=html.match(/<script>([\s\S]+?)<\/script>/)[1]
const elements={}, phases=[], positions=[]
function element(id){
  return elements[id]??={hidden:true,toggleAttribute(k,v){this[k]=v},getAttribute(k){return this[k]},
    setAttribute(k,v){
      this[k]=v
      if(id==='scene' && k==='data-phase')phases.push(v)
      if(id==='parcelFile')positions.push(Number(v.match(/ (\d+)/)[1]))
    }}
}
const browser={window:{isSecureContext:true,addEventListener(){}},
  navigator:{serial:{}},document:{getElementById:element,querySelector:element},
  performance,crypto,TextEncoder,TextDecoder,AbortController,DOMException,URL,
  Blob,atob,setTimeout,clearTimeout,Uint8Array}
vm.runInNewContext(script+'\nthis.read=receive404;this.ref=expected',browser)
const {read,ref}=browser
assert.equal(ref.size,exe.length)
const token='0011223344556677'
const hello='NULL404/1\nSAVE1 '+token+' 1 0 3 0 5 0 0\n'
function fake(mode){
  let controller,errors=0
  function reply(s){
    const b=Buffer.from(s)
    for(let i=0;i<b.length;i+=231)controller.enqueue(b.subarray(i,i+231))
  }
  return {
    async open(opts){assert.equal(opts.baudRate,115200);reply('partial\n'+hello)},
    async close(){this.closed=true;assert(!this.readable.locked&&!this.writable.locked)},
    readable:new ReadableStream({start(c){controller=c}}),
    writable:new WritableStream({write(line){
      const request=JSON.parse(new TextDecoder().decode(line))
      const i=request.offset
      assert.deepEqual(request,{read404:token,offset:i})
      if(i===-1){
        reply('SETUP1 '+token+' '+ref.size+' '+(mode==='version'?'0'.repeat(64):ref.sha)+'\n')
        return
      }
      if(mode==='drop')return controller.close()
      if(mode==='reset')return reply(hello.replace(token,'ff11223344556677'))
      if(mode==='stall')return
      if(mode==='delay' && errors++===0)return
      if(mode==='repeat' || (mode==='crc' && errors++===0))return reply('PART1 '+i+' 00000000 YQ==\n')
      const data=Buffer.from(exe.subarray(i,i+1536))
      if(mode==='hash'&&i===0)data[22]^=1
      const prefix='PART1 '+i+' '+crc32(data).toString(16).padStart(8,'0')+' '
      reply('NULL404/1\nPART1 999999 aabbccdd YQ==\n'+prefix+data.toString('base64')+'\n')
    }})
  }
}
async function test(port,mode,fail){
  const job=new AbortController()
  let chunks=0
  const p=read(port,ref,job.signal,(n,total)=>{
    chunks++;assert.equal(total,exe.length);assert.equal(n,Math.min(chunks*1536,total))
  })
  if(mode==='stall')setTimeout(()=>job.abort(),30)
  if(fail)await assert.rejects(p,fail)
  else {
    assert.equal(Buffer.compare(await p,exe),0)
    assert.equal(chunks,Math.ceil(exe.length/1536))
  }
  assert(port.closed)
  console.log('OK',mode,chunks,'blocks, closed')
}
async function main(){
  for(const [mode,fail] of [['crc'],['delay'],['version',/versiones/],['repeat',/interrumpido/],
    ['hash',/SHA-256/],['drop',/desconectado/],['reset',/reiniciado/],['stall',/Cancelado/]])
    await test(fake(mode),mode,fail)
  browser.navigator.serial.requestPort=async()=>fake('hash')
  await element('connect').onclick()
  assert(element('save').hidden && !element('save').href)
  assert.deepEqual(phases,['waiting','reading','idle'])
  assert.equal(positions.at(-1),61)
  phases.length=positions.length=0
  browser.navigator.serial.requestPort=async()=>fake('ok')
  await element('connect').onclick()
  assert(!element('save').hidden)
  assert.deepEqual(phases,['waiting','reading','ready'])
  assert.equal(positions[0],61)
  assert.equal(positions.at(-2),5)
  assert.equal(positions.at(-1),0)
  assert(positions.every((p,i)=>!i||p<=positions[i-1]))
  assert(html.includes('prefers-reduced-motion:no-preference'))
  console.log('OK gift tracks bytes and celebrates only after verification')
  const url=element('save').href
  assert.deepEqual(Buffer.from(await (await fetch(url)).arrayBuffer()),exe)
  URL.revokeObjectURL(url)
  console.log('OK browser callbacks, fail closed, retry, byte-identical download')
  if(process.argv[2]==='--port'){
    const com=process.argv[3]
    assert(/^COM[0-9]+$/.test(com))
    const child=spawn('python',['-u',path.join(__dirname,'usb-port.py'),com],{stdio:['pipe','pipe','inherit']})
    try{
      const port={async open(){},readable:Readable.toWeb(child.stdout),writable:Writable.toWeb(child.stdin),
        async close(){child.stdin.end();this.closed=true}}
      console.time('serial')
      await test(port,'physical '+com)
      console.timeEnd('serial')
    }finally{child.stdin.end()}
  }
}
main().catch(e=>{console.error(e);process.exitCode=1})
