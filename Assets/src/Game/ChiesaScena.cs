using System.Linq;
using UnityEngine;

// Chiesa: cassetta delle offerte (la moneta si prende in mano e si infila), registro, candele, lumini, confessionale.
// Setta: predica, festa della sera, rinfresco, catino, offerte.
public sealed partial class BottegheScena
{
    const int Candele = 12;
    static readonly int[] TagliOfferta = { 9, 0, 2, 3 }; // 500, 1.000, 5.000, 10.000 (indici di Cassa.Tagli)

    readonly GameObject[] fiamme = new GameObject[Candele], spente = new GameObject[Candele];
    Light luceCandele;
    Stanza stanzaMoneta;
    Transform moneta; // in mano
    int taglio;

    static Vector3 Alto(Stanza s, string punto)
    {
        var p = s.Qui(punto);
        if (p.y < .3f) p.y = 1; // il punto è a terra: la cosa sta sul suo mobile
        return p;
    }

    void ArredaChiesa(Stanza s)
    {
        var p = WorldBuilder.Group("Arredo vivo", s.root);
        bool nuda = !Resources.Load<GameObject>("Models/v5/interni/chiesa_interno");
        if (nuda)
        {
            WorldBuilder.Box("Altare", p, s.Qui("altare") + Vector3.up * .55f, new Vector3(2, 1.1f, .8f), Pietra);
            WorldBuilder.Box("Ambone", p, s.Qui("ambone") + Vector3.up * .55f, new Vector3(.5f, 1.1f, .4f), Legno);
            for (int r = 1; r <= 5; r++)
                for (int k = 1; k <= 3; k += 2)
                {
                    var centro = (s.Qui($"panca_{r}_{k}") + s.Qui($"panca_{r}_{k + 1}")) / 2;
                    WorldBuilder.Box("Panca", p, centro + new Vector3(0, .25f, -.05f), new Vector3(1.5f, .45f, .4f), Legno);
                }
            var confessionale = s.Qui("confessionale");
            WorldBuilder.Box("Confessionale", p, confessionale + Vector3.up * 1.1f, new Vector3(.9f, 2.2f, 1.6f), Legno);
        }

        // ci si siede: mezza panca alla volta, Giulia accanto
        for (int r = 1; r <= 6 && !nuda; r++)
        {
            string fila = $"panca_{r}_";
            Panca(p, s, fila + 3, fila + 2, new Vector3(2.6f, 1, .9f));
            Panca(p, s, fila + 4, fila + 5, new Vector3(2.6f, 1, .9f));
        }
        if (!nuda)
        {
            var acqua = WorldBuilder.Group("Acquasantiera", p);
            acqua.position = s.origine + new Vector3(5.95f, .95f, .34f);
            CounterSpot.Add(acqua, Vector3.zero, new Vector3(.55f, .35f, .55f), () => "Fatti il segno della croce", () => { Suono.Fai("chiesa/acqua_benedetta", acqua.position, 1, 4); Braccia.Fai(Gesto.Fronte); }).mossa = Gesto.Fronte;
        }

        // cassetta, borsellino e registro
        var cassetta = Cassetta(p, s, "Cassetta delle offerte", nuda, lire => S.Botteghe.Offri(S, lire));

        var leggio = WorldBuilder.Group("Registro delle offerte", p);
        leggio.position = nuda ? cassetta + Vector3.back * .55f : s.Qui("registro") + new Vector3(0, 1.12f, -.62f); // il punto è a terra, dove si sta in piedi: il libro è sul leggio
        if (nuda) CounterTools.Part(leggio, "Libro", Vector3.zero, new Vector3(.32f, .05f, .42f), new Color(.75f, .7f, .55f));
        CounterSpot.Add(leggio, Vector3.zero, new Vector3(.5f, .4f, .5f), () => "Leggi il registro delle offerte", Registro);

        var morti = WorldBuilder.Group("Libro dei morti", p);
        morti.position = nuda ? cassetta + Vector3.back * 1.1f : s.Qui("registro") + new Vector3(-1f, .98f, -.64f);
        CounterTools.Part(morti, "Copertina", Vector3.zero, new Vector3(.34f, .07f, .46f), new Color(.2f, .12f, .08f));
        CounterTools.Part(morti, "Pagine", new Vector3(.006f, .004f, 0), new Vector3(.335f, .05f, .44f), new Color(.78f, .71f, .55f));
        CounterTools.Part(morti, "Piede", new Vector3(0, -.035f - (morti.position.y - s.origine.y - .035f) / 2, 0), new Vector3(.3f, morti.position.y - s.origine.y - .035f, .38f), Legno);
        CounterSpot.Add(morti, Vector3.zero, new Vector3(.44f, .3f, .54f), () => "Apri il libro dei morti", () => LibroDeiMorti(0));

        // candele
        for (int i = 0; i < Candele; i++)
        {
            int n = i;
            var c = WorldBuilder.Group("Candela " + (i + 1), p);
            c.position = Alto(s, "candela_" + (i + 1));
            Transform fiamma;
            if (nuda)
            {
                CounterTools.Part(c, "Cera", new Vector3(0, .06f, 0), new Vector3(.04f, .12f, .04f), new Color(.92f, .88f, .76f));
                fiamma = CounterTools.Part(c, "Fiamma", new Vector3(0, .145f, 0), new Vector3(.022f, .045f, .022f), Color.white);
                fiamma.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(1f, .62f, .2f), true);
            }
            else
            {
                spente[i] = WorldBuilder.Model("candela_spenta", c, c.position);
                fiamma = WorldBuilder.Model("candela_accesa", c, c.position).transform;
            }
            fiamme[i] = fiamma.gameObject;
            CounterSpot.Add(c, new Vector3(0, .1f, 0), new Vector3(.12f, .24f, .12f),
                () => S.Botteghe.Candele.Contains(n) ? null : $"Accendi una candela  (L. {HUD.Lire(GlobalConfig.Instance.candelaPrezzo)})",
                () =>
                {
                    if (!S.Botteghe.Accendi(S, n, GlobalConfig.Instance.candelaPrezzo)) UIKit.Toast(StoryTexts.NoMoney);
                    else Suono.Fai("chiesa/candela", c.position, 1, 5);
                    prossimo = 0;
                });
        }
        luceCandele = WorldBuilder.Lamp(p, Alto(s, "candela_" + Candele / 2) + Vector3.up * .4f, new Color(1f, .6f, .25f), 0, 3);

