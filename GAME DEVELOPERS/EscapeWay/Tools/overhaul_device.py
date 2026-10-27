#!/usr/bin/env python3
"""Version 0.3: actual Android touches, opposite views, art checks, complete matches."""
import json
from pathlib import Path
import subprocess,time
import device_checks as d

d.OUTPUT=d.ROOT/'Documentation/Presentation/Device'; d.OUTPUT.mkdir(parents=True,exist_ok=True); d.checks=[]
log_process=log_handle=None

def stop_log():
    global log_process,log_handle
    if log_process:
        log_process.terminate()
        try:log_process.wait(timeout=5)
        except subprocess.TimeoutExpired:log_process.kill();log_process.wait()
        log_process=None
    if log_handle:log_handle.close();log_handle=None

def launch(scenario=None,name='session'):
    global log_process,log_handle
    stop_log();data=d.launch(scenario)
    pid=d.adb('shell','pidof',d.PACKAGE).split()[0]
    log_handle=(d.OUTPUT/(name+'-continuous-logcat.txt')).open('w')
    log_process=subprocess.Popen(['adb','logcat','--pid='+pid,'-v','threadtime'],stdout=log_handle,stderr=subprocess.STDOUT)
    return data

def read():return d.wait_for(lambda v:True)
def interactive():
    return d.wait_for(lambda v:v['scene']=='Match' and not v['busy'] and not v['paused'] and not v['modal'] and v['clockArmed'] and not v['transitioning'] and not v['match']['handoverPending'] and v['viewPlayer']==v['match']['activePlayer'],35)

def resume_if_needed():
    if any(c['name']=='Resume' for c in read()['controls']):d.tap('Resume')
    return interactive()

def start(arcade=False):
    launch(name='arcade-menu' if arcade else 'competitive-menu');d.screenshot('01-menu')
    d.tap('StartSetup');d.tap('Arcade' if arcade else 'Competitive')
    d.tap('Character2','Player0Selection');d.tap('Character3','Player1Selection');d.screenshot('02-characters')
    d.tap('CharactersNext');d.tap('StartingPlayer');d.screenshot('03-configuration');d.tap('StartMatch')
    if any(c['name']=='Accept' for c in read()['controls']):d.tap('Accept')
    return interactive()

def roll():
    data=interactive()
    if data['match']['phase']==0:
        d.tap('RollDice');data=d.wait_for(lambda v:not v['busy'] and v['clockArmed'] and v['match']['phase']==1)
    return data

def move_one():
    data=roll();state=data['match'];path=d.path_to_goal(state)
    if not path:raise AssertionError('No legal path in smoke match')
    d.tap('MoveMode');d.board_tap(*path[0]);d.tap('ConfirmAction')
    d.wait_for(lambda v:v['match']['turn']>state['turn'] or v['match']['phase']==3)
    if read()['match']['phase']==3:return d.wait_for(lambda v:any(c['name']=='Replay' for c in v['controls']))
    return interactive()

def bomb(wall_id,capture=None):
    data=roll();p=next(p for p in data['wallTargets'] if p['id']==wall_id)
    d.tap('BombMode');d.tap_xy(p['screenX'],p['screenY']);d.tap('ConfirmAction',pause=0)
    if capture:
        time.sleep(.08);d.screenshot(capture)
    return interactive()

def finish_match(label):
    until=time.monotonic()+240
    while read()['match']['phase']!=3 and time.monotonic()<until:move_one()
    data=d.wait_for(lambda v:any(c['name']=='Replay' for c in v['controls']))
    d.record(label+' complete match reaches goal',data['match']['finishReason']=='goal')
    d.screenshot(label+'-result');return data

def performance(label):
    # Pause flush includes the final partial sampling window. Resume explicitly afterwards.
    d.adb('shell','input','keyevent','KEYCODE_HOME');time.sleep(.8)
    data=json.loads(d.adb('exec-out','cat',d.DEVICE_FILES+'performance.json'))
    (d.OUTPUT/(label+'-performance.json')).write_text(json.dumps(data,indent=2))
    d.record(label+' mean and p95 meet 30fps',data['meanFps']>=30 and data['p95FrameMs']<=1000/30,data)
    d.adb('shell','am','start','-n',d.ACTIVITY);time.sleep(1)
    if any(c['name']=='Resume' for c in read()['controls']):d.tap('Resume')
    return data

