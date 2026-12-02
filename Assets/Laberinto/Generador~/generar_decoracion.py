"""Genera el plan de decoracion del laberinto (deco_plan.txt).

Modos de linea:
  F|prefab|grupo|x|z|yaw|escala|yoff|col|mat              -> suelo (raycast hacia abajo)
  W|prefab|grupo|x|z|nx|nz|y|lat|escala|zback|col|mat|torch -> pared (raycast hacia la pared; frente local +Z = normal)
  C|prefab|grupo|x|z|yaw|escala|top|col|mat               -> techo (raycast hacia arriba; cuelga desde el techo)
  A|prefab|grupo|x|y|z|rx|yaw|rz|escala|col|mat           -> posicion absoluta
col: 1 conserva colisionadores, 0 los quita. mat: zona (RUI/CAT/CAL/INF) para teñir, '-' material original.
torch: '-' o 'fx,fy,fz' (posicion local de la llama).
"""
import random, sys, collections, glob

random.seed(29)
G = [l.rstrip('\n') for l in open(sys.argv[1]) if l.strip()]
PLAN = [l.rstrip('\n').split('|') for l in open(sys.argv[2]) if l.strip()]
OUT = sys.argv[3]
n = 20
P = 5.85
ROOT = 'C:/Users/matin/LAB/'
BASE = 'Assets/PolygonDungeonRealms/Prefabs/'
cache = {}
def pf(name):
    if name not in cache:
        m = glob.glob(ROOT + BASE + '**/' + name + '.prefab', recursive=True)
        assert m, name
        cache[name] = m[0].replace('\\', '/').replace(ROOT, '')
    return cache[name]

ENTRY, EXIT = (0, -1), (n - 1, n)
def zone(i, j):
    if (i, j) == ENTRY: return 'RUI'
    if (i, j) == EXIT: return 'INF'
    if i < 10: return 'RUI' if j < 10 else 'CAT'
    return 'CAL' if j < 10 else 'INF'
ZN = {'RUI': 'Ruinas', 'CAT': 'Catacumbas', 'CAL': 'Calabozos', 'INF': 'Infierno'}
ROOF = {'CAT', 'CAL'}
DIRS = {'N': (-1, 0), 'S': (1, 0), 'W': (0, -1), 'E': (0, 1)}
VEC = {'N': (0, 1), 'S': (0, -1), 'W': (-1, 0), 'E': (1, 0)}   # direccion mundo (x,z) hacia ese lado

def center(i, j): return ((j - 9.5) * P, (9.5 - i) * P)
def is_open(i, j, d):
    di, dj = DIRS[d]
    return G[2 * i + 1 + di][2 * j + 1 + dj] == '.'
def wall_label(i, j, d):
    return {'N': 'Muro_H_%d_%d' % (i, j), 'S': 'Muro_H_%d_%d' % (i + 1, j),
            'W': 'Muro_V_%d_%d' % (i, j), 'E': 'Muro_V_%d_%d' % (i, j + 1)}[d]

wall_prefab = {}
for f in PLAN:
    if f[0] == 'P' and f[16].startswith('Muro_'): wall_prefab[f[16]] = f[1].split('/')[-1][:-7]

cells = [(i, j) for i in range(n) for j in range(n)]
opens = {c: [d for d in 'NSWE' if is_open(*c, d)] for c in cells}
dead = [c for c in cells if len(opens[c]) == 1]

# camino solucion
seen = {(0, 0): None}; q = collections.deque([(0, 0)])
while q:
    c = q.popleft()
    for d in opens[c]:
        di, dj = DIRS[d]; x = (c[0] + di, c[1] + dj)
        if 0 <= x[0] < n and 0 <= x[1] < n and x not in seen: seen[x] = c; q.append(x)
path = set(); c = (n - 1, n - 1)
while c is not None: path.add(c); c = seen[c]

lines = []
used_face = set()
used_floor = set()
count = collections.Counter()

def grp(z, kind): return 'Decoracion/%s/%s' % (ZN[z], kind)

def face(c, d):
    """punto sobre la linea del muro y normal hacia dentro de la celda"""
    x, zc = center(*c); vx, vz = VEC[d]
    return (x + vx * P / 2, zc + vz * P / 2), (-vx, -vz)