        var grata = WorldBuilder.Group("Grata", p);
        grata.position = s.Qui("confessionale") + Vector3.up * 1.2f;
        CounterSpot.Add(grata, Vector3.zero, new Vector3(1f, 1.6f, 1.4f), () => "Inginocchiati al confessionale", Confessione);
    }

    // mio = il posto del giocatore, suo = quello di Giulia (null: posto singolo)
    static void Panca(Transform p, Stanza s, string mio, string suo, Vector3 misura)
    {
        Vector3 qui = s.Qui(mio), accanto = suo == null ? qui : s.Qui(suo);
        var t = WorldBuilder.Group("Posto " + mio, p);
        t.position = new Vector3(accanto.x, s.origine.y + misura.y / 2, qui.z + (suo == null ? 0 : .14f));
        Cose.Panca(t, Vector3.zero, misura, qui, s.dati[mio].yaw, suo == null ? (Vector3?)null : accanto);
    }

    // Cassetta e borsellino: servono in chiesa e dalla setta.
    Vector3 Cassetta(Transform p, Stanza s, string nome, bool nuda, System.Func<int, bool> dove)
    {
        var cassetta = Alto(s, "offerte");
        var cosa = WorldBuilder.Group(nome, p);
        cosa.position = cassetta;
        if (nuda) CounterTools.Part(cosa, "Cassetta", new Vector3(0, -.02f, 0), new Vector3(.3f, .22f, .3f), Legno);
        if (nuda) CounterTools.Part(cosa, "Fessura", new Vector3(0, .095f, 0), new Vector3(.03f, .012f, .18f), Color.black);
        if (nuda) CounterTools.Part(cosa, "Colonnina", new Vector3(0, -cassetta.y / 2 - .06f, 0), new Vector3(.12f, cassetta.y - .12f, .12f), Pietra);
        CounterSpot.Add(cosa, Vector3.zero, new Vector3(.36f, .28f, .36f),
            () => moneta ? $"Infila L. {HUD.Lire(Cassa.Tagli[taglio])}" : nome, () => Infila(dove));

        var vassoio = WorldBuilder.Group("Borsellino", p);
        vassoio.position = cassetta + Vector3.forward * .62f;
        CounterTools.Part(vassoio, "Vassoio", new Vector3(0, -.02f, 0), new Vector3(.24f, .02f, .74f), new Color(.3f, .1f, .08f));
        // il tavolino sotto: il vassoio non sta per aria
        float alto = vassoio.position.y - .03f;
        for (int g = -1; g <= 1; g += 2)
            CounterTools.Part(vassoio, "Gamba", new Vector3(0, -.03f - alto / 2, .32f * g), new Vector3(.04f, alto, .04f), Legno);
        for (int i = 0; i < TagliOfferta.Length; i++)
        {
            int t = TagliOfferta[i];
            var pezzo = CounterTools.Money(vassoio, t, new Vector3(0, 0, -.27f + .18f * i));
            CounterSpot.Add(pezzo, new Vector3(0, .02f, 0), new Vector3(.2f, .06f, .14f),
                () => moneta && taglio == t ? "Rimetti nel borsellino" : $"Prendi L. {HUD.Lire(Cassa.Tagli[t])}", () => Prendi(t, s));
        }
        return cassetta;
    }

    // ---------------------------------------------------------------- setta

    Villager[] predicatori; // non sono paesani: fronte pulita, fuori da GameState
    AudioSource musica;

    void ArredaSetta(Stanza s)
    {
        var p = WorldBuilder.Group("Arredo vivo", s.root);
        bool nuda = !Resources.Load<GameObject>("Models/v5/interni/setta_interno");
        if (nuda)
        {
            for (int r = 1; r <= 2; r++)
                for (int k = 1; k <= 4; k++)
                    WorldBuilder.Box("Sedia", p, s.Qui($"sedia_{r}_{k}") + new Vector3(0, .22f, -.05f), new Vector3(.4f, .44f, .4f), Legno);
            for (int i = 1; i <= 4; i++)
                WorldBuilder.Box("Divano", p, s.Qui("divano_" + i) + new Vector3(0, .22f, -.12f), new Vector3(1f, .42f, .55f), new Color(.45f, .1f, .14f));
            WorldBuilder.Box("Mobiletto del giradischi", p, Alto(s, "giradischi") + Vector3.down * .5f, new Vector3(.6f, .9f, .5f), Legno);
        }

        if (!nuda)
        {
            for (int r = 1; r <= 4; r++) for (int k = 1; k <= 4; k++) Panca(p, s, $"sedia_{r}_{k}", null, new Vector3(.6f, .92f, .56f));
            for (int i = 1; i <= 4; i++) Panca(p, s, "divano_" + i, null, new Vector3(.92f, 1, .8f));
        }

        var banco = Alto(s, "rinfresco");
        var tavola = WorldBuilder.Group("Rinfresco", p);
        tavola.position = banco;
        if (nuda) CounterTools.Part(tavola, "Tavola", new Vector3(0, -.05f, 0), new Vector3(.7f, .08f, 1.6f), new Color(.9f, .9f, .86f));
        Offerta(tavola, "merendine", new Vector3(0, 0, -.35f), "Mangia una merendina", FoodKind.Industrial, "Dolce da allegare i denti.");
        Offerta(tavola, "vino_sfuso", new Vector3(0, 0, .35f), "Bevi un bicchiere di vino", FoodKind.Alcohol, "Vino leggero. Il bicchiere è già di nuovo pieno.");
        Cassetta(p, s, "Offerte per la comunità", nuda, lire => S.Botteghe.OffriSetta(S, lire));

        var disco = WorldBuilder.Group("Giradischi", p);
        disco.position = Alto(s, "giradischi");
        if (nuda) CounterTools.Part(disco, "Piatto", new Vector3(0, 0, 0), new Vector3(.4f, .07f, .34f), new Color(.1f, .08f, .07f));
        musica = disco.gameObject.AddComponent<AudioSource>();
        musica.clip = Brano();
        musica.loop = true;
        musica.playOnAwake = false;
        musica.spatialBlend = .7f;
        musica.minDistance = 3;
        musica.volume = .5f;
        Suono.Instrada(musica, Canale.Musica).ignoreListenerPause = true;

        // il catino è un gesto: non tocca il marchio, la regola resta il cibo
        var catino = WorldBuilder.Group("Catino", p);
        catino.position = Alto(s, "catino");
        if (nuda) CounterTools.Part(catino, "Smalto", Vector3.zero, new Vector3(.42f, .12f, .42f), new Color(.9f, .9f, .92f));
        if (nuda) CounterTools.Part(catino, "Acqua", new Vector3(0, .062f, 0), new Vector3(.34f, .005f, .34f), new Color(.45f, .25f, .35f));
        CounterSpot.Add(catino, Vector3.zero, new Vector3(.48f, .24f, .48f), () => "Lavati la fronte", () =>
            { Suono.Fai("chiesa/catino", catino.position, 1, 4); UIKit.Toast(S.Botteghe.Segna(S.Day, "catino") ? BottegheTesti.Lavato : BottegheTesti.Catino, 6); });
    }

    // Un giro di ballabile fatto a mano: basso e melodia, con il fruscio del disco.
    static AudioClip Brano()
    {
        var inciso = Suono.Una("musica/ballabile_disco");
        if (inciso) return inciso;
        const int hz = 22050;
        const float battuta = .5f;
        int[] basso = { 0, 0, 5, 5, 7, 7, 5, 3 }, canto = { 12, 15, 19, 15, 17, 20, 17, 12, 19, 22, 19, 15, 17, 14, 12, 7 };
        var dati = new float[(int)(hz * battuta * basso.Length * 2)];
        var fruscio = new System.Random(1);
        for (int i = 0; i < dati.Length; i++)
        {
            float t = i / (float)hz, inBattuta = t % battuta, inMezza = t % (battuta / 2);
            float Nota(int semitoni) => Mathf.Sin(2 * Mathf.PI * 110 * Mathf.Pow(2, semitoni / 12f) * t);
            float b = Nota(basso[(int)(t / battuta) % basso.Length] - 12) * Mathf.Exp(-inBattuta * 6);
            float c = Nota(canto[(int)(t / (battuta / 2)) % canto.Length] + 12) * Mathf.Exp(-inMezza * 5) * Mathf.Min(1, inMezza * 80);
            dati[i] = .35f * b + .16f * c + .012f * (float)(fruscio.NextDouble() - .5);
        }
        var clip = AudioClip.Create("Ballabile", dati.Length, 1, hz, false);
        clip.SetData(dati, 0);
        return clip;
    }

    void Musica(bool suona)
    {
        if (!musica || musica.isPlaying == suona) return;
        if (suona) musica.Play(); else musica.Stop();
    }

    // In festa: sei in pista, quattro sui divani, gli altri attorno al rinfresco.
    void Invitato(Stanza s, Villager v, int n)
    {
        string punto = n < 6 ? "pista_" + (n + 1) : "divano_" + (1 + (n - 6) % 4);
        bool pista = n < 6;
        var go = Persona(s, v, s.Qui(punto), s.Verso(punto), pista ? Gesture.Parla : Gesture.Beve, !pista,
            () => UIKit.Toast(BottegheTesti.InFesta(v.Name, n + S.Day), 6));
        if (pista) go.AddComponent<Ballo>().fase = n * 1.3f;
    }

    void Offerta(Transform tavola, string prodotto, Vector3 pos, string azione, FoodKind tipo, string dopo)
    {
        var g = ProductLook.Build(Catalog.Get(prodotto), tavola.position + pos);
        g.transform.SetParent(tavola, true);
        var spot = g.AddComponent<CounterSpot>();
        spot.Label = () => azione;
        spot.Use = () => UIKit.Toast(S.Botteghe.Rinfresco(S, tipo) ? dopo : "Per oggi ne hai avuto abbastanza.");
    }

    string FirmaSetta(float ora) => Botteghe.PredicaSetta(S, Giorno, ora) + "|" + Botteghe.Festa(S, Giorno, ora);

    void VivaSetta(Stanza s, float ora)
    {
        predicatori ??= BottegheTesti.Predicatori.Select((nome, i) => new Villager { Id = "predicatore" + i, Name = nome }).ToArray();
        for (int i = 0; i < predicatori.Length; i++)
        {
            string punto = i == 0 ? "predicatore" : "predicatore_2";
            int chi = i;
            GameObject go = null;
            go = Persona(s, predicatori[i], s.Qui(punto), s.Verso(punto), Gesture.Parla, false,
                () => ParlaPredicatore(chi, go.GetComponent<VillageFigure>()));
        }
        if (UIKit.MenuOpen) return;
        if (Botteghe.PredicaSetta(S, Giorno, ora) && S.Botteghe.Segna(S.Day, "predica_setta"))
        {
            float entro = Time.time + 45;
            StartCoroutine(ScenaViva.Ascolta(Luogo.ExCinema, predicatori[0].Name, _ => InStanza(Botteghe.Setta, "predicatore0"),
                BottegheTesti.PredicaSetta(Story.Act(S.Day)) + "\n\n" + BottegheTesti.Rinfresco,
                () => Time.time > entro, () => Botteghe.PredicaSetta(S, Giorno, Ora)));
        }
        else if (Botteghe.Festa(S, Giorno, ora) && S.Botteghe.Segna(S.Day, "festa"))
            UIKit.Toast(BottegheTesti.Festa, 6);
    }

    // prima il discorso a scelte (il profeta ha il suo), se non ha altro da dire la solita predica
    void ParlaPredicatore(int chi, VillageFigure figura)
    {
        if (Parlata.Apri(chi == 0 ? "profeta_elia" : "profeta_nives", predicatori[chi].Name, figura)) return;
        int atto = Story.Act(S.Day);
        string testo = Botteghe.PredicaSetta(S, Giorno, Ora) ? BottegheTesti.PredicaSetta(atto) : BottegheTesti.Predicatore(atto);
        UIKit.Choices(predicatori[chi].Name, testo, new[] { "Annuisci", "Volta le spalle" }, _ => { }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    string FirmaChiesa(float ora) =>
        S.Botteghe.Candele.Count + "|" + S.Villagers.Count(v => v.Taken) + "|" + Botteghe.Messa(S, Giorno, ora) + Botteghe.Rosario(S, Giorno, ora);

    AudioSource organo;

    // la messa della domenica: l'organo, dal fondo; finita la messa sfuma
    void Organo(Stanza s, bool suona)
    {
        if (!organo)
        {
            if (!suona || !(Suono.Una("musica/organo_domenica") is AudioClip c)) return;
            organo = new GameObject("Organo").AddComponent<AudioSource>();
            organo.transform.SetParent(s.root, false);
            organo.transform.position = s.origine + new Vector3(s.dati.larghezza / 2, 3, 2);
            organo.clip = c; organo.loop = true; organo.playOnAwake = false; organo.volume = 0;
            organo.spatialBlend = .5f; organo.rolloffMode = AudioRolloffMode.Linear; organo.minDistance = 8; organo.maxDistance = 40;
            Suono.Instrada(organo, Canale.Musica).ignoreListenerPause = true;
        }
        organo.volume = Mathf.MoveTowards(organo.volume, suona ? .8f : 0, .15f); // si passa di qui ogni mezzo secondo
        if (suona && !organo.isPlaying) organo.Play();
        else if (!suona && organo.isPlaying && organo.volume <= 0) organo.Stop();
    }

    // Quello che cambia: fiamme accese, un lumino per ogni chiamato, la predica.
    void VivaChiesa(Stanza s, float ora)
    {
        for (int i = 0; i < Candele; i++)
        {
            fiamme[i].SetActive(S.Botteghe.Candele.Contains(i));
            if (spente[i]) spente[i].SetActive(!fiamme[i].activeSelf);
        }
        luceCandele.intensity = .12f * S.Botteghe.Candele.Count;

        var chiamati = S.Villagers.Where(v => v.Taken).OrderBy(v => v.TakenOnDay).ToList();
        for (int i = 0; i < chiamati.Count; i++)
        {
            var v = chiamati[i];
            var t = WorldBuilder.Group("Lumino di " + v.Name, s.vivi);
            t.position = s.Qui("scomparsi") + new Vector3(.66f + .12f * (i / 7), .818f, -.42f + .14f * (i % 7)); // sul tavolo scuro, in file da sette
            CounterTools.Part(t, "Vetro", new Vector3(0, .045f, 0), new Vector3(.07f, .09f, .07f), new Color(.5f, .08f, .06f));
            var f = CounterTools.Part(t, "Fiamma", new Vector3(0, .11f, 0), new Vector3(.018f, .035f, .018f), Color.white);
            f.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(1f, .5f, .15f), true);
            CounterSpot.Add(t, new Vector3(0, .07f, 0), new Vector3(.16f, .18f, .16f),
                () => "Lumino di " + v.Name, () => UIKit.Toast($"{BottegheTesti.Lumino}«{v.Name}, giorno {v.TakenOnDay}»."));
        }

        if (Botteghe.Messa(S, Giorno, ora) && !Botteghe.Preso(S, Botteghe.Chiesa) && !UIKit.MenuOpen && S.Botteghe.Segna(S.Day, "predica"))
            StartCoroutine(ScenaViva.Ascolta(Luogo.Chiesa, "Don Mario", _ => InStanza(Botteghe.Chiesa, "parroco"), PredicaDiOggi(),
                () => Ora >= Botteghe.MetaMessa, () => Botteghe.Messa(S, Giorno, Ora)));
    }

    string PredicaDiOggi() => BottegheTesti.Predica(Story.Act(S.Day), S.Botteghe.TotaleOfferte, S.Villagers.Count(v => v.Taken),
        Botteghe.Fedeli(S, Giorno, Ora).Count, S.Botteghe.OfferteSetta > 0);

    void ParlaParroco()
    {
        int atto = Story.Act(S.Day);
        string testo = Botteghe.Messa(S, Giorno, Ora)
            ? PredicaDiOggi()
            : BottegheTesti.Parroco(atto);
        UIKit.Choices("Don Mario", testo, new[] { "Amen" }, _ => { }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    void Confessione()
    {
        if (NovenaScena.InCorso) { UIKit.Toast("Don Mario è all'altare. Qui dentro non c'è nessuno."); return; }
        if (Botteghe.Preso(S, Botteghe.Chiesa)) { UIKit.Toast(BottegheTesti.ConfessionaleVuoto, 6); return; }
        Suono.Fai("chiesa/confessionale");
        var scelte = BottegheTesti.Colpe.Append("Alzati").ToArray();
        UIKit.Choices("Il confessionale", BottegheTesti.ConfessionaleApre, scelte, i =>
        {
            if (i < BottegheTesti.Colpe.Length)
                UIKit.Choices("Don Mario", BottegheTesti.Penitenza(i, Story.Act(S.Day)), new[] { "Alzati" }, _ => { }, UIKit.Page.Dialogue, UIKit.CloseMenu);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    // ---------------------------------------------------------------- offerte

    void Prendi(int t, Stanza s)
    {
        bool stesso = moneta && taglio == t;
        Posa();
        if (stesso) return;
        if (!S.Money.CanAfford(Cassa.Tagli[t])) { UIKit.Toast(StoryTexts.NoMoney); return; }
        taglio = t;
        stanzaMoneta = s;
        moneta = CounterTools.Money(Mani.holdPosition, t, Vector3.zero);
        moneta.localRotation = Quaternion.Euler(-70, 0, 0);
    }

    void Posa()
    {
        if (moneta) Destroy(moneta.gameObject);
        moneta = null;
    }

    // le lire si spendono solo infilandole: uscendo tornano nel borsellino
    void Moneta()
    {
        if (moneta && (!stanzaMoneta.Contiene(WorldAnchors.Player.position) || Mani.IsHoldingItem())) Posa();
    }

    void Infila(System.Func<int, bool> dove)
    {
        if (!moneta) { UIKit.Toast("Prima prendi una moneta dal borsellino."); return; }
        if (!dove(Cassa.Tagli[taglio])) { UIKit.Toast(StoryTexts.NoMoney); return; }
        Posa();
        Suono.Fai("chiesa/offerta", WorldAnchors.Player.position + WorldAnchors.Player.forward, 1, 6);
        UIKit.Toast("Cade sul fondo della cassetta.");
    }

    void LibroDeiMorti(int pagina)
    {
        int quante = Parrocchia.Leggibili(S);
        if (quante == 0) { UIKit.Toast("È chiuso col fermaglio. Don Mario: «Quello è dei morti, figliolo. Un'altra volta.»", 6f); return; }
        Suono.Ui("quaderno");
        var (anno, testo, _) = Parrocchia.Pagine[pagina];
        S.Clues.Add("parrocchia:" + pagina);
        bool altra = pagina + 1 < quante, negata = pagina + 1 == quante && quante == 1;
        UIKit.Choices("Libro dei morti, " + anno, testo + (negata ? "\n\nDon Mario posa la mano sulla pagina dopo. «Basta così, per oggi.»" : ""),
            altra ? new[] { "Volta le pagine", "Chiudi" } : new[] { "Chiudi" }, i => { if (altra && i == 0) LibroDeiMorti(pagina + 1); }, UIKit.Page.Book, UIKit.CloseMenu);
    }

    void Registro()
    {
        var o = S.Botteghe.Offerte;
        string righe = o.Count == 0 ? "La pagina è bianca."
            : string.Join("\n", o.Skip(Mathf.Max(0, o.Count - 10)).Select(x => $"Giorno {x.giorno}    L. {HUD.Lire(x.lire)}"))
              + $"\n\nIn tutto    L. {HUD.Lire(S.Botteghe.TotaleOfferte)}";
        UIKit.Choices("Registro delle offerte", righe, new[] { "Chiudi" }, _ => { }, UIKit.Page.Book, UIKit.CloseMenu);
    }
}

/// <summary>Il passo di ballo di chi sta in pista: dondola sul posto.</summary>
public sealed class Ballo : MonoBehaviour
{
    public float fase;
    Vector3 centro;
    Quaternion verso;

    void Start() { centro = transform.position; verso = transform.rotation; }

    void Update()
    {
        float t = Time.time * 2.2f + fase;
        transform.position = centro + verso * new Vector3(Mathf.Sin(t) * .18f, Mathf.Abs(Mathf.Sin(t * 2)) * .03f, 0);
        transform.rotation = verso * Quaternion.Euler(0, Mathf.Sin(t * .5f) * 45, 0);
    }
}
