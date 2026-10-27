#!/usr/bin/env python3
"""Native touch checks for the immersive board, physical dice and pawn fronts.

Requires the development APK and one authorized Android device. Deterministic
v0.4 fixtures only create starting positions, equipment and dice; all actions
below enter through the same visible controls and world touches as normal play.
The script never installs an APK or starts a Unity build.
"""
import argparse
import json
import math
import time
from pathlib import Path

import device_checks as d


def idle():
    return d.wait_for(lambda s: s.get('scene') == 'Match' and
                      s.get('match', {}).get('activePlayer') == 0 and
                      s['match']['phase'] != 3 and not s['busy'] and
                      not s['paused'] and not s['modal'] and s['clockArmed'] and
                      not s.get('cameraMoving', True), 45)


def distance(a, b):
    return math.sqrt(sum((a[k] - b[k]) ** 2 for k in ('x', 'y', 'z')))


def roll():
    before = idle()
    if before['match']['phase'] == 0:
        expected_rolls = before['match']['telemetry']['rolls'] + 1
        match_id, turn = before['match']['matchId'], before['match']['turn']
        if not before.get('diceVisible'):
            raise AssertionError('Arcade roll requires visible physical dice')
        # A rapid second touch must never roll a second time.
        d.tap_xy(before['diceScreenX'], before['diceScreenY'], pause=0)
        d.tap_xy(before['diceScreenX'], before['diceScreenY'], pause=0)
        # Do not accept stale pre-touch telemetry as a completed roll.
        d.wait_for(lambda s: s['match']['matchId'] == match_id and
                   s['match']['turn'] == turn and s['match']['phase'] == 1 and
                   s['match']['telemetry']['rolls'] == expected_rolls, 15)
    return idle()


def overview(wanted):
    state = idle()
    if state['cameraOverview'] != wanted:
        d.tap('Overview', pause=0)
        d.wait_for(lambda s: s.get('cameraOverview') == wanted and
                   not s.get('cameraMoving', True) and s.get('clockArmed'), 12)
    return idle()


def check_faces(state, label):
    for player, sign in ((0, 1), (1, -1)):
        front = state['facing'][player]
        model = state['pawnModelForward'][player]
        d.record(label + ' player ' + str(player) + ' visible body faces its goal',
                 front['z'] * sign > .99 and model['z'] * sign > .99,
                 {'wrapper': front, 'model': model})


def step(x, y, label):
    state = roll()
    before = state['match']
    old = before['players'][0]['position']
    dx, dz = x - old['x'], y - old['y']
    if abs(dx) + abs(dz) != 1:
        raise AssertionError('Device step must be one orthogonal cell')
    # The overview guarantees the requested world target is inside the screen.
    overview(True)
    d.tap('Move')
    d.board_tap(x, y)
    button = d.control(d.ready(), 'Confirm')
    d.tap_xy(button['x'], button['y'], pause=0)
    d.tap_xy(button['x'], button['y'], pause=0)
    d.wait_for(lambda s: s['match']['turn'] > before['turn'], 20)
    state = idle()
    front, model = state['facing'][0], state['pawnModelForward'][0]
    expected = {'x': x - 4, 'y': .17, 'z': y - 4}
    position = state['match']['players'][0]['position']
    d.record(label + ' logical and rendered positions agree',
             position == {'x': x, 'y': y} and
             distance(state['pawnPositions'][0], expected) < .025,
             {'logical': position, 'rendered': state['pawnPositions'][0]})
    d.record(label + ' visible body faces actual travel direction',
             front['x'] * dx + front['z'] * dz > .99 and
             model['x'] * dx + model['z'] * dz > .99,
             {'travel': [dx, dz], 'wrapper': front, 'model': model})
    d.record(label + ' repeated confirm accepts one human action',
             state['match']['turn'] == before['turn'] + 2 and
             state['match']['players'][0]['position'] == {'x': x, 'y': y})
    return state


def camera_suite():
    d.launch('v04-arcade')
    start = idle()
    d.record('new runtime starts in close immersive view',
             not start['cameraOverview'] and 51.5 <= start['cameraElevation'] <= 52.5,
             {'elevation': start['cameraElevation'], 'size': start['cameraOrthographicSize']})
    d.screenshot('01-close-main')
    wide = overview(True)
    d.record('overview exposes every one of 81 cell centers',
             len(wide['cells']) == 81 and all(
                 0 < p['screenX'] < wide['width'] and
                 0 < p['screenY'] < wide['height'] for p in wide['cells']))
    d.record('close view makes cells substantially larger than overview',
             wide['cameraOrthographicSize'] > start['cameraOrthographicSize'] * 1.35,
             {'close': start['cameraOrthographicSize'], 'overview': wide['cameraOrthographicSize']})
    d.screenshot('02-overview')
    close = overview(False)
    w, h = close['width'], close['height']
    d.adb('shell', 'input', 'swipe', round(w * .40), round(h * .49),
          round(w * .67), round(h * .43), 650)
    moved = d.wait_for(lambda s: distance(s['cameraPosition'], close['cameraPosition']) > .15)
    d.record('drag pans the close camera without spending an action',
             moved['match']['turn'] == close['match']['turn'] and
             moved['match']['telemetry']['actions'] == close['match']['telemetry']['actions'])
    d.screenshot('03-camera-after-pan')
    d.tap('Pause')
    paused = d.wait_for(lambda s: s['paused'])
    time.sleep(1.1)
    frozen = d.telemetry()
    d.record('pause freezes clocks and camera',
             [p['secondsLeft'] for p in paused['match']['players']] ==
             [p['secondsLeft'] for p in frozen['match']['players']] and
             distance(paused['cameraPosition'], frozen['cameraPosition']) < .0001)
    d.tap('Accept')
    idle()
    d.collect_log('camera')


