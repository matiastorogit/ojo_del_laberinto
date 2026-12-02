import random, sys, collections, glob

random.seed(13)
G = [l.rstrip('\n') for l in open(sys.argv[1]) if l.strip()]
N = len(G)
n = (N - 1) // 2
P = 5.85     # paso de la cuadricula: >=5 m de pasillo libre + muro
WL = 5.25    # largo visual de cada tramo de muro (entre pilares)
FS = P / 5.0 # escala de suelos/techos 5 m -> P
SY = 0.6     # escala vertical: piezas de 5 m -> 3 m
HW = 3.0     # altura de muros / techos
ROOT = 'C:/Users/matin/LAB/'
BASE = 'Assets/PolygonDungeonRealms/Prefabs/'

cache = {}
def pf(name):
    if name not in cache:
        m = glob.glob(ROOT + BASE + '**/' + name + '.prefab', recursive=True)
        assert m, name
        cache[name] = m[0].replace('\\', '/').replace(ROOT, '')
    return cache[name]

ZN = {'RUI': 'Zona_Ruinas', 'CAT': 'Zona_Catacumbas', 'CAL': 'Zona_Calabozos', 'INF': 'Zona_Infierno'}
PRIO = ('CAL', 'CAT', 'INF', 'RUI')
ROOF = {'CAT', 'CAL'}
ENTRY = (0, -1)
EXIT = (n - 1, n)

def zone(i, j):
    if (i, j) == ENTRY: return 'RUI'
    if (i, j) == EXIT: return 'INF'
    if i < 10: return 'RUI' if j < 10 else 'CAT'
    return 'CAL' if j < 10 else 'INF'

def inside(i, j): return 0 <= i < n and 0 <= j < n
def valid(c): return inside(*c) or c in (ENTRY, EXIT)
def cell_c(i, j): return ((j - 9.5) * P, (9.5 - i) * P)

lines = []
def put(name, group, z, t, rot=(0, 0, 0), s=(1, 1, 1), a=(0, 0, 0), label=''):
    lines.append('P|%s|%s|%s|%.3f|%.3f|%.3f|%g|%g|%g|%.4f|%.4f|%.4f|%.3f|%.3f|%.3f|%s' % (
        pf(name), group, z, t[0], t[1], t[2], rot[0], rot[1], rot[2], s[0], s[1], s[2], a[0], a[1], a[2], label))
def box(group, c, yaw, size, label):
    lines.append('B|%s|%.3f|%.3f|%.3f|%g|%.3f|%.3f|%.3f|%s' % (group, c[0], c[1], c[2], yaw, size[0], size[1], size[2], label))

ZC = {'SM_Env_Dwarf_Wall_01': 0.14, 'SM_Env_Dwarf_Wall_02': 0.14, 'SM_Env_Dwarf_Wall_03': 0.085, 'SM_Env_Dwarf_Wall_04': 0.085,
      'SM_Env_Dwarf_Wall_05': 0.14, 'SM_Env_Dwarf_Wall_06': 0.14,
      'SM_Env_Dwarf_Wall_Alcove_Small_01': 0.10, 'SM_Env_Dwarf_Wall_Alcove_Small_02': 0.01, 'SM_Env_Dwarf_Wall_Alcove_Angular_01': -0.05}
def DWA(name): return (-2.5, 0, ZC.get(name, 0.0))   # ancla: centro del grosor del muro
WS = (WL / 5.0, SY, 1)

def pick(opts):
    r = random.random(); acc = 0
    for w, v in opts:
        acc += w
        if r < acc: return v
    return opts[-1][1]

def dw(): return ('SM_Env_Dwarf_Wall_0%d' % random.randint(1, 6), 'dw')

