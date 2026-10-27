#!/usr/bin/env python3
"""Package the runnable Unity source, keeping the original heavy art in the workspace."""
import json
import subprocess
from pathlib import Path
import zipfile

root = Path(__file__).resolve().parents[1]
paths = [root / 'README.md', root / '.gitignore']
for folder in ['Assets', 'Packages', 'ProjectSettings', 'Tools', 'Documentation']:
    paths.extend(p for p in (root / folder).rglob('*') if p.is_file() and '__pycache__' not in p.parts and p.suffix != '.pyc')
destination = root / 'Builds/EscapeWay-UnityProject.zip'
destination.parent.mkdir(parents=True, exist_ok=True)
commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=root, text=True).strip()
with zipfile.ZipFile(destination, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
    archive.writestr('EscapeWay/SOURCE_COMMIT.txt', commit + '\n')
    for path in sorted(paths):
        archive.write(path, 'EscapeWay/' + path.relative_to(root).as_posix())
    archive.writestr('EscapeWay/PACKAGE_CONTENTS.txt',
        'Runnable Unity project, prepared mobile art, source code and validation evidence.\n'
        'Original high-resolution GLB/OBJ/texture archives remain in SourceAssets in the original workspace.\n'
        'Unity caches, SDKs, private signing keys and build logs are not included.\n')
with zipfile.ZipFile(destination) as archive:
    invalid = archive.testzip()
    if invalid: raise RuntimeError('Archive verification failed: ' + invalid)
print(json.dumps({'file': str(destination), 'files': len(paths), 'bytes': destination.stat().st_size}))
