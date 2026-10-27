#!/usr/bin/env python3
"""Prepare mobile PBR maps from the supplied ZIP; wall UVs use Blender rebakes."""
from pathlib import Path
import hashlib, io, json, struct, zipfile
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/EscapeWay/Art/Textures'; OUT.mkdir(parents=True,exist_ok=True)
ARCHIVE=ROOT/'SourceAssets/Textures/Original_Texture_Archive.zip'
EXTRACTED=ROOT/'SourceAssets/Textures/Extracted'
RECORDS=[]
MAPPING={'ConstructionWorker':'Character_Engineer','Viking':'Character_Warrior','Wizard':'Character_Wizard','King':'Character_King'}

def maps(name, base, normal, packed, size, source):
    def resize(im): return im.convert('RGB').resize((size,size),Image.Resampling.LANCZOS)
    resize(base).save(OUT/(name+'_BaseColor.png'))
    # Renormalize tangent-space normals after filtering.
    n=np.asarray(resize(normal),dtype=np.float32)/127.5-1
    n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),.0001)
    Image.fromarray(np.uint8(np.clip((n+1)*127.5,0,255))).save(OUT/(name+'_Normal.png'))
    p=np.asarray(resize(packed)); converted=np.zeros((size,size,4),dtype=np.uint8)
    converted[:,:,0]=p[:,:,2]; converted[:,:,3]=255-p[:,:,1]
    Image.fromarray(converted).save(OUT/(name+'_MetallicSmoothness.png'))
    Image.fromarray(p[:,:,0]).save(OUT/(name+'_Occlusion.png'))
    RECORDS.append({'asset':name,'source':source,'texture_size':size,'source_size':list(base.size),
        'channels':{'metallic':'B -> Unity R','smoothness':'1-G -> Unity A','occlusion':'R'},'normal':'filtered and renormalized tangent space'})

with zipfile.ZipFile(ARCHIVE) as z:
    for member in z.infolist():
        if member.is_dir(): continue
        dest=EXTRACTED/member.filename
        if not dest.resolve().is_relative_to(EXTRACTED.resolve()): raise ValueError('Invalid archive path')
        dest.parent.mkdir(parents=True,exist_ok=True)
        data=z.read(member); dest.write_bytes(data)
    for folder,name in MAPPING.items():
        base=EXTRACTED/'textures_by_model'/folder
        # The supplied ZIP swapped the two filenames. Decoded pixels match the
        # authoritative glTF BaseColor/Normal semantics in this order.
        images=[Image.open(base/f) for f in ['normal.png','base_color.png','roughness_metallic_ao.png']]
        maps(name,*images,2048,'ZIP:textures_by_model/'+folder)
        RECORDS[-1]['filename_roles']={'normal.png':'BaseColor','base_color.png':'Normal','roughness_metallic_ao.png':'ORM'}
        RECORDS[-1]['source_sha256']={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in base.glob('*.png')}

# The ZIP does not contain the arena or walls. Arena uses original GLB maps;
# wall material images are left intact because their low mesh has rebaked UVs.
p=ROOT/'SourceAssets/Models/Arena_Neon_Source.glb'
with p.open('rb') as f:
    f.seek(12); length,_=struct.unpack('<II',f.read(8)); g=json.loads(f.read(length)); f.read(8); start=f.tell()
    m=g['materials'][0]
    def read(info):
        im=g['images'][g['textures'][info['index']]['source']]; v=g['bufferViews'][im['bufferView']]
        f.seek(start+v.get('byteOffset',0)); return Image.open(io.BytesIO(f.read(v['byteLength'])))
    maps('Arena_Neon',read(m['pbrMetallicRoughness']['baseColorTexture']),read(m['normalTexture']),read(m['pbrMetallicRoughness']['metallicRoughnessTexture']),2048,p.name)
report=ROOT/'Documentation/Presentation'; report.mkdir(parents=True,exist_ok=True)
(report/'TextureSources.json').write_text(json.dumps({'zip_sha256':hashlib.sha256(ARCHIVE.read_bytes()).hexdigest(),'assets':RECORDS,
    'unused_set':'Character6 preserved in extracted sources; no corresponding playable model supplied',
    'walls':'1024px selected-to-active bake from original GLBs, performed by prepare_assets.py'},indent=2))
print('Prepared four ZIP character materials and original arena; preserved wall UV rebakes.')
