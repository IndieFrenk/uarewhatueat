using System.Linq;
using UnityEngine;

/// <summary>Mette Giulia e i bambini dove stanno a quest'ora (quando non è per mano) e il barattolo del lievito.</summary>
public class GiornataGiulia : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(GiornataGiulia)).AddComponent<GiornataGiulia>();

    readonly GameObject[] bambini = new GameObject[Giulia.Bambini.Length];
    GameObject corda;
    Daughter figlia;
    int giorno = -1;
    GamePhase fase;
    Giulia.Posto posto = (Giulia.Posto)(-1);
    GameObject cartella;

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
        corda.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(.72f, .6f, .42f)); // il materiale delle primitive nella build non c'è: viola

        var barattolo = WorldBuilder.Group("Barattolo del lievito", transform);
        barattolo.position = casa.position + casa.forward * 1.2f + Vector3.up;
        CounterSpot.Add(barattolo, Vector3.zero, new Vector3(.2f, .3f, .2f),
            () => Giulia.LievitoDaCurare(GameState.Current) ? "Rinfresca il lievito" : "",
            () => { if (Giulia.CuraLievito(GameState.Current)) { Suono.Fai("casa/barattolo", barattolo.position, 1, 3); Braccia.Fai(Gesto.Posa, barattolo.position); UIKit.Toast("Un po' d'acqua, un po' di farina."); } });
    }

    /// <summary>Cosa fare con lei, quando si è a casa e la bottega è chiusa (si chiede a lei).</summary>
    public static void Scegli(System.Action fine = null, System.Action inizia = null)
    {
        var s = GameState.Current;
        var possibili = Giulia.Tutte.Where(a => !a.Cucina || Giulia.Manca(s, a.Id) == null).ToArray();
        UIKit.Choices("Con Giulia", "«Davvero hai chiuso? Allora cosa facciamo?»", possibili.Select(a => a.Nome).ToArray(), i =>
        {
            UIKit.CloseMenu();
            inizia?.Invoke();
            CucinaInsieme.Avvia(possibili[i].Id, fine);
        }, UIKit.Page.Book, () => { UIKit.CloseMenu(); fine?.Invoke(); });
    }

    void Update()
    {
        var s = GameState.Current;
        if (s == null) return;
        if (cartella) cartella.SetActive(Giornata.AspettaScuola(s));
        var dove = Giornata.DoveGiulia(s);
        // lasciata in giro la sera: quando rientri è già a casa
        bool rientra = figlia && !PerMano.Tenuta && Giornata.Serale(s.Phase) && ScenaViva.Dentro(Luogo.Casa)
            && GameFlow.LuogoDi(figlia.transform.position) != Luogo.Casa;
        if (s.Day == giorno && s.Phase == fase && dove == posto && !rientra) return;
        giorno = s.Day; fase = s.Phase; posto = dove;
        bool giorni = s.Phase != GamePhase.Night && s.Phase != GamePhase.Evening && s.Phase != GamePhase.Bar;
        for (int i = 0; i < bambini.Length; i++) bambini[i].SetActive(giorni && s.Day <= Giulia.Bambini[i].Ultimo
            && !(s.Day <= Giulia.UltimoGiornoScuola && s.Phase == GamePhase.ShopMorning));
        corda.SetActive(s.Day > Giulia.Bambini[1].Ultimo);

        if (!figlia) figlia = FindAnyObjectByType<Daughter>();
        if (!figlia) { giorno = 0; return; } // nel prologo non c'è: si riprova
        if (s.Daughter == null || s.Daughter.Taken) return;
        if (!cartella)
        {
            cartella = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cartella.name = "Cartella";
            Destroy(cartella.GetComponent<Collider>());
            cartella.transform.SetParent(figlia.transform, false);
            cartella.transform.localPosition = new Vector3(0, .72f, -.15f);
            cartella.transform.localScale = new Vector3(.22f, .24f, .09f);
            cartella.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(.16f, .28f, .42f));
        }
        bool qui = posto != Giulia.Posto.Scuola;
        foreach (var r in figlia.GetComponentsInChildren<Renderer>(true)) r.enabled = qui;
        foreach (var c in figlia.GetComponentsInChildren<Collider>(true)) c.enabled = qui;
        if (PerMano.Tenuta) return;
        PerMano.Raddrizza();
        var casa = WorldAnchors.HomeSpawn;
        figlia.transform.position = posto == Giulia.Posto.Bottega ? WorldAnchors.ShopSpawn.position + new Vector3(-1f, 0, .5f)
            : posto == Giulia.Posto.Strada ? WorldAnchors.ShopEntrance.position + new Vector3(1.4f, 0, -2.4f)
            : casa.position + (s.Phase == GamePhase.Night ? new Vector3(7.2f, 0, 1.05f) : new Vector3(-1.5f, 0, 1.8f)); // di notte ai piedi del lettino, in camera
        if (posto == Giulia.Posto.Strada && Giulia.Traccia(s.Day) is string traccia) UIKit.Toast(traccia, 6f, true);
    }
}