def wall_style(z, perim):
    if z == 'RUI':
        return pick([(0.35, ('SM_Bld_Ruin_Wall_Broken_01', 'ruin')), (0.15, ('SM_Bld_Ruin_Wall_01', 'ruin')), (0.5, dw())])
    if z == 'CAT':
        if perim:
            return pick([(0.45, ('SM_Env_Dwarf_Wall_Alcove_Small_0%d' % random.randint(1, 2), 'in')),
                         (0.25, ('SM_Env_Dwarf_Wall_Alcove_Angular_01', 'in')), (0.3, dw())])
        return pick([(0.75, dw()), (0.25, ('SM_Env_Dwarf_Wall_Window_0%d' % random.choice([2, 4]), 'dw'))])
    if z == 'CAL':
        if perim:
            return pick([(0.5, ('SM_Env_Dwarf_Wall_Alcove_Small_0%d' % random.randint(1, 2), 'in')), (0.5, dw())])
        return pick([(0.3, ('SM_Env_Dwarf_Wall_Archway_0%d' % random.choice([1, 3]), 'barsA')),
                     (0.1, ('SM_Env_Dwarf_Wall_DoorFrame_Single_01', 'barsD')),
                     (0.15, ('SM_Env_Dwarf_Wall_DoorFrame_Slider_01', 'dw')),
                     (0.15, ('SM_Env_Dwarf_Wall_Window_0%d' % random.choice([1, 3]), 'dw')), (0.3, dw())])
    if z == 'INF':
        return pick([(0.3, ('SM_Prop_Hell_Fence_05', 'fence')), (0.25, ('SM_Bld_Ruin_Wall_Broken_01', 'ruin')), (0.45, dw())])

def bars(group, z, c, yaw, w, h, cnt):
    d = (1, 0) if yaw % 180 == 0 else (0, 1)
    for k in range(cnt):
        o = -w / 2 + w * (k + 0.5) / cnt
        put('SM_Env_Dwarf_Gate_01_Bar', group, z, (c[0] + d[0] * o, h / 2, c[1] + d[1] * o), (0, yaw, 90),
            (h / 6.12, 0.3, 0.8), label='Barrote')
    for y in (0.3, h - 0.12):
        put('SM_Env_Dwarf_Gate_01_Bar', group, z, (c[0], y, c[1]), (0, yaw, 0), (w / 6.12, 0.25, 0.8), label='Travesano')

def wall(c, orient, z, inward_yaw, perim, label):
    g = ZN[z] + '/Muros'
    name, kind = wall_style(z, perim)
    if kind == 'in': yaw = inward_yaw
    else: yaw = random.choice([0, 180]) if orient == 'H' else random.choice([90, 270])
    if kind == 'ruin': put(name, g, z, (c[0], 0, c[1]), (0, yaw, 0), (WL / 5.02, SY, 1), (0, 0, 0), label)
    elif kind == 'fence': put(name, g, z, (c[0], 0, c[1]), (0, yaw, 0), (WL / 5.96, 1.04, 1), (0, -0.74, 0), label)
    else: put(name, g, z, (c[0], 0, c[1]), (0, yaw, 0), WS, DWA(name), label)
    if kind == 'barsA': bars(ZN[z] + '/Rejas', z, c, yaw, 3.6, 2.1, 9)
    if kind == 'barsD': bars(ZN[z] + '/Rejas', z, c, yaw, 1.7, 1.5, 5)
    box('Colisiones_Muros', (c[0], 1.6, c[1]), 0 if orient == 'H' else 90, (P, 3.2, 0.6), label)
    return kind

# ---------- muros
walls = []
for i in range(n + 1):
    for j in range(n):
        if G[2 * i][2 * j + 1] == '#': walls.append(('H', i, j))
for i in range(n):
    for j in range(n + 1):
        if G[2 * i + 1][2 * j] == '#': walls.append(('V', i, j))
walls += [('H', 0, -1), ('H', 1, -1), ('V', 0, -1), ('H', n - 1, n), ('H', n, n), ('V', n - 1, n + 1)]

nodes = set()
kinds = collections.Counter()
for o, i, j in walls:
    if o == 'H':
        c = ((j - 9.5) * P, (10 - i) * P); a = (i - 1, j); b = (i, j)
        nodes.update([(i, j), (i, j + 1)])
    else:
        c = ((j - 10) * P, (9.5 - i) * P); a = (i, j - 1); b = (i, j)
        nodes.update([(i, j), (i + 1, j)])
    cells = [x for x in (a, b) if valid(x)]
    perim = len(cells) == 1
    z = zone(*min(cells, key=lambda x: PRIO.index(zone(*x))))
    if o == 'H': inward = (180 if cells[0] == b else 0) if perim else 0
    else: inward = (90 if cells[0] == b else 270) if perim else 90
    kinds[(z, wall(c, o, z, inward, perim, 'Muro_%s_%d_%d' % (o, i, j)))] += 1

