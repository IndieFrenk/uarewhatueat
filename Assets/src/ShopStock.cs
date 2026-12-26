using UnityEngine;

/// <summary>
/// Spawna lo stock iniziale sugli scaffali e tiene GameState.Stock = pezzi sugli scaffali con prezzo assegnato.
/// </summary>
[DefaultExecutionOrder(100)]
public class ShopStock : MonoBehaviour
{
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(ShopStock)).AddComponent<ShopStock>();

    void Start()
    {
        var slots = WorldAnchors.ShelfSlots;
        ShelfGeometry.Prepare(slots);
        int n = Catalog.All.Count;
        if (MorningSave.Loaded != null) MorningSave.Loaded.RestoreStock();
        else if (slots != null && n > 0)
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                var p = Catalog.All[i % n];
                // partita nuova: un pezzo è ancora in magazzino, senza prezzo (il primo giorno si impara da lì)
                int posto = 0;
                if (i == 0 && GameState.Current.Day == 1 && WorldAnchors.StoreroomDrop && TruckOrders.FreeSlot(WorldAnchors.StoreroomDrop.position, ref posto, out var dietro))
                { ShopItem.Spawn(p, dietro); continue; }
                var it = ShopItem.Spawn(p, slots[i].position);
                it.transform.rotation=slots[i].rotation;
                it.SetPrice(p.BasePrice); // lo stock iniziale parte a listino
                it.OnPlace();
            }
        Refresh();
    }

    // ponytail: scansione a 1 Hz, basta per pochi decine di pezzi; eventi se diventano centinaia.
    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 1f;
        Refresh();
    }

    /// <summary>Oltre il muro di fondo è magazzino: lì la merce non si vende.</summary>
    public static bool InStoreroom(Vector3 p) => WorldAnchors.StoreroomDrop && p.z > WorldAnchors.StoreroomDrop.position.z - 1.7f;

    /// <summary>Posato in negozio, prezzato e non scaduto.</summary>
    public static bool OnSale(ShopItem i) => i.isPlaced && i.HasPrice() && i.Product != null
        && i.Freschezza != Freschezza.Scaduto && !InStoreroom(i.transform.position) && !Mezzo.Carico(i);

    /// <summary>Ricalcola GameState.Stock. Chiamato anche da chi toglie o prezza prodotti.</summary>
    public static void Refresh()
    {
        var stock = GameState.Current?.Stock;
        if (stock == null) return;
        stock.Clear();
        foreach (var it in ShopItem.All)
        {
            if (!OnSale(it)) continue;
            stock.TryGetValue(it.productId, out int n);
            stock[it.productId] = n + 1;
        }
        ShelfPrice.Refresh();
    }
}