def main():
    info={k:d.adb('shell','getprop',p) for k,p in [('model','ro.product.model'),('android','ro.build.version.release'),('sdk','ro.build.version.sdk')]}
    (d.OUTPUT/'device.json').write_text(json.dumps(info,indent=2))
    backup=d.adb('exec-out','run-as',d.PACKAGE,'cat','files/match-v2.json',check=False)
    if backup.startswith('{'):
        p=d.ROOT/'Builds/DeviceBackups';p.mkdir(parents=True,exist_ok=True)
        target=p/'before-v03-smoke.json'
        if target.exists(): target=p/('before-v03-smoke-'+str(time.time_ns())+'.json')
        target.write_text(backup)
    data=start();d.screenshot('04-competitive-view0')
    d.record('portrait initial automatic turn without ready button',data['height']>data['width'] and data['viewPlayer']==0 and not any(c['name']=='ReadyTurn' for c in data['controls']))
    d.record('competitive has no dice bomb or repair controls',not any(c['name'] in ['RollDice','BombMode','RepairMode'] for c in data['controls']))
    d.board_tap(4,3);d.record('long move has no confirmation',not any(c['name']=='ConfirmAction' for c in read()['controls']))
    d.tap('WallMode');d.board_tap(3,3,True);d.tap('RotateWall');d.tap('WallRight');d.screenshot('05-wall-precision')
    d.tap('CancelPreview');state=read()['match'];d.record('cancel does not spend turn or wall',state['turn']==1 and not state['walls'] and state['players'][0]['wallsLeft']==9)
    d.tap('WallMode');d.board_tap(3,3,True);c=d.control(read(),'ConfirmAction')
    yaw=data['cameraYaw'];d.tap_xy(c['x'],c['y'],0);d.tap_xy(c['x'],c['y'],0)
    d.wait_for(lambda v:v['match']['turn']==2);data=interactive();state=data['match']
    d.record('rapid duplicate touch commits one wall and auto rotates',state['turn']==2 and len(state['walls'])==1 and state['players'][0]['wallsLeft']==8 and data['viewPlayer']==1 and abs(abs(data['cameraYaw']-yaw)-180)<.1)
    d.screenshot('06-competitive-view1')
    d.tap('WallMode');d.board_tap(3,3,True);data=read()
    d.record('overlap preview is invalid from opposite view',not d.control(data,'ConfirmAction')['enabled'] and data['match']['players'][1]['wallsLeft']==9)
    d.screenshot('07-invalid-wall');d.tap('CancelPreview')
    before=read()['match'];after=move_one()['match'];i=before['activePlayer'];a=before['players'][i]['position'];b=after['players'][i]['position']
    d.record('rotated-view real touch moves one orthogonal cell',abs(a['x']-b['x'])+abs(a['y']-b['y'])==1 and after['turn']==before['turn']+1)
    d.tap('Pause');state=read()['match'];banks=[p['secondsLeft'] for p in state['players']];time.sleep(1.2)
    d.record('pause freezes exact time banks',[p['secondsLeft'] for p in read()['match']['players']]==banks);d.screenshot('08-pause');d.tap('Resume')
    d.adb('shell','input','keyevent','KEYCODE_HOME');time.sleep(1.1);d.adb('shell','am','start','-n',d.ACTIVITY)
    d.wait_for(lambda v:v['paused']);d.record('background waits for explicit resume',read()['paused']);d.tap('Resume')
    snapshot=interactive();d.collect_log('before-restore')
    launch(name='restored');d.tap('ResumeMatch');d.wait_for(lambda v:any(c['name']=='Resume' for c in v['controls']))
    data=read();d.record('restoration rebuilds owner and stays paused',data['paused'] and data['viewPlayer']==snapshot['match']['activePlayer'])
    d.tap('Resume');data=interactive();state=data['match']
    d.record('cold restore preserves resources and cannot refund clock',state['turn']==snapshot['match']['turn'] and state['walls']==snapshot['match']['walls'] and all(state['players'][i]['secondsLeft']<=snapshot['match']['players'][i]['secondsLeft']+.1 for i in range(2)))
    result=finish_match('09-competitive');first=result['match']['config']['firstPlayer'];performance('competitive');d.collect_log('competitive')
    d.tap('Replay');data=interactive();state=data['match']
    d.record('rematch reverses starter and derives matching view',state['activePlayer']==1-first and data['viewPlayer']==1-first and state['turn']==1 and not state['walls'] and all(p['wallsLeft']==9 and p['secondsLeft']>119 for p in state['players']))
    d.screenshot('10-rematch')
    start(True);finish_match('11-arcade');performance('arcade');d.collect_log('arcade-full')
    launch('arcade-bomb','bomb');data=roll();d.record('arcade charge is optional bomb not extra movement',data['match']['stepsLeft']==1 and d.control(data,'MoveMode')['enabled'] and d.control(data,'BombMode')['enabled'])
    data=bomb(1,'12a-bomb-flight-view0');d.record('front-face volume selects bomb target and keeps positive wall',data['match']['walls'][0]['health']==50 and data['match']['players'][0]['charge']==0);d.screenshot('12-bomb-hit')
    data=bomb(1,'13a-bomb-flight-view1');d.record('opposite-view bomb destroys wall with equal damage',data['match']['walls'][0]['health']==0 and data['match']['players'][1]['charge']==0);d.screenshot('13-bomb-destroyed');d.collect_log('bomb')
    for character in range(4):
        launch('showcase-'+str(character),'art-'+str(character));roll();d.screenshot('14-character-'+str(character)+'-view0')
        data=move_one();d.screenshot('14-character-'+str(character)+'-view1')
        d.record('character '+str(character)+' visible with intact art fixture in both views',data['match']['config']['characters']==[character,(character+1)%4] and data['viewPlayer']==1 and len(data['match']['walls'])==5)
        d.collect_log('art-'+str(character))
    launch('timeout','timeout');d.wait_for(lambda v:v['match']['phase']==3,20)
    d.record('automatic turn clock expiration resolves winner',read()['match']['finishReason']=='timeout');d.collect_log('timeout')
    size=d.adb('shell','wm','size');previous=next((s.split(':',1)[1].strip() for s in size.splitlines() if 'Override size:' in s),None)
    try:
        d.adb('shell','wm','size','1080x1920');time.sleep(1);launch('near-goal','ratio-16x9');interactive()
        d.board_tap(4,8);d.tap('ConfirmAction');d.wait_for(lambda v:v['match']['phase']==3)
        d.record('16x9 oblique far-edge touch reaches winning cell',read()['match']['winner']==0);d.screenshot('15-ratio-16x9');d.collect_log('ratio-16x9')
    finally:d.adb('shell','wm','size',previous or 'reset');time.sleep(1)
    print('PRESENTATION DEVICE CHECKS COMPLETE',len(d.checks),flush=True)

if __name__=='__main__':
    try:main()
    finally:stop_log()
