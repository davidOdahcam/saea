#!/usr/bin/env python3
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SQL_DIR = ROOT / 'scripts' / 'sql'
SVG_DIR = ROOT / 'saea-site' / 'public' / 'floors'

ROOM_ROW = re.compile(r"\('ROOM-(?P<id>[A-Z0-9]+)',\s*N'[^']*',\s*(?P<reservable>[01]),\s*\d+\)")
DESK_SERIES = re.compile(r"\('ROOM-(?P<room>[A-Z0-9]+)',\s*'DESK-(?P<prefix>[A-Z]+)-',\s*(?P<start>\d+),\s*(?P<count>\d+),\s*(?P<reservable>[01])\)")
SVG_ELEMENT = re.compile(r'data-component="(?P<kind>ROOM|DESK)"\s+data-identification="(?P<id>[^"]+)"')


def read_seed(sql_file: Path) -> tuple[dict[str, bool], dict[str, tuple[str, bool]]]:
    text = sql_file.read_text(encoding='utf-8')
    rooms = {m['id']: m['reservable'] == '1' for m in ROOM_ROW.finditer(text)}
    desks: dict[str, tuple[str, bool]] = {}
    for m in DESK_SERIES.finditer(text):
        for number in range(int(m['start']), int(m['start']) + int(m['count'])):
            desks[f"{m['prefix']}-{number:05d}"] = (m['room'], m['reservable'] == '1')
    return rooms, desks


def read_plan(svg_file: Path) -> tuple[set[str], set[str]]:
    rooms: set[str] = set()
    desks: set[str] = set()
    for m in SVG_ELEMENT.finditer(svg_file.read_text(encoding='utf-8')):
        (rooms if m['kind'] == 'ROOM' else desks).add(m['id'].upper())
    return rooms, desks


def compare(label: str, seed: set[str], plan: set[str]) -> list[str]:
    problems = [f'{label} no seed sem elemento na planta: {item}' for item in sorted(seed - plan)]
    problems += [f'{label} na planta sem registro no seed: {item}' for item in sorted(plan - seed)]
    return problems


def validate(floor: str) -> list[str]:
    seed_rooms, seed_desks = read_seed(SQL_DIR / f'{floor}.sql')
    plan_rooms, plan_desks = read_plan(SVG_DIR / f'{floor.lower()}.svg')

    problems = compare('Sala', set(seed_rooms), plan_rooms) + compare('Mesa', set(seed_desks), plan_desks)
    for desk, (room, reservable) in sorted(seed_desks.items()):
        if room not in seed_rooms:
            problems.append(f'Mesa {desk} aponta para a sala inexistente {room}')
        elif reservable and seed_rooms[room]:
            problems.append(f'Mesa reservável {desk} em sala reservável {room} (RN03)')

    print(f'{floor}: {len(seed_rooms)} salas e {len(seed_desks)} mesas no seed; '
          f'{len(plan_rooms)} salas e {len(plan_desks)} mesas na planta.')
    return problems


def main() -> int:
    floors = sorted(p.stem for p in SQL_DIR.glob('BCP*.sql'))
    problems = [f'{floor}: {problem}' for floor in floors for problem in validate(floor)]
    for problem in problems:
        print(f'  - {problem}')
    print('Seed e plantas conferem.' if not problems else f'{len(problems)} divergência(s) encontrada(s).')
    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
