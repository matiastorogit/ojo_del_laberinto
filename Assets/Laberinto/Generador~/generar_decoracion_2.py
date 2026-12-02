"""Segunda pasada de decoracion: duplica la cantidad evitando solapes con lo existente.
Uso: python deco_gen2.py grid.txt plan.txt deco_existing.txt deco_plan2.txt
Formato de salida igual que deco_gen.py; las lineas F admiten un campo extra 'torch' (llama local).
"""
import random, sys, collections, glob, math

random.seed(71)
G = [l.rstrip('\n') for l in open(sys.argv[1]) if l.strip()]
PLAN = [l.rstrip('\n').split('|') for l in open(sys.argv[2]) if l.strip()]
EXIST = [l.rstrip('\n').split('|') for l in open(sys.argv[3]) if l.strip()]
OUT = sys.argv[4]
n = 20; P = 5.85; LANE = 2.0
ROOT = 'C:/Users/matin/LAB/'; BASE = 'Assets/PolygonDungeonRealms/Prefabs/'
cache = {}
def pf(name):
    if name not in cache:
        m = glob.glob(ROOT + BASE + '**/' + name + '.prefab', recursive=True); assert m, name
        cache[name] = m[0].replace('\\', '/').replace(ROOT, '')
    return cache[name]

def zone(i, j):
    if i < 10: return 'RUI' if j < 10 else 'CAT'
    return 'CAL' if j < 10 else 'INF'
ZN = {'RUI': 'Ruinas', 'CAT': 'Catacumbas', 'CAL': 'Calabozos', 'INF': 'Infierno'}
DIRS = {'N': (-1, 0), 'S': (1, 0), 'W': (0, -1), 'E': (0, 1)}
VEC = {'N': (0, 1), 'S': (0, -1), 'W': (-1, 0), 'E': (1, 0)}
OPP = {'N': 'S', 'S': 'N', 'W': 'E', 'E': 'W'}
def center(i, j): return ((j - 9.5) * P, (9.5 - i) * P)
def cell_of(x, z): return (int(round(9.5 - z / P)), int(round(x / P + 9.5)))
def is_open(i, j, d): di, dj = DIRS[d]; return G[2 * i + 1 + di][2 * j + 1 + dj] == '.'
def wall_label(i, j, d):
    return {'N': 'Muro_H_%d_%d' % (i, j), 'S': 'Muro_H_%d_%d' % (i + 1, j), 'W': 'Muro_V_%d_%d' % (i, j), 'E': 'Muro_V_%d_%d' % (i, j + 1)}[d]
wall_prefab = {f[16]: f[1].split('/')[-1][:-7] for f in PLAN if f[0] == 'P' and f[16].startswith('Muro_')}
cells = [(i, j) for i in range(n) for j in range(n)]
opens = {c: [d for d in 'NSWE' if is_open(*c, d)] for c in cells}
walls_of = {c: [d for d in 'NSWE' if d not in opens[c]] for c in cells}
dead = [c for c in cells if len(opens[c]) == 1]
seen = {(0, 0): None}; q = collections.deque([(0, 0)])
while q:
    c = q.popleft()
    for d in opens[c]:
        di, dj = DIRS[d]; x = (c[0] + di, c[1] + dj)
        if 0 <= x[0] < n and 0 <= x[1] < n and x not in seen: seen[x] = c; q.append(x)
path = set(); c = (n - 1, n - 1)
while c is not None: path.add(c); c = seen[c]

# ---------------------------------------------------------------- ocupacion
occ = []                       # (x, z, r, y0, y1)
intr = collections.defaultdict(float)   # (cell, lado) -> intrusion maxima desde la linea del muro
torch_pts = []
web_keys = set()
def wall_side(c, x, z):
    cx, cz = center(*c); dx, dz = x - cx, z - cz
    if abs(dx) > abs(dz): return 'E' if dx > 0 else 'W'
    return 'N' if dz > 0 else 'S'
