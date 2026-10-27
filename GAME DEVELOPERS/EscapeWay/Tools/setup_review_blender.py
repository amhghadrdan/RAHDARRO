#!/usr/bin/env python3
"""Install the pinned Blender used to read the supplied 5.1 material libraries."""
import hashlib,io,tarfile,urllib.request
from pathlib import Path

VERSION='5.1.2'
ROOT=Path.home()/'.cache/escapeway/tools'
NAME=f'blender-{VERSION}-linux-x64'
URL=f'https://download.blender.org/release/Blender5.1/'
if (ROOT/NAME/'blender').exists():
    print(ROOT/NAME/'blender');raise SystemExit(0)
checks=urllib.request.urlopen(URL+f'blender-{VERSION}.sha256',timeout=30).read().decode()
expected=next(line.split()[0] for line in checks.splitlines() if NAME+'.tar.xz' in line)
class CheckedStream(io.RawIOBase):
    def __init__(self,response): self.response=response;self.hash=hashlib.sha256()
    def read(self,size=-1):
        block=self.response.read(size);self.hash.update(block);return block
ROOT.mkdir(parents=True,exist_ok=True)
with urllib.request.urlopen(URL+NAME+'.tar.xz',timeout=60) as response:
    stream=CheckedStream(response)
    with tarfile.open(fileobj=stream,mode='r|xz') as archive:
        for member in archive:
            target=(ROOT/member.name).resolve()
            if not target.is_relative_to((ROOT/NAME).resolve()):raise ValueError('Unexpected archive path')
            archive.extract(member,ROOT,filter='data')
    while stream.read(1024*1024):pass
    if stream.hash.hexdigest()!=expected:raise ValueError('Blender archive SHA-256 mismatch')
print('Verified Blender',VERSION,expected,ROOT/NAME/'blender',flush=True)
