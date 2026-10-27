#!/usr/bin/env python3
"""Real touch validation of v0.4 solo APK; fixtures only prepare rare equipment/clock states."""
import argparse,json,subprocess,time
from pathlib import Path
import device_checks as d

d.OUTPUT=d.ROOT/'Documentation/V04Implementation/Device';d.OUTPUT.mkdir(parents=True,exist_ok=True);d.checks=[]
log_process=log_handle=None
observed_bot_ms=[]

def stop_log():
 global log_process,log_handle
 if log_process:
  log_process.terminate()
  try:log_process.wait(timeout=5)
  except subprocess.TimeoutExpired:log_process.kill();log_process.wait()
 if log_handle:log_handle.close()
 log_process=log_handle=None

def read():
 value=d.wait_for(lambda s:True)
 if value.get('botDecisionMs',0)>0:observed_bot_ms.append(value['botDecisionMs'])
 return value
def launch(scenario=None,label='session'):
 global log_process,log_handle
 stop_log();state=d.launch(scenario)
 pid=d.adb('shell','pidof',d.PACKAGE).split()[0];log_handle=(d.OUTPUT/(label+'-logcat.txt')).open('w')
 log_process=subprocess.Popen(['adb','logcat','--pid='+pid,'-v','threadtime'],stdout=log_handle,stderr=subprocess.STDOUT)
 return state

def idle():return d.wait_for(lambda v:v['scene']=='Match' and (v['match']['phase']==3 or (v['match']['activePlayer']==0 and not v['busy'] and not v['paused'] and v['clockArmed'] and not v['modal'])),40)
def roll():
 state=idle()
 if state['match']['phase']==0:
  d.tap('Move');state=idle()
 return state

def start(arcade):
 launch(label='arcade-menu' if arcade else 'competitive-menu');d.screenshot('01-menu')
 d.tap('StartSetup');d.tap('Arcade' if arcade else 'Competitive');d.tap('Character2','Player0Selection');d.tap('Character3','Player1Selection');d.screenshot('02-characters')
 d.tap('CharactersNext');d.tap('StartingPlayer');d.tap('Time');d.tap('Time');d.screenshot('03-settings');d.tap('StartMatch')
 if any(c['name']=='Accept' for c in read()['controls']):d.tap('Accept')
 return idle()

def move():
 data=roll();s=data['match']
 if s['phase']==3:return data
 path=d.path_to_goal(s)
 if not path:
  a=tuple(s['players'][0]['position'][k] for k in ['x','y']);enemy=tuple(s['players'][1]['position'][k] for k in ['x','y']);options=[]
  for dx,dy in [(0,1),(1,0),(0,-1),(-1,0)]:
   b=(a[0]+dx,a[1]+dy)
   if not (0<=b[0]<9 and 0<=b[1]<9) or b==enemy:continue
   blocked=False
   for w in s['walls']:
    if w['health']<=0:continue
    if w['orientation']==0:blocked|=a[0]==b[0] and a[0] in (w['x'],w['x']+1) and min(a[1],b[1])==w['y']
    else:blocked|=a[1]==b[1] and a[1] in (w['y'],w['y']+1) and min(a[0],b[0])==w['x']
   if not blocked:options.append(b)
  if not options:return d.wait_for(lambda v:v['match']['phase']==3,330)
  recent=s['players'][0].get('recentPositions',[]);options.sort(key=lambda b:sum(c['x']==b[0] and c['y']==b[1] for c in recent)*10-b[1]);path=[options[0]]
 d.tap('Move');d.board_tap(*path[0]);d.tap('Confirm',pause=0)
 d.wait_for(lambda v:v['match']['turn']>s['turn'] or v['match']['phase']==3)
 return idle()

def finish(label):
 until=time.monotonic()+240
 while read()['match']['phase']!=3 and time.monotonic()<until:move()
 data=d.wait_for(lambda v:v['match']['phase']==3 and any(c['name']=='Accept' for c in v['controls']),30)
 d.record(label+' complete real-touch match reaches goal',data['match']['finishReason']=='goal',{'turn':data['match']['turn'],'winner':data['match']['winner']});d.screenshot(label+'-result')
 return data

def perf(label):
 d.adb('shell','input','keyevent','KEYCODE_HOME');time.sleep(.8)
 value=json.loads(d.adb('exec-out','cat',d.DEVICE_FILES+'performance.json'));(d.OUTPUT/(label+'-performance.json')).write_text(json.dumps(value,indent=2))
 d.record(label+' at least 30 mean FPS and p95 <=33.333ms',value['meanFps']>=30 and value['p95FrameMs']<=1000/30,value)
 d.adb('shell','am','start','-n',d.ACTIVITY);time.sleep(1)
 if any(c['name']=='Accept' for c in read()['controls']) and read()['paused']:d.tap('Accept')
 return value

