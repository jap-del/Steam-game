"""Region looks for the common monsters, so the six regions do not share one set of faces.

Every monster keeps its shape and its moves (the brute is still the big one that charges, the shooter still the eye
on legs), so a player who knows it in the citadel knows it everywhere. What changes is what it is made of and what it
wears. Sheets are named <Kind>_<Region>, e.g. Brute_Clock. The game uses one when it exists (StageBuilder.EnemySheet).

  Sanctum  the light lord's servants: pale marble, gold, halos of light
  Clock    clockwork: brass bodies, steam pipes, wind-up keys, cyan glass
  Canyon   dusk raiders and desert beasts: bandanas, feathers, a vulture
  Forest   the first night: moss, antlers, mushroom folk, moths
  Cradle   the sun's own: lava rock, sunstone crystal, flame
"""
from contextlib import contextmanager
import px
import enemies

R = px.hexc

# Each region: ramps swapped while drawing (by name) and the style flags the drawing functions read (enemies.S).
REGIONS = {
    'Sanctum': {
        'Brute': dict(
            ramps={'brute': ['#2c2433', '#4a3f52', '#6e6278', '#968a9c', '#bcb0bc', '#dcd2d6', '#f6f0ee'],
                   'iron': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'],
                   'leather': ['#3c3640', '#6a6270', '#9a92a0', '#c8c2cc', '#f0ecf4']},
            style=dict(horns='halo', chest='sigil', eye='#fff3a0', eye2='#ffc23a')),
        'Shooter': dict(
            ramps={'stone_o': ['#3a3448', '#5e5670', '#8a8299', '#b6b0c2', '#dcd8e4', '#f4f2f8', '#ffffff'],
                   'iron': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'],
                   'glow_o': ['#ffc23a', '#ffe98a', '#fffbe0']},
            style=dict(crown='halo', rune='#ffc23a')),
        'Shield': dict(
            ramps={'steel': ['#2c2a3a', '#4a4860', '#76748e', '#a4a2ba', '#d0cfe0', '#f4f4ff'],
                   'iron': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'],
                   'cloth_b': ['#5a3a10', '#8a5c18', '#b88228', '#e0ae40'],
                   'plume': ['#9a6a18', '#c99a2a', '#f0c850', '#ffe890', '#fffbe0']},
            style=dict(helm='crest', emblem='sun', visor='#fff3a0', visor_dim='#9a6a18', trim='#ffe890', shield_line='#ffffff')),
        'Bomber': dict(
            ramps={'goblin': ['#14121c', '#221e2e', '#322c42', '#443c58', '#5a5070', '#72688a', '#8c84a4'],
                   'leather': ['#3c3640', '#6a6270', '#9a92a0', '#c8c2cc', '#f0ecf4'],
                   'pack': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850'],
                   'iron': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0']},
            style=dict(head='hood', lens=('#fff3a0', '#ffc23a'), mouth='#14121c')),
        'Flyer': dict(
            ramps={'wing': ['#5a5470', '#8a86a4', '#b8b6d0', '#e0e0f0', '#ffffff'],
                   'imp': ['#4a3410', '#7a5a20', '#a88030', '#d4ac50', '#f0d080', '#fff0c0', '#fffbe8']},
            style=dict(wings='feather', head='halo', eye=('#3a2508', '#6b4510', '#3a2508'), bone_f='#ffffff', bone_b='#b8b6d0')),
    },
    'Clock': {
        'Brute': dict(
            ramps={'brute': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c', '#d8a458', '#f6d48a'],
                   'iron': ['#10141c', '#1e2430', '#323c4c', '#4c5a6e', '#72849a', '#a8b8cc'],
                   'leather': ['#141820', '#232a36', '#36404e', '#4c5868', '#667686']},
            style=dict(horns='pipes', chest='gear', eye='#d8ffff', eye2='#5ae8ff')),
        'Shooter': dict(
            ramps={'stone_o': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c', '#d8a458', '#f6d48a'],
                   'iron': ['#10141c', '#1e2430', '#323c4c', '#4c5a6e', '#72849a', '#a8b8cc'],
                   'glow_o': ['#5ae8ff', '#a8f4ff', '#e8ffff']},
            style=dict(crown='gear', rune='#5ae8ff')),
        'Shield': dict(
            ramps={'steel': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c', '#d8a458'],
                   'iron': ['#10141c', '#1e2430', '#323c4c', '#4c5a6e', '#72849a', '#a8b8cc'],
                   'cloth_b': ['#0c1e20', '#143234', '#1e4a4c', '#2c6466']},
            style=dict(helm='key', emblem='gear', visor='#5ae8ff', visor_dim='#1e4a4c', trim='#f6d48a', shield_line='#f6d48a')),
        'Bomber': dict(
            ramps={'goblin': ['#16161e', '#262634', '#3a3a4e', '#52546a', '#6e7290', '#9094b4', '#b8bcd8'],
                   'iron': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c', '#d8a458', '#f6d48a'],
                   'pack': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c'],
                   'leather': ['#141820', '#232a36', '#36404e', '#4c5868', '#667686']},
            style=dict(head='tinker', lens=('#d8ffff', '#5ae8ff'), mouth='#16161e')),
        'Flyer': dict(
            ramps={'wing': ['#1e1208', '#3a2410', '#5e3c18', '#86582a', '#b07c3c', '#d8a458'],
                   'imp': ['#10141c', '#1e2430', '#323c4c', '#4c5a6e', '#72849a', '#a8b8cc', '#d8e2ee']},
            style=dict(wings='mech', head='lens', bone_f='#f6d48a', bone_b='#86582a', feet='iron')),
    },
    'Canyon': {
        'Brute': dict(
            ramps={'brute': ['#1a0c1e', '#2e1434', '#4a2050', '#6a2e6a', '#8c4282', '#b0629a', '#d08cb4'],
                   'plume': ['#4a0c08', '#7a1a0c', '#a82c14', '#d24a24', '#f07a44'],
                   'iron': ['#2a1a0c', '#4a3018', '#6e4a26', '#967038', '#bc9852', '#e0c27a']},
            style=dict(horns='bandana', chest='scarf', eye='#ffe0a0', eye2='#ff9a50')),
        'Shooter': dict(
            ramps={'stone_o': ['#0c1e22', '#163638', '#225252', '#337272', '#4a9890', '#70bcae', '#a8e0cc'],
                   'plume': ['#4a0c08', '#7a1a0c', '#a82c14', '#d24a24', '#f07a44'],
                   'glow_o': ['#ff3b3b', '#ff9a7a', '#ffe0d0']},
            style=dict(crown='feathers', rune='#f07a44')),
        'Shield': dict(
            ramps={'steel': ['#1e120a', '#36220f', '#553518', '#784e24', '#9c6c36', '#c49058'],
                   'iron': ['#2a1a0c', '#4a3018', '#6e4a26', '#967038', '#bc9852', '#e0c27a'],
                   'cloth_b': ['#4a0c08', '#7a1a0c', '#a82c14', '#d24a24'],
                   'plume': ['#5a4a38', '#8a7458', '#b49c7a', '#d8c4a0', '#f4e6c8']},
            style=dict(helm='turban', shield='round', visor='#ffb060', visor_dim='#6e4a26', trim='#e0c27a',
                       rim='#e0c27a', plank='#36220f', turban_fold='#8a7458')),
        'Bomber': dict(
            ramps={'goblin': ['#24100a', '#401c10', '#602c18', '#844024', '#a85a34', '#cc7c4a', '#eeaa70'],
                   'plume': ['#4a0c08', '#7a1a0c', '#a82c14', '#d24a24', '#f07a44'],
                   'pack': ['#3a2a18', '#5a4426', '#7c6038', '#a08050', '#c4a46c']},
            style=dict(head='scarf', lens=('#ffe0a0', '#ff9a50'), mouth='#24100a')),
        'Flyer': dict(
            ramps={'wing': ['#140c0a', '#261814', '#3a2620', '#52382c', '#6e4e3c'],
                   'imp': ['#3a1010', '#5e1c1a', '#8a2e28', '#b04a3c', '#d07060', '#ecaa96'],
                   'bone': ['#5a4410', '#8a6c20', '#b89434', '#e0bc58', '#fae08a']},
            style=dict(wings='feather', head='vulture', body='wing', bone_f='#8a6a50', bone_b='#52382c', feet='bone')),
    },
    'Forest': {
        'Brute': dict(
            ramps={'brute': ['#0c1410', '#16241c', '#22362a', '#30503a', '#446a4a', '#5e8a5c', '#86b07a'],
                   'iron': ['#0e1c12', '#1a3220', '#2a4c2e', '#3e6a3c', '#5a8c4c', '#82b066'],
                   'leather': ['#140c08', '#24160e', '#382416', '#4e3420', '#68482c']},
            style=dict(horns='antler', chest='moss', eye='#d8ffff', eye2='#5ae8ff')),
        'Shooter': dict(
            ramps={'stone_o': ['#140c08', '#24160e', '#382416', '#4e3420', '#68482c', '#86603a', '#a87e50'],
                   'glow_o': ['#9dff5a', '#d0ff9a', '#f4ffe0']},
            style=dict(crown='leaves', rune='#9dff5a')),
        'Shield': dict(
            ramps={'steel': ['#100a08', '#1e140e', '#302016', '#46301e', '#5e4228', '#7a5834'],
                   'iron': ['#0e1c12', '#1a3220', '#2a4c2e', '#3e6a3c', '#5a8c4c', '#82b066'],
                   'cloth_b': ['#0e1c12', '#1a3220', '#2a4c2e', '#3e6a3c'],
                   'plume': ['#0e1c12', '#1a3220', '#2a4c2e', '#3e6a3c', '#5a8c4c']},
            style=dict(helm='leaf', shield='round', emblem='leaf', visor='#9dff5a', visor_dim='#2a4c2e', trim='#82b066',
                       rim='#5a8c4c', plank='#1e140e', shield_ramp='wood')),
        'Bomber': dict(
            ramps={'goblin': ['#10101c', '#1c1a30', '#2c2848', '#3e3a62', '#56527e', '#726e9c', '#9894c0'],
                   'bomb': ['#1a0c20', '#2e1438', '#4a2058', '#6a3080', '#8c48a8'],
                   'pack': ['#140c08', '#24160e', '#382416', '#4e3420', '#68482c']},
            style=dict(head='mushroom', lens=('#d8ffff', '#5ae8ff'), mouth='#10101c', gill='#e8d0f0')),
        'Flyer': dict(
            ramps={'wing': ['#1a1424', '#2c2238', '#42344e', '#5c4a66', '#7a6684', '#9c88a4'],
                   'imp': ['#3a3020', '#5e5034', '#86764e', '#ac9c70', '#d0c296', '#ece2c0', '#fbf6e4']},
            style=dict(wings='moth', head='moth', bone_f='#9c88a4', bone_b='#5c4a66', antenna='#ece2c0', fuzz='#fbf6e4')),
    },
    'Cradle': {
        'Brute': dict(
            ramps={'brute': ['#100808', '#201010', '#341818', '#4a2220', '#62302a', '#7c4034', '#9a5444'],
                   'iron': ['#3a2508', '#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#fff0a0'],
                   'leather': ['#1a0e0a', '#2c1810', '#42241a', '#5a3224', '#764432']},
            style=dict(horns='flame', chest='cracks', eye='#fffbe0', eye2='#ffc04a')),
        'Shooter': dict(
            ramps={'stone_o': ['#3a2a10', '#5e4418', '#866224', '#ae8434', '#d4a84c', '#f0cc70', '#fff0b0'],
                   'glow_o': ['#ffffff', '#fffbe0', '#ffffff']},
            style=dict(crown='crystal', rune='#ffffff')),
        'Shield': dict(
            ramps={'steel': ['#2e1c06', '#553610', '#80541a', '#ac7626', '#d49c3a', '#f4c660'],
                   'iron': ['#5a4320', '#8a6a30', '#b8944a', '#e0c070', '#f6e2a0', '#fff8dc'],
                   'cloth_b': ['#3a0808', '#621010', '#8c1c18', '#b83024'],
                   'plume': ['#7a2a08', '#c4500e', '#f08a1e', '#ffc04a', '#fff0a0']},
            style=dict(helm='crest', emblem='sun', visor='#fffbe0', visor_dim='#80541a', trim='#fff8dc', shield_line='#fff8dc')),
        'Bomber': dict(
            ramps={'goblin': ['#2a0a04', '#4a1406', '#72220a', '#9c3410', '#c64e1a', '#ea7428', '#ffa848'],
                   'bomb': ['#3a2508', '#6b4510', '#c99a2a', '#ffe070', '#fffbe0'],
                   'pack': ['#1a0e0a', '#2c1810', '#42241a', '#5a3224', '#764432'],
                   'bone': ['#2a1a0c', '#4a3018', '#6e4a26', '#967038', '#bc9852']},
            style=dict(head='flame', lens=('#fffbe0', '#ffc04a'), mouth='#2a0a04')),
        'Flyer': dict(
            ramps={'imp': ['#6b4510', '#9a6a18', '#c99a2a', '#f0c850', '#ffe890', '#fff6c8', '#ffffff']},
            style=dict(wings='flame', head='wisp', eye=('#7a2a08', '#c4500e', '#7a2a08'), bone_f='#fff3c0', bone_b='#ffc04a', mouth='#6b4510')),
    },
}

ORDER = ['Sanctum', 'Clock', 'Canyon', 'Forest', 'Cradle']
KINDS = ['Brute', 'Shooter', 'Shield', 'Bomber', 'Flyer']


@contextmanager
def region(spec):
    saved = {}
    for name, colors in spec.get('ramps', {}).items():
        saved[name] = px.RAMPS.get(name)
        px.RAMPS[name] = [R(c) for c in colors]
    enemies.STYLE.clear()
    enemies.STYLE.update(spec.get('style', {}))
    try:
        yield
    finally:
        enemies.STYLE.clear()
        for name, old in saved.items():
            if old is None:
                del px.RAMPS[name]
            else:
                px.RAMPS[name] = old


def frames(kind, region_name):
    spec = REGIONS[region_name][kind]
    with region(spec):
        return enemies.ALL[kind][0]()


if __name__ == '__main__':
    import sys
    from px import preview
    kinds = sys.argv[1:] or KINDS
    for kind in kinds:
        rows = []
        for reg in [None] + ORDER:
            fr = enemies.ALL[kind][0]() if reg is None else frames(kind, reg)
            rows += fr['idle'][:2] + fr['walk'][:1] + fr['windup'][:1] + fr['attack'][:1] + fr['recover'][:1]
        preview(rows, scale=4, cols=6, path='/tmp/artmock/var_%s.png' % kind)
        print(kind)
