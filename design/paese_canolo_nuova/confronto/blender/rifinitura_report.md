# Rifinitura Blender degli obj v5

16 modelli. Vertici 18796 -> 19000, triangoli 34404 -> 32839, z-fighting (area) 24.902 -> 24.899 m2 (84 -> 83 coppie di materiali).
Girati: 12 triangoli su solidi chiusi, 41 su superfici aperte. Fusi 0 vertici, tolte 446 facce degeneri, 1119 doppie.

## Z-fighting (dopo)

Facce complanari (<4 mm) sovrapposte fra materiali diversi, stesso verso. Area = somma delle sovrapposizioni; xyz = baricentro del triangolo minore nelle coordinate del modello.

- `design/modelli-3d/obj_v5/nuova/chiosco_bar.obj` 10.533 m2
  - crosta_8d8a78 / muffa_d9d5c7: 2.608 m2 (es. a [2.07, 0.77, 0.0])
  - cemento_8a867a / muffa_d9d5c7: 2.55 m2 (es. a [2.08, 0.3, 4.2])
  - muffa_d9d5c7 / vetro_1d2a26: 1.76 m2 (es. a [4.13, 1.62, 4.2])
  - crosta_a8a28c / muffa_d9d5c7: 1.303 m2 (es. a [4.35, 2.55, 0.0])
- `design/modelli-3d/obj_v5/nuova/casa_ocra.obj` 5.241 m2
  - crosta_b88652 / intonaco_d6a066: 3.468 m2 (es. a [1.13, 6.23, 0.0])
  - intonaco_c99458 / pietra_b8b2a0: 0.7416 m2 (es. a [1.22, 3.25, 0.0])
  - legno_c9a85a / liscio_d8d2c2: 0.5035 m2 (es. a [-2.14, 0.63, 0.0])
  - legno_c9a85a / liscio_d1cbbb: 0.4465 m2 (es. a [-2.53, 0.32, 0.0])
- `design/modelli-3d/obj_v5/nuova/bottega_esterno.obj` 4.965 m2
  - crosta_8d2e25 / intonaco_b3382d: 2.9892 m2 (es. a [-2.1, 6.47, -0.4])
  - intonaco_b3382d / pietra_a8a290: 0.9 m2 (es. a [-4.5, 0.9, -0.2])
  - legno_2f1d14 / pietra_6f6b64: 0.5 m2 (es. a [-1.45, 0.08, -0.43])
  - intonaco_b3382d / pietra_6f6b64: 0.1925 m2 (es. a [-5.91, 0.08, -0.4])
- `design/modelli-3d/obj_v5/nuova/casa_grigia.obj` 4.102 m2
  - crosta_4a4a3e / muffa_b9b7ad: 1.6105 m2 (es. a [-3.16, 2.02, 0.0])
  - muffa_8f8d84 / tegole_946052: 1.1232 m2 (es. a [1.18, 5.67, -0.85])
  - cemento_8d8a82 / liscio_241e1b: 0.425 m2 (es. a [-0.38, 0.72, 0.0])
  - cemento_8d8a82 / liscio_1a1614: 0.4 m2 (es. a [1.23, 0.72, 0.0])
- `design/modelli-3d/obj_v5/nuova/bottega_arredo.obj` 0.059 m2
  - gomma_2b5ea8 / liscio_e8e8ee: 0.028 m2 (es. a [-2.17, 0.27, -1.13])
  - liscio_d6b320 / terra_a8613f: 0.016 m2 (es. a [-5.44, 0.97, -0.79])
  - erba_2f5a30 / erba_4b7a3a: 0.0101 m2 (es. a [-5.3, 0.32, -0.62])
  - erba_3d6a38 / erba_4b7a3a: 0.0029 m2 (es. a [-5.21, 0.21, -0.71])

## Tabella

| modello | vert | tri | tri prima | z-fight m2 | girati | bbox min..max |
|---|---|---|---|---|---|---|
| bottega_arredo.obj | 1851->1851 | 3214 | 3248 | 0.0615->0.0589 | 12 | [-6.34, -0.01, -2.66]..[0.34, 1.67, -0.46] |
| bottega_esterno.obj | 4606->4625 | 8992 | 9568 | 4.9649->4.9649 | 0 | [-6.43, 0.0, -2.4]..[0.88, 10.91, 12.82] |
| casa_grigia.obj | 1363->1366 | 2078 | 2080 | 4.1016->4.1016 | 0 | [-3.52, 0.0, -0.97]..[3.55, 7.93, 9.52] |
| casa_ocra.obj | 1991->2059 | 3357 | 3492 | 5.2409->5.2409 | 0 | [-3.52, 0.0, -1.04]..[3.52, 8.64, 9.62] |
| chiosco_bar.obj | 5788->5879 | 10178 | 10996 | 10.5329->10.533 | 0 | [-5.1, -0.01, -2.75]..[5.42, 5.46, 6.12] |
| fontana_tettoia.obj | 184->184 | 292 | 292 | 0->0 | 0 | [-1.06, 0.0, -1.36]..[0.97, 1.85, 0.57] |
| pino_laricio_0.obj | 288->288 | 464 | 464 | 0->0 | 4 | [-2.71, 0.0, -2.53]..[2.79, 18.7, 2.55] |
| pino_laricio_1.obj | 330->330 | 532 | 532 | 0->0 | 1 | [-2.69, 0.0, -2.59]..[2.75, 20.7, 2.68] |
| pino_laricio_2.obj | 372->372 | 600 | 600 | 0->0 | 2 | [-2.7, 0.0, -2.75]..[2.77, 22.7, 2.4] |
| pino_laricio_bordo_0.obj | 506->506 | 816 | 816 | 0->0 | 2 | [-3.57, 0.0, -3.41]..[3.44, 19.2, 3.37] |
| pino_laricio_bordo_1.obj | 547->548 | 884 | 884 | 0->0 | 0 | [-3.84, 0.0, -3.9]..[3.42, 21.7, 3.42] |
| pino_laricio_bordo_lod.obj | 38->38 | 60 | 60 | 0->0 | 0 | [-2.73, 0.0, -2.36]..[2.73, 20.0, 2.36] |
| pino_laricio_lod.obj | 38->38 | 60 | 60 | 0->0 | 0 | [-2.1, 0.0, -1.82]..[2.1, 20.0, 1.82] |
| scalinata_steccato.obj | 524->546 | 764 | 764 | 0->0 | 32 | [-1.71, -0.15, -0.96]..[1.71, 2.25, 3.81] |
| steccato_croce.obj | 48->48 | 56 | 56 | 0->0 | 0 | [-1.31, -0.15, -0.1]..[1.31, 1.05, 0.06] |
| tettoia_legno.obj | 322->322 | 492 | 492 | 0->0 | 0 | [-2.62, 0.0, -1.64]..[2.62, 3.99, 1.64] |