def solid_faces(c, avoid=('Archway', 'DoorFrame_Single', 'Alcove', 'Fence')):
    r = []
    for d in 'NSWE':
        if d in opens[c] or (c, d) in used_face: continue
        name = wall_prefab.get(wall_label(*c, d), '')
        if any(a in name for a in avoid): continue
        r.append(d)
    return r

def W(prefab, z, kind, c, d, y, lat, s, zback, col=0, mat='-', torch='-', reserve=True):
    (x, zz), (nx, nz) = face(c, d)
    lines.append('W|%s|%s|%.3f|%.3f|%d|%d|%.3f|%.3f|%.3f|%.3f|%d|%s|%s' % (pf(prefab), grp(z, kind), x, zz, nx, nz, y, lat, s, zback, col, mat, torch))
    if reserve: used_face.add((c, d))
    count[(z, kind)] += 1

def F(prefab, z, kind, x, zz, yaw, s, yoff=0.0, col=1, mat='-'):
    lines.append('F|%s|%s|%.3f|%.3f|%g|%.3f|%.3f|%d|%s' % (pf(prefab), grp(z, kind), x, zz, yaw, s, yoff, col, mat))
    count[(z, kind)] += 1

def C(prefab, z, kind, x, zz, yaw, s, top, col=0, mat='-'):
    lines.append('C|%s|%s|%.3f|%.3f|%g|%.3f|%.3f|%d|%s' % (pf(prefab), grp(z, kind), x, zz, yaw, s, top, col, mat))
    count[(z, kind)] += 1

def A(prefab, kind_group, x, y, zz, rx, yaw, rz, s, col=1, mat='-'):
    lines.append('A|%s|%s|%.3f|%.3f|%.3f|%g|%g|%g|%.3f|%d|%s' % (pf(prefab), kind_group, x, y, zz, rx, yaw, rz, s, col, mat))

def yaw_facing(nx, nz):
    # yaw que hace que el +Z local mire hacia (nx,nz)
    return {(0, 1): 0, (1, 0): 90, (0, -1): 180, (-1, 0): 270}[(nx, nz)]

def near_wall(c, d, dist, lat):
    (x, zz), (nx, nz) = face(c, d)
    tx, tz = -nz, nx
    return x + nx * dist + tx * lat, zz + nz * dist + tz * lat, yaw_facing(nx, nz)

def cells_of(z, cond=lambda c: True):
    return [c for c in cells if zone(*c) == z and cond(c)]

def dead_end_wall(c):
    o = opens[c][0]
    return {'N': 'S', 'S': 'N', 'W': 'E', 'E': 'W'}[o]

# ------------------------------------------------------------------ catalogos
BODIES = ['SM_Prop_DeadBody_Dwarf_0%d' % k for k in (1, 2, 3, 4)] + ['SM_Prop_DeadBody_KingDwarf_01'] + ['SM_Prop_DeadBody_Nomad_0%d' % k for k in (1, 2, 3)]
FURN = ['SM_Prop_Chair_Broken_01', 'SM_Prop_Dwarf_Table_Broken_01', 'SM_Prop_Dwarf_Table_Broken_02', 'SM_Prop_Dwarf_Table_Small_Broken_01',
        'SM_Prop_Crate_Broken_01', 'SM_Prop_Barrel_Broken_02', 'SM_Prop_Barrel_Broken_03']
SHELVES = ['SM_Prop_Barrel_Shelf_Large_Broken_02', 'SM_Prop_Barrel_Shelf_Small_Broken_01', 'SM_Prop_Barrel_Shelf_Small_Broken_02']
RUBBLE = [('SM_Env_Rubble_Slab_03', 0.7), ('SM_Env_Rubble_Slab_04', 1.0), ('SM_Env_Rubble_Slab_05', 1.0), ('SM_Env_Rubble_Tile_01', 0.7),
          ('SM_Env_Rubble_Tile_02', 0.7), ('SM_Env_Rubble_Tile_03', 0.7), ('SM_Env_Tiles_Loose_01', 0.8), ('SM_Env_Tiles_Loose_02', 0.8),
          ('SM_Env_Tiles_Loose_03', 0.8), ('SM_Env_Tiles_Loose_04', 0.8), ('SM_Env_Tiles_Loose_05', 0.8), ('SM_Env_Tiles_Loose_06', 0.8),
          ('SM_Env_Rubble_Slab_02', 0.5), ('SM_Env_Rubble_Slab_01', 0.35)]
