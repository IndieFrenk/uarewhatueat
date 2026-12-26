using UnityEngine;

/// <summary>
/// Le cose che si toccano per mandare avanti la giornata: cartello e interruttore della bottega,
/// cucina, tavola, letto, sedia e panchine (seduti, tenendo T il tempo passa).
/// </summary>
public sealed class Cose : MonoBehaviour
{
    const float PortaX = WorldBuilder.DoorX;
    public static bool Seduto { get; private set; }
    public static bool PassaIlTempo => Seduto && Tasti.Tenuto(Azione.Tempo);

    static readonly Color Carta = new Color(.93f, .89f, .78f);
    readonly TextMesh[] scritte = new TextMesh[2];
    static int sedutoAl;
    Collider cucina, tavola, mia;
    static Sedia sedia; // quella scostata per sedersi

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => { Seduto = alPosto = false; new GameObject(nameof(Cose)).AddComponent<Cose>(); };

    static GameState S => GameState.Current;
    static float Ora => GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f;

    void Start()
    {
        // il cartello sulla porta: uno da fuori, uno da dentro
        Cartello(0, new Vector3(PortaX + .22f, 1.5f, -.24f), 0);
        Cartello(1, new Vector3(PortaX + .22f, 1.5f, .03f), 180);
        var interruttore = Punto("Interruttore", new Vector3(PortaX + .72f, 1.3f, .03f));
        CounterTools.Part(interruttore, "Placca", Vector3.zero, new Vector3(.09f, .13f, .02f), Carta);
        CounterSpot.Add(interruttore, Vector3.zero, new Vector3(.16f, .2f, .12f),
            () => LuceAccesa ? "Spegni la luce" : "Accendi la luce", () => { Suono.Fai("casa/interruttore", interruttore.position, 1, 5); Luce(!LuceAccesa); });

        Vector3 casa = Regia.Casa;
        cucina = CounterSpot.Add(Punto("Cucina", casa + new Vector3(2, 1.05f, 4.3f)), Vector3.zero, new Vector3(1.6f, .4f, .5f),
            () => Colazione ? "Prepara la colazione a Giulia" : !Giornata.Serale(S.Phase) || Giornata.Cenato(S) || S.Day >= GameState.LastDay ? null
                : Giornata.GiuliaDorme(Ora, GameFlow.Campana, PerMano.Tenuta) ? "Giulia dorme già" : "Prepara la cena",
            () =>
            {
                if (Colazione) GameFlow.Io.Colazione();
                else if (Giornata.GiuliaDorme(Ora, GameFlow.Campana, PerMano.Tenuta)) UIKit.Toast("Dorme con la coperta fino al naso. La cena è rimasta da fare.");
                else GameFlow.Io.Cena();
            }).GetComponent<Collider>();
        tavola = CounterSpot.Add(Punto("Tavola", casa + new Vector3(4.5f, .95f, 3.2f)), Vector3.zero, new Vector3(1.5f, .25f, .95f),
            () => S.Day >= GameState.LastDay && S.Phase == GamePhase.Morning ? "Siediti a tavola" : null,
            () => GameFlow.Io.ATavola()).GetComponent<Collider>();
        CounterSpot.Add(Punto("Letto", casa + new Vector3(9.3f, .65f, 1.1f)), Vector3.zero, new Vector3(1.45f, .45f, 2.1f),
            () => Giornata.Serale(S.Phase) && S.Day < GameState.LastDay ? "Vai a letto" : null,
            () => GameFlow.Io.Letto());

        // il capotavola a est è il tuo; a ovest ci si siede a pranzo (PranzoScena)
        mia = Panca(Punto("Sedia di casa", casa + new Vector3(5.6f, .6f, 3.2f)), Vector3.zero, new Vector3(.5f, .7f, .5f), casa + new Vector3(5.6f, .55f, 3.2f), 270).GetComponent<Collider>();
        foreach (var posto in VillageRoutine.Spots.Values)
            if (posto.Id.StartsWith("panchina") || posto.Id.StartsWith("sagrato_panca"))
                Sedile("Panchina " + posto.Id, new Vector3(posto.X, VillageDay.Ground(posto.X, posto.Z, Canolo.GroundAt(posto.X, posto.Z)) + .5f, posto.Z));
    }

    // la mattina, finché Giulia è in casa
    static bool Colazione => S.Phase == GamePhase.Morning && S.Day < GameState.LastDay && !Servizio.ColazioneFatta(S)
        && Giornata.DoveGiulia(S) == Giulia.Posto.Casa && !PerMano.Tenuta;

    Transform Punto(string nome, Vector3 pos)
    {
        var t = WorldBuilder.Group(nome, transform);
        t.position = pos;
        return t;
    }

