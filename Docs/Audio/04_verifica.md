# Verifica dell'audio nel gioco (25/12/2026)

Registrato nell'editor con `ProvaAudio` (menu «Prove Natale/Giro audio»), misurato con `design/audio/registrazioni.py`. Volumi del giocatore ai valori predefiniti. **Nessuno ha ancora ascoltato:** qui ci sono misure, non giudizi.

| Luogo | Ciclo 1 (LUFS) | Ciclo 2 (LUFS) | Picco vero | Campioni al limite |
|---|---|---|---|---|
| Menu | -43,1 | -26,2 | -11,7 | 0 |
| Casa | non misurata | -37,1 | -19,9 | 0 |
| Bottega aperta, con gesti | -32,4 | -22,6 | -6,3 | 0 |
| Strada, camminando | non misurata | -28,2 | -7,2 | 0 |
| Messa | -34,9 | -26,2 | -7,5 | 0 |
| Ex cinema | non misurato | -26,3 | -10,9 | 0 |

Obiettivo: -23 LUFS ±2 sull'insieme, picco sotto -1 dBTP. La casa è piano per scelta (orologio, stufa, silenzio).

Corretto tra i cicli: guadagni dei canali (i volumi predefiniti toglievano 8 dB), il menu si abbassava da solo e suonava l'ambiente «casa», limitatore di sicurezza sul Master.
Dopo il ciclo 2, senza nuova registrazione: Novena da .6 a .8, passi sul selciato con più attacco (sopra 2 kHz in strada non c'era energia).

Non verificato: ascolto umano; misura su 20-30 minuti di gioco vero; mezzi in movimento; cucina; prologo; finali; sparizioni (il paese che perde suoni); cursori del volume mossi a mano.
