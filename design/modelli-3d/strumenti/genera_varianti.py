#!/usr/bin/env python3
"""Genera solo le varianti di case_schiera con civici personalizzati."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from viale_europa_nuova import casa_schiera, USCITA, ROT
import canolo_v5 as c5

for i, civico, nome in [
    (1, '34', 'casa_schiera_1_34'),
    (2, '36', 'casa_schiera_2_36'),
    (3, '38', 'casa_schiera_3_38'),
    (4, '30', 'casa_schiera_4_30'),
    (5, '32', 'casa_schiera_5_32'),
    (4, '14', 'casa_schiera_4_14'),
    (5, '12', 'casa_schiera_5_12'),
    (1, '10', 'casa_schiera_1_10'),
]:
    m = casa_schiera(i, civico_override=civico, nome_override=nome)
    for ext in ('.obj', '.mtl'):
        (USCITA / (m.nome + ext)).unlink(missing_ok=True)
    c5.scrivi(m.nome, USCITA, ROT, dec=3)
    print(f"Generated {m.nome}")
