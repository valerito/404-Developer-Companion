// Read-only client for the Null404/1 serial protocol. No network access.
async function receive404(port, expected, signal, notify) {
  const block = 1536, encode = new TextEncoder(), decode = new TextDecoder()
  const abort = () => new DOMException('Cancelado', 'AbortError')
  let reader, writer, pending, opened = false, lines = '', boot
  const stop = () => { if (signal.aborted) throw abort() }
  function within(promise, ms) {
    stop()
    let timer,cancel
    const limit=new Promise((_,reject)=>{
      cancel=()=>reject(abort())
      timer=setTimeout(()=>reject(new DOMException('Sin respuesta','TimeoutError')),ms)
      signal.addEventListener('abort',cancel,{once:true})
    })
    return Promise.race([promise,limit]).finally(()=>{
      clearTimeout(timer)
      signal.removeEventListener('abort',cancel)
    })
  }
  async function nextLine(end) {
    while (true) {
      stop()
      const left = end - performance.now()
      if (left<=0) throw new DOMException('Sin respuesta','TimeoutError')
      const at = lines.indexOf('\n')
      if (at>=0) {
        const s = lines.slice(0,at).trim()
        lines = lines.slice(at+1)
        if (s.length<=2200) return s
        continue
      }
      if (lines.length>4096) lines=''
      // Reuse a still-pending read on timeout. A late reply cannot steal
      // the next read, and only the requested offset will be accepted.
      pending ??= reader.read()
      const item = await within(pending,left)
      pending = null
      if (item.done) throw new Error('Null se ha desconectado. Revisa el cable USB.')
      lines += decode.decode(item.value)
    }
  }
  async function request(offset) {
    const packet=encode.encode('\n'+JSON.stringify({read404:boot,offset})+'\n')
    for(let attempt=0;attempt<3;attempt++) {
      stop()
      await within(writer.write(packet),1800)
      const end=performance.now()+1500
      while(true) {
        let line
        try { line=await nextLine(end) }
        catch(e) { if(e.name==='TimeoutError')break;throw e }
        if (line.startsWith('SAVE1 ') && line.split(' ')[1]!==boot)
          throw new Error('Null se ha reiniciado. Vuelve a conectar.')
        if(offset===-1) {
          if (!line.startsWith('SETUP1 '))continue
          if(line!=='SETUP1 '+boot+' '+expected.size+' '+expected.sha)
            throw new Error('La placa y este HTML son de versiones distintas. Usa el HTML de esta versión o la WiFi de Null.')
          return
        }
        if(!line.startsWith('PART1 '+offset+' '))continue
        const part=/^PART1 \d+ ([0-9a-f]{8}) ([a-zA-Z0-9+/]+={0,2})$/.exec(line)
        if(!part)break
        let binary
        try { binary=atob(part[2]) } catch { break }
        if(binary.length!==Math.min(block,expected.size-offset))break
        const bytes=Uint8Array.from(binary,c=>c.charCodeAt(0))
        let crc=0xffffffff
        for(const byte of bytes){
          crc^=byte
          for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0)
        }
        if((~crc>>>0)===parseInt(part[1],16))return bytes
        break
      }
    }
    throw new Error(offset===-1?'La placa no responde a la descarga USB. Comprueba el firmware o usa la WiFi de Null.':
      'Se ha interrumpido la lectura. Revisa el cable y vuelve a conectar.')
  }
  try {
    stop()
    await port.open({baudRate:115200,bufferSize:65536,flowControl:'none'})
    opened=true
    stop()
    reader=port.readable.getReader()
    writer=port.writable.getWriter()
    const end=performance.now()+5500
    let hello=false
    while(!boot || !hello) {
      const line=await nextLine(end)
      if(line==='NULL404/1')hello=true
      const match=/^SAVE1 ([a-f0-9]{16}) /.exec(line)
      if(match)boot=match[1]
    }
    await request(-1)
    const result=new Uint8Array(expected.size)
    for(let offset=0;offset<result.length;offset+=block){
      const bytes=await request(offset)
      result.set(bytes,offset)
      notify(offset+bytes.length,result.length)
    }
    stop()
    const sum=await crypto.subtle.digest('SHA-256',result)
    const sha=Array.from(new Uint8Array(sum),n=>n.toString(16).padStart(2,'0')).join('')
    stop()
    if(sha!==expected.sha || result[0]!==77 || result[1]!==90)
      throw new Error('La suma SHA-256 del archivo no coincide. Se ha descartado la descarga.')
    return result
  } finally {
    if(reader){
      try { await reader.cancel() } catch {}
      reader.releaseLock()
    }
    if(writer)writer.releaseLock()
    if(opened)await port.close()
  }
}