def main(duration):
 info={k:d.adb('shell','getprop',p) for k,p in [('model','ro.product.model'),('android','ro.build.version.release'),('sdk','ro.build.version.sdk')]};(d.OUTPUT/'device.json').write_text(json.dumps(info,indent=2))
 backup=d.adb('exec-out','run-as',d.PACKAGE,'cat','files/match-v2.json',check=False)
 if backup.startswith('{'):
  target=d.ROOT/'Builds/DeviceBackups';target.mkdir(exist_ok=True,parents=True);(target/('before-v04-'+str(time.time_ns())+'.json')).write_text(backup)
 data=start(False);d.screenshot('04-competitive-start')
 d.record('solo starts facing respective goal with camera fixed to human',data['viewPlayer']==0 and data['facing'][0]['z']>.99 and data['facing'][1]['z']<-.99 and data['match']['config']['solo'])
 d.record('competitive hides bomb and has nine standard walls',not any(c['name']=='Bomb' for c in data['controls']) and data['match']['players'][0]['wallInventory']==[9,0,0,0])
 yaw=data['cameraYaw'];d.board_tap(3,0);d.tap('Confirm',pause=0);d.wait_for(lambda v:v['match']['turn']>=2);data=idle()
 d.record('bot independently completes turn and human view never rotates',data['match']['turn']==3 and data['viewPlayer']==0 and abs(data['cameraYaw']-yaw)<.01 and data['match']['players'][1]['secondsLeft']<data['match']['config']['totalSeconds']/2)
 d.record('lateral walk faces actual movement',data['facing'][0]['x']<-.99)
 d.tap('Wall');d.tap('WallType0');d.tap('Rotate');d.tap('ColumnPlus');d.screenshot('05-wall-preview');before=read()['match'];d.tap('Cancel');after=read()['match']
 d.record('cancelled real-model wall preview spends nothing',before['turn']==after['turn'] and before['players'][0]['wallsLeft']==after['players'][0]['wallsLeft'])
 d.tap('Pause');data=read();banks=[p['secondsLeft'] for p in data['match']['players']];time.sleep(1.2);d.record('pause freezes both exact clocks',[p['secondsLeft'] for p in read()['match']['players']]==banks);d.screenshot('06-pause');d.tap('Accept')
 d.adb('shell','input','keyevent','KEYCODE_HOME');time.sleep(1);d.adb('shell','am','start','-n',d.ACTIVITY);d.wait_for(lambda v:v['paused']);d.record('background requires explicit continue',read()['paused']);d.tap('Accept')
 snapshot=idle();launch(label='restore');d.tap('ResumeMatch');d.wait_for(lambda v:v['paused']);restored=read();d.record('cold resume preserves turn/resources and waits paused',restored['match']['turn']==snapshot['match']['turn'] and restored['match']['players'][0]['wallInventory']==snapshot['match']['players'][0]['wallInventory'] and restored['viewPlayer']==0);d.tap('Accept');idle()
 result=finish('07-competitive');first=result['match']['config']['firstPlayer'];perf('competitive');d.tap('Accept');time.sleep(.25)
 fresh=d.wait_for(lambda v:v['match']['matchId']!=result['match']['matchId']);d.record('replay changes match identity and reverses starter',fresh['match']['config']['firstPlayer']==1-first and fresh['match']['players'][0]['wallsLeft']==9)
 data=start(True);d.screenshot('08-arcade-start');d.record('arcade equal typed inventory for human and bot',all(p['wallInventory']==[6,1,1,1] for p in data['match']['players']));finish('09-arcade');perf('arcade')
 for kind in range(6):
  launch('v04-bomb-'+str(kind),'bomb-'+str(kind));roll();d.screenshot('10-equipment-world-'+str(kind));d.tap('Bomb');d.screenshot('11-bomb-selection-'+str(kind));d.tap('BombType'+str(kind));data=read();target=next(p for p in data['wallTargets'] if p['id']==1);d.tap_xy(target['screenX'],target['screenY']);d.screenshot('12-bomb-target-'+str(kind));before=read()['match'];c=d.control(read(),'Confirm');d.tap_xy(c['x'],c['y'],pause=0);d.tap_xy(c['x'],c['y'],pause=0)
  data=d.wait_for(lambda v:v['match']['turn']>=2);s=data['match'];wall=next(w for w in s['walls'] if w['id']==1)
  expected=[50,25,70,60,0,20][kind];cost=[3,4,3,4,5,5][kind]
  d.record('bomb '+str(kind)+' actual front-volume touch, correct damage/cost and no duplicate',wall['health']==expected and s['players'][0]['charge']==5-cost and s['telemetry']['bombs']==1,{'health':wall['health'],'charge':s['players'][0]['charge'],'bombs':s['telemetry']['bombs']});d.screenshot('13-bomb-impact-'+str(kind));idle()
  if kind==3:d.record('magic splash affects adjacent wall and friendly primary target',next(w for w in s['walls'] if w['id']==2)['health']==110)
 for character in range(4):
  launch('v04-showcase-'+str(character),'character-'+str(character));roll();d.screenshot('14-character-'+str(character));d.record('character '+str(character)+' initial goal facing',read()['facing'][0]['z']>.99 and read()['facing'][1]['z']<-.99)
 launch('v04-timeout','timeout');d.wait_for(lambda v:v['match']['phase']==3,20);d.record('real clock timeout resolves result',read()['match']['finishReason']=='timeout')
 size=d.adb('shell','wm','size');old=next((s.split(':',1)[1].strip() for s in size.splitlines() if 'Override size:' in s),None)
 try:
  d.adb('shell','wm','size','1080x1920');launch('v04-near-goal','ratio-16x9');idle();d.screenshot('15-match-16x9');d.board_tap(4,8);d.tap('Confirm');d.wait_for(lambda v:v['match']['phase']==3);d.record('16x9 far goal cell touch wins',read()['match']['winner']==0)
 finally:d.adb('shell','wm','size',old or 'reset')
 if duration:soak(duration)
 finalize()

