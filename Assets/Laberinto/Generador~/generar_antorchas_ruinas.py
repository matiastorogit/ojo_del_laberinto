"""Antorchas para la zona de Ruinas (ahora techada) y la antesala ritual.
Reutiliza los ayudantes de deco_gen2.py (ocupacion, try_wall, try_floor...).
Uso: python deco_gen3.py grid.txt plan.txt deco_existing.txt deco_plan3.txt
"""
import sys
S = 'C:/Users/matin/AppData/Local/Temp/claude/b021fe4b79b06217/99752c7d-e4a0-4127-a8da-3d0b83ce72cc/scratchpad/'
src = open(S + 'deco_gen2.py', encoding='utf-8').read()
cut = src.index('# ---------------------------------------------------------------- piezas unicas nuevas')
code = src[:cut].replace('random.seed(71)', 'random.seed(113)')
code += r'''
z = 'RUI'
run(torch, z, Z[z], 52)
run(brazier, z, DEAD[z] + OFF[z], 6)
# antesala ritual: dos antorchas de pie en las esquinas del lado oeste (detras del jugador)
ex, ez = (-1 - 9.5) * P, 9.5 * P
for dz in (2.0, -2.0):
    lines.append('F|%s|Decoracion/Entrada|%.3f|%.3f|%g|1.200|0.000|0|-|0.02,1.21,0.01' % (pf('SM_Prop_Dwarf_Torch_07'), ex - 2.0, ez + dz, 45))
    count[('ENT', 'Antorchas')] += 1
open(OUT, 'w').write('\n'.join(lines) + '\n')
print(len(lines), 'lineas', sorted(count.items()), 'fallidos', dict(miss))
'''
exec(compile(code, 'deco_gen3', 'exec'))