CHAINS = [('SM_Env_Hell_Chains_01', 53.14), ('SM_Env_Hell_Chains_02', 30.62), ('SM_Env_Hell_Chains_03', 41.73),
          ('SM_Env_Hell_Chains_04', 22.32), ('SM_Env_Hell_Chains_05', 40.46), ('SM_Env_Hell_Chains_06', 17.78)]
RUNES = ['SM_Rune_Symbol_%02d' % k for k in range(1, 80)] + ['SM_Rune_Letter_0%d' % k for k in range(1, 10)]
BANNERS = [('SM_Prop_Banner_Damaged_03', 0.6), ('SM_Prop_Banner_Damaged_04', 0.95), ('SM_Prop_Banner_Damaged_05', 1.1), ('SM_Prop_Banner_Damaged_02', 0.4)]
SYMBOLS = ['SM_Prop_Hell_Symbol_0%d' % k for k in range(1, 6)]
WEBS_CORNER = ['SM_Env_SpiderWeb_01', 'SM_Env_SpiderWeb_03']

# ------------------------------------------------------------------ helpers de colocacion
def rubble_in(c, z, k):
    walls = [d for d in 'NSWE' if d not in opens[c]] or ['N']
    for _ in range(k):
        d = random.choice(walls)
        name, s = random.choice(RUBBLE)
        x, zz, yw = near_wall(c, d, random.uniform(0.55, 1.0), random.uniform(-2.0, 2.0))
        F(name, z, 'Escombros', x, zz, random.uniform(0, 360), s * random.uniform(0.85, 1.15), 0.0, 0, z)

def body_in(c, z, against=None):
    walls = [d for d in 'NSWE' if d not in opens[c]]
    d = against or random.choice(walls)
    x, zz, yw = near_wall(c, d, random.uniform(0.75, 1.0), random.uniform(-1.4, 1.4))
    F(random.choice(BODIES), z, 'Cadaveres', x, zz, yw + random.uniform(-70, 70), 1.0, 0.0, 1, '-')

def corner_web(c, z):
    """telarana en una esquina interior (dos muros que se cruzan)"""
    opts = [(a, b) for a in 'NS' for b in 'WE' if a not in opens[c] and b not in opens[c]]
    if not opts: return False
    a, b = random.choice(opts)
    x, zz = center(*c); va, vb = VEC[a], VEC[b]
    cx, cz = x + vb[0] * (P / 2 - 0.32), zz + va[1] * (P / 2 - 0.32)   # esquina desplazada dentro de la celda
    inward = ((-vb[0], 0), (0, -va[1]))   # ejes hacia el interior
    # la telarana ocupa local (-X, +Z): buscar yaw que lleve -X y +Z a los ejes interiores
    import math
    for yaw in (0, 90, 180, 270):
        r = math.radians(yaw)
        def rot(v): return (round(v[0] * math.cos(r) + v[1] * math.sin(r)), round(-v[0] * math.sin(r) + v[1] * math.cos(r)))
        if {rot((-1, 0)), rot((0, 1))} == set(inward): break
    name = random.choice(WEBS_CORNER)
    s = 0.55 if name.endswith('01') else 0.6
    A(name, grp(z, 'Telaranas'), cx, 0.15, cz, 0, yaw, 0, s, 0, '-')
    count[(z, 'Telaranas')] += 1
    return True

