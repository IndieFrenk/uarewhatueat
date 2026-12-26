using UnityEngine;

/// <summary>La vetrina: si posa un prodotto nel cestone davanti al vetro e i clienti lo cercano di più. A mani vuote si riprende.</summary>
public sealed class Vetrina : MonoBehaviour
{
    static readonly Vector3 Cestone = new Vector3(5.16f, 1.17f, .24f);
    GameObject esposto;
    string mostrato;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(Vetrina)).AddComponent<Vetrina>();

    static Registro R => GameState.Current.Registro;
    static PlayerInteraction Mani => WorldAnchors.Player ? WorldAnchors.Player.GetComponent<PlayerInteraction>() : null;

    void Start()
    {
        var t = WorldBuilder.Group("Vetrina", transform);
        t.position = Cestone;
        CounterSpot.Add(t, new Vector3(0, .02f, 0), new Vector3(.76f, .62f, .56f), Etichetta, Usa).ConOggetto = true;
    }

    static string Etichetta()
    {
        var tenuto = Mani && Mani.IsHoldingItem() ? Mani.GetHeldItem().Product : null;
        if (tenuto != null) return R.Vetrina == null ? "Metti in vetrina" : null;
        return R.Vetrina == null ? "Vetrina vuota: porta qui un prodotto" : "Togli dalla vetrina: " + Catalog.Get(R.Vetrina).Name;
    }

    static void Usa()
    {
        var mani = Mani;
        if (!mani) return;
        if (mani.IsHoldingItem())
        {
            var i = mani.GetHeldItem();
            if (i.Product == null || R.Vetrina != null) return;
            if (i.Freschezza == Freschezza.Scaduto) { UIKit.Toast("È andato a male."); return; }
            R.Vetrina = i.productId;
            R.VetrinaArrivo = i.arrivedDay;
            R.VetrinaPrezzo = i.assignedPrice;
            mani.Consuma();
            Suono.Fai("mani/posa_cartone", Cestone, 1, 6);
            UIKit.Toast($"In vetrina: {Catalog.Get(R.Vetrina).Name}.");
            return;
        }
        if (R.Vetrina == null) return;
        var preso = ShopItem.Spawn(Catalog.Get(R.Vetrina), Cestone);
        preso.arrivedDay = R.VetrinaArrivo;
        preso.assignedPrice = R.VetrinaPrezzo;
        R.Vetrina = null;
        mani.GrabItem(preso);
    }

    void Update()
    {
        if (mostrato == R.Vetrina) return;
        mostrato = R.Vetrina;
        if (esposto) Destroy(esposto);
        esposto = null;
        if (mostrato == null) return;
        esposto = ProductLook.Build(Catalog.Get(mostrato), Cestone);
        esposto.transform.SetParent(transform, true);
        esposto.transform.rotation = Quaternion.Euler(0, 180, 0); // l'etichetta verso la strada
        foreach (var c in esposto.GetComponentsInChildren<Collider>()) c.enabled = false;
    }
}
