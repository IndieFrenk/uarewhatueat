using System.Linq;
using UnityEngine;

/// <summary>Mette Giulia e i bambini dove stanno a quest'ora, il cartello «CHIUSO» sulla porta e il barattolo del lievito.</summary>
public class GiornataGiulia : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(GiornataGiulia)).AddComponent<GiornataGiulia>();

    readonly GameObject[] bambini = new GameObject[Giulia.Bambini.Length];
    GameObject corda;
    Daughter figlia;
    int giorno = -1;
    GamePhase fase;

    void Start()
    {
        var casa = WorldAnchors.HomeSpawn;
        var strada = WorldAnchors.ShopEntrance.position;
        for (int i = 0; i < bambini.Length; i++)
        {
            var b = Giulia.Bambini[i];
            bambini[i] = new GameObject("Bambino " + b.Nome);
            bambini[i].transform.position = strada + new Vector3(2f + i * .7f, 0, -2f - i % 2);
            VillageFigure.Build(bambini[i], new Villager { Id = "bimbo" + i, Name = b.Nome }, true);
        }
        corda = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // ripiego: una corda abbandonata
        corda.name = "Corda per saltare";
        Destroy(corda.GetComponent<Collider>());
        corda.transform.SetPositionAndRotation(strada + new Vector3(2.4f, .02f, -2.6f), Quaternion.Euler(0, 30, 90));
        corda.transform.localScale = new Vector3(.02f, .5f, .02f);

        var porta = WorldBuilder.Group("Cartello chiuso", transform);
        porta.position = strada + Vector3.up * 1.4f;
        CounterSpot.Add(porta, Vector3.zero, new Vector3(.4f, .3f, .2f),
            () => Giulia.PuoChiudere(GameState.Current) ? "Gira il cartello: CHIUSO" : "", Chiedi);

        var barattolo = WorldBuilder.Group("Barattolo del lievito", transform);
        barattolo.position = casa.position + casa.forward * 1.2f + Vector3.up;
        CounterSpot.Add(barattolo, Vector3.zero, new Vector3(.2f, .3f, .2f),
            () => Giulia.LievitoDaCurare(GameState.Current) ? "Rinfresca il lievito" : "",
            () => { if (Giulia.CuraLievito(GameState.Current)) { Braccia.Fai(Gesto.Posa, barattolo.position); UIKit.Toast("Un po' d'acqua, un po' di farina."); } });
    }

    static void Chiedi()
    {
        if (!Giulia.PuoChiudere(GameState.Current)) return;
        UIKit.Choices("Il cartello", "Chiudi adesso e passi il pomeriggio con Giulia. Da qui a domani non vendi più niente.",
            new[] { "Chiudi la bottega", "Resta aperto" }, i =>
            {
                UIKit.CloseMenu();
                if (i != 0 || !Giulia.Chiudi(GameState.Current)) return;
                Braccia.Fai(Gesto.Tocca, WorldAnchors.ShopEntrance.position + Vector3.up * 1.4f);
                // nessun cliente nuovo: chi è dentro finisce o se ne va
                if (GlobalConfig.Instance) GlobalConfig.Instance.isShopOpen = false;
                Scegli();
            }, UIKit.Page.Book, UIKit.CloseMenu);
    }

    /// <summary>La scelta di cosa fare con lei. Serve anche la sera, al posto del bar o dell'ex cinema.</summary>
    public static void Scegli(System.Action fine = null)
    {
        var s = GameState.Current;
        var possibili = Giulia.Tutte.Where(a => !a.Cucina || Giulia.Manca(s, a.Id) == null).ToArray();
        UIKit.Choices("Con Giulia", "«Davvero hai chiuso? Allora cosa facciamo?»", possibili.Select(a => a.Nome).ToArray(), i =>
        {
            UIKit.CloseMenu();
            CucinaInsieme.Avvia(possibili[i].Id, fine);
        }, UIKit.Page.Book, () => { UIKit.CloseMenu(); fine?.Invoke(); });
    }

    void Update()
    {
        var s = GameState.Current;
        if (s == null || (s.Day == giorno && s.Phase == fase)) return;
        giorno = s.Day; fase = s.Phase;
        var posto = Giulia.Dove(s.Day, s.Phase);
        bool giorni = s.Phase != GamePhase.Night && s.Phase != GamePhase.Evening && s.Phase != GamePhase.Bar;
        for (int i = 0; i < bambini.Length; i++) bambini[i].SetActive(giorni && s.Day <= Giulia.Bambini[i].Ultimo
            && !(s.Day <= Giulia.UltimoGiornoScuola && s.Phase == GamePhase.ShopMorning));
        corda.SetActive(s.Day > Giulia.Bambini[1].Ultimo);

        if (!figlia) figlia = FindAnyObjectByType<Daughter>();
        if (!figlia || s.Daughter == null || s.Daughter.Taken) return;
        bool qui = posto != Giulia.Posto.Scuola;
        foreach (var r in figlia.GetComponentsInChildren<Renderer>(true)) r.enabled = qui;
        foreach (var c in figlia.GetComponentsInChildren<Collider>(true)) c.enabled = qui;
        var casa = WorldAnchors.HomeSpawn;
        figlia.transform.position = posto == Giulia.Posto.Bottega ? WorldAnchors.ShopSpawn.position + new Vector3(-1f, 0, .5f)
            : posto == Giulia.Posto.Strada ? WorldAnchors.ShopEntrance.position + new Vector3(1.4f, 0, -2.4f)
            : casa.position + new Vector3(-1.5f, 0, 1.8f);
        if (posto == Giulia.Posto.Strada && Giulia.Traccia(s.Day) is string traccia) UIKit.Toast(traccia, 6f, true);
        if (s.Phase == GamePhase.ShopMorning && posto == Giulia.Posto.Scuola) Accompagna();
    }

    // ponytail: l'accompagnamento è una scelta con una riga; il tragitto vero quando i mezzi porteranno un passeggero
    static void Accompagna()
    {
        var s = GameState.Current;
        if (UIKit.MenuOpen || s.Clues.Contains($"scuola:{s.Day}")) return;
        string[] come = { "A piedi", "In vespina", "In apecar", "Va da sola" };
        string[] lei = { "«Mi tieni la mano fino al cancello?»", "«Suona il clacson!»", "«Dietro sto come le casse.»" };
        UIKit.Choices("La scuola", "Giulia ha già lo zaino in spalla.", come, i =>
        {
            UIKit.CloseMenu();
            if (!s.Clues.Add($"scuola:{s.Day}") || i >= lei.Length) return;
            s.Daughter.Fiducia = Fede.Limita(s.Daughter.Fiducia + .01f, 0, 1);
            UIKit.Toast("Giulia: " + lei[i], 5f);
        }, UIKit.Page.Book, UIKit.CloseMenu);
    }
}
