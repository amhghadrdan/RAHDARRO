#!/usr/bin/env python3
"""Touch-review character screens/movement; restore the phone's save and preferences."""
import hashlib
import json
from pathlib import Path
import subprocess
import time
import device_checks as d

d.OUTPUT=d.ROOT/'Documentation/CharacterMotion046/Device'
d.OUTPUT.mkdir(parents=True,exist_ok=True)


def idle():
    return d.wait_for(lambda s:s['scene']=='Match' and not s['busy'] and not s['paused'] and s['clockArmed'] and s['match']['activePlayer']==0,30)


def backup_phone():
    backup=d.ROOT/'Builds/DeviceBackups'/('character-motion-046-'+str(time.time_ns()))
    backup.mkdir(parents=True)
    manifest={}
    for name in ['match-v3.json','match-v2.json','playerprefs.xml']:
        source=['run-as',d.PACKAGE,'cat','shared_prefs/'+d.PACKAGE+'.v2.playerprefs.xml'] if name=='playerprefs.xml' else ['cat',d.DEVICE_FILES+name]
        result=subprocess.run(['adb','exec-out',*source],capture_output=True,timeout=20)
        manifest[name]={'exists':result.returncode==0}
        if result.returncode==0:
            (backup/name).write_bytes(result.stdout)
            manifest[name]['sha256']=hashlib.sha256(result.stdout).hexdigest()
    (backup/'manifest.json').write_text(json.dumps(manifest,indent=2))
    return backup,manifest


def main():
    version=d.adb('shell','dumpsys','package',d.PACKAGE)
    d.record('installed APK is 0.4.6', 'versionName=0.4.6' in version and 'versionCode=10 ' in version)
    backup,manifest=backup_phone()
    for name,entry in manifest.items():
        if entry['exists']:
            assert hashlib.sha256((backup/name).read_bytes()).hexdigest()==entry['sha256']
    recorder=None
    try:
        d.launch()
        remote_video='/sdcard/escapeway-character-motion-046.mp4'
        recorder=subprocess.Popen(['adb','shell','screenrecord','--size','540x1200','--bit-rate','3000000','--time-limit','25',remote_video],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        for character in range(4):
            d.tap('StartSetup');d.tap('Arcade');d.tap('Character'+str(character),'Player0Selection');d.tap('Back');d.tap('Back')
            d.wait_for(lambda s:any(c['name']=='Settings' for c in s['controls']))
            d.screenshot('home-'+str(character))
            d.tap('Settings');d.wait_for(lambda s:any(c['name']=='CloseSettings' for c in s['controls']))
            d.screenshot('settings-'+str(character));d.tap('CloseSettings')
            d.record('character '+str(character)+' opens home and settings through real touch',True)
        d.collect_log('menu-characters')
        recorder.wait(timeout=30)
        d.adb('pull',remote_video,d.OUTPUT/'menu-motion.mp4');d.adb('shell','rm',remote_video)
        for character in range(4):
            d.launch('v04-showcase-'+str(character));state=idle()
            if state['match']['phase']==0:d.tap('Move');state=idle()
            d.screenshot('board-'+str(character))
            d.tap('Move');d.board_tap(3,0);d.tap('Confirm',pause=0)
            state=d.wait_for(lambda s:s['match']['turn']>=3 and not s['busy'] and s['clockArmed'] and s['match']['activePlayer']==0,30)
            pawn=state['pawnPositions'][0];facing=state['facing'][0]
            d.record('character '+str(character)+' steps left and faces its actual direction',state['match']['config']['characters'][0]==character and abs(pawn['x']+1)<.001 and abs(pawn['z']+4)<.001 and facing['x']<-.999,{'position':pawn,'facing':facing})
            d.screenshot('step-'+str(character))
            d.tap('Pause');held=d.wait_for(lambda s:s['paused']);time.sleep(.75);after=d.telemetry()
            d.record('character '+str(character)+' pause holds pawn and clocks',held['pawnPositions']==after['pawnPositions'] and [p['secondsLeft'] for p in held['match']['players']]==[p['secondsLeft'] for p in after['match']['players']])
            d.tap('Accept');idle();d.collect_log('board-character-'+str(character))
        d.launch('v04-near-goal');idle();d.tap('Move');d.board_tap(4,8);d.tap('Confirm',pause=0)
        d.wait_for(lambda s:s['match']['phase']==3 and any(c['name']=='Accept' for c in s['controls']),15)
        time.sleep(1.5);d.screenshot('victory-settled');d.collect_log('victory')
        d.launch('v04-timeout')
        d.wait_for(lambda s:s['match']['phase']==3 and any(c['name']=='Accept' for c in s['controls']),20)
        time.sleep(1.5);d.screenshot('defeat-settled');d.collect_log('defeat')
        d.record('victory and defeat reach visible result controls on phone',True)
    finally:
        if recorder is not None and recorder.poll() is None:
            recorder.terminate()
        d.adb('shell','am','force-stop',d.PACKAGE)
        restored={}
        for name,entry in manifest.items():
            if name=='playerprefs.xml':
                target='shared_prefs/'+d.PACKAGE+'.v2.playerprefs.xml'
                if entry['exists']:
                    temporary='/data/local/tmp/escapeway-motion-prefs.xml'
                    d.adb('push',backup/name,temporary);d.adb('shell','run-as',d.PACKAGE,'cp',temporary,target);d.adb('shell','rm',temporary)
                    actual=d.adb('exec-out','run-as',d.PACKAGE,'cat',target,binary=True)
                    restored[name]=hashlib.sha256(actual).hexdigest()==entry['sha256']
                else:
                    d.adb('shell','run-as',d.PACKAGE,'rm','-f',target);restored[name]=True
            else:
                target=d.DEVICE_FILES+name
                if entry['exists']:
                    d.adb('push',backup/name,target)
                    actual=d.adb('exec-out','cat',target,binary=True)
                    restored[name]=hashlib.sha256(actual).hexdigest()==entry['sha256']
                else:
                    d.adb('shell','rm','-f',target);restored[name]=True
        d.record('original phone saves and preferences restored byte for byte',all(restored.values()),restored)
        d.launch()
    (d.OUTPUT/'device.json').write_text(json.dumps({'model':d.adb('shell','getprop','ro.product.model'),'android':d.adb('shell','getprop','ro.build.version.release'),'width':1080,'height':2400,'version':'0.4.6'},indent=2))


if __name__=='__main__':
    main()