def soak(duration):
 began=time.monotonic();matches=0;launch('v04-arcade','soak')
 while time.monotonic()-began<duration:
  data=idle()
  if data['match']['phase']==3:
   d.wait_for(lambda v:any(c['name']=='Accept' for c in v['controls']));d.tap('Accept');matches+=1
  else:move()
 value=perf('soak');d.record('continuous real-match soak reaches requested duration',time.monotonic()-began>=duration,{'seconds':time.monotonic()-began,'completedMatches':matches,'performance':value});d.screenshot('16-soak-end')

def finalize():
 d.record('observed native bot decisions stay within 750ms',bool(observed_bot_ms) and max(observed_bot_ms)<=750,{'samples':len(observed_bot_ms),'maxMs':max(observed_bot_ms) if observed_bot_ms else None})
 stop_log()
 errors=[]
 for f in d.OUTPUT.glob('*-logcat.txt'):
  for line in f.read_text(errors='replace').splitlines():
   if any(t in line for t in ['FATAL EXCEPTION','ArgumentNullException','NullReferenceException','IndexOutOfRangeException','KeyNotFoundException','AndroidRuntime: FATAL','Fatal signal']):errors.append({'file':f.name,'line':line})
 (d.OUTPUT/'errors.json').write_text(json.dumps(errors,indent=2));d.record('no crash or blocking runtime exception',not errors,errors)
 print('V04 DEVICE VALIDATION COMPLETE',len(d.checks),flush=True)

def final_build_validation(duration):
 global observed_bot_ms
 previous=d.OUTPUT/'checks.json'
 if previous.exists():d.checks=json.loads(previous.read_text())
 data=launch('v04-bomb-0','final-human-wall');roll();before=read()['match']['players'][0]
 d.tap('Wall');d.tap('WallType3');d.board_tap(0,0,True);d.tap('Confirm',pause=0)
 data=d.wait_for(lambda v:v['match']['turn']>=2);p=data['match']['players'][0]
 d.record('final APK human diamond placement consumes exact typed stock',p['wallsLeft']==before['wallsLeft']-1 and p['wallInventory'][3]==before['wallInventory'][3]-1 and any(w['owner']==0 and w['kind']==3 and w['x']==0 and w['y']==0 for w in data['match']['walls']))
 idle();d.screenshot('17-final-human-wall')
 data=launch('v04-competitive','final-competitive');idle();d.screenshot('18-final-competitive')
 d.record('final competitive hides special equipment quick slots',not any(c['name'].startswith('Inventory_') for c in read()['controls']))
 move();d.record('final APK bot and directional walk still operate',read()['match']['turn']>=3 and abs(read()['cameraYaw']-315)<.01)
 if duration:soak(duration)
 finalize()

if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--soak-seconds',type=int,default=600);p.add_argument('--final-build',action='store_true');args=p.parse_args()
 try:(final_build_validation(args.soak_seconds) if args.final_build else main(args.soak_seconds))
 finally:stop_log()