for e in EXIST:
    zn, kind, name = e[0], e[1], e[2]
    x, y, z, ex, ey, ez = map(float, e[3:9])
    if kind == 'Telaranas':
        web_keys.add((round(x / 1.5), round(z / 1.5))); continue
    occ.append((x, z, max(ex, ez), y - ey, y + ey))
    if kind == 'Antorchas': torch_pts.append((x, z))
    c = cell_of(x, z)
    if c in opens and y - ey < 1.8 and kind not in ('Cadenas', 'Patibulos', 'Antorchas', 'Runas', 'Simbolos', 'Estandartes', 'Armas_Colgadas', 'Grilletes'):
        s = wall_side(c, x, z); cx, cz = center(*c); vx, vz = VEC[s]
        line = (cx + vx * P / 2, cz + vz * P / 2)
        far = abs((x - line[0]) * vx + (z - line[1]) * vz) + max(ex, ez) if vx == 0 and vz == 0 else abs((x - line[0]) if vx else (z - line[1])) + (ex if vx else ez)
        intr[(c, s)] = max(intr[(c, s)], far)

def free(x, z, r, y0, y1, slack=0.08):
    for (ox, oz, orr, oy0, oy1) in occ:
        if y1 < oy0 or y0 > oy1: continue
        if (x - ox) ** 2 + (z - oz) ** 2 < (r + orr - slack) ** 2: return False
    return True

lines = []; count = collections.Counter(); miss = collections.Counter()
def grp(z, kind): return 'Decoracion/%s/%s' % (ZN[z], kind)
def face(c, d):
    x, zc = center(*c); vx, vz = VEC[d]
    return (x + vx * P / 2, zc + vz * P / 2), (-vx, -vz)
def yaw_facing(nx, nz): return {(0, 1): 0, (1, 0): 90, (0, -1): 180, (-1, 0): 270}[(nx, nz)]
def near_wall(c, d, dist, lat):
    (x, zz), (nx, nz) = face(c, d); tx, tz = -nz, nx
    return x + nx * dist + tx * lat, zz + nz * dist + tz * lat, yaw_facing(nx, nz)
def bad_wall(c, d, avoid):
    return any(a in wall_prefab.get(wall_label(*c, d), '') for a in avoid)

AV = ('Archway', 'DoorFrame_Single', 'Alcove', 'Fence')
AV_HI = AV + ('Ruin_Wall_Broken',)

def try_floor(prefab, z, kind, cands, r, h, s, yoff=0.0, col=1, mat='-', yaw_off=(0, 0), dist=(0.6, 1.0), lat=(-2.0, 2.0), torch='-', lane=True, tries=25):
    for _ in range(tries):
        c = random.choice(cands)
        if not walls_of[c]: continue
        d = random.choice(walls_of[c])
        dd = random.uniform(*dist)
        x, zz, yw = near_wall(c, d, dd, random.uniform(*lat))
        inner = dd + r
        if lane and inner + max(intr[(c, OPP[d])], 0.3) > P - LANE: continue
        if not free(x, zz, r, yoff, yoff + h): continue
        yaw = yw + random.uniform(*yaw_off)
        extra = '|' + torch if torch != '-' else ''
        lines.append('F|%s|%s|%.3f|%.3f|%g|%.3f|%.3f|%d|%s%s' % (pf(prefab), grp(z, kind), x, zz, yaw, s, yoff, col, mat, extra))
        occ.append((x, zz, r, yoff, yoff + h)); intr[(c, d)] = max(intr[(c, d)], inner)
        if torch != '-': torch_pts.append((x, zz))
        count[(z, kind)] += 1; return True
    miss[(z, kind)] += 1; return False

