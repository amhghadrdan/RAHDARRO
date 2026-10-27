#!/usr/bin/env python3
"""Build the punchier game mix; source recordings remain untouched in SourceAssets."""
import json
import subprocess
import wave
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
RATE = 44100
RNG = np.random.default_rng(20261024)


def write_wave(name, samples, peak=.78):
    samples = np.tanh(samples)
    samples *= peak / max(float(np.max(np.abs(samples))), .001)
    edge = min(220, len(samples) // 4)
    samples[:edge] *= np.linspace(0, 1, edge)
    samples[-edge:] *= np.linspace(1, 0, edge)
    with wave.open(str(ROOT / 'Assets/EscapeWay/Audio' / name), 'wb') as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(RATE)
        output.writeframes((samples * 32767).astype('<i2').tobytes())


def add(track, at, sound, gain=1):
    start = round(at * RATE)
    count = min(len(sound), len(track) - start)
    if count > 0:
        track[start:start+count] += sound[:count] * gain


def tone(midi, duration, gain):
    t = np.arange(round(duration * RATE)) / RATE
    frequency = 440 * 2 ** ((midi - 69) / 12)
    signal = np.sin(2*np.pi*frequency*t) + .22*np.sin(4*np.pi*frequency*t)
    envelope = np.minimum(1, t/.008) * np.minimum(1, (duration-t)/.035)
    return signal * envelope * gain


def main():
    beat = 60 / 128
    song = np.zeros(round(32 * beat * RATE))
    for step in range(64):
        time = step * beat / 2
        chord = (step // 16) % 4
        root = [40, 36, 43, 38][chord]
        third = [3, 4, 4, 4][chord]
        add(song, time, tone(root, beat*.43, .24))
        interval = [0, 7, 12, third, 7, 12, 7, third][step % 8]
        add(song, time, tone(root+24+interval, beat*.36, .085))
        t = np.arange(round(.075*RATE))/RATE
        noise = RNG.uniform(-1, 1, len(t))
        hat = (noise - np.roll(noise, 1)) * np.exp(-t/0.017)
        add(song, time, hat, .042 if step % 2 else .026)
        if step % 2 == 0:
            t = np.arange(round(.22*RATE))/RATE
            phase = 2*np.pi*(48*t+95*.022*(1-np.exp(-t/.022)))
            kick = np.sin(phase)*np.exp(-t/.075)
            add(song, time, kick, .39)
        if step % 4 == 2:
            t = np.arange(round(.13*RATE))/RATE
            clap = RNG.uniform(-1, 1, len(t))*np.exp(-t/.028)
            add(song, time, clap, .105)
    write_wave('Music.wav', song, .72)
    t = np.arange(round(.38*RATE))/RATE
    roll = RNG.uniform(-1, 1, len(t))*np.exp(-t/0.10)*(np.sin(2*np.pi*28*t)**12)
    write_wave('Roll.wav', roll, .76)
    write_wave('Turn.wav', np.concatenate([tone(76,.055,.3),tone(83,.07,.3)]), .65)
    write_wave('Error.wav', tone(47,.09,.25), .5)

    originals = ROOT / 'SourceAssets/HelpAssets/music game'
    outputs = ROOT / 'Assets/EscapeWay/Art/V04/Audio'
    clips = {
        'Footsteps': ('freesound_community-footsteps-stairs-slow-106711.mp3', .27),
        'Explosion': ('wings_of_freedom-bomb-explosion-469038.mp3', 1.0),
        'PlaceWall': ('freesound_community-plate-put-down-88789.mp3', .34),
        'Start': ('freesound_community-game-start-6104.mp3', 1.2),
        'Win': ('master_of_dreams_success_sound_1_748.mp3', 1.6),
        'Lose': ('freesound_community-game-over-38511.mp3', 1.5),
        'Impact': ('alex_kizenkov-aggressive-huge-hit-logo-139134.mp3', .5),
    }
    for name, (source, duration) in clips.items():
        decoded = subprocess.run(['ffmpeg','-v','error','-i',str(originals/source),'-ar',str(RATE),
                                  '-ac','1','-f','f32le','-'], check=True, capture_output=True).stdout
        samples = np.frombuffer(decoded, dtype='<f4')
        window = RATE // 50
        blocks = samples[:len(samples)//window*window].reshape(-1, window)
        # Put the audible impact near the start, instead of retaining a quiet logo intro.
        attack = int(np.argmax(np.mean(blocks**2, axis=1))) * window
        start = max(0, attack-round(.035*RATE))
        excerpt = samples[start:start+round(duration*RATE)].copy()
        excerpt /= max(float(np.max(np.abs(excerpt))), .001)
        excerpt = np.tanh(excerpt * 2.2)
        write_wave('MixTemporary.wav', excerpt, .62)
        temporary = ROOT / 'Assets/EscapeWay/Audio/MixTemporary.wav'
        destination = outputs/(name+'.mp3')
        # Verify decoded MP3 peaks too: lossy encoding can overshoot PCM limits.
        trim_gain = 1.0
        for attempt in range(4):
            subprocess.run(['ffmpeg','-v','error','-y','-i',str(temporary),'-af',f'volume={trim_gain}',
                            '-ar',str(RATE),'-ac','1','-q:a','3',str(destination)], check=True)
            encoded = subprocess.run(['ffmpeg','-v','error','-i',str(destination),'-f','f32le','-'],
                                     check=True,capture_output=True).stdout
            peak = float(np.max(np.abs(np.frombuffer(encoded,dtype='<f4'))))
            if peak <= .68:
                break
            trim_gain *= .675 / peak
        else:
            raise RuntimeError(f'{name}: encoded peak exceeded mix headroom')
        temporary.unlink()
        metadata = Path(str(destination)+'.meta')
        if metadata.exists():
            metadata.write_text(metadata.read_text().replace('    compressionFormat: 1', '    compressionFormat: 0'))
        print(f'{name}: audible onset {start/RATE:.3f}s, decoded peak {peak:.3f}')
    print(json.dumps({'bpm':128,'musicSeconds':len(song)/RATE,'sourceRecordingsPreserved':True,
                      'effects':list(clips)}, indent=2))


if __name__ == '__main__':
    main()
