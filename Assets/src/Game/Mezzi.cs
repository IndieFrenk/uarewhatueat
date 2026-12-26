using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Vespina e apecar del protagonista: si sale e si scende con E, guida cinematica (scatole di PhysX contro i collider del paese,
/// niente WheelCollider), cassone e portapacchi per la merce, motore e clacson sintetizzati.
/// Modelli: design/modelli-3d/strumenti/mezzi_nuova.py (i perni delle parti mobili stanno anche li').
/// </summary>
public sealed class Mezzo : Interactable
{
    [System.Serializable] public class Salvato { public string id; public Vector3 pos; public float yaw; }

    public static readonly List<Mezzo> Tutti = new List<Mezzo>();
    public static Mezzo Guida { get; private set; }
    public static bool Guidato => Guida != null;
    internal static Transform Passeggera; // Giulia seduta sul mezzo: non è un ostacolo

    public string Id { get; private set; }
    bool ape;
    float yaw, pendenza, v, sterzoAngolo, manetta, giro, mezzaL, mezzaW, passo;
    Vector3 occhio;
    Transform carrozzeria, sterzo, lancetta;
    Vector3 asseSterzo;
    readonly List<Transform> ruote = new List<Transform>();
    Light faro;
    AudioSource motore, botto, tromba;
    readonly List<(Vector3 pos, float yaw)> storia = new List<(Vector3, float)>();
    float prossimaStoria, prossimoCarico;

    // il conducente
    Transform player;
    Transform camera_;
    Vector3 camLocale, salitaDa, ultimaPosa;
    float sguardoX, sguardoY, fermo, vicinoPrima;
    int salitoAl;
    static int riattivaAl = -1;
    Vector2[] rotta;
    int tappa;

    static VillageFigure[] figure = new VillageFigure[0];
    static float prossimeFigure;
    static readonly Collider[] urti = new Collider[64];
    static readonly RaycastHit[] sotto = new RaycastHit[24];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += Crea;

    static void Crea()
    {
        Tutti.Clear(); Guida = null; riattivaAl = -1; figure = new VillageFigure[0]; prossimeFigure = 0;
        if (!GameObject.Find("Area giocabile")) return;
        var salvati = MorningSave.Loaded?.mezzi;
        foreach (var id in new[] { "apecar", "vespina" })
        {
            var m = new GameObject(id == "apecar" ? "Apecar" : "Vespina").AddComponent<Mezzo>();
            m.Costruisci(id);
            var s = salvati?.FirstOrDefault(x => x.id == id);
            if (s != null) m.Metti(s.pos, s.yaw); else m.Parcheggia();
        }
    }

    public static Salvato[] Stato() => Tutti.Select(m => new Salvato { id = m.Id, pos = m.transform.position, yaw = m.yaw }).ToArray();

    // ---------------------------------------------------------------- costruzione

    internal static Transform Modello(string nome, Transform parent, Vector3 pos)
    {
        var t = new GameObject(nome).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        var prefab = Resources.Load<GameObject>("Models/v5/mezzi/" + nome);
        if (prefab) Instantiate(prefab, t, false);
        return t;
    }

    void Solido(Vector3 centro, Vector3 lati)
    {
        var go = new GameObject("Ingombro");
        go.transform.SetParent(transform, false);
        var box = go.AddComponent<BoxCollider>();
        box.center = centro; box.size = lati;
    }

    void Costruisci(string id)
    {
        Id = id; ape = id == "apecar";
        Tutti.Add(this);
        carrozzeria = new GameObject("Carrozzeria").transform;
        carrozzeria.SetParent(transform, false);
        // coordinate Unity: x = -x dei modelli Python
        var perno = new Vector3(0, .62f, ape ? .98f : .5f);
        Modello(id + "_corpo", carrozzeria, Vector3.zero);
        sterzo = Modello(id + "_sterzo", carrozzeria, perno);
        asseSterzo = new Vector3(0, ape ? .62f : .7f, ape ? -.2f : -.195f).normalized;
        ruote.Add(Modello(id + "_ruota", sterzo, new Vector3(0, .2f, ape ? 1.05f : .62f) - perno));
        if (ape)
        {
            foreach (float x in new[] { -.555f, .555f }) ruote.Add(Modello("apecar_ruota", carrozzeria, new Vector3(x, .2f, -.78f)));
            Modello("apecar_tergi", carrozzeria, new Vector3(-.14f, .952f, 1.1f));
            lancetta = Modello("lancetta", carrozzeria, new Vector3(0, .975f, 1.024f));
            mezzaW = .65f; mezzaL = 1.32f; passo = .9f; occhio = new Vector3(0, 1.38f, .36f);
            Solido(new Vector3(0, .95f, .66f), new Vector3(1.04f, 1.25f, .98f));      // cabina
            Solido(new Vector3(0, .5f, -.58f), new Vector3(1.22f, .06f, 1.36f));      // pianale: ci si posa la merce
            foreach (float x in new[] { -.615f, .615f }) Solido(new Vector3(x, .70f, -.58f), new Vector3(.04f, .36f, 1.34f));
            Solido(new Vector3(0, .70f, -1.26f), new Vector3(1.2f, .36f, .04f));
            Solido(new Vector3(0, .25f, 1.15f), new Vector3(.3f, .5f, .3f));
        }
        else
        {
            ruote.Add(Modello("vespina_ruota", carrozzeria, new Vector3(0, .2f, -.6f)));
            lancetta = Modello("lancetta", sterzo, new Vector3(0, 1.045f, .384f) - perno);
            mezzaW = .32f; mezzaL = .9f; passo = .6f; occhio = new Vector3(0, 1.55f, -.22f);
            Solido(new Vector3(0, .42f, -.35f), new Vector3(.55f, .64f, 1f));
            Solido(new Vector3(0, .6f, .48f), new Vector3(.5f, 1f, .42f));
            Solido(new Vector3(0, .735f, -.84f), new Vector3(.32f, .04f, .4f));       // portapacchi
        }
        var luce = new GameObject("Faro").transform;
        luce.SetParent(ape ? carrozzeria : sterzo, false);
        luce.localPosition = ape ? new Vector3(0, .7f, 1.32f) : new Vector3(0, .955f, .56f) - perno;
        luce.localRotation = Quaternion.Euler(8, 0, 0);
        faro = luce.gameObject.AddComponent<Light>();
        faro.type = LightType.Spot; faro.range = 22; faro.spotAngle = 68; faro.intensity = 14; faro.color = new Color(1, .91f, .72f); faro.enabled = false;

        motore = Sorgente("Motore", Suono.Una(ape ? "mezzi/apecar_motore" : "mezzi/vespina_motore") ?? SuonoMotore(ape ? 46 : 58), true);
        botto = Sorgente("Botto", Suono.Una("mezzi/urto") ?? SuonoBotto(), false);
        tromba = Sorgente("Clacson", Suono.Variante("mezzi/clacson", ape ? 0 : 1) ?? SuonoTromba(ape ? 370 : 440), false);
    }

    AudioSource Sorgente(string nome, AudioClip clip, bool loop)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(transform, false);
        var a = go.AddComponent<AudioSource>();
        Suono.Instrada(a, Canale.Effetti);
        a.clip = clip; a.loop = loop; a.playOnAwake = false;
        a.spatialBlend = .7f; a.minDistance = 2; a.maxDistance = 45; a.rolloffMode = AudioRolloffMode.Linear;
        return a;
    }

    static AudioClip Clip(string nome, float durata, System.Func<float, float> onda)
    {
        const int hz = 22050;
        var d = new float[(int)(hz * durata)];
        for (int i = 0; i < d.Length; i++) d[i] = onda(i / (float)hz);
        var clip = AudioClip.Create(nome, d.Length, 1, hz, false);
        clip.SetData(d, 0);
        return clip;
    }

    // due tempi: uno scoppio per giro, rumore dentro lo scoppio (giri interi in mezzo secondo: il ciclo non schiocca)
    static AudioClip SuonoMotore(int giri)
    {
        var r = new System.Random(giri);
        return Clip("motore", .5f, t =>
        {
            float fase = t * giri % 1, scoppio = Mathf.Exp(-fase * 7);
            return .42f * scoppio * (Mathf.Sin(2 * Mathf.PI * giri * 3 * t) + .6f * ((float)r.NextDouble() - .5f)) + .18f * (fase * 2 - 1);
        });
    }

    static AudioClip SuonoBotto()
    {
        var r = new System.Random(7);
        return Clip("botto", .22f, t => Mathf.Exp(-t * 22) * ((float)r.NextDouble() - .5f + Mathf.Sin(2 * Mathf.PI * 90 * t)) * .6f);
    }

    static AudioClip SuonoTromba(float nota) => Clip("clacson", .45f, t =>
        .25f * Mathf.Min(1, Mathf.Min(t * 60, (.45f - t) * 30)) * (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * nota * t)) * .5f + Mathf.Sin(2 * Mathf.PI * nota * 1.26f * t)));

    // ---------------------------------------------------------------- posa e collisioni

    public void Parcheggia()
    {
        var p = ape ? Consegne.ParcheggioApecar : Consegne.ParcheggioVespina;
        var pos = new Vector3(p[0], Canolo.GroundAt(p[0], p[1]), p[1]);
        if (Terra(pos, pos.y, out float y)) pos.y = y;   // la strada sta un filo sopra il terreno
        Metti(pos, p[2]);
    }

    void Metti(Vector3 pos, float verso)
    {
        yaw = verso; v = 0; pendenza = 0;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0, verso, 0));
        storia.Clear(); storia.Add((pos, verso));
    }

    bool Mio(Collider c) => c.transform.IsChildOf(transform);
    static bool Persona(Collider c) => c is CharacterController || c.GetComponentInParent<VillageFigure>();
    static bool Suolo(Collider c) => c is TerrainCollider || c.name.StartsWith("Suolo") || c.name.StartsWith("Platea") || c.name == "Marciapiedi" || c.GetComponent<Sentiero>();

    // Il piano piu' alto sotto il punto, che non sia un gradino troppo alto.
    bool Terra(Vector3 p, float da, out float y)
    {
        y = float.MinValue;
        int n = Physics.RaycastNonAlloc(new Vector3(p.x, da + 1.2f, p.z), Vector3.down, sotto, 4f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = sotto[i];
            if (h.point.y > da + .45f || h.point.y <= y || Mio(h.collider) || Persona(h.collider) || h.collider.GetComponentInParent<ShopItem>()) continue;
            y = h.point.y;
        }
        return y > float.MinValue;
    }

    bool Libero(Vector3 pos, Quaternion rot)
    {
        int n = Physics.OverlapBoxNonAlloc(pos + rot * new Vector3(0, (Urto.Basso + Urto.Alto) / 2, 0), new Vector3(mezzaW, (Urto.Alto - Urto.Basso) / 2, mezzaL), urti, rot, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = urti[i];
            if (!Mio(c) && !Suolo(c) && !Persona(c) && !c.GetComponentInParent<ShopItem>()) return false;
        }
        var inv = Quaternion.Inverse(rot);
        foreach (var f in figure)
        {
            if (!f || !f.isActiveAndEnabled || f.transform == Passeggera) continue;
            var l = inv * (f.transform.position - pos);
            if (Mathf.Abs(l.x) < mezzaW + .25f && Mathf.Abs(l.z) < mezzaL + .25f && Mathf.Abs(l.y) < 2) return false;
        }
        return true;
    }

    // Prova la posa in (x, z) col verso dato: segue il terreno, rifiuta muri, gradini e pendii oltre il 70%.
    bool Prova(Vector3 xz, float verso)
    {
        var avanti = Quaternion.Euler(0, verso, 0) * Vector3.forward * passo;
        float y = transform.position.y;
        if (!Terra(xz + avanti, y, out float ya) || !Terra(xz - avanti, y, out float yd)) return false;
        // sotto le ruote non si sale piu' di un cordolo: ne' muretti bassi ne' bordi
        var ora = Quaternion.Euler(0, yaw, 0) * Vector3.forward * passo;
        var qui = transform.position;
        if (Terra(qui + ora, y, out float pa) && Urto.Scalino(pa, ya) || Terra(qui - ora, y, out float pd) && Urto.Scalino(pd, yd)) return false;
        float salita = (ya - yd) / (2 * passo);
        if (Mathf.Abs(salita) > .7f) return false;
        var pos = new Vector3(xz.x, (ya + yd) / 2, xz.z);
        var rot = Quaternion.Euler(-Mathf.Atan(salita) * Mathf.Rad2Deg, verso, 0);
        if (!Libero(pos, rot)) return false;
        pendenza = salita; yaw = verso;
        transform.SetPositionAndRotation(pos, rot);
        return true;
    }

    /// <summary>Rimette il mezzo dov'era libero qualche secondo fa (tasto R, o se qualcosa lo ha incastrato).</summary>
    public void Recupera()
    {
        var (pos, verso) = storia.Count > 0 ? storia[0] : (transform.position, yaw);
        Metti(pos, verso);
    }

    // se anche la posa di qualche secondo fa e' occupata, si cerca il primo posto libero li' attorno
    void Disincastra()
    {
        if (Libero(transform.position, transform.rotation)) return;
        for (float r = .25f; r <= 3; r += .25f)
            for (int a = 0; a < 360; a += 45)
            {
                var p = transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                if (!Terra(p, transform.position.y, out float y)) continue;
                p.y = y;
                if (Libero(p, Quaternion.Euler(0, yaw, 0))) { Metti(p, yaw); return; }
            }
    }

    /// <summary>Fermato e rimandato indietro (posti di blocco).</summary>
    public void Respingi(Vector3 pos, float verso) { Metti(pos, verso); rotta = null; }

    // ---------------------------------------------------------------- guida

    void Update()
    {
        if (riattivaAl >= 0 && Time.frameCount >= riattivaAl && Guida == null && WorldAnchors.Player)
        {
            var pi = WorldAnchors.Player.GetComponent<PlayerInteraction>();
            if (pi) pi.enabled = true;
            riattivaAl = -1;
        }
        if (Time.time >= prossimeFigure) { prossimeFigure = Time.time + .5f; figure = FindObjectsByType<VillageFigure>(FindObjectsSortMode.None); }
        if (Time.time >= prossimoCarico) { prossimoCarico = Time.time + .2f; Carica(); }
        if (Guida != this) return;

        float ora = GlobalConfig.Instance.currentHour;
        faro.enabled = ora >= 18 || ora < 7;
        if (FPSController.InputBlocked || Time.timeScale == 0) { motore.volume = 0; return; }

        if (Time.frameCount > salitoAl && Tasti.Giu(Azione.Usa))
        {
            if (Mathf.Abs(v) < 2) { Scendi(true); return; }
            UIKit.Toast("Rallenta per scendere.", 2);
        }
        if (Tasti.Giu(Azione.Ruota)) { Recupera(); UIKit.Toast("Rimesso in strada.", 2); }
        if (Tasti.Giu(Azione.Clacson) || Tasti.Giu(Azione.Salta) && Mathf.Abs(v) < 1) tromba.Play();
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

        bool gas = Tasti.Tenuto(Azione.Avanti), freno = Tasti.Tenuto(Azione.Indietro), mano = Tasti.Tenuto(Azione.Salta);
        float giraInput = (Tasti.Tenuto(Azione.Destra) ? 1 : 0) - (Tasti.Tenuto(Azione.Sinistra) ? 1 : 0);
        if (rotta != null) Autopilota(ref gas, ref freno, ref giraInput);
        Muovi(gas, freno, mano, giraInput, Mathf.Min(Time.deltaTime, .05f));
    }

    void Muovi(bool gas, bool freno, bool mano, float giraInput, float dt)
    {
        var c = GlobalConfig.Instance;
        // in salita l'apecar arranca, la vespina molto meno
        float vmax = (ape ? c.apecarVelocita : c.vespinaVelocita) * Mathf.Clamp(1 - pendenza * (ape ? 3f : 1.5f), .35f, 1.15f);
        float spunto = ape ? c.apecarSpunto : c.vespinaSpunto;
        if (mano) v = Mathf.MoveTowards(v, 0, c.mezziFreno * 1.6f * dt);
        else if (gas) v = Mathf.MoveTowards(v, vmax, (v < 0 ? c.mezziFreno : spunto) * dt);
        else if (freno) v = Mathf.MoveTowards(v, v > .1f ? 0 : -1.6f, (v > .1f ? c.mezziFreno : 1.5f) * dt);   // poi retromarcia, piano
        else v = Mathf.MoveTowards(v, 0, 1.4f * dt);

        // i paesani: si frena per tempo e ci si ferma, mai addosso
        float dir = v > .05f ? 1 : v < -.05f ? -1 : 0;
        if (dir != 0)
            foreach (var f in figure)
            {
                if (!f || !f.isActiveAndEnabled || f.transform == Passeggera) continue;
                var l = transform.InverseTransformPoint(f.transform.position);
                float avanti = l.z * dir - mezzaL;
                if (Mathf.Abs(l.x) > mezzaW + .45f || l.z * dir <= 0 || Mathf.Abs(l.y) > 2) continue;
                v = dir * Mathf.Min(Mathf.Abs(v), Mathf.Sqrt(2 * c.mezziFreno * Mathf.Max(0, avanti - .6f)));
            }

        sterzoAngolo = Mathf.MoveTowards(sterzoAngolo, giraInput * 28, 110 * dt);
        manetta = Mathf.MoveTowards(manetta, gas ? 1 : 0, 4 * dt);
        if (!Libero(transform.position, transform.rotation)) { Recupera(); Disincastra(); return; }

        float imbardata = sterzoAngolo / 28 * (ape ? 65 : 90) * Mathf.Clamp(v / 2.5f, -1, 1);
        int passi = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(v) * dt / .2f));
        for (int i = 0; i < passi && (v != 0 || imbardata != 0); i++)
        {
            float nuovo = yaw + imbardata * dt / passi;
            var p = transform.position + Quaternion.Euler(0, nuovo, 0) * Vector3.forward * (v * dt / passi);
            if (Prova(p, nuovo) || Prova(transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (v * dt / passi), yaw) || Mathf.Abs(v) < 1.5f && Prova(transform.position, nuovo)) continue;
            // di sbieco contro un muro si scivola lungo il muro, perdendo un po' di velocita'
            var qui = transform.position;
            float striscio = Urto.Scivola(qui.x, qui.z, yaw, v * dt / passi, (x, z, verso) => Prova(new Vector3(x, qui.y, z), verso));
            if (striscio > 0) { v *= 1 - (1 - striscio) * dt / passi * 3; continue; }
            if (Mathf.Abs(v) > 1) botto.Play();
            v = -v * .25f;   // piccolo rimbalzo
            break;
        }
        if (Time.time >= prossimaStoria)
        {
            prossimaStoria = Time.time + 1;
            if (storia.Count == 0 || (storia[storia.Count - 1].pos - transform.position).sqrMagnitude > 1) storia.Add((transform.position, yaw));
            if (storia.Count > 5) storia.RemoveAt(0);
        }

        // ruote, sterzo, lancetta, piega, motore
        giro += v * dt / .2f * Mathf.Rad2Deg;
        foreach (var r in ruote) r.localRotation = Quaternion.Euler(giro, 0, 0);
        sterzo.localRotation = Quaternion.AngleAxis(sterzoAngolo, asseSterzo);
        float frazione = Mathf.Abs(v) / (ape ? c.apecarVelocita : c.vespinaVelocita);
        lancetta.localRotation = Quaternion.Euler(0, 0, 120 - 200 * Mathf.Clamp01(frazione));   // 0 km/h a sinistra
        carrozzeria.localRotation = ape ? Quaternion.identity : Quaternion.Euler(0, 0, Piega);
        motore.pitch = .75f + frazione * 1.1f + (gas ? .12f : 0);
        motore.volume = c.motoreVolume * (gas ? 1 : .7f);
    }

    float Piega => ape ? 0 : -sterzoAngolo / 28 * Mathf.Clamp01(Mathf.Abs(v) / GlobalConfig.Instance.vespinaVelocita) * 16;

    // ---------------------------------------------------------------- salire, guardare, scendere

    public override string Prompt => ape ? "Sali sull'apecar" : "Sali sulla vespina";
    public override bool CanInteract => Guida == null;
    public override void Interact() => Sali();

    // le manopole nel riferimento del mezzo a sterzo dritto (vedi mezzi_nuova.py)
    Vector3 Manopola(int s) => ape ? new Vector3(.29f * s, .945f, .825f) : new Vector3(.33f * s, .995f, .365f);

    /// <summary>Dove stringe la mano (-1 sinistra, 1 destra): la manopola, che gira col manubrio.</summary>
    internal Vector3 Impugnatura(int s) => sterzo.TransformPoint(Manopola(s) - sterzo.localPosition);

    /// <summary>La spalla del guidatore: sul busto, che accompagna la manopola quando si sterza.</summary>
    internal Vector3 Spalla(int s)
    {
        float avanti = carrozzeria.InverseTransformPoint(Impugnatura(s)).z - Manopola(s).z;
        return carrozzeria.TransformPoint(occhio + new Vector3(.22f * s, -.32f, .14f + avanti * .6f));
    }

    /// <summary>Rotazione del polso destro col gas.</summary>
    internal Quaternion Gas => Quaternion.AngleAxis(-28 * manetta, sterzo.right);

    public void Sali()
    {
        if (Guida != null) return;
        Suono.Fai("mezzi/sali_scendi", transform.position, 1, 8);
        player = WorldAnchors.Player;
        var pi = player.GetComponent<PlayerInteraction>();
        if (pi.IsHoldingItem()) return;
        Guida = this;
        salitoAl = Time.frameCount; riattivaAl = -1;
        pi.enabled = false;
        PlayerInteraction.Looking = null;
        player.GetComponent<FPSController>().enabled = false;
        salitaDa = player.position;
        player.GetComponent<CharacterController>().enabled = false;
        camera_ = pi.playerCamera.transform;
        camLocale = camera_.localPosition;
        vicinoPrima = pi.playerCamera.nearClipPlane;
        pi.playerCamera.nearClipPlane = .08f;
        sguardoX = 0; sguardoY = 12; fermo = 0;
        ultimaPosa = player.position;
        motore.volume = 0; motore.Play();
        Posa();
        UIKit.Toast($"{Tasti.Nome(Azione.Avanti)} gas · {Tasti.Nome(Azione.Indietro)} freno e retro · {Tasti.Nome(Azione.Sinistra)}/{Tasti.Nome(Azione.Destra)} sterzo · {Tasti.Nome(Azione.Salta)} freno a mano · {Tasti.Nome(Azione.Clacson)} clacson · {Tasti.Nome(Azione.Ruota)} rimetti in strada · {Tasti.Nome(Azione.Usa)} scendi" + (ape ? Giro.Promemoria() : ""), 7);
    }

    void LateUpdate()
    {
        if (Guida != this) return;
        // qualcun altro ha spostato il giocatore (cena, risveglio): si scende li' dov'e' stato messo
        if ((player.position - ultimaPosa).sqrMagnitude > .04f) { Scendi(false); return; }
        if (!FPSController.InputBlocked && Cursor.lockState == CursorLockMode.Locked && Time.timeScale > 0)
        {
            float x = Input.GetAxis("Mouse X") * 2 * Opzioni.Sensibilita, y = Input.GetAxis("Mouse Y") * 2 * Opzioni.Sensibilita * Opzioni.VersoY;
            fermo = Mathf.Abs(x) + Mathf.Abs(y) > .05f ? 0 : fermo + Time.deltaTime;
            sguardoX = Mathf.Clamp(sguardoX + x, -120, 120);
            sguardoY = Mathf.Clamp(sguardoY - y, -35, 55);
            if (fermo > 1.5f)   // ritorno morbido in avanti
            {
                float k = 1 - Mathf.Exp(-2.5f * Time.deltaTime);
                sguardoX = Mathf.Lerp(sguardoX, 0, k);
                sguardoY = Mathf.Lerp(sguardoY, 12, k);
            }
        }
        Posa();
    }

    // La testa sta ferma sul sedile: segue il verso del mezzo, niente dondolio.
    void Posa()
    {
        var rot = Quaternion.Euler(0, yaw + sguardoX, 0);
        player.SetPositionAndRotation(transform.TransformPoint(occhio) - rot * camLocale, rot);
        camera_.localRotation = Quaternion.Euler(sguardoY, 0, Piega * GlobalConfig.Instance.mezziInclinazioneVisuale);
        ultimaPosa = player.position;
    }

    public void Scendi(bool sposta)
    {
        if (Guida != this) return;
        Suono.Fai("mezzi/sali_scendi", transform.position, 1, 8);
        Guida = null; rotta = null; v = 0; sterzoAngolo = 0; manetta = 0;
        sterzo.localRotation = Quaternion.identity;
        carrozzeria.localRotation = Quaternion.identity;
        motore.Stop(); faro.enabled = false;
        var cc = player.GetComponent<CharacterController>();
        camera_.GetComponent<Camera>().nearClipPlane = vicinoPrima;
        if (sposta)
        {
            var dove = PostoPerScendere(cc.radius);
            cc.enabled = false;
            player.SetPositionAndRotation(dove, Quaternion.Euler(0, yaw, 0));
        }
        cc.enabled = true;
        var fps = player.GetComponent<FPSController>();
        fps.enabled = true;
        fps.ResetView();
        riattivaAl = Time.frameCount + 1;   // la E di adesso non deve far risalire
    }

    Vector3 PostoPerScendere(float raggio)
    {
        var rot = Quaternion.Euler(0, yaw, 0);
        var posti = new List<Vector3> { new Vector3(-mezzaW - .65f, 0, 0), new Vector3(mezzaW + .65f, 0, 0), new Vector3(-mezzaW - .65f, 0, -.9f),
            new Vector3(mezzaW + .65f, 0, -.9f), new Vector3(0, 0, -mezzaL - .7f), new Vector3(0, 0, mezzaL + .7f) };
        for (float r = 2; r <= 4; r += 1)
            for (int a = 0; a < 360; a += 45) posti.Add(Quaternion.Euler(0, a, 0) * Vector3.forward * r);
        foreach (var locale in posti)
        {
            var p = transform.position + rot * locale;
            if (!Terra(p, transform.position.y, out float y)) continue;
            p.y = y + .02f;
            if (Physics.CheckCapsule(p + Vector3.up * (raggio + .12f), p + Vector3.up * (1.8f - raggio), raggio, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (Physics.Linecast(transform.position + Vector3.up, p + Vector3.up, 1 << 2, QueryTriggerInteraction.Ignore)) continue;   // mai oltre un muro
            return p;
        }
        return salitaDa;
    }

    // ---------------------------------------------------------------- carico

    bool Sopra(Vector3 mondo)
    {
        var p = transform.InverseTransformPoint(mondo);
        return ape ? Mathf.Abs(p.x) < .6f && p.y > .45f && p.y < 1.2f && p.z > -1.26f && p.z < .1f
                   : Mathf.Abs(p.x) < .2f && p.y > .72f && p.y < 1.1f && p.z > -1.06f && p.z < -.63f;
    }

    public IEnumerable<ShopItem> Merce => ShopItem.All.Where(i => i && i.transform.IsChildOf(transform));
    public int Capienza => ape ? Consegne.Cassone : Consegne.Portapacchi;

    /// <summary>La merce sul mezzo non e' in vendita.</summary>
    public static bool Carico(ShopItem i) => i.transform.parent && i.GetComponentInParent<Mezzo>();

    /// <summary>Il punto sta su un cassone o un portapacchi gia' pieno.</summary>
    public static bool Pieno(Vector3 p) => Tutti.Any(m => m && m.Sopra(p) && m.Merce.Count() >= m.Capienza);

    /// <summary>Posa un prodotto nuovo nel cassone (ritiro dal fornitore). False se non c'e' posto.</summary>
    public bool Aggiungi(Product p)
    {
        if (Merce.Count() >= Capienza) return false;
        for (int k = 0; k < 2 * Capienza; k++)
        {
            // 4 x 4 posti sul pianale, poi un secondo strato
            var locale = ape ? new Vector3(-.43f + .29f * (k % 4), .535f + .3f * (k / 16), -1.08f + .32f * (k / 4 % 4)) : new Vector3(0, .76f, -.84f);
            var pos = transform.TransformPoint(locale);
            if (ape && Merce.Any(i => (i.transform.position - pos - Vector3.up * .14f).sqrMagnitude < .045f)) continue;
            var item = ShopItem.Spawn(p, pos);
            item.transform.rotation = transform.rotation;
            item.SetPrice(GameState.Current.PriceFor(p));
            item.OnPlace();
            Fissa(item);
            return true;
        }
        return false;
    }

    void Fissa(ShopItem item)
    {
        item.transform.SetParent(carrozzeria, true);
        item.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.None;
    }

    // Cio' che e' posato sul mezzo gli diventa solidale; cio' che si riprende in mano torna libero.
    void Carica()
    {
        foreach (var item in ShopItem.All)
        {
            var rb = item.GetComponent<Rigidbody>();
            if (item.isBeingHeld || item.transform.parent != null || !Sopra(item.transform.position))
            {
                // ripreso in mano o tolto dal mezzo: torna la fisica di sempre
                if (rb.interpolation == RigidbodyInterpolation.None && (item.isBeingHeld || item.transform.parent == null))
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                continue;
            }
            if (!item.isPlaced)
            {
                if (rb.linearVelocity.sqrMagnitude > .05f) continue;   // lanciato: si aspetta che si fermi
                item.OnPlace();
            }
            Fissa(item);
        }
    }

    // ---------------------------------------------------------------- prove

    /// <summary>Per le prove in Play: sale sul mezzo ("apecar" o "vespina") e lo guida da solo lungo i punti (x, z).</summary>
    public static bool GuidaLungo(string id, params Vector2[] punti)
    {
        var m = Tutti.FirstOrDefault(x => x.Id == id);
        if (!m || punti.Length == 0) return false;
        if (Guida == null) m.Sali();
        if (Guida != m) return false;
        m.rotta = punti; m.tappa = 0;
        return true;
    }

    void Autopilota(ref bool gas, ref bool freno, ref float gira)
    {
        var verso = new Vector3(rotta[tappa].x - transform.position.x, 0, rotta[tappa].y - transform.position.z);
        if (verso.magnitude < 2)
        {
            Debug.Log($"{name}: tappa {tappa} raggiunta in {transform.position}");
            if (++tappa >= rotta.Length) { rotta = null; gas = false; freno = false; gira = 0; return; }
            return;
        }
        float angolo = Vector3.SignedAngle(Quaternion.Euler(0, yaw, 0) * Vector3.forward, verso, Vector3.up);
        gira = Mathf.Clamp(angolo / 25, -1, 1);
        gas = v < Mathf.Lerp(5, 2, Mathf.Abs(angolo) / 60);
        freno = !gas && v > 3 && Mathf.Abs(angolo) > 45;
    }

    void OnDestroy()
    {
        Tutti.Remove(this);
        if (Guida == this) Guida = null;
    }
}