def torch_on(c, z):
    faces = solid_faces(c)
    if not faces: return False
    d = random.choice(faces)
    kind = random.random()
    if kind < 0.7: W('SM_Prop_Dwarf_Torch_01', z, 'Antorchas', c, d, 1.75, random.uniform(-0.8, 0.8), 1.3, -0.03, 0, '-', '0,0.46,0.39')
    elif kind < 0.85: W('SM_Prop_Dwarf_Torch_04', z, 'Antorchas', c, d, 1.9, random.uniform(-0.8, 0.8), 1.2, 0.0, 0, '-', '0,0.22,0.15')
    else: W('SM_Prop_Dwarf_Torch_05', z, 'Antorchas', c, d, 1.9, random.uniform(-0.8, 0.8), 1.2, 0.0, 0, '-', '0,0.10,0.12')
    return True

def runes_on(c, z, k):
    walls = [d for d in 'NSWE' if d not in opens[c]]
    if not walls: return
    d = random.choice(walls)
    for _ in range(k):
        W(random.choice(RUNES), z, 'Runas', c, d, random.uniform(1.0, 2.5), random.uniform(-2.0, 2.0), random.uniform(0.45, 0.8), -0.07, 0, z, '-', reserve=False)

def hanging_chain(c, z, near=True):
    x, zz = center(*c)
    walls = [d for d in 'NSWE' if d not in opens[c]]
    if near and walls:
        d = random.choice(walls); x, zz, _ = near_wall(c, d, random.uniform(0.7, 1.1), random.uniform(-2.0, 2.0))
    else:
        x += random.uniform(-1.2, 1.2); zz += random.uniform(-1.2, 1.2)
    name, h = random.choice(CHAINS)
    length = random.uniform(1.2, 1.9)
    C(name, z, 'Cadenas', x, zz, random.uniform(0, 360), length / h, h, 0, '-')

# ------------------------------------------------------------------ ENTRADA: circulo ritual
ex, ez = center(*ENTRY)
A('SM_Env_Hell_Circle_01', 'Decoracion/Entrada', ex, -0.93 * 0.37 + 0.07, ez, 0, 0, 0, 0.37, 1, '-')
A('SM_Prop_Hell_Circle_02', 'Decoracion/Entrada', ex, 0.05 + 1.34 * 0.85, ez, 0, 0, 0, 0.85, 0, '-')
A('SM_Prop_Hell_Circle_01', 'Decoracion/Entrada', ex, 0.16 * 0.55 + 0.07, ez, 0, 45, 0, 0.55, 0, '-')

# ------------------------------------------------------------------ SALIDA: calavera colosal y simbolos
sx, sz = center(*EXIT)
A('SM_Env_Skull_Huge_01', 'Decoracion/Salida', sx + P / 2 - 0.3 - 4.92 * 0.32, 2.44 * 0.32, sz, 0, 270, 0, 0.32, 1, '-')
for d in ('N', 'S'):
    (x, zz), (nx, nz) = face(EXIT, d)
    lines.append('W|%s|%s|%.3f|%.3f|%d|%d|%.3f|%.3f|%.3f|%.3f|%d|%s|%s' % (pf('SM_Prop_Hell_Symbol_0%d' % random.randint(1, 5)), 'Decoracion/Salida', x, zz, nx, nz, 1.6, -1.0, 0.65, -0.14, 0, '-', '-'))

# ------------------------------------------------------------------ RUINAS (cielo abierto)
z = 'RUI'
rc = cells_of(z)
for c in random.sample(rc, 40): rubble_in(c, z, random.randint(1, 3))
rui_dead = [d for d in dead if zone(*d) == z]; random.shuffle(rui_dead)
for c in rui_dead[:4]: body_in(c, z, dead_end_wall(c))
for c in random.sample([x for x in rc if x not in path], 3): body_in(c, z)
for c in rui_dead[4:7]:
    x, zz, yw = near_wall(c, dead_end_wall(c), 0.9, random.uniform(-1.2, 1.2))
    F(random.choice(FURN), z, 'Muebles_Rotos', x, zz, yw + random.uniform(-40, 40), 1.0, 0.0, 1, '-')
k = 0
for c in random.sample(rc, len(rc)):
    if k >= 10: break
    faces = solid_faces(c, avoid=('Archway', 'DoorFrame_Single', 'Alcove', 'Fence', 'Ruin_Wall_Broken'))
    if faces:
        name, s = random.choice(BANNERS); W(name, z, 'Estandartes', c, random.choice(faces), 2.85, random.uniform(-1.5, 1.5), s, -0.12, 0, z); k += 1