def try_wall(prefab, z, kind, cands, y0, y1, r, yc, s, zback, col=0, mat='-', torch='-', lat=(-1.8, 1.8), avoid=AV, tries=25, extra=None, torch_sep=0.0):
    for _ in range(tries):
        c = random.choice(cands)
        ds = [d for d in walls_of[c] if not bad_wall(c, d, avoid)]
        if not ds: continue
        d = random.choice(ds); lt = random.uniform(*lat)
        (x, zz), (nx, nz) = face(c, d); tx, tz = -nz, nx
        mx, mz = x + nx * 0.45 + tx * lt, zz + nz * 0.45 + tz * lt
        if not free(mx, mz, r, y0, y1): continue
        if torch_sep and any((mx - a) ** 2 + (mz - b) ** 2 < torch_sep ** 2 for a, b in torch_pts): continue
        items = [(prefab, yc, lt, s, zback, torch)] + (extra(lt) if extra else [])
        for (p2, y2, l2, s2, zb2, t2) in items:
            lines.append('W|%s|%s|%.3f|%.3f|%d|%d|%.3f|%.3f|%.3f|%.3f|%d|%s|%s' % (pf(p2), grp(z, kind), x, zz, nx, nz, y2, l2, s2, zb2, col, mat, t2))
        occ.append((mx, mz, r, y0, y1))
        if torch != '-': torch_pts.append((mx, mz))
        count[(z, kind)] += len(items); return True
    miss[(z, kind)] += 1; return False

def try_ceil(prefab, z, kind, cands, r, length, top, s, near=True, tries=25, center_only=False):
    for _ in range(tries):
        c = random.choice(cands)
        if center_only: x, zz = center(*c); x += random.uniform(-0.5, 0.5); zz += random.uniform(-0.5, 0.5)
        elif near and walls_of[c]:
            x, zz, _ = near_wall(c, random.choice(walls_of[c]), random.uniform(0.7, 1.2), random.uniform(-2.0, 2.0))
        else:
            x, zz = center(*c); x += random.uniform(-1.3, 1.3); zz += random.uniform(-1.3, 1.3)
        if not free(x, zz, r, 3.0 - length, 3.0): continue
        lines.append('C|%s|%s|%.3f|%.3f|%g|%.4f|%.3f|0|-' % (pf(prefab), grp(z, kind), x, zz, random.uniform(0, 360), s, top))
        occ.append((x, zz, r, 3.0 - length, 3.0)); count[(z, kind)] += 1; return True
    miss[(z, kind)] += 1; return False

def try_web(z, cands, tries=40):
    for _ in range(tries):
        c = random.choice(cands)
        opts = [(a, b) for a in 'NS' for b in 'WE' if a not in opens[c] and b not in opens[c]]
        if not opts: continue
        a, b = random.choice(opts)
        x, zz = center(*c); va, vb = VEC[a], VEC[b]
        cx, cz = x + vb[0] * (P / 2 - 0.32), zz + va[1] * (P / 2 - 0.32)
        key = (round(cx / 1.5), round(cz / 1.5))
        if key in web_keys: continue
        inward = ((-vb[0], 0), (0, -va[1]))
        for yaw in (0, 90, 180, 270):
            rr = math.radians(yaw)
            rot = lambda v: (round(v[0] * math.cos(rr) + v[1] * math.sin(rr)), round(-v[0] * math.sin(rr) + v[1] * math.cos(rr)))
            if {rot((-1, 0)), rot((0, 1))} == set(inward): break
        name = random.choice(['SM_Env_SpiderWeb_01', 'SM_Env_SpiderWeb_03', 'SM_Env_SpiderWeb_02'])
        s = {'SM_Env_SpiderWeb_01': 0.55, 'SM_Env_SpiderWeb_03': 0.6, 'SM_Env_SpiderWeb_02': 0.55}[name]
        y = 0.15 if name != 'SM_Env_SpiderWeb_02' else 1.0
        lines.append('A|%s|%s|%.3f|%.3f|%.3f|0|%g|0|%.3f|0|-' % (pf(name), grp(z, 'Telaranas'), cx, y, cz, yaw, s))
        web_keys.add(key); count[(z, 'Telaranas')] += 1; return True
    miss[(z, 'Telaranas')] += 1; return False

