import random, glob
random.seed(5)
S = 'C:/Users/matin/AppData/Local/Temp/claude/b021fe4b79b06217/99752c7d-e4a0-4127-a8da-3d0b83ce72cc/scratchpad/'
P = 5.85; FS = P / 5.0; HW = 3.0
BS = chr(92)
def pf(name):
    m = glob.glob('C:/Users/matin/LAB/Assets/PolygonDungeonRealms/Prefabs/**/' + name + '.prefab', recursive=True)
    return m[0].replace(BS, '/').replace('C:/Users/matin/LAB/', '')
cells = [(i, j) for i in range(10) for j in range(10)] + [(0, -1)]
out = []
for (i, j) in cells:
    cx, cz = (j - 9.5) * P, (9.5 - i) * P
    v = random.choice([k for k in range(1, 30) if k != 9])
    g = 'Zona_Ruinas/Techos' if j >= 0 else 'Entrada/Techos'
    out.append('P|%s|%s|RUI|%.3f|%.3f|%.3f|180|%d|0|%.4f|1.0000|%.4f|-2.500|0.000|2.500|Techo_%d_%d' % (
        pf('SM_Env_Dwarf_Floor_%02d' % v), g, cx, HW, cz, random.choice([0, 90, 180, 270]), FS, FS, i, j))
open(S + 'plan_techo_ruinas.txt', 'w').write('\n'.join(out) + '\n')
b = open(S + 'build.txt', encoding='utf-8').read()
b = b.replace('scratchpad' + BS + 'plan.txt"', 'scratchpad' + BS + 'plan_techo_ruinas.txt"').replace('__ZONE__', 'RUI')
assert 'plan_techo_ruinas' in b
open(S + 'build_techo.txt', 'w', encoding='utf-8').write(b)
print(len(out), 'techos |', out[0][:120])
