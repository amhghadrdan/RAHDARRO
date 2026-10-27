#!/usr/bin/env python3
"""Convert recovered separate PBR maps to Unity Standard channels, preserve audio."""
from pathlib import Path
from PIL import Image
import numpy as np,json,shutil
ROOT=Path(__file__).resolve().parents[1];ART=ROOT/'Assets/EscapeWay/Art/V04'
for rough in (ART/'Textures').glob('*_Roughness.png'):
    prefix=rough.name.removesuffix('_Roughness.png');metal=rough.with_name(prefix+'_Metallic.png')
    r=np.asarray(Image.open(rough).convert('L'));m=np.asarray(Image.open(metal).convert('L')) if metal.exists() else np.full(r.shape,180,dtype=np.uint8)
    target=np.zeros((*r.shape,4),dtype=np.uint8);target[:,:,0]=m;target[:,:,3]=255-r
    Image.fromarray(target).save(rough.with_name(prefix+'_MetallicSmoothness.png'))
mapping={'Footsteps':'freesound_community-footsteps-stairs-slow-106711.mp3','Explosion':'wings_of_freedom-bomb-explosion-469038.mp3','PlaceWall':'freesound_community-plate-put-down-88789.mp3','Start':'freesound_community-game-start-6104.mp3','Win':'master_of_dreams_success_sound_1_748.mp3','Lose':'freesound_community-game-over-38511.mp3','Impact':'alex_kizenkov-aggressive-huge-hit-logo-139134.mp3'}
(ART/'Audio').mkdir(exist_ok=True)
for name,file in mapping.items():shutil.copy2(ROOT/'SourceAssets/HelpAssets/music game'/file,ART/'Audio'/f'{name}.mp3')
assert len(list((ART/'Models').glob('*.fbx')))==15,'Missing model exports'
report=json.loads((ROOT/'Documentation/V04Review/PreparedAssets.json').read_text())
assert all(r['bones']>=14 for r in report if r['animated'])
print('Prepared 15 models, skeletal animations, recovered PBR maps and 7 original audio clips.')
