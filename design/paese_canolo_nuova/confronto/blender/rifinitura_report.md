# Rifinitura Blender degli obj v5

179 modelli. Vertici 189003 -> 196027, triangoli 291020 -> 290873, z-fighting (area) 50.996 -> 47.664 m2 (602 -> 603 coppie di materiali).
Girati: 0 triangoli su solidi chiusi, 3 su superfici aperte. Fusi 0 vertici, tolte 0 facce degeneri, 147 doppie.

## Avvisi

- `design/modelli-3d/obj_v5/nuova/piazzale_scritte.obj`: base a y=0.020 (attesa 0, o fondazione interrata fino a -1.05)
- `design/modelli-3d/obj_v5/nuova/scritte_incrocio.obj`: base a y=0.020 (attesa 0, o fondazione interrata fino a -1.05)

## Z-fighting (dopo)

Facce complanari (<4 mm) sovrapposte fra materiali diversi, stesso verso. Area = somma delle sovrapposizioni; xyz = baricentro del triangolo minore nelle coordinate del modello.

- `design/modelli-3d/obj_v5/nuova/casa_schiera_4.obj` 5.235 m2
  - intonaco_7c7a72 / metallo_2c2a24: 1.8263 m2 (es. a [-2.01, 0.81, 0.0])
  - intonaco_7c7a72 / legno_6a4a36: 0.9831 m2 (es. a [0.99, 0.88, 0.0])
  - cemento_76736c / metallo_2c2a24: 0.836 m2 (es. a [-1.0, 0.18, 0.0])
  - cemento_76736c / legno_6a4a36: 0.55 m2 (es. a [1.1, 0.73, 0.0])
- `design/modelli-3d/obj_v5/nuova/casa_schiera_5.obj` 4.679 m2
  - intonaco_73716c / legno_5b4030: 1.2609 m2 (es. a [-1.46, 0.74, 0.0])
  - cemento_76736c / metallo_2c2a24: 0.836 m2 (es. a [1.0, 0.37, 0.0])
  - intonaco_73716c / metallo_2c2a24: 0.6142 m2 (es. a [0.69, 1.09, 0.0])
  - cemento_76736c / legno_5b4030: 0.55 m2 (es. a [-1.44, 0.73, 0.0])
- `design/modelli-3d/obj_v5/nuova/luoghi/chiesa_madonna_della_neve.obj` 3.892 m2
  - pietra_8a8374 / pietra_99917f: 3.272 m2 (es. a [0.33, 1.47, 9.16])
  - pietra_a39b8a / vetro_1d2730: 0.1972 m2 (es. a [-10.48, 2.64, -0.93])
  - pietra_a39b8a / pietra_b3ab9a: 0.1766 m2 (es. a [-12.67, 14.69, -2.92])
  - intonaco_bdb5a2 / pietra_a79f8d: 0.1616 m2 (es. a [-9.98, 3.1, -8.35])
- `design/modelli-3d/obj_v5/nuova/luoghi/panificio_pane_amore_fantasia.obj` 3.558 m2
  - legno_4a3a30 / tegole_9a4a36: 2.824 m2 (es. a [-2.17, 6.55, -0.45])
  - intonaco_e0c98f / legno_e8e2d0: 0.326 m2 (es. a [-3.45, 4.69, -0.01])
  - intonaco_e0c98f / legno_3a2a1e: 0.244 m2 (es. a [-0.22, 2.4, -0.01])
  - intonaco_e0c98f / legno_4a3426: 0.108 m2 (es. a [-0.95, 1.97, 0.0])
- `design/modelli-3d/obj_v5/nuova/cassonetto_grigio.obj` 1.160 m2
  - metallo_767a7c / metallo_858889: 1.152 m2 (es. a [-0.21, 0.14, 0.15])
  - gomma_1c1d1e / metallo_858889: 0.008 m2 (es. a [-0.13, 1.0, -0.49])
- `design/modelli-3d/obj_v5/nuova/cassonetto_verde.obj` 1.160 m2
  - metallo_355d33 / metallo_3f6b3b: 1.152 m2 (es. a [-0.21, 0.14, 0.15])
  - gomma_1c1d1e / metallo_3f6b3b: 0.008 m2 (es. a [-0.13, 1.0, -0.49])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383205a.obj` 1.086 m2
  - tegole_7a5a4a / tegole_b0725a: 0.4066 m2 (es. a [4.29, 9.94, 7.45])
  - legno_d9d0b8 / vetro_2a3238: 0.3854 m2 (es. a [6.16, 4.43, 9.28])
  - intonaco_9a5244 / pietra_a8a290: 0.1838 m2 (es. a [-0.38, 3.04, -11.14])
  - legno_d9d0b8 / pietra_a8a290: 0.0496 m2 (es. a [0.17, 3.12, -11.14])
- `design/modelli-3d/obj_v5/nuova/luoghi/area_picnic.obj` 0.879 m2
  - mattone_5a3a30 / pietra_8d867a: 0.3168 m2 (es. a [0.1, 0.86, 3.07])
  - liscio_1a1613 / mattone_5a3a30: 0.2736 m2 (es. a [-0.43, 0.28, 3.5])
  - pietra_8d867a / pietra_a39d90: 0.2624 m2 (es. a [0.28, 0.9, 3.35])
  - mattone_5a3a30 / metallo_2a2a2a: 0.0252 m2 (es. a [0.04, 0.59, 3.06])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242522.obj` 0.874 m2
  - legno_d9d0b8 / vetro_2a3238: 0.8597 m2 (es. a [-9.36, 4.43, 6.39])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0104 m2 (es. a [-5.77, 1.74, 8.91])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [-4.54, 1.08, 8.93])
- `design/modelli-3d/obj_v5/nuova/auto_panda.obj` 0.855 m2
  - gomma_1c1c1e / metallo_8e9499: 0.6161 m2 (es. a [-0.79, 0.35, 0.82])
  - gomma_232426 / metallo_9ea1a3: 0.239 m2 (es. a [-0.81, 0.32, -1.0])
- `design/modelli-3d/obj_v5/nuova/auto_uno.obj` 0.825 m2
  - gomma_1c1c1e / metallo_7d4640: 0.5864 m2 (es. a [-0.77, 0.35, 0.93])
  - gomma_232426 / metallo_9ea1a3: 0.239 m2 (es. a [-0.79, 0.32, 1.02])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383208a.obj` 0.798 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2392 m2 (es. a [-13.98, 4.87, 2.88])
  - intonaco_c4ad6a / pietra_a8a290: 0.184 m2 (es. a [-11.55, 3.04, 6.21])
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [11.92, 3.04, -6.24])
  - legno_d9d0b8 / pietra_a8a290: 0.1 m2 (es. a [-12.1, 3.12, 6.23])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177b.obj` 0.785 m2
  - legno_d9d0b8 / vetro_2a3238: 0.5008 m2 (es. a [8.57, 4.49, -6.74])
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [8.18, 3.04, -6.74])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [8.73, 3.12, -6.76])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [8.95, 3.08, -6.74])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602175b.obj` 0.758 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1953 m2 (es. a [-7.27, 4.43, -3.15])
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [-4.79, 3.04, 5.14])
  - intonaco_b88d82 / pietra_a8a290: 0.184 m2 (es. a [4.85, 3.04, -5.14])
  - legno_d9d0b8 / pietra_a8a290: 0.1 m2 (es. a [-5.34, 3.12, 5.17])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801b.obj` 0.613 m2
  - legno_d9d0b8 / vetro_2a3238: 0.3345 m2 (es. a [-11.49, 4.87, 6.61])
  - intonaco_b88d82 / pietra_a8a290: 0.1839 m2 (es. a [12.77, 3.04, -6.51])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [13.32, 3.12, -6.56])
  - legno_3d2a20 / pietra_a8a290: 0.03 m2 (es. a [13.54, 3.08, -6.54])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602173.obj` 0.602 m2
  - intonaco_c6c1b2 / pietra_a8a290: 0.184 m2 (es. a [-5.36, 3.04, -3.13])
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [2.8, 3.04, -7.29])
  - legno_d9d0b8 / pietra_a8a290: 0.0995 m2 (es. a [3.35, 3.12, -7.32])
  - legno_2f5b3a / pietra_a8a290: 0.06 m2 (es. a [-4.59, 3.08, -3.13])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241432.obj` 0.590 m2
  - intonaco_c6c1b2 / pietra_a8a290: 0.2503 m2 (es. a [-7.46, 3.04, -0.08])
  - legno_d9d0b8 / vetro_2a3238: 0.0999 m2 (es. a [9.55, 4.43, -6.41])
  - legno_d9d0b8 / pietra_a8a290: 0.0994 m2 (es. a [1.88, 3.12, -7.42])
  - legno_3d2a20 / metallo_2b2d2f: 0.0462 m2 (es. a [-8.04, 3.41, -0.08])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716810a.obj` 0.541 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2415 m2 (es. a [11.1, 4.87, -2.98])
  - intonaco_b88d82 / pietra_a8a290: 0.184 m2 (es. a [-8.67, 3.04, 6.3])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [-9.22, 3.12, 6.33])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [-9.44, 3.08, 6.3])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242527.obj` 0.525 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2409 m2 (es. a [8.8, 4.43, 2.8])
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [2.31, 3.04, -5.99])
  - legno_d9d0b8 / pietra_a8a290: 0.0505 m2 (es. a [2.86, 3.12, -6.02])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [3.08, 3.08, -5.99])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383206.obj` 0.521 m2
  - intonaco_c18977 / pietra_b8b2a0: 0.2401 m2 (es. a [1.89, 2.34, -3.18])
  - legno_d9d0b8 / vetro_2a3238: 0.1433 m2 (es. a [-1.66, 1.43, 3.31])
  - metallo_8a8d8f / pietra_928c86: 0.138 m2 (es. a [-1.24, 0.72, 3.37])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241434.obj` 0.519 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2398 m2 (es. a [5.62, 1.43, -4.59])
  - intonaco_9a5244 / pietra_a8a290: 0.184 m2 (es. a [3.21, 3.04, -7.28])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [3.76, 3.12, -7.31])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [3.97, 3.08, -7.28])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729688.obj` 0.506 m2
  - intonaco_b88d82 / pietra_b8b2a0: 0.2401 m2 (es. a [1.88, 2.34, -2.75])
  - metallo_8a8d8f / pietra_9b9386: 0.138 m2 (es. a [1.23, 0.72, -2.75])
  - legno_d9d0b8 / vetro_2a3238: 0.0959 m2 (es. a [-1.78, 1.43, 2.75])
  - cemento_7a766e / pietra_b8b2a0: 0.0318 m2 (es. a [1.08, 2.37, -2.73])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716811b.obj` 0.505 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2217 m2 (es. a [13.03, 3.8, -6.36])
  - intonaco_9a5244 / pietra_a8a290: 0.1839 m2 (es. a [12.65, 3.04, -6.35])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [13.2, 3.12, -6.39])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [13.42, 3.08, -6.38])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177c.obj` 0.503 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2182 m2 (es. a [8.59, 3.8, -6.74])
  - intonaco_b88d82 / pietra_a8a290: 0.184 m2 (es. a [8.21, 3.04, -6.74])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [8.76, 3.12, -6.76])
  - legno_3d2a20 / pietra_a8a290: 0.03 m2 (es. a [8.98, 3.08, -6.74])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729691.obj` 0.496 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2188 m2 (es. a [7.38, 4.49, -3.5])
  - intonaco_c4ad6a / pietra_a8a290: 0.184 m2 (es. a [6.99, 3.04, -3.5])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [7.54, 3.12, -3.53])
  - legno_3d2a20 / pietra_a8a290: 0.03 m2 (es. a [7.75, 3.08, -3.5])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825665b.obj` 0.456 m2
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [-8.21, 3.04, -8.04])
  - legno_d9d0b8 / vetro_2a3238: 0.1502 m2 (es. a [-0.17, 4.87, 10.42])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [-8.24, 3.12, -8.59])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [-8.21, 3.08, -8.81])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648342c.obj` 0.453 m2
  - intonaco_b88d82 / pietra_a8a290: 0.184 m2 (es. a [11.04, 3.04, -3.83])
  - legno_d9d0b8 / vetro_2a3238: 0.1709 m2 (es. a [11.43, 4.49, -3.83])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [11.59, 3.12, -3.86])
  - legno_4a3326 / pietra_a8a290: 0.03 m2 (es. a [11.81, 3.08, -3.83])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716810b.obj` 0.448 m2
  - intonaco_c6c1b2 / pietra_a8a290: 0.1838 m2 (es. a [8.73, 3.04, -5.86])
  - legno_d9d0b8 / vetro_2a3238: 0.1496 m2 (es. a [5.91, 4.43, -6.0])
  - legno_d9d0b8 / pietra_a8a290: 0.0496 m2 (es. a [9.28, 3.12, -5.85])
  - legno_4a3326 / pietra_a8a290: 0.0299 m2 (es. a [9.49, 3.08, -5.82])
- `design/modelli-3d/obj_v5/nuova/casa_schiera_0.obj` 0.439 m2
  - pietra_85807a / pietra_9a9484: 0.1488 m2 (es. a [1.54, 0.04, 0.0])
  - intonaco_b39b6a / pietra_a8a290: 0.135 m2 (es. a [0.7, 3.09, 0.0])
  - pietra_85807a / pietra_aaa492: 0.088 m2 (es. a [1.93, 0.17, 0.0])
  - legno_d9d0b8 / pietra_b8b2a0: 0.0366 m2 (es. a [-1.58, 0.97, 0.02])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825668.obj` 0.438 m2
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [-0.13, 3.04, -5.22])
  - legno_d9d0b8 / vetro_2a3238: 0.1588 m2 (es. a [9.3, 7.87, 2.98])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [0.42, 3.12, -5.24])
  - legno_3d2a20 / pietra_a8a290: 0.03 m2 (es. a [0.64, 3.08, -5.22])