BODIES = ['SM_Prop_DeadBody_Dwarf_0%d' % k for k in (1, 2, 3, 4)] + ['SM_Prop_DeadBody_KingDwarf_01'] + ['SM_Prop_DeadBody_Nomad_0%d' % k for k in (1, 2, 3)]
FURN = [('SM_Prop_Chair_Broken_01', 0.45), ('SM_Prop_Dwarf_Table_Broken_01', 1.25), ('SM_Prop_Dwarf_Table_Broken_02', 1.35), ('SM_Prop_Dwarf_Table_Small_Broken_01', 0.65),
        ('SM_Prop_Crate_Broken_01', 0.6), ('SM_Prop_Barrel_Broken_02', 0.4), ('SM_Prop_Barrel_Broken_03', 0.5),
        ('SM_Prop_Barrel_Shelf_Large_Broken_02', 1.1), ('SM_Prop_Barrel_Shelf_Small_Broken_01', 1.0), ('SM_Prop_Barrel_Shelf_Small_Broken_02', 1.0)]
RUBBLE = [('SM_Env_Rubble_Slab_03', 0.7, 0.6), ('SM_Env_Rubble_Slab_04', 1.0, 0.45), ('SM_Env_Rubble_Slab_05', 1.0, 0.33), ('SM_Env_Rubble_Tile_01', 0.7, 0.7),
          ('SM_Env_Rubble_Tile_02', 0.7, 0.5), ('SM_Env_Rubble_Tile_03', 0.7, 0.7), ('SM_Env_Tiles_Loose_01', 0.8, 0.8), ('SM_Env_Tiles_Loose_02', 0.8, 0.8),
          ('SM_Env_Tiles_Loose_03', 0.8, 0.6), ('SM_Env_Tiles_Loose_04', 0.8, 0.65), ('SM_Env_Tiles_Loose_05', 0.8, 0.5), ('SM_Env_Tiles_Loose_06', 0.8, 0.4),
          ('SM_Env_Rubble_Slab_02', 0.5, 0.65), ('SM_Env_Rubble_Slab_01', 0.35, 0.7)]
CHAINS = [('SM_Env_Hell_Chains_01', 53.14), ('SM_Env_Hell_Chains_02', 30.62), ('SM_Env_Hell_Chains_03', 41.73), ('SM_Env_Hell_Chains_04', 22.32), ('SM_Env_Hell_Chains_05', 40.46), ('SM_Env_Hell_Chains_06', 17.78)]
RUNES = ['SM_Rune_Symbol_%02d' % k for k in range(1, 80)] + ['SM_Rune_Letter_0%d' % k for k in range(1, 10)]
BANNERS = [('SM_Prop_Banner_Damaged_03', 0.6, 3.94), ('SM_Prop_Banner_Damaged_04', 0.95, 2.35), ('SM_Prop_Banner_Damaged_05', 1.1, 1.84), ('SM_Prop_Banner_Damaged_02', 0.4, 5.97)]
SYMBOLS = ['SM_Prop_Hell_Symbol_0%d' % k for k in range(1, 6)]

def rubble(z, cands):
    name, s, r = random.choice(RUBBLE)
    return try_floor(name, z, 'Escombros', cands, r * s, 0.4, s * random.uniform(0.85, 1.15), 0.0, 0, z, yaw_off=(0, 360), dist=(0.5, 1.1))
def body(z, cands, dist=(0.75, 1.05)):
    return try_floor(random.choice(BODIES), z, 'Cadaveres', cands, 0.8, 1.0, 1.0, 0.0, 1, '-', yaw_off=(-70, 70), dist=dist, lat=(-1.6, 1.6))
def furniture(z, cands):
    name, r = random.choice(FURN)
    return try_floor(name, z, 'Muebles_Rotos', cands, r, 1.2, 1.0, 0.0, 1, '-', yaw_off=(-30, 30), dist=(0.3 + r, 0.4 + r), lat=(-1.5, 1.5))
def banner(z, cands):
    name, s, L = random.choice(BANNERS)
    return try_wall(name, z, 'Estandartes', cands, 2.85 - L * s, 2.85, 0.96 * s, 2.85, s, -0.12, 0, z, lat=(-1.6, 1.6), avoid=AV_HI)
def runes(z, cands):
    return try_wall(random.choice(RUNES), z, 'Runas', cands, 0.9, 2.6, 0.35, random.uniform(1.0, 2.5), random.uniform(0.45, 0.8), -0.07, 0, z, lat=(-2.1, 2.1), avoid=('Alcove', 'Fence'))
