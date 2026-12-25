using System;
using System.Collections.Generic;
using UnityEngine;

public class TruckOrders : MonoBehaviour
{
    private class OrderMenu : Interactable
    {
        public override string Prompt => "Ordina al camion";
        public override void Interact() => TruckOrders.Instance?.OpenMenu();
        public override Gesto Gesto => Gesto.Scrivi;
    }

    public static TruckOrders Instance { get; private set; }

    private int currentPage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(TruckOrders)).AddComponent<TruckOrders>();

    /// <summary>Prezzo d'acquisto al camion: sconto sull'industriale, ricarico sui freschi (GlobalConfig).</summary>
    public static int UnitCost(Product p)
    {
        var c = GlobalConfig.Instance;
        float k = p.Kind == FoodKind.Industrial ? 1f - c.truckIndustrialDiscount : p.Kind == FoodKind.Natural ? 1f + c.truckSurchargeNatural + Quarantena.RincaroFresco(GameState.Current.Day) : 1f;
        return Mathf.RoundToInt(p.Cost * k);
    }

    void OnEnable()
    {
        Instance = this;
        if (WorldAnchors.StoreroomDrop == null) { Destroy(gameObject); return; }

        var anchor = WorldAnchors.OrderBook != null ? WorldAnchors.OrderBook : WorldAnchors.StoreroomDrop;
        var registerGo = new GameObject("OrderBook");
        registerGo.transform.position = anchor.position + Vector3.up * 0.05f;
        registerGo.transform.SetParent(anchor.parent);

        var collider = registerGo.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.4f, 0.1f, 0.3f); // registro aperto sulla scrivania
        registerGo.AddComponent<OrderMenu>();

        GameState.Current.PhaseChanged += OnPhaseChanged;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OpenMenu()
    {
        currentPage = 0;
        ShowPage();
    }

    void ShowPage()
    {
        const int itemsPerPage = 6;
        int start = currentPage * itemsPerPage;
        int end = Mathf.Min(start + itemsPerPage, Catalog.All.Count);
        int pageCount = (Catalog.All.Count + itemsPerPage - 1) / itemsPerPage;

        var options = new List<string>();

        // Prodotti
        for (int i = start; i < end; i++)
        {
            var p = Catalog.All[i];
            int ordered = GameState.Current.PendingOrder.ContainsKey(p.Id) ? GameState.Current.PendingOrder[p.Id] : 0;
            int cost = UnitCost(p);
            int shelf=ShopItem.All.FindAll(x=>x.productId==p.Id && ShopStock.OnSale(x)).Count;
            int other=ShopItem.All.FindAll(x=>x.productId==p.Id).Count-shelf; // magazzino, in mano, scaduti
            options.Add($"{p.Name,-22} {HUD.Lire(cost),6}  {shelf,3} {other,3}  {ordered,3}");
        }

        // Navigazione
        if (currentPage > 0) options.Add("< Indietro");
        if (currentPage < pageCount - 1) options.Add("Avanti >");
        options.Add("Chiudi");

        int totalCost = 0;
        foreach (var entry in GameState.Current.PendingOrder)
        {
            var product = Catalog.Get(entry.Key);
            if (product != null) totalCost += UnitCost(product) * entry.Value;
        }
        string body = $"Totale   L. {HUD.Lire(totalCost)}     Pagina {currentPage+1}\nLotti da {GlobalConfig.Instance.truckOrderQuantity} pezzi, Ctrl un pezzo. Maiusc toglie.\n\n    Prodotto             Costo  Scaf. Mag.  Ordine";
        UIKit.Choices("Ordine al camion", body, options.ToArray(), idx => OnMenuChoice(idx, start, end, pageCount),
            UIKit.Page.Ledger,UIKit.CloseMenu);
    }

    void OnMenuChoice(int idx, int pageStart, int pageEnd, int pageCount)
    {
        int productCount = pageEnd - pageStart;

        // Prodotti
        if (idx < productCount)
        {
            var p = Catalog.All[pageStart + idx];
            int qty = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ? 1 : GlobalConfig.Instance.truckOrderQuantity;
            if (!GameState.Current.PendingOrder.ContainsKey(p.Id))
                GameState.Current.PendingOrder[p.Id] = 0;
            var order=GameState.Current.PendingOrder;
            order[p.Id]+=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -qty : qty;
            if(order[p.Id]<=0)order.Remove(p.Id);
            ShowPage();
            return;
        }

        int navIdx = idx - productCount;
        bool hasBack = currentPage > 0;
        bool hasNext = currentPage < pageCount - 1;

        // "< Indietro"
        if (hasBack && navIdx == 0)
        {
            currentPage--;
            ShowPage();
            return;
        }

        // "Avanti >"
        int nextIdx = hasBack ? 1 : 0;
        if (hasNext && navIdx == nextIdx)
        {
            currentPage++;
            ShowPage();
            return;
        }

        // "Chiudi"
        UIKit.CloseMenu();
    }

    void OnPhaseChanged(GamePhase phase)
    {
        if (phase != GamePhase.ShopMorning || GameState.Current.PendingOrder.Count == 0) return;

        var anchor = WorldAnchors.StoreroomDrop;
        if (anchor == null) return;
        int spent = 0, dropped = 0, slot = 0;
        Physics.SyncTransforms();
        foreach (var entry in new Dictionary<string, int>(GameState.Current.PendingOrder))
        {
            var p = Catalog.Get(entry.Key);
            int unitCost = p == null ? 0 : UnitCost(p);
            if (p == null || unitCost <= 0) continue;
            // solo i pezzi che si possono pagare: il saldo non va sotto zero
            int qty = Mathf.Min(entry.Value, GameState.Current.Money.Savings / unitCost);
            for (int i = 0; i < qty; i++)
            {
                if (!FreeSlot(anchor.position,ref slot,out var pos)) break;
                ShopItem.Spawn(p,pos).SetPrice(GameState.Current.PriceFor(p));
                spent += GameState.Current.Money.Spend(unitCost);
                dropped++;
                GameState.Current.PendingOrder[entry.Key]--;
            }
            if (GameState.Current.PendingOrder[entry.Key]==0) GameState.Current.PendingOrder.Remove(entry.Key);
        }
        string remaining = GameState.Current.PendingOrder.Count>0 ? "\nConsegna parziale. Il resto rimane in ordine." : "";
        if(dropped>0) Suono.Fai("bottega/camion_consegna", anchor.position, 1, 25);
        UIKit.Toast($"Camion · {dropped} pezzi consegnati per L. {HUD.Lire(spent)}"+remaining);
    }

    internal static bool FreeSlot(Vector3 origin, ref int slot, out Vector3 pos)
    {
        // 4 × 4, quattro livelli. Il collo più grande misura 36 × 30 × 27 cm.
        while(slot < 64)
        {
            int n=slot++;
            pos=origin+new Vector3(.40f*(n%4),.015f+.34f*(n/16),.34f*(n/4%4));
            if (!Physics.CheckBox(pos+Vector3.up*.155f,new Vector3(.19f,.155f,.15f),
                Quaternion.identity,~0,QueryTriggerInteraction.Ignore)) return true;
        }
        pos=default;
        return false;
    }
}