- `design/modelli-3d/obj_v5/nuova/casa_schiera_1.obj` 0.438 m2
  - pietra_85807a / pietra_9a9484: 0.1488 m2 (es. a [-1.96, 0.04, 0.0])
  - intonaco_b9a665 / pietra_a8a290: 0.135 m2 (es. a [-1.6, 3.09, 0.0])
  - pietra_85807a / pietra_aaa492: 0.088 m2 (es. a [-1.93, 0.15, 0.0])
  - legno_d9d0b8 / pietra_b8b2a0: 0.0366 m2 (es. a [1.15, 0.97, 0.02])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383205b.obj` 0.433 m2
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [8.93, 3.04, -6.01])
  - legno_d9d0b8 / vetro_2a3238: 0.1485 m2 (es. a [-11.41, 4.43, 2.81])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [9.48, 3.12, -6.04])
  - legno_3d2a20 / pietra_a8a290: 0.03 m2 (es. a [9.69, 3.08, -6.01])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602164.obj` 0.426 m2
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [-0.39, 3.04, -5.96])
  - legno_d9d0b8 / vetro_2a3238: 0.1479 m2 (es. a [5.46, 4.43, 2.8])
  - legno_d9d0b8 / pietra_a8a290: 0.0505 m2 (es. a [0.16, 3.12, -6.0])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [0.38, 3.08, -5.97])
- `design/modelli-3d/obj_v5/nuova/casa_schiera_2.obj` 0.423 m2
  - pietra_85807a / pietra_9a9484: 0.1488 m2 (es. a [1.54, 0.04, 0.0])
  - intonaco_a99060 / pietra_a8a290: 0.135 m2 (es. a [-1.6, 3.09, 0.0])
  - pietra_85807a / pietra_aaa492: 0.088 m2 (es. a [1.93, 0.17, 0.0])
  - legno_d9d0b8 / pietra_b8b2a0: 0.0366 m2 (es. a [-1.58, 0.97, 0.02])
- `design/modelli-3d/obj_v5/nuova/casa_schiera_3.obj` 0.422 m2
  - pietra_85807a / pietra_9a9484: 0.1488 m2 (es. a [-1.96, 0.04, 0.0])
  - intonaco_b38a7e / pietra_a8a290: 0.135 m2 (es. a [0.7, 3.09, 0.0])
  - pietra_85807a / pietra_aaa492: 0.088 m2 (es. a [-1.93, 0.15, 0.0])
  - legno_d9d0b8 / pietra_b8b2a0: 0.0366 m2 (es. a [1.15, 0.97, 0.02])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242519.obj` 0.386 m2
  - intonaco_b88d82 / pietra_a8a290: 0.184 m2 (es. a [0.38, 3.04, 6.45])
  - legno_d9d0b8 / vetro_2a3238: 0.1022 m2 (es. a [5.56, 4.43, -3.04])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [-0.17, 3.12, 6.48])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [-0.38, 3.08, 6.46])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669c.obj` 0.363 m2
  - legno_d9d0b8 / vetro_2a3238: 0.3362 m2 (es. a [2.63, 4.43, 4.11])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0128 m2 (es. a [8.33, 1.74, -5.94])
  - intonaco_d6bd74 / tegole_763825: 0.0055 m2 (es. a [-5.47, 7.77, 6.09])
  - legno_4c3428 / metallo_c9a227: 0.0028 m2 (es. a [6.99, 1.08, -5.96])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825667.obj` 0.360 m2
  - legno_d9d0b8 / vetro_2a3238: 0.3386 m2 (es. a [16.1, 4.43, -5.48])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0128 m2 (es. a [9.33, 1.74, 8.49])
  - intonaco_c99a8e / tegole_87442e: 0.0048 m2 (es. a [12.35, 8.27, 8.54])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [10.67, 1.08, 8.46])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241433.obj` 0.357 m2
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [-1.72, 3.04, -7.17])
  - legno_d9d0b8 / vetro_2a3238: 0.056 m2 (es. a [-7.51, 4.43, -4.17])
  - legno_d9d0b8 / pietra_a8a290: 0.0505 m2 (es. a [-1.17, 3.12, -7.19])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [-0.95, 3.08, -7.16])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729692.obj` 0.355 m2
  - intonaco_9c998e / pietra_a8a290: 0.1829 m2 (es. a [-0.38, 3.04, -5.48])
  - legno_d9d0b8 / vetro_2a3238: 0.0778 m2 (es. a [-0.01, 3.8, -5.44])
  - legno_d9d0b8 / pietra_a8a290: 0.0498 m2 (es. a [0.17, 3.12, -5.45])
  - legno_2f5b3a / pietra_a8a290: 0.0298 m2 (es. a [0.38, 3.08, -5.4])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729687.obj` 0.353 m2
  - metallo_8a8d8f / pietra_868179: 0.138 m2 (es. a [1.87, 0.72, -2.24])
  - intonaco_c6c1b2 / pietra_b8b2a0: 0.12 m2 (es. a [4.4, 2.34, -2.23])
  - legno_d9d0b8 / vetro_2a3238: 0.0953 m2 (es. a [-4.66, 1.43, -2.18])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716802.obj` 0.353 m2
  - metallo_8a8d8f / pietra_928c86: 0.1379 m2 (es. a [1.33, 0.72, -3.59])
  - intonaco_9a5244 / pietra_b8b2a0: 0.12 m2 (es. a [1.97, 2.34, -3.59])
  - legno_d9d0b8 / vetro_2a3238: 0.0953 m2 (es. a [1.78, 1.87, -3.54])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383207.obj` 0.353 m2
  - metallo_8a8d8f / pietra_9b9386: 0.138 m2 (es. a [1.47, 0.72, -2.5])
  - intonaco_9a5244 / pietra_b8b2a0: 0.12 m2 (es. a [2.21, 2.34, -2.48])
  - legno_d9d0b8 / vetro_2a3238: 0.0948 m2 (es. a [2.0, 1.43, -2.44])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648342a.obj` 0.353 m2
  - intonaco_c4ad6a / pietra_a8a290: 0.184 m2 (es. a [9.61, 3.04, -3.87])
  - legno_d9d0b8 / vetro_2a3238: 0.075 m2 (es. a [10.0, 4.49, -3.87])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [10.16, 3.12, -3.89])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [10.37, 3.08, -3.87])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825665a.obj` 0.334 m2
  - intonaco_bca063 / pietra_a8a290: 0.1836 m2 (es. a [-0.99, 3.04, 4.82])
  - legno_d9d0b8 / pietra_a8a290: 0.0501 m2 (es. a [-1.54, 3.12, 4.81])
  - liscio_2a2a30 / liscio_e6e1d2: 0.034 m2 (es. a [-2.29, 1.62, 4.76])
  - legno_2f5b3a / pietra_a8a290: 0.0299 m2 (es. a [-1.75, 3.08, 4.77])
