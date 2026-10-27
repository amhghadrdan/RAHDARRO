#!/usr/bin/env python3
"""Exercise the installed development APK through real Android touch events.

Telemetry is read from the app's development files. Test fixtures only make rare rolls and
timeouts deterministic; all tested actions still enter through visible controls.
"""
import argparse
from collections import deque
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'Documentation/Validation/Device'
PACKAGE = 'com.beyond.escapeway'
ACTIVITY = PACKAGE + '/com.unity3d.player.UnityPlayerActivity'
DEVICE_FILES = '/sdcard/Android/data/' + PACKAGE + '/files/'
OUTPUT.mkdir(parents=True, exist_ok=True)
checks = []


def adb(*args, timeout=35, binary=False, check=True):
    p = subprocess.run(['adb', *map(str, args)], capture_output=True, timeout=timeout)
    if check and p.returncode:
        raise RuntimeError('adb ' + ' '.join(map(str, args)) + ': ' + p.stderr.decode(errors='replace')[:400])
    return p.stdout if binary else p.stdout.decode(errors='replace').strip()


def telemetry():
    try:
        return json.loads(adb('exec-out', 'cat', DEVICE_FILES + 'telemetry.json'))
    except (ValueError, RuntimeError):
        return None


def wait_for(predicate, timeout=30):
    deadline = time.monotonic() + timeout
    last = None
    while time.monotonic() < deadline:
        last = telemetry()
        if last and predicate(last):
            return last
        time.sleep(.35)
    raise AssertionError('Timed out waiting for device state: ' + json.dumps(last, ensure_ascii=False)[:1000])


def ready():
    return wait_for(lambda d: d['scene'] == 'Match' and not d['busy'] and not d['paused'])


def record(name, condition, details=None):
    checks[:] = [entry for entry in checks if entry['name'] != name]
    checks.append({'name': name, 'passed': bool(condition), 'details': details})
    (OUTPUT / 'checks.json').write_text(json.dumps(checks, indent=2, ensure_ascii=False))
    print(('PASS ' if condition else 'FAIL ') + name, flush=True)
    if not condition:
        raise AssertionError(name + ': ' + str(details))


def launch(scenario=None):
    adb('shell', 'input', 'keyevent', 'KEYCODE_WAKEUP')
    adb('shell', 'wm', 'dismiss-keyguard', check=False)
    adb('shell', 'am', 'force-stop', PACKAGE)
    adb('shell', 'rm', DEVICE_FILES + 'telemetry.json', check=False)
    args = ['shell', 'am', 'start', '-n', ACTIVITY, '--ez', 'escape_diagnostics', 'true']
    if scenario:
        args += ['--es', 'escape_scenario', scenario]
    adb(*args)
    time.sleep(2)
    return wait_for(lambda d: d['scene'] == ('Match' if scenario else 'MainMenu'), 35)


def control(data, name, path=None):
    values = [c for c in data['controls'] if c['name'] == name and (path is None or path in c['path'])]
    if not values:
        raise AssertionError('Control missing: ' + name)
    return values[0]


def tap_xy(x, y, pause=.85):
    adb('shell', 'input', 'tap', round(x), round(y))
    if pause:
        time.sleep(pause)


def tap(name, path=None, pause=.85):
    data = wait_for(lambda d: any(c['name'] == name and c['enabled'] and (path is None or path in c['path']) for c in d['controls']))
    c = control(data, name, path)
    tap_xy(c['x'], c['y'], pause)
    return telemetry()


def board_tap(x, y, anchor=False):
    data = ready()
    points = data['anchors' if anchor else 'cells']
    point = next(c for c in points if c['x'] == x and c['y'] == y)
    tap_xy(point['screenX'], point['screenY'])


def screenshot(name):
    activity = adb('shell', 'dumpsys', 'activity', 'activities')
    focused = [line for line in activity.splitlines() if 'topResumedActivity=' in line or 'mResumedActivity:' in line]
    if not any(PACKAGE in line for line in focused):
        raise AssertionError('Game is not the foreground activity; screenshot skipped')
    (OUTPUT / (name + '.png')).write_bytes(adb('exec-out', 'screencap', '-p', binary=True))


