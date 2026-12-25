using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Prodotto fisico del negozio: si prende, si posa sullo scaffale, ha un prezzo in lire.
/// Il legame col catalogo è productId (Catalog.Get). Prezzo assegnato = prezzo di vendita.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class ShopItem : MonoBehaviour
{
    /// <summary>Tutti i prodotti attivi nel mondo (i disattivati, es. nel carrello di un cliente, non ci sono).</summary>
    public static readonly List<ShopItem> All = new List<ShopItem>();

    [Header("Item Info")]
    public string productId = "";
    public string itemName = "Prodotto";
    public int assignedPrice = 0; // lire, 0 = nessun prezzo
    public int arrivedDay = 1; // giorno di consegna, per le scadenze

    public Freschezza Freschezza => Scorte.Stato(Product, arrivedDay, GameState.Current?.Day ?? arrivedDay);

    [Header("State")]
    public bool isBeingHeld = false;
    public bool isPlaced = false;

    private Rigidbody rb;
    private Collider col;
    Renderer[] visuals;
    bool hidden;

    internal void UpdateVisibility(Vector3 eye)
    {
        // Piccola isteresi sul limite, senza toccare fisica, prezzi o inventario.
        float distance = hidden ? 22f : 25f;
        SetHidden(!isBeingHeld && (transform.position-eye).sqrMagnitude > distance*distance);
    }

    internal void RestoreVisibility() => SetHidden(false);

    void SetHidden(bool value)
    {
        if (hidden == value) return;
        hidden = value;
        visuals ??= GetComponentsInChildren<Renderer>(true);
        foreach (var r in visuals) if (r) r.forceRenderingOff = value;
    }

    public Product Product => string.IsNullOrEmpty(productId) ? null : Catalog.Get(productId);

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    /// <summary>Crea il prodotto fisico (aspetto in ProductLook). pos = punto d'appoggio.</summary>
    public static ShopItem Spawn(Product p, Vector3 pos)
    {
        var go = ProductLook.Build(p, pos); // aspetto per prodotto; root con BoxCollider, pivot al centro
        int layer = LayerMask.NameToLayer("ShopItem");
        if (layer >= 0) go.layer = layer;
        go.AddComponent<Rigidbody>();
        var item = go.AddComponent<ShopItem>();
        item.productId = p.Id;
        item.itemName = p.Name;
        item.arrivedDay = GameState.Current?.Day ?? 1;
        return item;
    }

    /// <summary>Called when grabbed by player</summary>
    public void OnGrab()
    {
        RestoreVisibility();
        isBeingHeld = true;
        isPlaced = false;
        rb.isKinematic = true;
        rb.useGravity = false;
        col.isTrigger = true; // trigger mentre è in mano, niente fisica strana
    }

    /// <summary>Called when placed by player</summary>
    public void OnPlace()
    {
        isBeingHeld = false;
        isPlaced = true;
        if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        rb.isKinematic = true;
        rb.useGravity = false;
        col.isTrigger = false;
        transform.hasChanged = false;
    }

    bool lanciato;
    
    // solo il suono del primo urto dopo un lancio: 2 varianti dure, 2 di vetro, 2 morbide
    void OnCollisionEnter(Collision urto)
    {
        if (!lanciato) return;
        lanciato = false;
        var m = Suono.Materiale(Product);
        int coppia = m == "vetro" ? 2 : m == "sacchetto" || m == "fresco" ? 4 : 0;
        Suono.Fai("mani/impatto", coppia + (Time.frameCount & 1), transform.position, 1, 10);
    }
    
    /// <summary>Called when thrown by player</summary>
    public void OnThrow(Vector3 velocity)
    {
        lanciato = true;
        isBeingHeld = false;
        isPlaced = false;
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.insideUnitSphere * 2f;
        col.isTrigger = false;
    }

    /// <summary>Prezzo di listino del catalogo (0 se il prodotto non è nel catalogo).</summary>
    public int GetSuggestedPrice() => Product?.BasePrice ?? 0;

    public void SetPrice(int lire)
    {
        assignedPrice = lire;
        Debug.Log($"{itemName}: prezzo {lire} lire");
    }

    public bool HasPrice() => assignedPrice > 0;
}