- `design/modelli-3d/obj_v5/nuova/edifici/b1088806819.obj` 0.307 m2
  - metallo_8a8d8f / pietra_868179: 0.138 m2 (es. a [1.25, 0.72, -3.23])
  - intonaco_c18977 / pietra_b8b2a0: 0.12 m2 (es. a [1.87, 2.34, -3.21])
  - legno_d9d0b8 / vetro_2a3238: 0.0491 m2 (es. a [-3.74, 1.43, 0.01])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648346.obj` 0.306 m2
  - metallo_8a8d8f / pietra_868179: 0.138 m2 (es. a [2.08, 0.72, -1.72])
  - intonaco_c4ad6a / pietra_b8b2a0: 0.12 m2 (es. a [4.05, 2.34, -1.72])
  - legno_d9d0b8 / vetro_2a3238: 0.0485 m2 (es. a [-3.76, 1.43, -1.62])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383210a.obj` 0.306 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2871 m2 (es. a [-13.47, 4.43, 4.26])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0124 m2 (es. a [9.54, 1.66, -6.79])
  - legno_5c3f2f / metallo_c9a227: 0.0028 m2 (es. a [8.32, 1.08, -6.81])
  - intonaco_cdae6c / tegole_7c4936: 0.0027 m2 (es. a [-13.67, 8.43, 0.06])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241429.obj` 0.301 m2
  - intonaco_9c998e / pietra_a8a290: 0.184 m2 (es. a [-3.99, 3.04, 7.12])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [-4.54, 3.12, 7.15])
  - legno_4a3326 / pietra_a8a290: 0.03 m2 (es. a [-4.76, 3.08, 7.12])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0224 m2 (es. a [3.61, 1.66, -0.44])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716811a.obj` 0.298 m2
  - intonaco_bca063 / pietra_a8a290: 0.1839 m2 (es. a [12.13, 3.04, -6.84])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [12.67, 3.12, -6.88])
  - legno_4a3326 / pietra_a8a290: 0.03 m2 (es. a [12.89, 3.08, -6.86])
  - legno_d9d0b8 / vetro_2a3238: 0.0133 m2 (es. a [12.5, 3.12, -6.86])
- `design/modelli-3d/obj_v5/nuova/tettoia_tegole.obj` 0.296 m2
  - legno_5a3d2b / legno_7a5230: 0.16 m2 (es. a [-3.13, 0.1, -2.17])
  - intonaco_d6957b / legno_7a5230: 0.065 m2 (es. a [3.1, 0.7, -2.08])
  - intonaco_d6957b / legno_5a3d2b: 0.058 m2 (es. a [2.95, 0.1, -2.15])
  - legno_4a3326 / tegole_b5573a: 0.0116 m2 (es. a [-3.7, 2.61, -2.88])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648343a.obj` 0.289 m2
  - intonaco_bca063 / pietra_a8a290: 0.184 m2 (es. a [12.87, 3.04, -4.22])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [13.42, 3.12, -4.25])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [13.63, 3.08, -4.22])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0132 m2 (es. a [10.82, 1.66, -4.25])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602176.obj` 0.287 m2
  - intonaco_c4ad6a / pietra_a8a290: 0.184 m2 (es. a [1.21, 3.04, -5.67])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [1.76, 3.12, -5.7])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [1.97, 3.08, -5.67])
  - liscio_2a2a30 / liscio_e6e1d2: 0.012 m2 (es. a [4.36, 1.74, -5.7])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648345.obj` 0.287 m2
  - intonaco_c6c1b2 / pietra_a8a290: 0.1839 m2 (es. a [-0.44, 3.04, -5.98])
  - legno_d9d0b8 / pietra_a8a290: 0.05 m2 (es. a [0.11, 3.12, -6.02])
  - legno_2f5b3a / pietra_a8a290: 0.03 m2 (es. a [0.32, 3.08, -6.0])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0144 m2 (es. a [-1.28, 1.68, -5.99])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242521.obj` 0.265 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2513 m2 (es. a [-10.14, 4.43, 6.62])
  - liscio_2a2a30 / liscio_e6e1d2: 0.01 m2 (es. a [-6.26, 1.66, 9.25])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [-5.04, 1.08, 9.27])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177a.obj` 0.260 m2
  - legno_d9d0b8 / vetro_2a3238: 0.2386 m2 (es. a [-10.48, 4.43, 6.74])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0124 m2 (es. a [10.04, 1.62, -6.76])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [8.7, 1.08, -6.79])
  - intonaco_d8d2c2 / tegole_87442e: 0.0027 m2 (es. a [14.26, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648347.obj` 0.259 m2
  - metallo_8a8d8f / pietra_928c86: 0.138 m2 (es. a [2.1, 0.72, -1.72])
  - intonaco_c18977 / pietra_b8b2a0: 0.12 m2 (es. a [4.59, 2.34, -1.75])
  - legno_d9d0b8 / vetro_2a3238: 0.0012 m2 (es. a [-4.33, 1.0, -1.55])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383209.obj` 0.258 m2
  - metallo_8a8d8f / pietra_868179: 0.1378 m2 (es. a [1.19, 0.72, -2.03])
  - intonaco_c4ad6a / pietra_b8b2a0: 0.119 m2 (es. a [1.79, 2.34, -1.98])
  - legno_d9d0b8 / vetro_2a3238: 0.0012 m2 (es. a [1.59, 1.0, -1.96])
- `design/modelli-3d/obj_v5/nuova/luoghi/prato_bordo.obj` 0.243 m2
  - pietra_837c70 / pietra_8d867a: 0.1394 m2 (es. a [-1.0, 0.18, -7.18])
  - pietra_8d867a / pietra_979084: 0.0681 m2 (es. a [-6.12, 0.18, -1.71])
  - pietra_837c70 / pietra_979084: 0.0336 m2 (es. a [-4.74, 0.18, -1.54])
  - erba_376624 / erba_3f6e2c: 0.0017 m2 (es. a [-4.13, 0.14, -5.7])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383208b.obj` 0.237 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1981 m2 (es. a [-10.73, 4.43, -2.92])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0216 m2 (es. a [-2.87, 1.74, 6.27])
  - intonaco_cdae6c / tegole_763825: 0.0056 m2 (es. a [6.07, 7.61, 4.18])
  - intonaco_aaa79b / tegole_93503b: 0.0056 m2 (es. a [-5.04, 7.94, 6.44])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602175a.obj` 0.232 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1941 m2 (es. a [-10.93, 4.87, -2.38])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0252 m2 (es. a [9.66, 1.74, -5.17])
  - metallo_c9a227 / metallo_c9b36a: 0.0072 m2 (es. a [8.32, 1.08, -5.19])
  - intonaco_d29582 / tegole_7c4936: 0.0025 m2 (es. a [11.1, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669b.obj` 0.211 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1456 m2 (es. a [8.74, 4.43, -5.95])
  - legno_d9d0b8 / vetro_e8d2a0_e: 0.0474 m2 (es. a [11.8, 4.87, -5.95])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0096 m2 (es. a [9.83, 1.62, -5.98])
  - legno_704c35 / metallo_c9a227: 0.0028 m2 (es. a [8.57, 1.08, -6.0])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241430.obj` 0.200 m2
  - metallo_8a8d8f / pietra_868179: 0.138 m2 (es. a [-0.47, 0.72, 3.44])
  - intonaco_bca063 / pietra_b8b2a0: 0.06 m2 (es. a [0.21, 2.34, -3.42])
  - cemento_7a766e / metallo_2a201c: 0.0018 m2 (es. a [-1.26, 2.4, 3.41])
  - legno_d9d0b8 / vetro_2a3238: 0.0006 m2 (es. a [0.0, 1.0, -3.39])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729690.obj` 0.199 m2
  - metallo_8a8d8f / pietra_928c86: 0.138 m2 (es. a [2.69, 0.72, 0.6])
  - intonaco_9a5244 / pietra_b8b2a0: 0.06 m2 (es. a [-2.66, 2.34, -0.2])
  - legno_d9d0b8 / vetro_2a3238: 0.0006 m2 (es. a [-2.63, 1.0, 0.01])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716799.obj` 0.185 m2
  - metallo_8a8d8f / pietra_868179: 0.1378 m2 (es. a [1.01, 0.72, -4.14])
  - legno_d9d0b8 / vetro_2a3238: 0.0474 m2 (es. a [3.33, 1.87, 0.1])
- `design/modelli-3d/obj_v5/nuova/parco_giochi.obj` 0.176 m2
  - legno_7a5230 / terra_cdb27c: 0.1764 m2 (es. a [-2.53, 0.04, -0.75])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383210b.obj` 0.165 m2
  - legno_d9d0b8 / vetro_2a3238: 0.0994 m2 (es. a [8.17, 1.43, -6.74])
  - legno_d9d0b8 / vetro_e8d2a0_e: 0.0474 m2 (es. a [8.17, 4.43, -6.74])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0096 m2 (es. a [6.3, 1.66, -6.77])
  - legno_704c35 / metallo_c9a227: 0.0028 m2 (es. a [4.95, 1.08, -6.79])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801c.obj` 0.163 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1462 m2 (es. a [-11.5, 4.87, -2.96])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0112 m2 (es. a [9.5, 1.74, -6.33])
  - legno_3a5c48 / metallo_c9a227: 0.0028 m2 (es. a [8.27, 1.08, -6.35])
  - intonaco_d29582 / tegole_7c4936: 0.0027 m2 (es. a [-11.7, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242525.obj` 0.160 m2
  - legno_d9d0b8 / vetro_2a3238: 0.104 m2 (es. a [-8.01, 4.87, 2.63])
  - legno_2f5b3a / liscio_e6e1d2: 0.0432 m2 (es. a [5.11, 1.72, -5.86])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0096 m2 (es. a [5.1, 1.62, -5.89])
  - legno_5c3f2f / metallo_c9a227: 0.0028 m2 (es. a [3.75, 1.08, -5.91])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729689.obj` 0.138 m2
  - metallo_8a8d8f / pietra_9b9386: 0.138 m2 (es. a [0.9, 0.72, -2.25])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729686.obj` 0.125 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1034 m2 (es. a [-1.79, 4.43, -3.91])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0144 m2 (es. a [6.76, 1.74, -4.11])
  - legno_4a3326 / legno_5a3d2b: 0.004 m2 (es. a [4.94, 2.31, -4.04])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [5.42, 1.08, -4.1])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716809.obj` 0.123 m2
  - legno_4a3326 / liscio_e6e1d2: 0.085 m2 (es. a [-9.91, 1.64, 2.62])
  - legno_d9d0b8 / vetro_2a3238: 0.0149 m2 (es. a [9.89, 4.0, -4.1])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0116 m2 (es. a [-9.94, 1.66, 2.52])
  - intonaco_cdae6c / tegole_93503b: 0.0055 m2 (es. a [-10.01, 8.43, -0.04])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801a.obj` 0.118 m2
  - legno_d9d0b8 / vetro_2a3238: 0.0976 m2 (es. a [-15.33, 4.43, 3.13])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0119 m2 (es. a [10.76, 1.68, -5.34])
  - legno_3a5c48 / metallo_c9a227: 0.0028 m2 (es. a [9.55, 1.08, -5.42])
  - intonaco_d6bd74 / tegole_93503b: 0.0027 m2 (es. a [15.53, 8.43, 0.35])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242526.obj` 0.114 m2
  - legno_2f5b3a / liscio_e6e1d2: 0.0946 m2 (es. a [-3.17, 1.64, 2.61])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0104 m2 (es. a [-3.2, 1.74, 2.51])
  - legno_d9d0b8 / vetro_2a3238: 0.004 m2 (es. a [-0.0, 1.0, -6.76])
  - legno_5c3f2f / metallo_c9a227: 0.0028 m2 (es. a [-3.22, 1.08, 3.85])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242528.obj` 0.113 m2
  - legno_d9d0b8 / vetro_2a3238: 0.1046 m2 (es. a [-9.88, 4.43, -2.84])
  - liscio_2a2a30 / liscio_e6e1d2: 0.006 m2 (es. a [-3.98, 1.68, -6.11])
  - legno_3a5c48 / metallo_c9a227: 0.0028 m2 (es. a [-5.31, 1.08, -6.14])