def collect_log(name):
    pid = adb('shell', 'pidof', PACKAGE)
    if not pid:
        record(name + ' process alive', False)
    text = adb('logcat', '-d', '--pid=' + pid.split()[0], '-v', 'threadtime')
    (OUTPUT / (name + '-logcat.txt')).write_text(text)
    errors = [line for line in text.splitlines() if any(s in line for s in ['NullReferenceException', 'MissingReferenceException', 'IndexOutOfRangeException', 'FATAL EXCEPTION', 'Fatal signal', 'ArgumentException:', 'Shader is not supported', "Can't add component", 'EscapeWay save:'])]
    record(name + ' no runtime exceptions', not errors, errors[:8])


def path_to_goal(state):
    player = state['activePlayer']
    start = tuple(state['players'][player]['position'][k] for k in ['x', 'y'])
    opponent = tuple(state['players'][1 - player]['position'][k] for k in ['x', 'y'])
    def blocked(a, b):
        for wall in state['walls']:
            if wall['health'] <= 0:
                continue
            x, y = wall['x'], wall['y']
            if wall['orientation'] == 0:
                if a[0] == b[0] and a[0] in (x, x + 1) and min(a[1], b[1]) == y:
                    return True
            elif a[1] == b[1] and a[1] in (y, y + 1) and min(a[0], b[0]) == x:
                return True
        return False
    def goal(p):
        return p == (4, 4) if state['config']['goal'] == 1 else p[1] == (8 if player == 0 else 0)
    queue = deque([start]); previous = {start: None}
    while queue:
        current = queue.popleft()
        if current != start and goal(current):
            result = []
            while current != start:
                result.append(current); current = previous[current]
            return result[::-1]
        for dx, dy in [(0, 1), (1, 0), (0, -1), (-1, 0)]:
            point = current[0] + dx, current[1] + dy
            if 0 <= point[0] < 9 and 0 <= point[1] < 9 and point not in previous and point != opponent and not blocked(current, point):
                previous[point] = current; queue.append(point)
    return []


def bomb_if_required(data):
    if data['match']['phase'] != 2:
        return data
    wall = next(w for w in data['match']['walls'] if w['health'] > 0)
    tap('BombMode'); board_tap(wall['x'], wall['y'], True); tap('ConfirmAction')
    return ready()


def play_to_result(timeout=150):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        data = ready(); state = data['match']
        if state['phase'] == 3:
            return data
        if state['phase'] == 0:
            tap('RollDice'); continue
        if state['phase'] == 2:
            bomb_if_required(data); continue
        path = path_to_goal(state)
        if not path:
            tap('EndTurn'); continue
        target = path[min(len(path), state['stepsLeft']) - 1]
        tap('MoveMode'); board_tap(*target); tap('ConfirmAction')
    raise AssertionError('Could not finish full match through touch controls')