def torch(z, cands):
    k = random.random()
    if k < 0.7: return try_wall('SM_Prop_Dwarf_Torch_01', z, 'Antorchas', cands, 1.4, 2.5, 0.4, 1.75, 1.3, -0.03, 0, '-', '0,0.46,0.39', lat=(-0.9, 0.9), torch_sep=4.0)
    if k < 0.85: return try_wall('SM_Prop_Dwarf_Torch_04', z, 'Antorchas', cands, 1.6, 2.4, 0.45, 1.9, 1.2, 0.0, 0, '-', '0,0.22,0.15', lat=(-0.9, 0.9), torch_sep=4.0)
    return try_wall('SM_Prop_Dwarf_Torch_05', z, 'Antorchas', cands, 1.6, 2.3, 0.4, 1.9, 1.2, 0.0, 0, '-', '0,0.10,0.12', lat=(-0.9, 0.9), torch_sep=4.0)
def brazier(z, cands):     # antorcha de pie en el suelo (Torch_07) con llama y luz
    return try_floor('SM_Prop_Dwarf_Torch_07', z, 'Antorchas', cands, 0.45, 1.6, 1.2, 0.0, 0, '-', yaw_off=(0, 360), dist=(0.75, 0.9), lat=(-2.0, 2.0), torch='0.02,1.21,0.01')
def weapon(z, cands):
    return try_wall('SM_Prop_Hanging_Weapon_0%d' % random.randint(1, 3), z, 'Armas_Colgadas', cands, 1.2, 2.2, 0.5, 1.7, 1.0, -0.02, 0, '-')
def chain(z, cands):
    name, h = random.choice(CHAINS); L = random.uniform(1.2, 1.9)
    return try_ceil(name, z, 'Cadenas', cands, 0.35, L, h, L / h)
def shackles(z, cands):
    def ex(lt):
        r = []
        for dl in (-0.45, 0.45):
            r.append(('SM_Prop_Dwarf_Chain_0%d' % random.randint(1, 2), 0.55, lt + dl, 0.42, -0.06, '-'))
            r.append(('SM_Prop_Dwarf_Chain_Clasp_01', 0.45, lt + dl, 1.0, -0.18, '-'))
        return r[1:]
    # el primer elemento lo pone try_wall; ex() anade los otros tres
    return try_wall('SM_Prop_Dwarf_Chain_01', z, 'Grilletes', cands, 0.3, 2.1, 0.75, 0.55, 0.42, -0.06, lat=(-1.5, 1.5), extra=lambda lt: [('SM_Prop_Dwarf_Chain_Clasp_01', 0.45, lt - 0.45, 1.0, -0.18, '-'),
                    ('SM_Prop_Dwarf_Chain_0%d' % random.randint(1, 2), 0.55, lt + 0.45, 0.42, -0.06, '-'), ('SM_Prop_Dwarf_Chain_Clasp_01', 0.45, lt + 0.45, 1.0, -0.18, '-')])
def spike_skull(z, cands):
    return try_floor('SM_Prop_Hell_Spike_Skull_0%d' % random.randint(1, 3), z, 'Calaveras', cands, 0.25, 2.6, random.uniform(0.85, 1.0), 1.5, 1, '-', yaw_off=(0, 360), dist=(0.5, 0.6), lat=(-2.3, 2.3))
def skull(z, cands):
    return try_floor('SM_Prop_Hell_Skull_0%d' % random.randint(1, 2), z, 'Calaveras', cands, 0.3, 0.4, random.uniform(1.0, 1.6), 0.0, 0, '-', yaw_off=(0, 360), dist=(0.45, 0.9))
def symbol(z, cands, frame=False):
    if frame:
        return try_wall('SM_Prop_Hell_Symbol_Frame_01', z, 'Simbolos', cands, 0.4, 2.7, 1.65, 1.55, 0.42, -0.18, 0, '-', lat=(0, 0), avoid=AV_HI,
                        extra=lambda lt: [(random.choice(SYMBOLS), 1.55, lt, 0.42, -0.30, '-')])
    return try_wall(random.choice(SYMBOLS), z, 'Simbolos', cands, 0.7, 2.5, 0.95, 1.6, random.uniform(0.55, 0.7), -0.14, 0, '-', lat=(-1.2, 1.2), avoid=AV_HI)