- `design/modelli-3d/obj_v5/nuova/edifici/b1088806818.obj` 0.070 m2
  - legno_d9d0b8 / vetro_2a3238: 0.0485 m2 (es. a [1.86, 1.43, -4.34])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0128 m2 (es. a [-0.89, 1.74, -4.37])
  - intonaco_d6bd74 / tegole_93503b: 0.0056 m2 (es. a [-0.03, 4.4, 4.54])
  - legno_5c3f2f / metallo_c9a227: 0.0028 m2 (es. a [-2.11, 1.08, -4.39])
- `design/modelli-3d/obj_v5/nuova/edifici/b1096729685.obj` 0.065 m2
  - legno_d9d0b8 / vetro_2a3238: 0.0497 m2 (es. a [2.53, 1.87, 4.35])
  - liscio_2a2a30 / liscio_e6e1d2: 0.0128 m2 (es. a [-1.59, 1.74, -4.1])
  - legno_3a5c48 / metallo_c9a227: 0.0028 m2 (es. a [-2.93, 1.08, -4.07])
- `design/modelli-3d/obj_v5/nuova/edifici/b615514535.obj` 0.040 m2
  - liscio_2a2a30 / liscio_e6e1d2: 0.0196 m2 (es. a [7.38, 1.68, 0.01])
  - legno_d9d0b8 / vetro_2a3238: 0.0092 m2 (es. a [-8.55, 1.0, 4.37])
  - intonaco_d6bd74 / tegole_7c4936: 0.0043 m2 (es. a [-6.44, 10.74, 7.55])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [-0.88, 1.08, -7.39])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669a.obj` 0.031 m2
  - liscio_2a2a30 / liscio_e6e1d2: 0.0128 m2 (es. a [8.71, 1.74, -6.02])
  - intonaco_d8d2c2 / tegole_93503b: 0.007 m2 (es. a [-11.32, 8.43, -0.05])
  - legno_d9d0b8 / vetro_2a3238: 0.004 m2 (es. a [-11.17, 4.0, 2.94])
  - metallo_c9a227 / metallo_c9b36a: 0.0036 m2 (es. a [7.37, 1.08, -6.04])
- `design/modelli-3d/obj_v5/nuova/muretto_ringhiera.obj` 0.026 m2
  - pietra_8a857a / pietra_9a9488: 0.0199 m2 (es. a [-0.74, 0.15, -0.2])
  - pietra_8d8576 / pietra_9a9488: 0.0055 m2 (es. a [-1.0, 0.46, -0.07])
  - pietra_7f7a70 / pietra_8a857a: 0.0005 m2 (es. a [0.22, 0.32, -0.21])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242524.obj` 0.024 m2
  - liscio_2a2a30 / liscio_e6e1d2: 0.0124 m2 (es. a [4.57, 1.74, -6.41])
  - legno_d9d0b8 / vetro_2a3238: 0.0086 m2 (es. a [6.88, 1.0, -0.22])
  - legno_5c3f2f / metallo_c9a227: 0.0028 m2 (es. a [3.22, 1.08, -6.43])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663c.obj` 0.022 m2
  - intonaco_aaa79b / tegole_763825: 0.0066 m2 (es. a [-4.79, 7.71, -8.79])
  - intonaco_d29582 / tegole_763825: 0.0054 m2 (es. a [1.38, 7.03, 4.01])
  - intonaco_d8d2c2 / tegole_763825: 0.0053 m2 (es. a [8.43, 7.77, -4.07])
  - intonaco_a85a4a / tegole_763825: 0.0046 m2 (es. a [-4.79, 7.71, 4.23])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663c_l1.obj` 0.022 m2
  - intonaco_aaa79b / tegole_763825: 0.0066 m2 (es. a [-4.79, 7.71, -8.79])
  - intonaco_d29582 / tegole_763825: 0.0054 m2 (es. a [1.38, 7.03, 4.01])
  - intonaco_d8d2c2 / tegole_763825: 0.0053 m2 (es. a [8.43, 7.77, -4.07])
  - intonaco_a85a4a / tegole_763825: 0.0046 m2 (es. a [-4.79, 7.71, 4.23])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663b.obj` 0.021 m2
  - intonaco_d6bd74 / tegole_763825: 0.0065 m2 (es. a [6.26, 7.11, 6.0])
  - intonaco_d29582 / tegole_763825: 0.0048 m2 (es. a [-9.56, 7.77, 1.16])
  - intonaco_d29582 / tegole_93503b: 0.0025 m2 (es. a [-5.9, 7.09, -7.24])
  - intonaco_d8d2c2 / tegole_93503b: 0.0025 m2 (es. a [-5.9, 7.09, 0.82])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663b_l1.obj` 0.021 m2
  - intonaco_d6bd74 / tegole_763825: 0.0065 m2 (es. a [6.26, 7.11, 6.0])
  - intonaco_d29582 / tegole_763825: 0.0041 m2 (es. a [-5.9, 7.09, -7.24])
  - intonaco_d29582 / tegole_7c4936: 0.0032 m2 (es. a [-9.56, 7.77, 1.16])
  - intonaco_d8d2c2 / tegole_763825: 0.0025 m2 (es. a [-5.9, 7.09, 0.82])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663a.obj` 0.021 m2
  - intonaco_cdae6c / tegole_763825: 0.0049 m2 (es. a [-4.79, 7.1, 4.29])
  - intonaco_d29582 / tegole_7c4936: 0.0029 m2 (es. a [14.15, 7.11, 4.55])
  - tegole_7c4936 / tegole_9c5c44: 0.0029 m2 (es. a [6.15, 7.11, 4.55])
  - intonaco_c99a8e / tegole_763825: 0.0025 m2 (es. a [2.46, 7.85, 9.5])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825663a_l1.obj` 0.021 m2
  - intonaco_cdae6c / tegole_763825: 0.0049 m2 (es. a [-4.79, 7.1, 4.29])
  - intonaco_d29582 / tegole_7c4936: 0.0029 m2 (es. a [14.15, 7.11, 4.55])
  - tegole_7c4936 / tegole_9c5c44: 0.0029 m2 (es. a [6.15, 7.11, 4.55])
  - intonaco_c99a8e / tegole_763825: 0.0025 m2 (es. a [2.46, 7.85, 9.5])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648342b.obj` 0.017 m2
  - intonaco_c99a8e / tegole_87442e: 0.0027 m2 (es. a [13.54, 7.54, 0.37])
  - intonaco_d29582 / tegole_7c4936: 0.0027 m2 (es. a [-13.54, 7.59, -0.19])
  - tegole_87442e / tegole_a9553a: 0.0027 m2 (es. a [4.02, 7.54, 0.37])
  - tegole_7c4936 / tegole_9c5c44: 0.0027 m2 (es. a [-3.73, 7.59, -0.19])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648342b_l1.obj` 0.015 m2
  - tegole_87442e / tegole_a9553a: 0.0053 m2 (es. a [-3.73, 7.59, -0.19])
  - intonaco_d29582 / tegole_87442e: 0.005 m2 (es. a [-13.54, 7.59, -0.19])
  - intonaco_c99a8e / tegole_87442e: 0.0027 m2 (es. a [13.54, 7.54, 0.37])
  - intonaco_d8d2c2 / tegole_87442e: 0.0023 m2 (es. a [0.11, 8.2, 7.08])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825665a_l1.obj` 0.014 m2
  - intonaco_c99a8e / tegole_763825: 0.0068 m2 (es. a [-11.56, 7.45, 8.06])
  - intonaco_cdae6c / tegole_763825: 0.0027 m2 (es. a [14.13, 8.43, -1.21])
  - tegole_763825 / tegole_94472f: 0.0027 m2 (es. a [-3.79, 8.43, -1.21])
  - intonaco_d6bd74 / tegole_763825: 0.002 m2 (es. a [-6.4, 8.18, -8.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825665b_l1.obj` 0.011 m2
  - intonaco_d6bd74 / tegole_763825: 0.0031 m2 (es. a [6.86, 8.0, -5.13])
  - intonaco_d29582 / tegole_763825: 0.0026 m2 (es. a [-2.93, 8.43, 10.62])
  - intonaco_aaa79b / tegole_763825: 0.0026 m2 (es. a [-2.93, 8.43, -10.38])
  - intonaco_c99a8e / tegole_763825: 0.0017 m2 (es. a [6.86, 8.0, 9.6])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383208b_l1.obj` 0.011 m2
  - intonaco_cdae6c / tegole_763825: 0.0056 m2 (es. a [6.07, 7.61, 4.18])
  - intonaco_aaa79b / tegole_93503b: 0.0056 m2 (es. a [-5.04, 7.94, 6.44])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669c_l1.obj` 0.011 m2
  - intonaco_d6bd74 / tegole_93503b: 0.0055 m2 (es. a [-5.47, 7.77, 6.09])
  - intonaco_c99a8e / tegole_93503b: 0.0028 m2 (es. a [10.49, 7.59, -0.79])
  - tegole_93503b / tegole_b8654a: 0.0028 m2 (es. a [-0.2, 7.59, -0.79])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825667_l1.obj` 0.010 m2
  - intonaco_c99a8e / tegole_87442e: 0.0048 m2 (es. a [12.35, 8.27, 8.54])
  - intonaco_d8d2c2 / tegole_763825: 0.0027 m2 (es. a [-15.98, 8.43, -2.06])
  - tegole_763825 / tegole_94472f: 0.0027 m2 (es. a [8.07, 8.43, -2.06])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669a_l1.obj` 0.010 m2
  - intonaco_d8d2c2 / tegole_93503b: 0.007 m2 (es. a [-11.32, 8.43, -0.05])
  - intonaco_aaa79b / tegole_93503b: 0.0026 m2 (es. a [13.92, 8.43, -0.05])
