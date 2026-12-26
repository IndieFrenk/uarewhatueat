# Cibo: cosa c'è negli asset

Controllati tutti i modelli di `Assets` guardandoli in anteprima. «Usato» = entra in `Resources/Models/v5/cibo` (script `design/modelli-3d/strumenti/cibo_kenney.py`, palette calda e spenta, misure in metri).

## Kit con licenza CC0 (usabili)

| Kit | Trovato | Esito |
|---|---|---|
| food-kit | pane, frutta, verdura, carne, formaggi, pentole, piatti, funghi, bottiglie, lattine, dolci | **Usato**: è la fonte principale. Scartate lattine, bibite, ketchup/senape, pizza, ananas, biscotti di zenzero: troppo americani o fuori stagione. |
| mini-market | `display-fruit`, `display-bread`, `freezers-standing` | **Usati** come `espositore_frutta`, `espositore_pane`, `frigo_bibite`. |
| mini-market | `freezer` | Scartato: in magazzino c'è già il congelatore. |
| mini-market | `shelf-boxes`, `shelf-bags`, `shelf-end` | Scartati: la bottega ha i suoi scaffali, con la merce vera sopra. |
| mini-market | `shopping-basket`, `shopping-cart`, `bottle-return` | Scartati: plastica da supermercato moderno. |
| nature-kit | `crop_carrot`, `crop_melon`, `crop_pumpkin`, `crop_turnip` | Scartati: piante da campo stilizzate; le verdure del food-kit si riconoscono meglio. Niente meloni a dicembre. |
| nature-kit | `mushroom_red*`, `mushroom_tan*` | Scartati: cappello a cono, rosso da ovolo malefico o indistinto; per la gita servono chiodini e zolfini (presi dal food-kit). |
| nature-kit | `pot_large`, `pot_small` | Scartati: i vasi davanti alla bottega ci sono già. |
| survival-kit | `bottle`, `bottle-large` | Scartati: tappo di sughero e nessuna etichetta leggibile. |
| survival-kit | `fish`, `fish-large` | Scartati: a tavola lo stocco è già nel piatto, non c'è una pescheria. |
| survival-kit | `box*`, `barrel*`, `bucket` | Scartati: casse e fusti da accampamento. |
| furniture-kit | `cardboardBox*`, `kitchenFridge*`, piante | Scartati: scatole e frigoriferi senza dettaglio. |
| graveyard-kit | `pumpkin*`, `detail-plate`, `detail-bowl` | Scartati: zucche da Halloween. |
| fantasy-town / retro-medieval | carretti, banchi, barili, casse | Scartati: aria medievale; le casse retro-medieval sono cubi bianchi senza texture. |
| suburban | case e recinzioni | Licenza CC0, ma niente cibo. |

## Altri pacchetti

| Cartella | Esito |
|---|---|
| `ResortTown` (`Bottle`, `Cup`, `Box`, `Pizza_Box`) | Scartato: nella cartella non c'è nessun file di licenza. |
| `FSP/MAST` (licenza MIT), `FSP/Modular Pixel Forest`, `Forst` | Niente cibo (solo una cassa generica). |

## Confronto con quello che c'era

| Cosa | Scelta |
|---|---|
| vino sfuso, vino rosso, birra, amaro, spumante, olio, passata, bibita | Restano i `v5/prodotti`: hanno etichetta e forma propria (fiasco, vasetto), meglio delle bottiglie dei kit. |
| panettone, torrone, caramelle | Restano i `v5/prodotti`: la confezione col nome si legge subito. |
| lasagne, tortellini | Erano primitive: nuove confezioni. |
| funghi buoni e cattivi, cestino | Nuovi: funghi del food-kit (arancio col gambo scuro; gialli, verdi sotto), cestino di vimini aperto. |
| scatoloni e cassette davanti alla bottega | Erano blocchi: cassette di legno con arance, cavoli e carote, cassa di bottiglie, cartone col nastro. |
| cesto in vetrina e all'ingresso (`cestone`) | Resta: è già una cassetta di legno con la frutta. |
| banchi di forno, macelleria, bar, fioraia | Restano: nei modelli degli interni pane, carni, paste e verdure sono già dettagliati. |
| orto | Nel codice non c'è un orto con cassette (restano solo riferimenti a «Zolla»): niente da sostituire. |

## Mobili da posare in bottega

Coordinate di mondo, per `WorldBuilder.BuildShop` (dopo gli scaffali). I modelli non hanno collider: aggiungerne uno per ciascuno.

| Modello | Posizione | Yaw | Ingombro (x, y, z) |
|---|---|---|---|
| `frigo_bibite` | (0.30, 0, 6.90), parete ovest oltre lo scaffale centrale | 90 | 0.55 × 1.62 × 0.95 |
| `espositore_frutta` | (0.40, 0, 5.95), stessa parete | 90 | 0.75 × 0.65 × 0.75 |
| `espositore_pane` | (4.60, 0, 0.40), sotto la vetrina a destra della porta | 0 | 0.80 × 0.57 × 0.69 |