k = 0
for c in random.sample(rc, len(rc)):
    if k >= 10: break
    if corner_web(c, z): k += 1
for c in rui_dead[7:] + rui_dead[:2]:   # calaveras en estaca marcando callejones
    x, zz, yw = near_wall(c, random.choice([d for d in 'NSWE' if d not in opens[c]]), 0.6, random.choice([-2.0, 2.0]))
    F('SM_Prop_Hell_Spike_Skull_0%d' % random.randint(1, 3), z, 'Calaveras', x, zz, random.uniform(0, 360), 0.9, 1.4, 1, '-')

# ------------------------------------------------------------------ CATACUMBAS (techo 3 m)
z = 'CAT'
cc = cells_of(z)
# sarcofagos en los nichos del perimetro
for f in PLAN:
    if f[0] != 'P' or f[3] != 'CAT' or 'Alcove' not in f[1]: continue
    lab = f[16]; o, i, j = lab.split('_')[1], int(lab.split('_')[2]), int(lab.split('_')[3])
    if o == 'H': lx, lz = (j - 9.5) * P, (10 - i) * P; out = (0, 1) if i == 0 else (0, -1)
    else: lx, lz = (j - 10) * P, (9.5 - i) * P; out = (-1, 0) if j == 0 else (1, 0)
    depth = 0.75 if 'Small' in f[1] else 0.55
    s = 0.85 if 'Small' in f[1] else 0.72
    yaw = 90 if o == 'H' else 0      # eje largo del sarcofago paralelo al muro
    A('SM_Prop_Sarcophagus_01', grp(z, 'Sarcofagos'), lx + out[0] * depth, 0.02, lz + out[1] * depth, 0, yaw, 0, s, 1, '-')
    count[(z, 'Sarcofagos')] += 1
cat_dead = [d for d in dead if zone(*d) == z]
random.shuffle(cat_dead)
for c in cat_dead[:4]:      # sarcofago al fondo del callejon
    d = dead_end_wall(c); x, zz, yw = near_wall(c, d, 1.1, 0.0)
    F('SM_Prop_Sarcophagus_01', z, 'Sarcofagos', x, zz, yw + 90, 0.9, 0.0, 1, '-')
for c in cat_dead[4:7]:     # anillo con cadenas colgando del techo
    x, zz = center(*c); C('SM_Env_Hell_Ring_Chains_01', z, 'Cadenas', x, zz, random.uniform(0, 360), 0.05, 1.04, 0, '-')
for c in cat_dead[7:10]: body_in(c, z, dead_end_wall(c))
for c in random.sample([x for x in cc if x not in path and x not in cat_dead], 4):
    d = random.choice([s for s in 'NSWE' if s not in opens[c]] or ['N'])
    x, zz, yw = near_wall(c, d, 0.85, random.uniform(-1.4, 1.4))
    F(random.choice(SHELVES + FURN), z, 'Muebles_Rotos', x, zz, yw, 1.0, 0.0, 1, '-')
for c in random.sample([x for x in cc if x not in path], 4): body_in(c, z)
for c in random.sample(cc, 22): rubble_in(c, z, random.randint(1, 2))
for c in random.sample(cc, 18): runes_on(c, z, random.randint(1, 3))
for c in random.sample(cc, 10): hanging_chain(c, z)
k = 0
for c in random.sample(cc, len(cc)):
    if k >= 16: break
    if corner_web(c, z): k += 1
k = 0
for c in random.sample(cc, len(cc)):
    if k >= 6: break
    f = solid_faces(c)
    if f: W('SM_Prop_Hanging_Weapon_0%d' % random.randint(1, 3), z, 'Armas_Colgadas', c, random.choice(f), 1.7, random.uniform(-1.3, 1.3), 1.0, -0.02, 0, '-'); k += 1
k = 0
order = sorted(cc, key=lambda c: (c[0] + c[1]) % 3)   # reparto regular
for c in random.sample(cc, len(cc)):
    if k >= 30: break
    if (c[0] + c[1]) % 2 == 0 and torch_on(c, z): k += 1