def character_and_dice_suite():
    for character in range(4):
        d.launch('v04-showcase-' + str(character))
        state = idle()
        label = 'character ' + str(character)
        check_faces(state, label)
        state = roll()
        match = state['match']
        d.record(label + ' two physical dice show authoritative top faces',
                 state['diceVisible'] and not state['diceRolling'] and
                 state['dice1'] == match['die1'] == state['diceTop1'] == 6 and
                 state['dice2'] == match['die2'] == state['diceTop2'] == 6,
                 {'shown': [state['dice1'], state['dice2']],
                  'faceUp': [state['diceTop1'], state['diceTop2']],
                  'ruleValues': [match['die1'], match['die2']]})
        d.record(label + ' rapid roll touch grants charge once',
                 match['telemetry']['rolls'] == 1 and match['phase'] == 1)
        d.screenshot('04-character-' + str(character) + '-dice')
        step(3, 0, label + ' left walk')
        d.screenshot('05-character-' + str(character) + '-left-facing')
        d.collect_log('character-' + str(character) + '-left')
        # Give the forward check a fresh starting board: a strong bot may
        # legitimately block (3,0)->(3,1) after the independent left-walk check.
        d.launch('v04-showcase-' + str(character))
        idle()
        step(4, 1, label + ' forward walk')
        d.screenshot('06-character-' + str(character) + '-forward-facing')
        d.collect_log('character-' + str(character) + '-forward')
    d.launch('v04-competitive')
    state = idle()
    d.record('competitive hides physical dice and special equipment',
             not state['diceVisible'] and not any(c['name'] == 'Bomb' for c in state['controls']))
    d.screenshot('07-competitive')


def bomb_suite():
    d.launch('v04-bomb-4')
    roll()
    overview(True)
    d.tap('Bomb')
    d.tap('BombType4')
    state = d.ready()
    target = next(p for p in state['wallTargets'] if p['id'] == 1)
    d.tap_xy(target['screenX'], target['screenY'])
    d.screenshot('08-bomb-preview')
    state = d.ready()
    button = d.control(state, 'Confirm')
    d.tap_xy(button['x'], button['y'], pause=0)
    d.wait_for(lambda s: s['match']['turn'] >= 2, 20)
    state = idle()
    wall = next(w for w in state['match']['walls'] if w['id'] == 1)
    d.record('golden bomb destroys the rendered target and spends five charge once',
             wall['health'] == 0 and state['match']['players'][0]['charge'] == 0 and
             state['match']['telemetry']['bombs'] == 1)
    d.record('action camera returns to requested overview before accepting input',
             state['cameraOverview'] and not state['cameraMoving'] and
             abs(state['cameraActionWeight']) < .001)
    d.screenshot('09-bomb-destroyed')
    d.collect_log('bomb')


def performance():
    d.adb('shell', 'input', 'keyevent', 'KEYCODE_HOME')
    time.sleep(.9)
    data = json.loads(d.adb('exec-out', 'cat', d.DEVICE_FILES + 'performance.json'))
    (d.OUTPUT / 'performance.json').write_text(json.dumps(data, indent=2))
    d.record('native smoke performance meets 30 FPS / p95 33.333 ms',
             data['meanFps'] >= 30 and data['p95FrameMs'] <= 1000 / 30, data)
    d.adb('shell', 'am', 'start', '-n', d.ACTIVITY)
    d.wait_for(lambda s: s['paused'])
    d.tap('Accept')
    idle()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--suite', choices=('all', 'camera', 'characters', 'bomb'), default='all')
    parser.add_argument('--output', type=Path,
                        default=d.ROOT / 'Documentation/ImmersiveImplementation/Device')
    args = parser.parse_args()
    devices = [line.split()[0] for line in d.adb('devices').splitlines()[1:]
               if '\tdevice' in line]
    if len(devices) != 1:
        raise SystemExit('Exactly one authorized Android device is required; found ' + str(len(devices)))
    d.OUTPUT = args.output
    d.OUTPUT.mkdir(parents=True, exist_ok=True)
    d.checks = []
    metadata = {'serial': devices[0], 'suite': args.suite,
                'model': d.adb('shell', 'getprop', 'ro.product.model'),
                'installed': d.adb('shell', 'dumpsys', 'package', d.PACKAGE),
                'validation': 'real Android touch, fixture setup only',
                'soak': 'not requested or performed by this script'}
    (d.OUTPUT / 'run.json').write_text(json.dumps(metadata, indent=2))
    if args.suite in ('all', 'camera'):
        camera_suite()
    if args.suite in ('all', 'characters'):
        character_and_dice_suite()
    if args.suite in ('all', 'bomb'):
        bomb_suite()
    performance()
    print('IMMERSIVE NATIVE VALIDATION COMPLETE: ' + str(len(d.checks)) + ' checks', flush=True)


if __name__ == '__main__':
    main()
