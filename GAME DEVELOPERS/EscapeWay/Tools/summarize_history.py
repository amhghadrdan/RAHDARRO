#!/usr/bin/env python3
"""Summarize exported local MatchHistory/*.json, excluding diagnostic runs by default."""
import argparse
import json
from pathlib import Path
import statistics
p = argparse.ArgumentParser()
p.add_argument('directory', type=Path)
p.add_argument('--include-diagnostics', action='store_true')
a = p.parse_args()
rows = [json.loads(f.read_text()) for f in a.directory.glob('*.json')]
if not a.include_diagnostics:
    rows = [r for r in rows if r['telemetry'].get('source', 'local') == 'local']
for mode in (0, 1):
    group = [r for r in rows if r['config']['mode'] == mode]
    if not group:
        continue
    n = len(group)
    print(json.dumps({'mode': 'Competitive' if mode == 0 else 'Arcade', 'matches': n,
        'first_player_win_percent': 100 * sum(r['winner'] == r['config']['firstPlayer'] for r in group) / n,
        'median_actions': statistics.median(r['telemetry']['actions'] for r in group),
        'median_decision_seconds': statistics.median(r['telemetry']['decisionSeconds'] for r in group),
        'mean_walls': statistics.mean(r['telemetry']['wallsPlaced'] for r in group),
        'rejected_actions': sum(r['telemetry']['rejectedActions'] for r in group),
        'rejected_previews': sum(r['telemetry'].get('previewRejections', 0) for r in group)}, indent=2))
if not rows:
    print('No human/local match records available. Diagnostic sessions are excluded.')
