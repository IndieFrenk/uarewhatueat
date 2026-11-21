# Rifinitura Blender degli obj v5

4 modelli. Vertici 9819 -> 9865, triangoli 18400 -> 17653, z-fighting (area) 14.315 -> 14.312 m2 (38 -> 37 coppie di materiali).
Girati: 12 triangoli su solidi chiusi, 0 su superfici aperte. Fusi 0 vertici, tolte 50 facce degeneri, 697 doppie.

## Z-fighting (dopo)

Facce complanari (<4 mm) sovrapposte fra materiali diversi, stesso verso. Area = somma delle sovrapposizioni; xyz = baricentro del triangolo minore nelle coordinate del modello.

- `design/modelli-3d/obj_v5/nuova/casa_ocra.obj` 5.241 m2
  - crosta_b88652 / intonaco_d6a066: 3.468 m2 (es. a [1.13, 6.23, 0.0])
  - legno_c9a85a / liscio_d7d1c2: 0.95 m2 (es. a [-2.14, 0.63, 0.0])
  - intonaco_d6a066 / pietra_b4ae9c: 0.7416 m2 (es. a [1.22, 3.25, 0.0])
  - legno_c9a85a / liscio_bcb6a4: 0.06 m2 (es. a [-1.17, 0.99, 0.0])
- `design/modelli-3d/obj_v5/nuova/bottega_esterno.obj` 4.939 m2
  - crosta_8d2e25 / intonaco_b3382d: 2.9892 m2 (es. a [-2.1, 6.47, -0.4])
  - intonaco_b3382d / pietra_a09a8a: 1.0925 m2 (es. a [-4.5, 0.9, -0.2])
  - legno_7a5b3a / pietra_a09a8a: 0.5356 m2 (es. a [-1.45, 0.08, -0.43])
  - piastrelle_c58b82 / pietra_a09a8a: 0.112 m2 (es. a [-2.77, 0.03, -0.4])
- `design/modelli-3d/obj_v5/nuova/casa_grigia.obj` 4.102 m2
  - crosta_4a4a3e / muffa_b9b7ad: 1.6105 m2 (es. a [-3.16, 2.02, 0.0])
  - muffa_8f8d84 / tegole_946052: 1.1232 m2 (es. a [1.18, 5.67, -0.85])
  - cemento_8d8a82 / liscio_1f1a18: 0.825 m2 (es. a [1.23, 0.72, 0.0])
  - muffa_b9b7ad / tegole_946052: 0.1716 m2 (es. a [-3.5, 6.08, 7.69])
- `design/modelli-3d/obj_v5/nuova/bottega_arredo.obj` 0.031 m2
  - liscio_d5ad1e / terra_a8613f: 0.016 m2 (es. a [-5.44, 0.97, -0.79])
  - erba_2f5a30 / erba_4d833a: 0.0101 m2 (es. a [-5.3, 0.32, -0.62])
  - erba_3d6a38 / erba_4d833a: 0.0029 m2 (es. a [-5.21, 0.21, -0.71])
  - liscio_4a4843 / liscio_ebeae4: 0.0019 m2 (es. a [-1.54, 0.94, -1.49])

## Tabella

| modello | vert | tri | tri prima | z-fight m2 | girati | bbox min..max |
|---|---|---|---|---|---|---|
| bottega_arredo.obj | 1851->1851 | 3214 | 3248 | 0.0335->0.0309 | 12 | [-6.34, -0.01, -2.66]..[0.34, 1.67, -0.46] |
| bottega_esterno.obj | 4614->4633 | 9004 | 9580 | 4.9389->4.9389 | 0 | [-6.43, 0.0, -2.4]..[0.88, 10.91, 12.82] |
| casa_grigia.obj | 1363->1366 | 2078 | 2080 | 4.1016->4.1016 | 0 | [-3.52, 0.0, -0.97]..[3.55, 7.93, 9.52] |
| casa_ocra.obj | 1991->2015 | 3357 | 3492 | 5.2409->5.2409 | 0 | [-3.52, 0.0, -1.04]..[3.52, 8.64, 9.62] |