# ------------------------------------------------------------------ CALABOZOS (techo 3 m)
z = 'CAL'
lc = cells_of(z)
cal_dead = [d for d in dead if zone(*d) == z]
random.shuffle(cal_dead)
for c in cal_dead[:3]:      # plataforma colgante (patibulo) en el callejon
    x, zz = center(*c); C('SM_Prop_Hanging_Platform_01', z, 'Patibulos', x, zz, random.choice([0, 90]), 0.4, 5.74, 0, '-')
for c in cal_dead[3:]:      # celdas: muebles rotos y cadaveres
    d = dead_end_wall(c)
    x, zz, yw = near_wall(c, d, 0.9, random.uniform(-1.2, 1.2))
    F(random.choice(FURN + SHELVES), z, 'Muebles_Rotos', x, zz, yw, 1.0, 0.0, 1, '-')
    side = [s for s in 'NSWE' if s not in opens[c] and s != d]
    if side: body_in(c, z, random.choice(side))
for c in random.sample([x for x in lc if x not in path], 5): body_in(c, z)
# grilletes: cadena + argolla en los muros
k = 0
for c in random.sample(lc, len(lc)):
    if k >= 16: break
    f = solid_faces(c)
    if not f: continue
    d = random.choice(f); lat = random.uniform(-1.6, 1.6)
    for dl in (-0.45, 0.45):
        W('SM_Prop_Dwarf_Chain_0%d' % random.randint(1, 2), z, 'Grilletes', c, d, 0.55, lat + dl, 0.42, -0.06, 0, '-', reserve=False)
        W('SM_Prop_Dwarf_Chain_Clasp_01', z, 'Grilletes', c, d, 0.45, lat + dl, 1.0, -0.18, 0, '-', reserve=False)
    used_face.add((c, d)); k += 1
for c in random.sample(lc, 14): hanging_chain(c, z)
k = 0
for c in random.sample(lc, len(lc)):
    if k >= 8: break
    f = solid_faces(c)
    if f: W('SM_Prop_Hanging_Weapon_0%d' % random.randint(1, 3), z, 'Armas_Colgadas', c, random.choice(f), 1.7, random.uniform(-1.3, 1.3), 1.0, -0.02, 0, '-'); k += 1
k = 0
for c in random.sample(lc, len(lc)):
    if k >= 5: break
    f = solid_faces(c)
    if f:
        name, s = random.choice(BANNERS); W(name, z, 'Estandartes', c, random.choice(f), 2.85, random.uniform(-1.5, 1.5), s, -0.12, 0, z); k += 1
for c in random.sample(lc, 16): runes_on(c, z, random.randint(1, 3))
for c in random.sample(lc, 14): rubble_in(c, z, 1)
for c in random.sample([x for x in lc if x not in path], 8):
    x, zz, yw = near_wall(c, random.choice([d for d in 'NSWE' if d not in opens[c]] or ['N']), 0.6, random.uniform(-2, 2))
    F('SM_Prop_Hell_Skull_0%d' % random.randint(1, 2), z, 'Calaveras', x, zz, random.uniform(0, 360), 1.0, 0.0, 0, '-')
k = 0
for c in random.sample(lc, len(lc)):
    if k >= 16: break
    if corner_web(c, z): k += 1
k = 0
for c in random.sample(lc, len(lc)):
    if k >= 30: break
    if (c[0] + c[1]) % 2 == 1 and torch_on(c, z): k += 1

# ------------------------------------------------------------------ INFIERNO (cielo abierto)
z = 'INF'
ic = cells_of(z)
inf_dead = [d for d in dead if zone(*d) == z]
random.shuffle(inf_dead)
c = inf_dead[0]; x, zz = center(*c)      # fuente infernal
F('SM_Prop_Hell_Fountain_01', z, 'Fuente', x, zz, random.choice([0, 45]), 0.9, 0.46, 1, '-')
for c in inf_dead[1:3]:                  # craneos de hueso semienterrados
    d = dead_end_wall(c); x, zz, yw = near_wall(c, d, 1.0, 0.0)
    F('SM_Env_Hell_Bone_Skull_01', z, 'Craneos', x, zz, yw, 0.11, -0.05, 1, '-')
