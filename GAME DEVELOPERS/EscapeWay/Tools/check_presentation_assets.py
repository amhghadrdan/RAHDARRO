#!/usr/bin/env python3
"""Independent semantic check against glTF material roles, not ZIP filenames."""
from pathlib import Path
import io,json,struct,hashlib
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[1];rows=[]
for role in ['Engineer','Warrior','Wizard','King']:
    name='Character_'+role
    with (ROOT/'SourceAssets/Models'/f'{name}_Source.glb').open('rb') as f:
        f.seek(12);length,_=struct.unpack('<II',f.read(8));g=json.loads(f.read(length));f.read(8);base=f.tell()
        info=g['materials'][0]['pbrMetallicRoughness']['baseColorTexture'];im=g['images'][g['textures'][info['index']]['source']];v=g['bufferViews'][im['bufferView']]
        f.seek(base+v.get('byteOffset',0));source=Image.open(io.BytesIO(f.read(v['byteLength']))).convert('RGB').resize((2048,2048),Image.Resampling.LANCZOS)
    output=Image.open(ROOT/'Assets/EscapeWay/Art/Textures'/f'{name}_BaseColor.png').convert('RGB')
    assert output.size==(2048,2048)
    expected=hashlib.sha256(source.tobytes()).hexdigest();actual=hashlib.sha256(output.tobytes()).hexdigest()
    assert expected==actual,name+' BaseColor is not the actual glTF color texture'
    normal=np.asarray(Image.open(ROOT/'Assets/EscapeWay/Art/Textures'/f'{name}_Normal.png').convert('RGB'))
    assert float(normal[:,:,2].mean())>200,name+' Normal map is not a tangent-space normal texture'
    rows.append({'asset':name,'basecolor_matches_authoritative_gltf_pixels':True,'decoded_basecolor_sha256':actual,'normal_mean_blue':float(normal[:,:,2].mean())})
(ROOT/'Documentation/Presentation/SemanticTextureChecks.json').write_text(json.dumps(rows,indent=2))
print('PASS: all four BaseColor maps match glTF semantic pixels; Normal maps have correct tangent-space data.')
