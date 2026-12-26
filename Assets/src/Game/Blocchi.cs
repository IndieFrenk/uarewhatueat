using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Il paese isolato: posti di blocco sulle uscite (Core/Isolamento.cs), agenti, altoparlanti e manifesti.
/// Prima della quarantena non esiste niente; poi chi esce dal perimetro, a piedi o su un mezzo, viene rimandato indietro.
/// </summary>
public sealed class Blocchi : MonoBehaviour
{
    static readonly string[][] Battute =
    {
        new[] { "Di qui non si passa. Ordini.", "Torni a casa, per favore.", "Domani? Domani non lo so.", "Solo il camion dei rifornimenti." },
        new[] { "Indietro. Non me lo faccia ripetere.", "Chi manca? Noi non abbiamo liste.", "Di notte qui non ci voglio stare.", "Ha visto anche lei quella luce? Niente. Vada." },
    };
    // Manifesti sui muri di Viale Europa: si cerca la facciata con un raggio dal marciapiede.
    static readonly float[] Muri = { -34f, -18f, -7.5f, 9f, 15.5f, 22.5f, 31f, 39f, 49f };

    readonly List<GameObject> attivi = new List<GameObject>();
    readonly List<Light> blu = new List<Light>(), fari = new List<Light>();
    static float fineVoce;
    
    /// <summary>Il comunicato sta parlando vicino al giocatore.</summary>
    public static bool Parlando => Time.time < fineVoce;
    