def normal_suite():
    data = launch(); screenshot('01-menu')
    record('portrait native display', data['height'] > data['width'], [data['width'], data['height']])
    tap('Character2', 'Player0Selection'); tap('Character3', 'Player1Selection')
    tap('Goal'); tap('Time'); screenshot('02-character-selection')
    tap('StartMatch')
    data = telemetry()
    if any(c['name'] == 'Accept' for c in data['controls']):
        tap('Accept')
    data = ready(); state = data['match']
    record('selected characters destination and clock reach match', state['config']['characters'] == [2, 3] and state['config']['goal'] == 1 and state['config']['totalSeconds'] == 240)
    screenshot('03-match')
    tap('RollDice'); data = ready()
    record('two dice determine movement budget', data['match']['stepsLeft'] == data['match']['die1'] + data['match']['die2'])
    before = data['match']['players'][0]['position'].copy()
    board_tap(4, 1); screenshot('04-path-preview'); tap('CancelPreview')
    record('cancelled path does not move pawn', ready()['match']['players'][0]['position'] == before)
    tap('WallMode'); board_tap(3, 2, True); tap('RotateWall'); screenshot('05-wall-preview'); tap('ConfirmAction')
    data = ready(); record('wall placement consumes once and changes turn', len(data['match']['walls']) == 1 and data['match']['players'][0]['wallsLeft'] == 8 and data['match']['activePlayer'] == 1)
    screenshot('06-wall-placed')
    tap('RollDice'); data = ready()
    while data['match']['phase'] == 2:
        bomb_if_required(data); tap('RollDice'); data = ready()
    tap('WallMode'); board_tap(3, 2, True); data = telemetry()
    record('overlapping wall cannot be confirmed', not control(data, 'ConfirmAction')['enabled'])
    screenshot('07-invalid-wall'); tap('CancelPreview')
    tap('WallMode'); board_tap(1, 4, True)
    data = telemetry(); c = control(data, 'ConfirmAction'); count = len(data['match']['walls'])
    tap_xy(c['x'], c['y'], 0); tap_xy(c['x'], c['y'])
    data = ready(); record('rapid duplicate touch creates only one wall', len(data['match']['walls']) == count + 1)
    tap('Pause'); paused = wait_for(lambda d: d['paused']); time.sleep(2.3); later = telemetry()
    record('pause freezes both clocks', [p['secondsLeft'] for p in paused['match']['players']] == [p['secondsLeft'] for p in later['match']['players']])
    screenshot('08-pause-and-volume'); tap('Sound'); tap('Sound'); tap('Resume')
    saved = ready()['match']
    adb('shell', 'input', 'keyevent', 'KEYCODE_HOME'); time.sleep(2); adb('shell', 'am', 'start', '-n', ACTIVITY); time.sleep(1)
    data = wait_for(lambda d: d['paused'] and d['modal'])
    record('background return requires explicit resume', data['paused'] and data['modal']); screenshot('09-background-return'); tap('Resume')
    tap('Pause'); tap('ExitToMenu'); tap('Accept'); wait_for(lambda d: d['scene'] == 'MainMenu')
    collect_log('normal-before-restart')
    launch(); screenshot('10-cold-start-resume'); tap('ResumeMatch'); data = ready()
    record('cold process restart restores board and inventory', data['match']['walls'] == saved['walls'] and [p['position'] for p in data['match']['players']] == [p['position'] for p in saved['players']])
    result = play_to_result(); record('complete center match reaches result', result['match']['phase'] == 3 and result['match']['finishReason'] == 'goal'); screenshot('11-center-result')
    tap('Replay'); wait_for(lambda d: d['scene'] == 'Match' and d['match']['phase'] != 3); data = ready(); record('replay resets board and resources', not data['match']['walls'] and all(p['wallsLeft'] == 9 and p['coins'] == 50 for p in data['match']['players']))
    tap('Pause'); tap('ExitToMenu'); tap('Accept'); wait_for(lambda d: d['scene'] == 'MainMenu')
    tap('StartMatch'); tap('Accept'); ready(); result = play_to_result()
    record('complete cross-board match reaches result', result['match']['config']['goal'] == 0 and result['match']['finishReason'] == 'goal'); screenshot('12-cross-board-result'); collect_log('normal')


def fixture_suite():
    launch('bomb'); ready(); tap('RollDice'); data = ready()
    record('double six requires bomb and disables movement', data['match']['phase'] == 2 and not control(data, 'MoveMode')['enabled'])
    screenshot('13-double-six'); tap('BombMode'); board_tap(3, 3, True); tap('ConfirmAction'); data = ready()
    record('bomb destroys target immediately and ends turn', data['match']['walls'][0]['health'] == 0 and data['match']['activePlayer'] == 1)
    screenshot('14-bomb-destruction'); collect_log('bomb')
    launch('repair'); ready(); tap('RollDice'); tap('RepairMode'); board_tap(1, 2, True); tap('ConfirmAction'); data = ready()
    record('repair restores wall and consumes exactly 20 coins', data['match']['walls'][1]['health'] == 100 and data['match']['players'][0]['coins'] == 30 and data['match']['players'][0]['maintenanceUsed'])
    screenshot('15-repair'); tap('RollDice'); tap('EndTurn'); tap('RollDice'); data = ready()
    record('maintenance cannot be repeated', not control(data, 'RepairMode')['enabled']); collect_log('repair')
    launch('rebuild'); ready(); tap('RollDice'); tap('RepairMode'); board_tap(5, 4, True); tap('ConfirmAction'); data = ready()
    record('rebuild costs 30 coins without refunding a wall', data['match']['walls'][2]['health'] == 100 and data['match']['players'][0]['coins'] == 20 and data['match']['players'][0]['wallsLeft'] == 7)
    screenshot('16-rebuild'); collect_log('rebuild')
    launch('timeout'); ready(); result = wait_for(lambda d: d['match'] and d['match']['phase'] == 3, 15)
    record('clock expiration produces correct shared result', result['match']['winner'] == 1 and result['match']['finishReason'] == 'timeout' and result['match']['players'][0]['secondsLeft'] == 0)
    screenshot('17-timeout-result'); collect_log('timeout')