- `design/modelli-3d/obj_v5/nuova/muretto_secco_basso.obj` 0.009 m2
  - pietra_9d9889 / pietra_a49f92: 0.0089 m2 (es. a [-1.0, 0.56, -0.07])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242527_l1.obj` 0.006 m2
  - intonaco_aaa79b / tegole_7c4936: 0.0029 m2 (es. a [8.99, 7.69, -0.06])
  - tegole_7c4936 / tegole_9c5c44: 0.0029 m2 (es. a [-3.39, 7.69, -0.06])
- `design/modelli-3d/obj_v5/nuova/edifici/b1088806818_l1.obj` 0.006 m2
  - intonaco_d6bd74 / tegole_93503b: 0.0056 m2 (es. a [-0.03, 4.4, 4.54])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716809_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_93503b: 0.0055 m2 (es. a [-10.01, 8.43, -0.04])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801a_l1.obj` 0.005 m2
  - intonaco_d6bd74 / tegole_93503b: 0.0027 m2 (es. a [15.53, 8.43, 0.35])
  - tegole_93503b / tegole_b8654a: 0.0027 m2 (es. a [-14.54, 8.43, 0.35])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801b_l1.obj` 0.005 m2
  - intonaco_a85a4a / tegole_93503b: 0.0027 m2 (es. a [-15.53, 8.43, 0.1])
  - intonaco_c99a8e / tegole_93503b: 0.0027 m2 (es. a [15.53, 8.43, 0.1])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716811a_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_7c4936: 0.0027 m2 (es. a [15.06, 11.43, 0.03])
  - intonaco_d29582 / tegole_7c4936: 0.0027 m2 (es. a [-15.36, 11.43, 0.52])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383208a_l1.obj` 0.005 m2
  - intonaco_d6bd74 / tegole_93503b: 0.0027 m2 (es. a [-14.28, 8.43, -0.05])
  - intonaco_cdae6c / tegole_93503b: 0.0027 m2 (es. a [14.51, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383210b_l1.obj` 0.005 m2
  - intonaco_d6bd74 / tegole_7c4936: 0.0027 m2 (es. a [10.29, 8.43, 0.01])
  - intonaco_a85a4a / tegole_7c4936: 0.0027 m2 (es. a [-10.3, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242519_l1.obj` 0.005 m2
  - intonaco_c99a8e / tegole_7c4936: 0.0054 m2 (es. a [-0.03, 8.11, 6.65])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177a_l1.obj` 0.005 m2
  - intonaco_d8d2c2 / tegole_87442e: 0.0027 m2 (es. a [14.26, 8.43, -0.03])
  - intonaco_d6bd74 / tegole_87442e: 0.0027 m2 (es. a [-14.29, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177b_l1.obj` 0.005 m2
  - intonaco_d29582 / tegole_763825: 0.0027 m2 (es. a [-10.77, 8.43, 0.03])
  - intonaco_cdae6c / tegole_763825: 0.0027 m2 (es. a [10.77, 8.43, 0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602177c_l1.obj` 0.005 m2
  - intonaco_d6bd74 / tegole_87442e: 0.0027 m2 (es. a [-10.73, 8.43, 0.03])
  - intonaco_c99a8e / tegole_87442e: 0.0027 m2 (es. a [10.77, 8.43, 0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716810a_l1.obj` 0.005 m2
  - intonaco_c99a8e / tegole_93503b: 0.0027 m2 (es. a [-11.31, 8.43, -0.04])
  - intonaco_cdae6c / tegole_93503b: 0.0026 m2 (es. a [11.3, 8.43, 0.54])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716811b_l1.obj` 0.005 m2
  - intonaco_a85a4a / tegole_7c4936: 0.0027 m2 (es. a [15.36, 11.43, -0.04])
  - intonaco_c99a8e / tegole_7c4936: 0.0026 m2 (es. a [-15.31, 11.43, 0.46])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825669b_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_93503b: 0.0026 m2 (es. a [-13.92, 8.43, 0.03])
  - intonaco_c99a8e / tegole_93503b: 0.0026 m2 (es. a [13.92, 8.43, -0.01])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383205b_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_763825: 0.0026 m2 (es. a [11.48, 11.43, -0.11])
  - intonaco_d8d2c2 / tegole_763825: 0.0026 m2 (es. a [-11.61, 11.43, 0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602175b_l1.obj` 0.005 m2
  - intonaco_aaa79b / tegole_7c4936: 0.0026 m2 (es. a [-7.45, 8.3, -0.03])
  - intonaco_c99a8e / tegole_7c4936: 0.0026 m2 (es. a [7.48, 8.3, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b947602175a_l1.obj` 0.005 m2
  - intonaco_d29582 / tegole_7c4936: 0.0025 m2 (es. a [11.1, 8.43, -0.03])
  - intonaco_d8d2c2 / tegole_7c4936: 0.0025 m2 (es. a [-11.12, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648343a_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_87442e: 0.0024 m2 (es. a [15.51, 8.43, -0.03])
  - intonaco_d8d2c2 / tegole_87442e: 0.0024 m2 (es. a [-15.59, 8.43, -0.21])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825664.obj` 0.005 m2
  - intonaco_cdae6c / tegole_87442e: 0.0047 m2 (es. a [9.91, 8.43, 14.57])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825664_l1.obj` 0.005 m2
  - intonaco_cdae6c / tegole_87442e: 0.0047 m2 (es. a [9.91, 8.43, 14.57])
- `design/modelli-3d/obj_v5/nuova/edifici/b615241433_l1.obj` 0.004 m2
  - intonaco_c99a8e / tegole_7c4936: 0.0045 m2 (es. a [4.73, 8.43, 9.23])
- `design/modelli-3d/obj_v5/nuova/edifici/b615514535_l1.obj` 0.004 m2
  - intonaco_d6bd74 / tegole_7c4936: 0.0043 m2 (es. a [-6.44, 10.74, 7.55])
- `design/modelli-3d/obj_v5/nuova/edifici/b1082825666.obj` 0.004 m2
  - intonaco_aaa79b / metallo_6a6e72: 0.0025 m2 (es. a [6.56, 9.07, -9.34])
  - intonaco_9c998e / metallo_6a6e72: 0.0014 m2 (es. a [6.56, 9.06, -9.38])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716801c_l1.obj` 0.003 m2
  - intonaco_d29582 / tegole_7c4936: 0.0027 m2 (es. a [-11.7, 8.43, -0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b1084716810b_l1.obj` 0.003 m2
  - intonaco_d8d2c2 / tegole_93503b: 0.0027 m2 (es. a [11.31, 8.43, 0.54])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383210a_l1.obj` 0.003 m2
  - intonaco_cdae6c / tegole_7c4936: 0.0027 m2 (es. a [-13.67, 8.43, 0.06])
- `design/modelli-3d/obj_v5/nuova/edifici/b1085383205a_l1.obj` 0.003 m2
  - intonaco_d6bd74 / tegole_763825: 0.0026 m2 (es. a [0.11, 11.43, 11.61])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648342c_l1.obj` 0.002 m2
  - intonaco_c99a8e / tegole_87442e: 0.0023 m2 (es. a [13.49, 8.43, 0.03])
- `design/modelli-3d/obj_v5/nuova/edifici/b615242526_l1.obj` 0.002 m2
  - intonaco_a85a4a / tegole_87442e: 0.0022 m2 (es. a [-0.25, 5.18, 7.22])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648344.obj` 0.002 m2
  - cemento_8d8a82 / metallo_6a3f2a: 0.0017 m2 (es. a [10.14, 6.2, 6.25])
- `design/modelli-3d/obj_v5/nuova/edifici/b962648344_l1.obj` 0.002 m2
  - cemento_8d8a82 / metallo_6a3f2a: 0.0017 m2 (es. a [10.14, 6.2, 6.25])
- `design/modelli-3d/obj_v5/nuova/lampione_verde.obj` 0.001 m2
  - metallo_17383a / metallo_1f4f4c: 0.0011 m2 (es. a [0.0, 7.34, -0.5])

## Tabella

| modello | vert | tri | tri prima | z-fight m2 | girati | bbox min..max |
|---|---|---|---|---|---|---|
| auto_panda.obj | 530->536 | 904 | 904 | 0.8551->0.8551 | 0 | [-0.87, -0.023, -1.78]..[0.85, 1.56, 1.78] |
| auto_uno.obj | 530->536 | 904 | 904 | 0.8254->0.8254 | 0 | [-0.86, -0.023, -1.9]..[0.84, 1.46, 1.9] |
| cartello_precedenza.obj | 69->70 | 112 | 112 | 0->0 | 0 | [-0.46, 0.0, -0.075]..[0.46, 2.83, 0.05] |
| casa_schiera_0.obj | 3053->3132 | 5038 | 5044 | 0.439->0.439 | 0 | [-3.02, -0.043, -1.09]..[3.02, 8.14, 9.34] |
| casa_schiera_1.obj | 2897->2958 | 4722 | 4728 | 0.4383->0.4383 | 0 | [-3.02, -0.043, -1.09]..[3.02, 8.14, 9.34] |
| casa_schiera_2.obj | 3125->3198 | 5112 | 5116 | 0.4228->0.4228 | 0 | [-3.02, -0.043, -1.09]..[3.02, 8.14, 9.34] |
| casa_schiera_3.obj | 2679->2752 | 4362 | 4372 | 0.4223->0.4223 | 0 | [-3.02, -0.043, -1.09]..[3.02, 8.14, 9.34] |
| casa_schiera_4.obj | 2799->2878 | 4670 | 4684 | 5.4233->5.2347 | 0 | [-3.02, -0.043, -1.12]..[3.02, 8.6, 9.34] |
| casa_schiera_5.obj | 2793->2881 | 4650 | 4660 | 4.8026->4.6794 | 0 | [-3.02, -0.043, -1.12]..[3.02, 8.6, 9.34] |
| cassonetto_grigio.obj | 144->144 | 236 | 236 | 1.16->1.16 | 0 | [-0.7, 0.0, -0.62]..[0.7, 1.2, 0.84] |
| cassonetto_verde.obj | 144->144 | 236 | 236 | 1.16->1.16 | 0 | [-0.7, 0.0, -0.62]..[0.7, 1.2, 0.84] |
| cedro_0.obj | 1041->1042 | 1796 | 1796 | 0->0 | 0 | [-3.763, -0.011, -3.748]..[3.811, 19.001, 3.85] |
| cedro_1.obj | 1130->1131 | 1948 | 1948 | 0->0 | 0 | [-3.825, -0.03, -3.937]..[2.95, 21.002, 3.475] |
| cordolo_marciapiede.obj | 24->24 | 36 | 36 | 0->0 | 0 | [-1.0, -0.2, 0.0]..[1.0, 0.16, 1.5] |
| cordolo_marciapiede_largo.obj | 24->24 | 36 | 36 | 0->0 | 0 | [-1.0, -0.2, 0.0]..[1.0, 0.16, 2.3] |
| edifici/b1082825663a.obj | 3052->3229 | 5078 | 5078 | 0.0205->0.0205 | 0 | [-14.359, -1.0, -9.884]..[14.147, 10.528, 9.89] |
| edifici/b1082825663a_l1.obj | 548->629 | 660 | 660 | 0.0205->0.0205 | 0 | [-14.327, -1.0, -9.868]..[14.147, 8.058, 9.87] |
| edifici/b1082825663b.obj | 3150->3372 | 5208 | 5208 | 0.0211->0.0211 | 0 | [-10.872, -1.0, -12.267]..[10.872, 10.493, 12.205] |
| edifici/b1082825663b_l1.obj | 486->588 | 648 | 648 | 0.0211->0.0211 | 0 | [-10.84, -1.0, -12.267]..[10.84, 8.023, 12.205] |
| edifici/b1082825663c.obj | 2774->2984 | 4566 | 4566 | 0.0219->0.0219 | 0 | [-10.872, -1.0, -9.532]..[10.872, 10.378, 9.563] |
| edifici/b1082825663c_l1.obj | 422->512 | 548 | 548 | 0.0219->0.0219 | 0 | [-10.84, -1.0, -9.516]..[10.84, 7.908, 9.543] |
| edifici/b1082825664.obj | 3105->3161 | 5132 | 5132 | 0.0047->0.0047 | 0 | [-13.914, -1.0, -14.466]..[14.192, 11.03, 14.67] |
| edifici/b1082825664_l1.obj | 489->521 | 438 | 438 | 0.0047->0.0047 | 0 | [-13.876, -1.0, -14.466]..[14.159, 8.56, 14.637] |
| edifici/b1082825665a.obj | 3499->3680 | 5518 | 5518 | 0.3788->0.3335 | 0 | [-14.153, -1.0, -8.105]..[14.13, 11.03, 8.263] |
| edifici/b1082825665a_l1.obj | 377->432 | 488 | 488 | 0.0142->0.0142 | 0 | [-14.12, -1.0, -8.072]..[14.13, 8.56, 8.063] |
| edifici/b1082825665b.obj | 3485->3679 | 5620 | 5620 | 0.6234->0.456 | 0 | [-9.299, -1.0, -10.508]..[8.621, 11.03, 10.623] |
| edifici/b1082825665b_l1.obj | 389->456 | 492 | 492 | 0.0114->0.0114 | 0 | [-8.589, -1.0, -10.483]..[8.589, 8.56, 10.623] |
| edifici/b1082825666.obj | 2576->2620 | 4314 | 4314 | 0.0039->0.0039 | 0 | [-12.327, -1.0, -10.28]..[12.647, 11.19, 10.266] |
| edifici/b1082825666_l1.obj | 522->566 | 616 | 616 | 0->0 | 0 | [-12.295, -1.0, -10.266]..[12.615, 11.19, 10.266] |
| edifici/b1082825667.obj | 2701->2775 | 4236 | 4236 | 0.3604->0.3604 | 0 | [-16.251, -1.0, -8.934]..[16.602, 9.405, 8.849] |
| edifici/b1082825667_l1.obj | 294->333 | 354 | 354 | 0.0102->0.0102 | 0 | [-16.249, -1.0, -8.902]..[16.569, 8.56, 8.617] |
| edifici/b1082825668.obj | 3530->3542 | 5638 | 5638 | 0.4384->0.4384 | 0 | [-9.578, -1.0, -6.307]..[9.56, 11.19, 5.633] |
| edifici/b1082825668_l1.obj | 365->377 | 296 | 296 | 0->0 | 0 | [-9.546, -1.0, -5.597]..[9.528, 11.19, 5.6] |
| edifici/b1082825669a.obj | 1766->1888 | 2762 | 2762 | 0.3114->0.0306 | 0 | [-13.908, -1.0, -6.4]..[13.921, 9.63, 6.363] |
| edifici/b1082825669a_l1.obj | 266->316 | 338 | 338 | 0.0096->0.0096 | 0 | [-13.876, -1.0, -6.368]..[13.921, 8.56, 6.331] |
| edifici/b1082825669b.obj | 1623->1695 | 2532 | 2532 | 0.351->0.2106 | 0 | [-13.921, -1.0, -6.363]..[13.921, 11.03, 6.364] |
| edifici/b1082825669b_l1.obj | 212->242 | 258 | 258 | 0.0052->0.0052 | 0 | [-13.921, -1.0, -6.331]..[13.921, 8.56, 6.332] |
| edifici/b1082825669c.obj | 2369->2496 | 3780 | 3780 | 0.5975->0.3635 | 0 | [-10.703, -1.0, -6.323]..[10.491, 10.194, 6.095] |
| edifici/b1082825669c_l1.obj | 242->285 | 302 | 302 | 0.0111->0.0111 | 0 | [-10.671, -1.0, -6.29]..[10.491, 7.907, 6.095] |
| edifici/b1084716799.obj | 376->392 | 548 | 548 | 0.1852->0.1852 | 0 | [-3.501, -1.0, -4.371]..[3.501, 3.1, 4.371] |
| edifici/b1084716799_l1.obj | 96->112 | 182 | 182 | 0->0 | 0 | [-3.501, -1.0, -4.371]..[3.501, 3.1, 4.371] |
| edifici/b1084716801a.obj | 1545->1621 | 2351 | 2351 | 0.1645->0.1177 | 0 | [-15.48, -1.0, -6.686]..[15.53, 11.03, 7.038] |
| edifici/b1084716801a_l1.obj | 248->282 | 301 | 301 | 0.0054->0.0054 | 0 | [-15.39, -1.0, -6.686]..[15.53, 8.56, 7.006] |
| edifici/b1084716801b.obj | 2042->2121 | 3187 | 3187 | 0.5198->0.6134 | 0 | [-15.53, -1.0, -7.527]..[15.53, 11.03, 7.023] |
| edifici/b1084716801b_l1.obj | 282->319 | 319 | 319 | 0.0054->0.0054 | 0 | [-15.53, -1.0, -6.725]..[15.53, 8.56, 6.991] |
| edifici/b1084716801c.obj | 1584->1656 | 2446 | 2446 | 0.1629->0.1629 | 0 | [-11.698, -1.0, -6.71]..[11.72, 8.56, 6.711] |
| edifici/b1084716801c_l1.obj | 202->232 | 244 | 244 | 0.0027->0.0027 | 0 | [-11.698, -1.0, -6.678]..[11.72, 8.56, 6.679] |
| edifici/b1084716802.obj | 492->508 | 750 | 750 | 0.3532->0.3532 | 0 | [-4.029, -1.0, -3.709]..[3.969, 3.1, 3.66] |
| edifici/b1084716802_l1.obj | 104->120 | 186 | 186 | 0->0 | 0 | [-3.969, -1.0, -3.689]..[3.969, 3.1, 3.66] |
| edifici/b1084716809.obj | 3359->3423 | 5336 | 5336 | 0.3572->0.1231 | 0 | [-11.078, -1.0, -7.478]..[10.292, 11.03, 7.474] |
| edifici/b1084716809_l1.obj | 296->318 | 274 | 274 | 0.0055->0.0055 | 0 | [-10.3, -1.0, -7.446]..[10.292, 8.56, 7.442] |
| edifici/b1084716810a.obj | 2475->2547 | 3866 | 3866 | 0.6618->0.5412 | 0 | [-11.31, -1.0, -6.722]..[11.307, 9.56, 7.389] |
| edifici/b1084716810a_l1.obj | 286->316 | 312 | 312 | 0.0053->0.0053 | 0 | [-11.31, -1.0, -6.69]..[11.307, 8.56, 6.679] |
| edifici/b1084716810b.obj | 2553->2625 | 4026 | 4026 | 0.4944->0.4476 | 0 | [-11.32, -1.0, -7.289]..[11.31, 11.03, 7.955] |
| edifici/b1084716810b_l1.obj | 296->326 | 318 | 318 | 0.0027->0.0027 | 0 | [-11.317, -1.0, -7.256]..[11.31, 8.56, 7.245] |
| edifici/b1084716811a.obj | 2986->3054 | 4736 | 4736 | 0.579->0.2982 | 0 | [-15.359, -1.0, -7.786]..[15.374, 14.03, 7.328] |
| edifici/b1084716811a_l1.obj | 370->396 | 356 | 356 | 0.0054->0.0054 | 0 | [-15.359, -1.0, -7.302]..[15.374, 11.56, 7.296] |
| edifici/b1084716811b.obj | 1998->2074 | 3118 | 3118 | 0.5985->0.5049 | 0 | [-15.36, -1.0, -7.481]..[15.359, 11.56, 6.845] |
| edifici/b1084716811b_l1.obj | 270->304 | 292 | 292 | 0.0053->0.0053 | 0 | [-15.36, -1.0, -6.819]..[15.359, 11.56, 6.812] |
| edifici/b1085383205a.obj | 2776->2848 | 4370 | 4370 | 1.0856->1.0856 | 0 | [-6.572, -1.0, -12.121]..[7.247, 14.03, 11.61] |
| edifici/b1085383205a_l1.obj | 298->328 | 304 | 304 | 0.0026->0.0026 | 0 | [-6.54, -1.0, -11.627]..[6.537, 11.56, 11.61] |
| edifici/b1085383205b.obj | 1966->2034 | 3098 | 3098 | 0.4333->0.4333 | 0 | [-11.61, -1.0, -6.915]..[11.617, 11.56, 6.43] |
| edifici/b1085383205b_l1.obj | 256->282 | 270 | 270 | 0.0052->0.0052 | 0 | [-11.61, -1.0, -6.395]..[11.617, 11.56, 6.397] |
| edifici/b1085383206.obj | 767->784 | 1244 | 1244 | 0.4278->0.5214 | 0 | [-3.842, -1.0, -3.416]..[3.918, 4.38, 3.46] |
| edifici/b1085383206_l1.obj | 132->148 | 214 | 214 | 0->0 | 0 | [-3.842, -1.0, -3.37]..[3.842, 3.1, 3.41] |
| edifici/b1085383207.obj | 435->451 | 662 | 662 | 0.2592->0.3528 | 0 | [-4.462, -1.0, -2.586]..[4.462, 3.1, 2.496] |
| edifici/b1085383207_l1.obj | 96->112 | 182 | 182 | 0->0 | 0 | [-4.462, -1.0, -2.528]..[4.462, 3.1, 2.496] |
| edifici/b1085383208a.obj | 2214->2290 | 3402 | 3402 | 0.9654->0.798 | 0 | [-14.519, -1.0, -7.333]..[14.506, 11.03, 7.107] |
| edifici/b1085383208a_l1.obj | 268->302 | 302 | 302 | 0.0054->0.0054 | 0 | [-14.519, -1.0, -6.623]..[14.506, 8.56, 6.623] |
| edifici/b1085383208b.obj | 3183->3309 | 5118 | 5118 | 0.3775->0.2371 | 0 | [-11.141, -1.0, -7.341]..[11.141, 10.543, 6.648] |
| edifici/b1085383208b_l1.obj | 347->389 | 384 | 384 | 0.0112->0.0112 | 0 | [-11.109, -1.0, -6.451]..[11.109, 8.073, 6.443] |
| edifici/b1085383209.obj | 495->512 | 774 | 774 | 0.258->0.258 | 0 | [-3.682, -1.0, -2.289]..[3.682, 4.38, 2.271] |
| edifici/b1085383209_l1.obj | 96->112 | 182 | 182 | 0->0 | 0 | [-3.682, -1.0, -2.27]..[3.682, 3.1, 2.271] |
| edifici/b1085383210a.obj | 1723->1799 | 2698 | 2698 | 0.3056->0.3056 | 0 | [-13.67, -1.0, -7.183]..[13.693, 11.03, 7.182] |
| edifici/b1085383210a_l1.obj | 234->268 | 268 | 268 | 0.0027->0.0027 | 0 | [-13.67, -1.0, -7.15]..[13.693, 8.56, 7.15] |
| edifici/b1085383210b.obj | 1635->1707 | 2566 | 2566 | 0.2582->0.1646 | 0 | [-10.303, -1.0, -7.832]..[10.303, 9.56, 7.155] |
| edifici/b1085383210b_l1.obj | 208->238 | 242 | 242 | 0.0054->0.0054 | 0 | [-10.303, -1.0, -7.122]..[10.303, 8.56, 7.122] |
| edifici/b1088806818.obj | 992->1056 | 1548 | 1548 | 0.1633->0.0697 | 0 | [-4.547, -1.0, -5.434]..[4.547, 5.529, 4.545] |
| edifici/b1088806818_l1.obj | 92->114 | 158 | 158 | 0.0056->0.0056 | 0 | [-4.514, -1.0, -4.545]..[4.514, 4.529, 4.545] |
| edifici/b1088806819.obj | 544->560 | 852 | 852 | 0.2603->0.3071 | 0 | [-3.894, -1.0, -3.364]..[3.889, 3.1, 3.291] |
| edifici/b1088806819_l1.obj | 104->120 | 186 | 186 | 0->0 | 0 | [-3.804, -1.0, -3.291]..[3.804, 3.1, 3.291] |
| edifici/b1096729685.obj | 895->907 | 1372 | 1372 | 0.0653->0.0653 | 0 | [-6.271, -1.0, -5.162]..[6.269, 4.512, 4.759] |
| edifici/b1096729685_l1.obj | 97->109 | 148 | 148 | 0->0 | 0 | [-6.238, -1.0, -4.735]..[6.236, 4.512, 4.727] |
| edifici/b1096729686.obj | 1963->1985 | 3140 | 3140 | 0.1254->0.1254 | 0 | [-9.089, -1.0, -5.171]..[9.262, 7.572, 4.539] |
| edifici/b1096729686_l1.obj | 244->266 | 286 | 286 | 0->0 | 0 | [-9.089, -1.0, -4.381]..[9.23, 7.572, 4.507] |
| edifici/b1096729687.obj | 564->580 | 850 | 850 | 0.2597->0.3533 | 0 | [-6.595, -1.0, -2.334]..[6.595, 3.1, 2.244] |
| edifici/b1096729687_l1.obj | 120->136 | 194 | 194 | 0->0 | 0 | [-6.595, -1.0, -2.277]..[6.595, 3.1, 2.244] |
| edifici/b1096729688.obj | 564->580 | 912 | 912 | 0.4122->0.5058 | 0 | [-4.036, -1.0, -2.863]..[4.036, 3.1, 2.897] |
| edifici/b1096729688_l1.obj | 132->148 | 214 | 214 | 0->0 | 0 | [-4.036, -1.0, -2.836]..[4.036, 3.1, 2.847] |
| edifici/b1096729689.obj | 327->344 | 506 | 506 | 0.138->0.138 | 0 | [-2.767, -1.0, -2.33]..[2.767, 4.38, 2.314] |
| edifici/b1096729689_l1.obj | 96->112 | 182 | 182 | 0->0 | 0 | [-2.767, -1.0, -2.314]..[2.767, 3.1, 2.314] |
| edifici/b1096729690.obj | 439->456 | 712 | 712 | 0.1986->0.1986 | 0 | [-2.778, -1.0, -1.876]..[2.761, 4.38, 1.876] |
| edifici/b1096729690_l1.obj | 116->132 | 206 | 206 | 0->0 | 0 | [-2.742, -1.0, -1.876]..[2.742, 3.1, 1.876] |
| edifici/b1096729691.obj | 1344->1366 | 2043 | 2048 | 0.3282->0.4956 | 0 | [-9.93, -1.0, -4.404]..[10.102, 7.433, 3.863] |
| edifici/b1096729691_l1.obj | 169->191 | 240 | 240 | 0->0 | 0 | [-9.93, -1.0, -3.884]..[10.07, 7.433, 3.831] |
| edifici/b1096729692.obj | 1087->1099 | 1660 | 1660 | 0.3551->0.3551 | 0 | [-3.395, -1.0, -6.459]..[3.387, 7.524, 6.026] |
| edifici/b1096729692_l1.obj | 141->153 | 184 | 184 | 0->0 | 0 | [-3.363, -1.0, -6.011]..[3.355, 7.524, 5.994] |
| edifici/b615241429.obj | 2292->2314 | 3569 | 3574 | 0.3009->0.3009 | 0 | [-6.701, -1.0, -7.344]..[6.864, 7.938, 8.209] |
| edifici/b615241429_l1.obj | 239->261 | 298 | 298 | 0->0 | 0 | [-6.668, -1.0, -7.312]..[6.832, 7.938, 7.319] |
| edifici/b615241430.obj | 384->400 | 594 | 594 | 0.2004->0.2004 | 0 | [-1.804, -1.0, -3.538]..[1.474, 3.1, 3.504] |
| edifici/b615241430_l1.obj | 116->132 | 206 | 206 | 0->0 | 0 | [-1.474, -1.0, -3.496]..[1.474, 3.1, 3.467] |
| edifici/b615241432.obj | 2024->2056 | 3118 | 3118 | 0.684->0.5904 | 0 | [-9.779, -1.0, -9.177]..[9.976, 8.19, 9.175] |
| edifici/b615241432_l1.obj | 279->311 | 380 | 380 | 0->0 | 0 | [-9.746, -1.0, -9.145]..[9.944, 8.19, 9.143] |
| edifici/b615241433.obj | 2705->2831 | 4282 | 4282 | 0.5913->0.3573 | 0 | [-8.268, -1.0, -10.509]..[8.621, 11.03, 9.484] |
| edifici/b615241433_l1.obj | 267->299 | 312 | 312 | 0.0045->0.0045 | 0 | [-8.268, -1.0, -9.607]..[8.589, 8.56, 9.484] |
| edifici/b615241434.obj | 1705->1727 | 2608 | 2608 | 0.3782->0.5186 | 0 | [-5.99, -1.0, -8.374]..[6.028, 7.802, 7.522] |
| edifici/b615241434_l1.obj | 174->196 | 236 | 236 | 0->0 | 0 | [-5.958, -1.0, -7.498]..[5.996, 7.802, 7.49] |
| edifici/b615242519.obj | 2068->2132 | 3296 | 3296 | 0.4328->0.386 | 0 | [-6.019, -1.0, -6.693]..[6.02, 8.241, 7.568] |
| edifici/b615242519_l1.obj | 216->238 | 234 | 234 | 0.0054->0.0054 | 0 | [-5.987, -1.0, -6.693]..[5.988, 8.241, 6.694] |
| edifici/b615242520.obj | 2636->2658 | 4358 | 4358 | 0->0 | 0 | [-10.113, -1.0, -11.353]..[10.113, 11.19, 11.37] |
| edifici/b615242520_l1.obj | 468->490 | 418 | 418 | 0->0 | 0 | [-10.081, -1.0, -11.32]..[10.081, 11.19, 11.337] |
| edifici/b615242521.obj | 3362->3374 | 5314 | 5314 | 0.8733->0.2649 | 0 | [-10.377, -1.0, -9.636]..[10.378, 8.19, 10.313] |
| edifici/b615242521_l1.obj | 333->345 | 280 | 280 | 0->0 | 0 | [-10.344, -1.0, -9.603]..[10.346, 8.19, 9.603] |
| edifici/b615242522.obj | 3323->3335 | 5270 | 5270 | 0.3121->0.8737 | 0 | [-9.598, -1.0, -9.32]..[9.598, 8.19, 9.978] |
| edifici/b615242522_l1.obj | 349->361 | 288 | 288 | 0->0 | 0 | [-9.566, -1.0, -9.288]..[9.565, 8.19, 9.289] |
| edifici/b615242524.obj | 1585->1597 | 2476 | 2476 | 0.3514->0.0238 | 0 | [-7.183, -1.0, -6.796]..[7.167, 7.954, 6.803] |
| edifici/b615242524_l1.obj | 221->233 | 224 | 224 | 0->0 | 0 | [-7.151, -1.0, -6.763]..[7.134, 7.954, 6.77] |
| edifici/b615242525.obj | 2132->2144 | 3352 | 3352 | 0.1596->0.1596 | 0 | [-8.319, -1.0, -6.948]..[8.317, 8.19, 6.272] |
| edifici/b615242525_l1.obj | 201->213 | 200 | 200 | 0->0 | 0 | [-8.287, -1.0, -6.238]..[8.285, 8.19, 6.24] |
| edifici/b615242526.obj | 1284->1348 | 2028 | 2028 | 0.114->0.114 | 0 | [-3.581, -1.0, -7.268]..[3.587, 5.311, 7.234] |
| edifici/b615242526_l1.obj | 152->174 | 202 | 202 | 0.0022->0.0022 | 0 | [-3.549, -1.0, -7.268]..[3.555, 5.311, 7.234] |
| edifici/b615242527.obj | 2040->2111 | 3216 | 3216 | 0.5248->0.5248 | 0 | [-9.179, -1.0, -7.098]..[8.995, 10.295, 6.361] |
| edifici/b615242527_l1.obj | 249->278 | 298 | 298 | 0.0058->0.0058 | 0 | [-9.147, -1.0, -6.373]..[8.995, 7.824, 6.329] |
| edifici/b615242528.obj | 2188->2200 | 3438 | 3438 | 0.6282->0.1134 | 0 | [-10.646, -1.0, -7.176]..[10.625, 8.19, 6.504] |
| edifici/b615242528_l1.obj | 233->245 | 216 | 216 | 0->0 | 0 | [-10.614, -1.0, -6.466]..[10.593, 8.19, 6.471] |
| edifici/b615514535.obj | 2620->2702 | 4123 | 4123 | 0.0395->0.0395 | 0 | [-8.912, -1.0, -8.435]..[8.956, 11.877, 7.579] |
| edifici/b615514535_l1.obj | 311->351 | 369 | 369 | 0.0043->0.0043 | 0 | [-8.88, -1.0, -7.54]..[8.923, 10.877, 7.547] |
| edifici/b947602164.obj | 1803->1815 | 2792 | 2792 | 0.6604->0.4264 | 0 | [-5.874, -1.0, -7.042]..[5.874, 7.583, 6.255] |
| edifici/b947602164_l1.obj | 161->173 | 180 | 180 | 0->0 | 0 | [-5.842, -1.0, -6.226]..[5.842, 7.583, 6.222] |
| edifici/b947602173.obj | 1939->1961 | 2933 | 2938 | 0.6017->0.6017 | 0 | [-8.605, -1.0, -8.192]..[8.621, 7.897, 7.533] |
| edifici/b947602173_l1.obj | 261->283 | 300 | 300 | 0->0 | 0 | [-8.573, -1.0, -7.489]..[8.588, 7.897, 7.501] |
| edifici/b947602175a.obj | 2151->2223 | 3346 | 3346 | 0.5123->0.2315 | 0 | [-11.125, -1.0, -5.553]..[11.128, 11.03, 6.231] |
| edifici/b947602175a_l1.obj | 226->256 | 268 | 268 | 0.005->0.005 | 0 | [-11.125, -1.0, -5.521]..[11.128, 8.56, 5.521] |
| edifici/b947602175b.obj | 2562->2630 | 4040 | 4040 | 1.0925->0.7577 | 0 | [-7.486, -1.0, -6.231]..[7.484, 10.904, 6.231] |
| edifici/b947602175b_l1.obj | 250->276 | 280 | 280 | 0.0052->0.0052 | 0 | [-7.486, -1.0, -5.521]..[7.484, 8.433, 5.521] |
| edifici/b947602176.obj | 2016->2028 | 3128 | 3128 | 0.642->0.2874 | 0 | [-7.108, -1.0, -6.761]..[7.108, 7.767, 6.085] |
| edifici/b947602176_l1.obj | 201->213 | 200 | 200 | 0->0 | 0 | [-7.075, -1.0, -6.051]..[7.076, 7.767, 6.052] |
| edifici/b947602177a.obj | 1713->1789 | 2602 | 2602 | 0.0728->0.26 | 0 | [-14.291, -1.0, -7.826]..[14.293, 11.03, 7.148] |
| edifici/b947602177a_l1.obj | 256->290 | 282 | 282 | 0.0054->0.0054 | 0 | [-14.291, -1.0, -7.116]..[14.293, 8.56, 7.116] |
| edifici/b947602177b.obj | 1890->1962 | 2926 | 2926 | 0.5704->0.7846 | 0 | [-10.768, -1.0, -7.826]..[10.768, 11.03, 7.148] |
| edifici/b947602177b_l1.obj | 212->242 | 246 | 246 | 0.0054->0.0054 | 0 | [-10.768, -1.0, -7.116]..[10.768, 8.56, 7.116] |
| edifici/b947602177c.obj | 1598->1670 | 2436 | 2436 | 0.3354->0.5028 | 0 | [-10.77, -1.0, -7.826]..[10.768, 11.03, 7.148] |
| edifici/b947602177c_l1.obj | 204->234 | 242 | 242 | 0.0054->0.0054 | 0 | [-10.77, -1.0, -7.116]..[10.768, 8.56, 7.116] |
| edifici/b962648342a.obj | 1083->1159 | 1600 | 1600 | 0.2788->0.3526 | 0 | [-13.727, -1.0, -4.768]..[13.728, 11.03, 4.284] |
| edifici/b962648342a_l1.obj | 188->222 | 246 | 246 | 0->0 | 0 | [-13.727, -1.0, -4.248]..[13.727, 8.56, 4.252] |
| edifici/b962648342b.obj | 2296->2434 | 3724 | 3724 | 0.0169->0.0169 | 0 | [-13.539, -1.0, -6.983]..[13.539, 10.803, 7.079] |
| edifici/b962648342b_l1.obj | 396->462 | 546 | 546 | 0.0153->0.0153 | 0 | [-13.539, -1.0, -6.953]..[13.539, 8.332, 7.079] |
| edifici/b962648342c.obj | 1430->1498 | 2212 | 2212 | 0.2854->0.4528 | 0 | [-13.567, -1.0, -4.921]..[13.556, 8.56, 4.246] |
| edifici/b962648342c_l1.obj | 202->228 | 252 | 252 | 0.0023->0.0023 | 0 | [-13.567, -1.0, -4.211]..[13.556, 8.56, 4.213] |
| edifici/b962648343a.obj | 1611->1687 | 2482 | 2482 | 0.2894->0.2894 | 0 | [-15.628, -1.0, -5.125]..[15.635, 11.03, 4.641] |
| edifici/b962648343a_l1.obj | 216->250 | 266 | 266 | 0.0048->0.0048 | 0 | [-15.628, -1.0, -4.605]..[15.635, 8.56, 4.608] |
| edifici/b962648344.obj | 872->884 | 1212 | 1212 | 0.0017->0.0017 | 0 | [-10.361, -1.0, -6.463]..[10.346, 7.769, 6.455] |
| edifici/b962648344_l1.obj | 356->368 | 446 | 446 | 0.0017->0.0017 | 0 | [-10.328, -1.0, -6.43]..[10.328, 7.769, 6.43] |
| edifici/b962648345.obj | 1601->1613 | 2428 | 2428 | 0.2871->0.2871 | 0 | [-5.451, -1.0, -7.052]..[5.453, 7.581, 6.324] |
| edifici/b962648345_l1.obj | 161->173 | 180 | 180 | 0->0 | 0 | [-5.418, -1.0, -6.3]..[5.42, 7.581, 6.292] |
| edifici/b962648346.obj | 468->484 | 730 | 730 | 0.3065->0.3065 | 0 | [-6.208, -1.0, -1.829]..[6.208, 3.1, 1.841] |
| edifici/b962648346_l1.obj | 104->120 | 186 | 186 | 0->0 | 0 | [-6.208, -1.0, -1.782]..[6.208, 3.1, 1.751] |
| edifici/b962648347.obj | 495->512 | 750 | 750 | 0.2592->0.2592 | 0 | [-6.301, -1.0, -1.861]..[6.301, 4.38, 1.794] |
| edifici/b962648347_l1.obj | 120->136 | 194 | 194 | 0->0 | 0 | [-6.301, -1.0, -1.825]..[6.301, 3.1, 1.794] |
| lampione_verde.obj | 154->155 | 284 | 284 | 0.0011->0.0011 | 0 | [-0.16, 0.0, -1.0]..[0.16, 7.4, 0.16] |
| luoghi/area_picnic.obj | 1575->1583 | 1872 | 1872 | 0.8792->0.8792 | 0 | [-5.112, -0.029, -3.39]..[3.704, 2.55, 3.64] |
| luoghi/castagno.obj | 380->380 | 688 | 688 | 0->0 | 0 | [-4.382, 0.0, -3.002]..[4.273, 8.576, 2.725] |
| luoghi/chiesa_madonna_della_neve.obj | 4361->4369 | 6574 | 6594 | 3.8921->3.8921 | 0 | [-14.697, 0.0, -14.001]..[15.229, 19.6, 12.587] |
| luoghi/fontanella.obj | 297->310 | 544 | 544 | 0->0 | 0 | [-0.4, 0.0, -1.0]..[0.4, 1.39, 0.4] |
| luoghi/panificio_pane_amore_fantasia.obj | 2696->2784 | 3932 | 3946 | 3.5575->3.5575 | 0 | [-4.52, -0.011, -1.327]..[2.52, 9.9, 7.313] |
| luoghi/pino_giovane.obj | 392->392 | 632 | 632 | 0->0 | 3 | [-2.401, 0.0, -2.414]..[2.156, 8.8, 2.119] |
| luoghi/prato_bordo.obj | 200->224 | 354 | 354 | 0.2428->0.2428 | 0 | [-7.496, 0.0, -8.807]..[7.811, 0.67, 11.119] |
| luoghi/ulivo.obj | 318->318 | 556 | 556 | 0->0 | 0 | [-2.691, 0.0, -1.927]..[2.575, 4.413, 2.082] |
| muretto_ringhiera.obj | 296->296 | 444 | 444 | 0.0259->0.0259 | 0 | [-1.015, -0.25, -0.225]..[1.015, 1.53, 0.225] |
| muretto_secco_basso.obj | 136->136 | 204 | 204 | 0.0089->0.0089 | 0 | [-1.0, -0.2, -0.25]..[1.0, 0.84, 0.25] |
| palo_luce_cemento.obj | 128->137 | 236 | 236 | 0->0 | 0 | [-0.6, -0.2, -1.05]..[0.6, 8.5, 0.18] |
| panchina.obj | 116->116 | 180 | 180 | 0->0 | 0 | [-0.9, 0.0, -0.26]..[0.9, 0.9, 0.36] |
| parco_giochi.obj | 1626->1626 | 2480 | 2528 | 0.1764->0.1764 | 0 | [-4.03, 0.0, -3.03]..[4.03, 2.343, 3.03] |
| piazzale_scritte.obj | 705->705 | 542 | 542 | 0->0 | 0 | [-6.42, 0.02, -3.09]..[6.42, 0.02, 3.09] |
| recinzione_nido_ape.obj | 456->456 | 684 | 684 | 0->0 | 0 | [-1.25, -0.2, -0.15]..[1.25, 1.65, 0.15] |
| scritte_incrocio.obj | 763->763 | 596 | 596 | 0->0 | 0 | [-6.42, 0.02, -3.09]..[6.42, 0.02, 3.09] |
| siepe_tuia.obj | 106->146 | 188 | 188 | 0->0 | 0 | [-1.5, -0.022, -0.587]..[1.5, 2.035, 0.528] |
| tettoia_tegole.obj | 693->693 | 1092 | 1092 | 0.2959->0.2959 | 0 | [-3.72, 0.0, -3.01]..[3.72, 3.7, 2.62] |
| transenna.obj | 164->206 | 328 | 328 | 0->0 | 0 | [-1.0, -0.008, -0.424]..[0.92, 1.26, 0.424] |
