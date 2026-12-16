"""Optional test fixture: pass the HTML client's JSON lines to a real Null.
Only read404 messages are allowed. Requires pyserial. No resets or flashing.
"""
import json
import re
import sys
import time
import serial

def receive(s, prefix):
    end = time.monotonic() + 6
    while time.monotonic() < end:
        line = s.readline(4096)
        if line:
            sys.stdout.buffer.write(line)
            sys.stdout.buffer.flush()
        if line.startswith(prefix):
            return
    raise TimeoutError("Null did not answer")

# Opening with RTS asserted can cause a C6 reset when Windows closes the handle.
port = serial.Serial(None, 115200, timeout=1.6, write_timeout=1, rtscts=False)
port.rts = False
port.port = sys.argv[1]
with port:
    receive(port, b'NULL404/1')
    receive(port, b'SAVE1 ')
    for raw in sys.stdin.buffer:
        if not raw.strip():
            continue
        data = json.loads(raw)
        if set(data) != {'read404','offset'} or not re.fullmatch('[a-f0-9]{16}',data['read404']) or type(data['offset']) is not int:
            raise ValueError('Unexpected command')
        port.write(b'\n'+raw)
        receive(port, b'SETUP1 ' if data['offset']==-1 else b'PART1 ')