def sarcophagus(z, cands, s=0.9):
    return try_floor('SM_Prop_Sarcophagus_01', z, 'Sarcofagos', cands, 1.15 * s, 1.4, s, 0.0, 1, '-', yaw_off=(90, 90), dist=(0.85, 0.95), lat=(-1.0, 1.0))
def hand(z, cands):
    return try_floor(random.choice(['SM_Env_Hell_Bone_Hand_L_01', 'SM_Env_Hell_Bone_Hand_R_01']), z, 'Manos', cands, 1.0, 1.0, 0.16, -0.35, 1, '-', yaw_off=(0, 360), dist=(1.0, 1.2))
def bone_skull(z, cands):
    return try_floor('SM_Env_Hell_Bone_Skull_01', z, 'Craneos', cands, 1.45, 1.1, 0.16, 0.42, 1, '-', yaw_off=(0, 0), dist=(0.85, 0.95), lat=(-0.8, 0.8))

def run(fn, z, cands, k, *a, **kw):
    for _ in range(k): fn(z, cands, *a, **kw)

Z = {z: [c for c in cells if zone(*c) == z] for z in ZN}
OFF = {z: [c for c in Z[z] if c not in path] for z in ZN}
DEAD = {z: [c for c in dead if zone(*c) == z] for z in ZN}

# ---------------------------------------------------------------- piezas unicas nuevas
# segundo sitio ritual: callejon del Infierno con un cadaver encima del circulo
def ritual_site():
    for c in sorted(DEAD['INF'], key=lambda c: -sum(1 for (x, zz, r, a, b) in occ if cell_of(x, zz) == c and r < 1.0)):
        x, zz = center(*c)
        if not free(x, zz, 1.0, 0.1, 1.0): continue
        lines.append('A|%s|%s|%.3f|%.3f|%.3f|0|0|0|0.360|1|-' % (pf('SM_Env_Hell_Circle_01'), grp('INF', 'Circulo_Ritual'), x, -0.93 * 0.36 + 0.07, zz))
        lines.append('A|%s|%s|%.3f|%.3f|%.3f|0|30|0|0.600|0|-' % (pf('SM_Prop_Hell_Circle_01'), grp('INF', 'Circulo_Ritual'), x, 0.16 * 0.6 + 0.07, zz))
        occ.append((x, zz, 1.1, 0, 1.0)); count[('INF', 'Circulo_Ritual')] += 2; return c
ritual = ritual_site()
# segunda fuente infernal en otro callejon
for c in DEAD['INF']:
    x, zz = center(*c)
    if c != ritual and free(x, zz, 1.65, 0, 2.6):
        lines.append('F|%s|%s|%.3f|%.3f|%g|0.900|0.460|1|-' % (pf('SM_Prop_Hell_Fountain_01'), grp('INF', 'Fuente'), x, zz, 45)); occ.append((x, zz, 1.65, 0, 2.6)); count[('INF', 'Fuente')] += 1; break
# segunda calavera colosal: al fondo de un callejon de las catacumbas (bajo el anillo de cadenas)
for c in DEAD['CAT']:
    d = OPP[opens[c][0]]
    (lx, lz), (nx, nz) = face(c, d)
    s = 0.27; x, zz = lx + nx * (0.3 + 4.92 * s), lz + nz * (0.3 + 4.92 * s)
    if free(x, zz, 1.2, 0, 1.0):
        lines.append('A|%s|%s|%.3f|%.3f|%.3f|0|%g|0|%.3f|1|-' % (pf('SM_Env_Skull_Huge_01'), grp('CAT', 'Calavera_Colosal'), x, 2.44 * s, zz, yaw_facing(nx, nz), s))
        occ.append((x, zz, 2.6, 0, 2.0)); count[('CAT', 'Calavera_Colosal')] += 1; break