    readonly List<AudioSource> altoparlanti = new List<AudioSource>();
    Confine confine;
    Vector3 dentro, dentroMezzo;
    bool attiva, manifestiMessi;
    float prossimo, prossimaVoce, prossimoAlt;
    int letto, battuta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        if (GameObject.Find("Area giocabile")) new GameObject("Posti di blocco").AddComponent<Blocchi>();
    };

    void Start()
    {
        confine = FindAnyObjectByType<Confine>();
        dentro = dentroMezzo = WorldAnchors.ShopSpawn.position;
        var voce = Suono.Una("voci/altoparlante") ?? Voce();
        foreach (var posto in Isolamento.Posti) Posto(posto, voce);
        foreach (var n in Isolamento.Nastri) Attivo(Posa("nastro", transform, Suolo(n[0], n[1]), 0));
        Altoparlante(transform, Suolo(-7.4f, -10.6f), 0, voce);   // in piazza, accanto alla bacheca
        foreach (var g in attivi) g.SetActive(false);
    }

    static Vector3 Suolo(float x, float z) => new Vector3(x, Canolo.GroundAt(x, z) + .02f, z);

    Transform Posa(string modello, Transform parent, Vector3 mondo, float yaw)
    {
        var t = Mezzo.Modello(modello, parent, Vector3.zero);
        t.SetPositionAndRotation(mondo, Quaternion.Euler(0, yaw, 0));
        return t;
    }

    void Attivo(Transform t) => attivi.Add(t.gameObject);

    static void Solido(Transform t, Vector3 centro, Vector3 lati)
    {
        var box = t.gameObject.AddComponent<BoxCollider>();
        box.center = centro; box.size = lati;
    }

    void Altoparlante(Transform parent, Vector3 mondo, float yaw, AudioClip voce)
    {
        var t = Posa("megafono", parent, mondo, yaw);
        Solido(t, new Vector3(0, 1.6f, 0), new Vector3(.14f, 3.2f, .14f));
        var a = new GameObject("Voce").AddComponent<AudioSource>();
        a.transform.SetParent(t, false);
        a.transform.localPosition = Vector3.up * 2.9f;
        a.clip = voce; a.playOnAwake = false; a.spatialBlend = 1; a.minDistance = 4; a.maxDistance = 45; a.rolloffMode = AudioRolloffMode.Linear;
        Suono.Instrada(a, Canale.Voci);
        altoparlanti.Add(a);
        if (parent == transform) Attivo(t);
    }

    // Asse locale: +z verso fuori dal paese. Il giocatore arriva da -z.
    void Posto(Isolamento.Posto p, AudioClip voce)
    {
        var root = new GameObject("Posto di blocco " + p.Id).transform;
        root.SetParent(transform, false);
        float yaw = Mathf.Atan2(p.FuoriX, p.FuoriZ) * Mathf.Rad2Deg;
        root.SetPositionAndRotation(Suolo(p.X, p.Z), Quaternion.Euler(0, yaw, 0));
        Attivo(root);
        Transform Metti(string modello, float x, float z, float giro)
        {
            var w = root.TransformPoint(new Vector3(x, 0, z));
            return Posa(modello, root, Suolo(w.x, w.z), yaw + giro);
        }
        for (int i = -1; i <= 1; i++) Solido(Metti("transenna", i * 2f, 0, 0), new Vector3(0, .6f, 0), new Vector3(2.05f, 1.2f, .4f));
        Metti("chiodi", -.6f, -1.2f, 0);
        for (int i = 0; i < 3; i++) { Metti("cono", -3.1f, -3f - i * 1.4f, 0); Metti("cono", 3.1f, -2.6f - i * 1.4f, 0); }
        var auto = Metti("auto_polizia", 4.4f, -3.6f, 9);
        Solido(auto, new Vector3(0, .75f, 0), new Vector3(1.6f, 1.45f, 3.7f));
        foreach (float x in new[] { -.34f, .34f })
        {
            var l = new GameObject("Lampeggiante").AddComponent<Light>();
            l.transform.SetParent(auto, false);
            l.transform.localPosition = new Vector3(x, 1.68f, -.52f);
            l.type = LightType.Point; l.color = new Color(.2f, .4f, 1); l.range = 13; l.intensity = 5;
            blu.Add(l);
        }
        Solido(Metti("garitta", -4.7f, -2.2f, 90), new Vector3(0, 1.15f, 0), new Vector3(1.45f, 2.3f, 1.45f));
        Solido(Metti("cartello_zona", 3.9f, -7.2f, 180), new Vector3(0, 1.05f, 0), new Vector3(1.75f, 2.1f, .12f));
        var faro = Metti("faro_treppiede", -3.9f, -5.2f, 180);
        var luce = new GameObject("Luce").AddComponent<Light>();
        luce.transform.SetParent(faro, false);
        luce.transform.localPosition = new Vector3(0, 2.22f, .1f);
        luce.transform.localRotation = Quaternion.Euler(20, 0, 0);
        luce.type = LightType.Spot; luce.spotAngle = 80; luce.range = 20; luce.intensity = 30; luce.color = new Color(1, .95f, .85f);
        fari.Add(luce);
        Metti("nastro", -6.2f, 0, 0); Metti("nastro", 6.2f, 0, 0);
        var meg = root.TransformPoint(new Vector3(-4.2f, 0, -7.4f));
        Altoparlante(root, Suolo(meg.x, meg.z), yaw + 180, voce);
        NuovoAgente(Metti, -1.2f, -2f, yaw);
        NuovoAgente(Metti, 1.5f, -2.4f, yaw);
    }

    void NuovoAgente(System.Func<string, float, float, float, Transform> metti, float x, float z, float yaw)
    {
        var t = metti("agente", x, z, 180);   // solo un nodo (nessun modello): la figura e' quella dei paesani
        var figura = VillageFigure.Build(t.gameObject, new Villager { Id = "agente" + (x < 0 ? "1" : "2"), Name = "Agente" });
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name == "Cardigan" || r.name == "Manica" || r.name == "Avambraccio") r.sharedMaterial = WorldBuilder.Mat(BottegaUI.C(0x25334f));
            else if (r.name == "Pantaloni" || r.name == "Gamba") r.sharedMaterial = WorldBuilder.Mat(BottegaUI.C(0x1c2436));
            else if (r.name == "Colletto" || r.name == "Polsino") r.sharedMaterial = WorldBuilder.Mat(BottegaUI.C(0xd8d4c4));
        }
        t.gameObject.AddComponent<Agente>().figura = figura;
    }

    // Voce da megafono: sillabe nasali e gracchianti, senza parole.
    static AudioClip Voce()
    {
        const int hz = 16000;
        var d = new float[hz * 5];
        var r = new System.Random(11);
        for (int i = 0; i < d.Length;)
        {
            int lunga = (int)(hz * (.09f + .13f * (float)r.NextDouble()));
            float nota = 150 + 130 * (float)r.NextDouble();
            for (int k = 0; k < lunga && i < d.Length; k++, i++)
            {
                float t = k / (float)hz, busta = Mathf.Sin(Mathf.PI * k / lunga);
                d[i] = busta * (.16f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * nota * t)) + .12f * Mathf.Sin(2 * Mathf.PI * nota * 5.3f * t) + .06f * ((float)r.NextDouble() - .5f));
            }
            i += r.Next(8) == 0 ? hz / 2 : hz / 40;   // le pause fra una frase e l'altra
        }
        var clip = AudioClip.Create("comunicato", d.Length, 1, hz, false);
        clip.SetData(d, 0);
        return clip;
    }

    void Manifesti()
    {
        manifestiMessi = true;
        Physics.SyncTransforms();
        void Attacca(Vector3 da, Vector3 verso)
        {
            if (!Physics.Raycast(da, verso, out var h, 3, (1 << 0) | (1 << 2), QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > .3f) return;
            var t = Mezzo.Modello("manifesto", transform, Vector3.zero);
            t.SetPositionAndRotation(h.point + h.normal * .02f, Quaternion.LookRotation(h.normal));
            CounterSpot.Add(t, new Vector3(0, 0, .03f), new Vector3(.52f, .72f, .06f), () => "Leggi l'avviso", Leggi);
            Attivo(t);
        }
        foreach (float x in Muri) Attacca(new Vector3(x, Canolo.GroundAt(x, -2) + 1.5f, -2.2f), Vector3.forward);
        Attacca(new Vector3(-5.4f, Canolo.GroundAt(-5.4f, -11) + 1.4f, -11.4f), Vector3.forward);   // sulla bacheca
    }

    static void Leggi()
    {
        int g = GameState.Current.Day;
        UIKit.Choices("Avviso alla cittadinanza", Quarantena.Comunicato(g), new[] { "Chiudi" }, _ => UIKit.CloseMenu(), UIKit.Page.Notice, UIKit.CloseMenu);
    }

    internal void Parla(VillageFigure chi)
    {
        if (Parlata.Apri(chi)) return;
        var lista = Battute[Quarantena.Livello(GameState.Current.Day) >= 3 ? 1 : 0] /* dal coprifuoco sono più duri */;
        Fumetto.Di(chi, lista[battuta++ % lista.Length]);
    }

    void Update()
    {
        var s = GameState.Current;
        var player = WorldAnchors.Player;
        if (s == null || !player) return;
        if (Time.time >= prossimo)
        {
            prossimo = Time.time + .5f;
            bool ora = Quarantena.Attiva(s.Day);
            if (ora != attiva)
            {
                attiva = ora;
                if (ora && !manifestiMessi) Manifesti();
                foreach (var g in attivi) g.SetActive(ora);
                if (ora)
                    foreach (var m in Mezzo.Tutti)
                        if (!Isolamento.Dentro(m.transform.position.x, m.transform.position.z)) m.Parcheggia();
            }
        }
        if (!attiva) return;

        bool accesi = GlobalConfig.Instance.currentHour >= 18 || GlobalConfig.Instance.currentHour < 7;
        bool primo = Time.time % 1 < .5f;
        for (int i = 0; i < blu.Count; i++) blu[i].enabled = (i % 2 == 0) == primo;
        foreach (var f in fari) f.enabled = accesi;

        if (Time.time >= prossimaVoce)
        {
            prossimaVoce = Time.time + 22;
            foreach (var a in altoparlanti)
            {
                if (!a.isActiveAndEnabled || (a.transform.position - player.position).sqrMagnitude > 40 * 40) continue;
                a.Play(); fineVoce = Time.time + a.clip.length;
                if (letto != s.Day && !UIKit.MenuOpen) { letto = s.Day; UIKit.Toast("Dall'altoparlante: «" + Quarantena.Comunicato(s.Day) + "»", 9, true); }
                break;
            }
        }
        Perimetro(player);
    }

    void Perimetro(Transform player)
    {
        var mezzo = Mezzo.Guida;
        var p = mezzo ? mezzo.transform.position : player.position;
        if (!confine || !confine.area.Contains(new Vector2(p.x, p.z))) return;   // le stanze di casa e bar stanno fuori
        if (Isolamento.Dentro(p.x, p.z))
        {
            // si ricorda un punto ben dentro (2 m di margine), dove rimandare chi prova a passare
            if (Isolamento.Dentro(p.x + 2, p.z) && Isolamento.Dentro(p.x - 2, p.z) && Isolamento.Dentro(p.x, p.z + 2) && Isolamento.Dentro(p.x, p.z - 2))
            {
                if (mezzo) dentroMezzo = p; else dentro = p;
            }
            return;
        }
        if (mezzo)
        {
            var indietro = dentroMezzo - p;
            mezzo.Respingi(dentroMezzo, Mathf.Atan2(indietro.x, indietro.z) * Mathf.Rad2Deg);
        }
        else
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.position = dentro + Vector3.up * .1f;
            cc.enabled = true;
        }
        if (Time.time >= prossimoAlt) { prossimoAlt = Time.time + 4; UIKit.Toast("«Alt! Di qui non si passa. Torni indietro, per favore.»", 4); }
    }

    /// <summary>Con E l'agente dice la sua.</summary>
    sealed class Agente : Interactable
    {
        internal VillageFigure figura;
        public override string Prompt => "Parla con l'agente";
        public override void Interact() => GetComponentInParent<Blocchi>().Parla(figura);
    }
}