# ---------- pilares en los nodos
for a, b in sorted(nodes):
    x, zc = (b - 10) * P, (10 - a) * P
    zs = [zone(*c) for c in [(a - 1, b - 1), (a - 1, b), (a, b - 1), (a, b)] if valid(c)] or ['RUI']
    z = min(zs, key=lambda q: PRIO.index(q))
    put('SM_Env_Dwarf_Pillar_0%d' % random.choice([4, 7, 8]), ZN[z] + '/Pilares', z, (x, 0, zc),
        (0, random.choice([0, 90, 180, 270]), 0), (0.64, SY, 0.64), (0, 0, 0), 'Pilar_%d_%d' % (a, b))

# ---------- suelos, techos, vigas
def opened(i, j):
    return [nm for di, dj, nm in ((-1, 0, 'N'), (1, 0, 'S'), (0, -1, 'W'), (0, 1, 'E'))
            if G[2 * i + 1 + di][2 * j + 1 + dj] == '.']

allcells = [(i, j) for i in range(n) for j in range(n)] + [ENTRY, EXIT]
for (i, j) in allcells:
    z = zone(i, j); c = cell_c(i, j); g = ZN[z]
    if (i, j) == ENTRY: g = 'Entrada'
    if (i, j) == EXIT: g = 'Salida'
    yaw = random.choice([0, 90, 180, 270])
    if z == 'RUI' and random.random() < 0.5:
        put('SM_Generic_Ground_02', g + '/Suelos', z, (c[0], 0, c[1]), (0, yaw, 0), (FS, 1, FS), (-2.5, 0, 2.5), 'Suelo_%d_%d' % (i, j))
    elif z == 'CAL' and random.random() < 0.25:
        put('SM_Env_Floor_Grate_01', g + '/Suelos', z, (c[0], 0, c[1]), (0, yaw, 0), (P / 5.24, 1, P / 5.16), (0, 0.39, 0), 'Suelo_Rejilla_%d_%d' % (i, j))
    else:
        put('SM_Env_Dwarf_Floor_%02d' % random.randint(1, 29), g + '/Suelos', z, (c[0], 0, c[1]), (0, yaw, 0), (FS, 1, FS), (-2.5, 0, 2.5), 'Suelo_%d_%d' % (i, j))
    if z in ROOF and inside(i, j):
        put('SM_Env_Dwarf_Floor_%02d' % random.choice([v for v in range(1, 30) if v != 9]), g + '/Techos', z, (c[0], HW, c[1]),
            (180, random.choice([0, 90, 180, 270]), 0), (FS, 1, FS), (-2.5, 0, 2.5), 'Techo_%d_%d' % (i, j))
        if z == 'CAT':
            o = opened(i, j)
            by = 90 if (('E' in o or 'W' in o) and not ('N' in o or 'S' in o)) else 0
            put('SM_Env_Dwarf_Beam_04', g + '/Vigas', z, (c[0], 2.78, c[1]), (0, by, 0), (FS, 1, 1), (0, 0, 0), 'Viga_%d_%d' % (i, j))

# ---------- pasadizos (arcos) donde un pasillo cruza de una zona a otra
gates = []
for i in range(n):
    for j in range(n):
        for di, dj in ((0, 1), (1, 0)):
            a, b = i + di, j + dj
            if not inside(a, b) or G[2 * i + 1 + di][2 * j + 1 + dj] != '.': continue
            za, zb = zone(i, j), zone(a, b)
            if za == zb: continue
            z = za if za in ROOF else zb
            if dj: c = ((j - 9) * P, (9.5 - i) * P); yaw = 90
            else: c = ((j - 9.5) * P, (9 - i) * P); yaw = 0
            put('SM_Env_Dwarf_Wall_Archway_01', ZN[z] + '/Pasadizos', z, (c[0], 0, c[1]), (0, yaw, 0), (FS, SY, 1), (-2.5, 0, 0),
                'Pasadizo_%s_a_%s' % (ZN[za][5:], ZN[zb][5:]))
            gates.append(((i, j), (a, b), za, zb))

open(sys.argv[2], 'w').write('\n'.join(lines) + '\n')
print(len(lines), 'lineas | muros', len(walls), '| pilares', len(nodes), '| pasadizos', len(gates))
print(sorted(kinds.items()))
print(gates)