# ---------------------------------------------------------------- RUINAS
z = 'RUI'
run(rubble, z, Z[z], 71); run(body, z, OFF[z] + DEAD[z], 7); run(banner, z, Z[z], 10)
for _ in range(10): try_web(z, Z[z])
run(furniture, z, OFF[z], 3); run(spike_skull, z, DEAD[z] + OFF[z], 3)
# ---------------------------------------------------------------- CATACUMBAS
z = 'CAT'
run(torch, z, Z[z], 26); run(brazier, z, DEAD[z] + OFF[z], 4)
run(weapon, z, Z[z], 6); run(body, z, OFF[z] + DEAD[z], 5); run(chain, z, Z[z], 10)
for _ in range(3): try_ceil('SM_Env_Hell_Ring_Chains_01', z, 'Cadenas', DEAD[z] + OFF[z], 0.95, 1.5, 1.04, 0.05, center_only=True)
run(rubble, z, Z[z], 33); run(furniture, z, OFF[z], 4); run(runes, z, Z[z], 31); run(sarcophagus, z, OFF[z] + DEAD[z], 19)
for _ in range(18): try_web(z, Z[z])
# ---------------------------------------------------------------- CALABOZOS
z = 'CAL'
run(torch, z, Z[z], 25); run(brazier, z, DEAD[z] + OFF[z], 4)
run(weapon, z, Z[z], 8); run(body, z, OFF[z] + DEAD[z], 15); run(chain, z, Z[z], 14); run(skull, z, OFF[z] + DEAD[z], 8)
run(rubble, z, Z[z], 14); run(banner, z, Z[z], 5); run(shackles, z, Z[z], 16); run(furniture, z, OFF[z] + DEAD[z], 10)
for _ in range(3): try_ceil('SM_Prop_Hanging_Platform_01', z, 'Patibulos', DEAD[z] + OFF[z], 0.85, 2.4, 5.74, 0.4, center_only=False)
run(runes, z, Z[z], 31)
for _ in range(21): try_web(z, Z[z])
# ---------------------------------------------------------------- INFIERNO
z = 'INF'
run(body, z, OFF[z] + DEAD[z], 6); run(spike_skull, z, Z[z], 18); run(skull, z, Z[z], 14)
run(bone_skull, z, OFF[z], 2); run(hand, z, Z[z], 6); run(rubble, z, Z[z], 26); run(banner, z, Z[z], 6)
run(runes, z, Z[z], 12)
for k in range(17): symbol(z, Z[z], frame=(k < 3))
# ---------------------------------------------------------------- SALIDA: dos simbolos mas
for d, lt in (('N', 1.0), ('S', 1.0)):
    (x, zz), (nx, nz) = face((n - 1, n), d)
    lines.append('W|%s|%s|%.3f|%.3f|%d|%d|%.3f|%.3f|%.3f|%.3f|0|-|-' % (pf(random.choice(SYMBOLS)), 'Decoracion/Salida', x, zz, nx, nz, 1.6, lt, 0.55, -0.14))
# ---------------------------------------------------------------- PASADIZOS: telaranas en los arcos que no tienen
gates = [f for f in PLAN if f[0] == 'P' and f[16].startswith('Pasadizo')]
for f in gates:
    x, zz, yaw = float(f[4]), float(f[6]), float(f[8])
    if (round(x / 1.5), round(zz / 1.5)) in web_keys: continue
    if count[('GATE', 'Telaranas')] >= 7: break
    lines.append('A|%s|%s|%.3f|%.3f|%.3f|0|%g|0|0.620|0|-' % (pf('SM_Env_SpiderWeb_05'), grp(f[3], 'Telaranas'), x, 2.05 - 2.3 * 0.62, zz, yaw))
    web_keys.add((round(x / 1.5), round(zz / 1.5))); count[('GATE', 'Telaranas')] += 1

open(OUT, 'w').write('\n'.join(lines) + '\n')
tot = collections.Counter()
for (zz, kd), v in count.items(): tot[zz] += v
print(len(lines), 'lineas', dict(tot), 'total piezas', sum(tot.values()))
print(sorted(count.items()))
print('fallidos', dict(miss))