    void Cartello(int i, Vector3 pos, float yaw)
    {
        var t = Punto("Cartello della porta", pos);
        t.rotation = Quaternion.Euler(0, yaw, 0);
        CounterTools.Part(t, "Cartoncino", Vector3.zero, new Vector3(.34f, .18f, .015f), Carta);
        scritte[i] = CounterTools.Display(t, new Vector3(0, 0, -.012f), .0075f);
        CounterSpot.Add(t, new Vector3(0, 0, -.03f), new Vector3(.38f, .24f, .06f),
            () => Giornata.Cartello(S.Phase, GlobalConfig.Instance.isShopOpen, S.Day) == null && Giornata.BottegaAperta(S.Day, S.Phase) ? null
                : GlobalConfig.Instance.isShopOpen ? "Gira il cartello: CHIUSO" : "Gira il cartello: APERTO",
            () => GameFlow.Io.GiraCartello()).ConOggetto = true;
    }

    static bool LuceAccesa => WorldAnchors.ShopLights != null && WorldAnchors.ShopLights.Length > 0 && WorldAnchors.ShopLights[0].enabled;

    public static void Luce(bool accesa)
    {
        if (WorldAnchors.ShopLights == null) return;
        foreach (var l in WorldAnchors.ShopLights) if (l) l.enabled = accesa;
    }

    void Sedile(string nome, Vector3 pos) =>
        CounterSpot.Add(Punto(nome, pos), Vector3.zero, new Vector3(.8f, .5f, .8f), () => Seduto ? null : "Siediti", () =>
        {
            Seduto = true; sedutoAl = Time.frameCount;
            Fps(true);
            UIKit.Toast($"Seduto. Tieni premuto {Tasti.Nome(Azione.Tempo)} per far passare il tempo; muoviti per alzarti.", 5f);
        });

    static Vector3 inPiedi; // da dove ci si è seduti: ci si rialza lì
    static bool alPosto;
    static readonly Collider[] vicini = new Collider[8];

    static bool Occupato(Vector3 posto)
    {
        int n = Physics.OverlapSphereNonAlloc(posto + Vector3.up * .5f, .2f, vicini, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            var f = vicini[i].GetComponentInParent<VillageFigure>();
            if (f && !f.GetComponent<PerMano>()) return true;
        }
        return false;
    }

    /// <summary>Un posto vero (panca, sedia): ci si siede sopra e si guarda dove si vuole. suo = il posto di Giulia, se è per mano.</summary>
    internal static CounterSpot Panca(Transform t, Vector3 centro, Vector3 misura, Vector3 mio, float yaw, Vector3? suo = null) =>
        CounterSpot.Add(t, centro, misura,
            () => Seduto || Occupato(mio) || suo is Vector3 l && PerMano.Tenuta && Occupato(l) ? null : suo != null && PerMano.Tenuta ? "Sedetevi" : "Siediti",
            () => Siedi(mio, yaw, suo));

    internal static void Siedi(Vector3 mio, float yaw, Vector3? suo)
    {
        var p = WorldAnchors.Player; var cam = Camera.main;
        if (Seduto || !p || !cam) return;
        Suono.Fai("persone/siediti");
        sedia = Sedia.Vicina(mio);
        if (sedia) { sedia.Scosta(); mio = new Vector3(sedia.Scostata.x, mio.y, sedia.Scostata.z); }
        inPiedi = p.position;
        alPosto = Seduto = true;
        sedutoAl = Time.frameCount;
        Fps(true);
        p.GetComponent<CharacterController>().enabled = false;
        p.position += mio + Vector3.up * .72f - cam.transform.position;
        p.rotation = Quaternion.Euler(0, yaw, 0);
        p.GetComponent<FPSController>().ResetView();
        if (suo is Vector3 lei && PerMano.Tenuta) PerMano.Siede(lei, yaw);
        UIKit.Toast($"Muoviti per alzarti. Tenendo {Tasti.Nome(Azione.Tempo)} il tempo passa.", 4f);
    }

    static void Alzati()
    {
        Suono.Fai("persone/alzati");
        Seduto = false;
        Fps(false);
        if (sedia) sedia.Rimetti();
        if (!alPosto) return;
        alPosto = false;
        var p = WorldAnchors.Player;
        if (!p) return;
        p.position = inPiedi;
        p.GetComponent<CharacterController>().enabled = true;
        Physics.SyncTransforms();
        PerMano.InPiedi();
    }

    static void Fps(bool seduto)
    {
        var fps = WorldAnchors.Player ? WorldAnchors.Player.GetComponent<FPSController>() : null;
        if (fps) fps.Seduto = seduto;
    }

    void Update()
    {
        cucina.enabled = tavola.enabled = mia.enabled = !PranzoScena.InCorso && !PranzoScena.Mangiato; // a pranzo si toccano i piatti
        foreach (var t in scritte)
            if (t)
            {
                bool aperto = GlobalConfig.Instance.isShopOpen;
                t.text = aperto ? "APERTO" : "CHIUSO";
                t.color = aperto ? new Color(.1f, .35f, .15f) : new Color(.55f, .1f, .08f);
            }
        if (Seduto && Time.frameCount > sedutoAl
            && (Regia.InScena || Tasti.SiMuove))
            Alzati();
    }
}