def ratio_suite():
    previous = adb('shell', 'wm', 'size')
    override = next((line.split(':', 1)[1].strip() for line in previous.splitlines() if line.startswith('Override size:')), None)
    try:
        adb('shell', 'wm', 'size', '1080x1920'); time.sleep(2)
        launch(); wait_for(lambda d: d['width'] == 1080 and d['height'] <= 1920); screenshot('18-menu-16x9')
        launch('center'); ready(); screenshot('19-board-16x9'); tap('RollDice'); board_tap(4, 4); tap('ConfirmAction'); result = ready()
        record('16x9 layout accepts real board touch', result['match']['phase'] == 3 and result['match']['winner'] == 0)
        collect_log('ratio-16x9')
    finally:
        adb('shell', 'wm', 'size', override or 'reset'); time.sleep(2)


def stress(seconds):
    launch(); tap('StartMatch'); data = telemetry()
    if any(c['name'] == 'Accept' for c in data['controls']):
        tap('Accept')
    ready(); screenshot('20-stress-start'); started = time.monotonic(); matches = 0; actions = 0; next_report = 30
    while time.monotonic() - started < seconds:
        data = ready(); state = data['match']
        if state['phase'] == 3:
            matches += 1; tap('Replay'); continue
        if state['phase'] == 0:
            tap('RollDice')
        elif state['phase'] == 2:
            bomb_if_required(data)
        else:
            # Keep a meaningful number of walls on the screen before progressing.
            placed = False
            if len(state['walls']) < 12 and state['players'][state['activePlayer']]['wallsLeft']:
                for x, y in [(0, 1), (2, 2), (5, 3), (1, 5), (4, 6), (6, 1), (0, 3), (6, 5), (2, 7), (4, 0), (6, 7), (3, 4)]:
                    if any(w['x'] == x and w['y'] == y for w in state['walls']):
                        continue
                    tap('WallMode'); board_tap(x, y, True); preview = telemetry()
                    if control(preview, 'ConfirmAction')['enabled']:
                        tap('ConfirmAction'); placed = True; break
                    tap('CancelPreview')
            if not placed:
                path = path_to_goal(state)
                if path:
                    target = path[min(len(path), state['stepsLeft']) - 1]; tap('MoveMode'); board_tap(*target); tap('ConfirmAction')
                else:
                    tap('EndTurn')
        actions += 1
        elapsed = time.monotonic() - started
        if elapsed >= next_report:
            print(f'STRESS {elapsed:.1f}s / {seconds}s; actions={actions}; matches={matches}', flush=True); next_report += 30
    # Flushing on pause includes the final partial 30-second measurement window.
    screenshot('21-stress-end')
    elapsed = time.monotonic() - started
    adb('shell', 'input', 'keyevent', 'KEYCODE_HOME'); time.sleep(.8)
    performance = json.loads(adb('exec-out', 'cat', DEVICE_FILES + 'performance.json'))
    adb('shell', 'am', 'start', '-n', ACTIVITY, '--ez', 'escape_diagnostics', 'true'); time.sleep(1)
    summary = {'wall_seconds': elapsed, 'actions': actions, 'completed_matches': matches, 'performance': performance}
    (OUTPUT / 'stress.json').write_text(json.dumps(summary, indent=2))
    record('sustained play at least ten minutes', summary['wall_seconds'] >= 600, summary)
    record('gameplay average and 95th percentile meet 30fps target', performance['meanFps'] >= 30 and performance['p95FrameMs'] <= 1000 / 30, performance)
    collect_log('stress')


def main():
    global checks
    parser = argparse.ArgumentParser(); parser.add_argument('--suite', choices=['all', 'normal', 'fixtures', 'ratios', 'stress'], default='all')
    parser.add_argument('--duration', type=int, default=600); args = parser.parse_args()
    if args.suite != 'all' and (OUTPUT / 'checks.json').exists():
        checks = json.loads((OUTPUT / 'checks.json').read_text())
    info = {key: adb('shell', 'getprop', prop) for key, prop in [('model', 'ro.product.model'), ('android', 'ro.build.version.release'), ('sdk', 'ro.build.version.sdk'), ('gpu_platform', 'ro.hardware')]}
    (OUTPUT / 'device.json').write_text(json.dumps(info, indent=2))
    if args.suite in ('all', 'normal'): normal_suite()
    if args.suite in ('all', 'fixtures'): fixture_suite()
    if args.suite in ('all', 'ratios'): ratio_suite()
    if args.suite in ('all', 'stress'): stress(args.duration)
    print('DEVICE CHECKS COMPLETE', len(checks), flush=True)


if __name__ == '__main__':
    main()
