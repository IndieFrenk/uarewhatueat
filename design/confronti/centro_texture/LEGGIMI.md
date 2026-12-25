# Texture del centro: da ricontrollare (Francesco)

La proposta è APPLICATA (approvata il 25/12/2026). Da controllare in gioco.

- `prima_N.png`: texture originali. `dopo_N.png`: texture nuove. `confronto.png`: affiancate.
- File del centro cambiati, elenco esatto: `centro_file.txt` (solo .obj e .mtl, copie design/ e Assets/; le png nuove stanno accanto alle originali).

## Tornare alle texture di prima, solo in centro

Dalla radice del progetto:

    git checkout backup-centro-texture --pathspec-from-file=design/confronti/centro_texture/centro_file.txt

Poi in Unity «Cuoci il mondo nella scena». Nomi nuovi, lettere e usura restano; fa eccezione `bottega_esterno`, che torna con l'insegna a lettere scure. Non rilanciare dopo `texture_v6.py`, che riapplica la proposta.

Il tag `backup-centro-originale` è lo stato ancora precedente (con i nomi veri e le lettere a pixel): non usarlo per questo.