for c in inf_dead[3:6]: body_in(c, z, dead_end_wall(c))
for c in random.sample([x for x in ic if x not in path], 3): body_in(c, z)
for c in random.sample(ic, 6):           # manos de hueso que salen del suelo
    d = random.choice([d for d in 'NSWE' if d not in opens[c]] or ['N'])
    x, zz, yw = near_wall(c, d, 1.0, random.uniform(-1.5, 1.5))
    F(random.choice(['SM_Env_Hell_Bone_Hand_L_01', 'SM_Env_Hell_Bone_Hand_R_01']), z, 'Manos', x, zz, random.uniform(0, 360), 0.16, -0.35, 1, '-')
for c in random.sample(ic, 18):          # calaveras en estacas
    walls = [d for d in 'NSWE' if d not in opens[c]] or ['N']
    x, zz, yw = near_wall(c, random.choice(walls), 0.55, random.choice([-2.1, 2.1, random.uniform(-1.5, 1.5)]))
    F('SM_Prop_Hell_Spike_Skull_0%d' % random.randint(1, 3), z, 'Calaveras', x, zz, random.uniform(0, 360), random.uniform(0.85, 1.0), 1.5, 1, '-')
for c in random.sample(ic, 14):          # calaveras sueltas
    walls = [d for d in 'NSWE' if d not in opens[c]] or ['N']
    x, zz, yw = near_wall(c, random.choice(walls), random.uniform(0.5, 0.9), random.uniform(-2, 2))
    F('SM_Prop_Hell_Skull_0%d' % random.randint(1, 2), z, 'Calaveras', x, zz, random.uniform(0, 360), random.uniform(1.0, 1.6), 0.0, 0, '-')
k = 0
for c in random.sample(ic, len(ic)):     # simbolos infernales en los muros
    if k >= 14: break
    f = solid_faces(c, avoid=('Archway', 'DoorFrame_Single', 'Alcove', 'Fence', 'Ruin_Wall_Broken'))
    if not f: continue
    d = random.choice(f)
    if k < 3:
        W('SM_Prop_Hell_Symbol_Frame_01', z, 'Simbolos', c, d, 1.55, 0.0, 0.42, -0.18, 0, '-')
        W(random.choice(SYMBOLS), z, 'Simbolos', c, d, 1.55, 0.0, 0.42, -0.30, 0, '-', reserve=False)
    else:
        W(random.choice(SYMBOLS), z, 'Simbolos', c, d, 1.6, random.uniform(-1.2, 1.2), random.uniform(0.55, 0.7), -0.14, 0, '-')
    k += 1
k = 0
for c in random.sample(ic, len(ic)):
    if k >= 6: break
    f = solid_faces(c, avoid=('Archway', 'DoorFrame_Single', 'Alcove', 'Fence', 'Ruin_Wall_Broken'))
    if f:
        name, s = random.choice(BANNERS); W(name, z, 'Estandartes', c, random.choice(f), 2.85, random.uniform(-1.5, 1.5), s, -0.12, 0, z); k += 1
for c in random.sample(ic, 16): rubble_in(c, z, random.randint(1, 2))
for c in random.sample(ic, 6): runes_on(c, z, 2)

# ------------------------------------------------------------------ PASADIZOS: telarana colgando en algunos arcos
gates = [f for f in PLAN if f[0] == 'P' and f[16].startswith('Pasadizo')]
for f in random.sample(gates, 7):
    x, zz, yaw = float(f[4]), float(f[6]), float(f[8])
    zg = f[3]
    A('SM_Env_SpiderWeb_05', grp(zg, 'Telaranas'), x, 2.05 - 2.3 * 0.62, zz, 0, yaw, 0, 0.62, 0, '-')
    count[(zg, 'Telaranas')] += 1

open(OUT, 'w').write('\n'.join(l for l in lines if l) + '\n')
tot = collections.Counter()
for (zz, kd), v in count.items(): tot[zz] += v
print(len(lines), 'lineas', dict(tot))
print(sorted(count.items()))
print('callejones por zona', collections.Counter(zone(*d) for d in dead))
