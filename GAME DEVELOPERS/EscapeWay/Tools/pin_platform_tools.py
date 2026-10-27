#!/usr/bin/env python3
"""Keep Unity's older SDK independent from a newer Android Studio platform-tools package."""
import hashlib
import json
from pathlib import Path
import shutil
from setup_toolchain import archive, unzip, CACHE, TOOLS, ROOT

destination = TOOLS / 'SDK/platform-tools'
version = destination / 'source.properties'
if not destination.is_symlink() and version.exists() and '32.0.0' in version.read_text():
    print('Isolated platform-tools 32.0.0 already installed.')
    raise SystemExit(0)
url = 'https://redirector.gvt1.com/edgedl/android/repository/platform-tools_r32.0.0-linux.zip'
p = archive('platform-tools.zip', url)
staging = CACHE / 'platform-tools-32-staging'
if staging.exists(): shutil.rmtree(staging)
unzip(p, staging)
properties = (staging / 'platform-tools/source.properties').read_text()
if '32.0.0' not in properties: raise RuntimeError('Unexpected platform-tools version')
destination = TOOLS / 'SDK/platform-tools'
if destination.is_symlink(): destination.unlink()
elif destination.exists():
    backup = TOOLS / 'SDK/platform-tools-before-pin'
    if backup.exists(): raise RuntimeError('Backup already exists; inspect manually')
    destination.rename(backup)
shutil.move(staging / 'platform-tools', destination); staging.rmdir()
manifest = ROOT / 'Documentation/ToolchainArchives.json'
records = json.loads(manifest.read_text())
if not any(r['archive'] == 'platform-tools.zip' for r in records):
    records.append({'archive': 'platform-tools.zip', 'sha256': hashlib.sha256(p.read_bytes()).hexdigest(), 'url': url})
    manifest.write_text(json.dumps(records, indent=2))
p.unlink()
print('Pinned isolated Unity platform-tools 32.0.0:', destination)
