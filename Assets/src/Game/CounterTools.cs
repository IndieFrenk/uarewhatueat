using System.Collections.Generic;
using UnityEngine;

internal static class CounterTools
{
    internal static Transform Part(Transform parent,string label,Vector3 pos,Vector3 size,Color color)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=label;
        g.GetComponent<Collider>().enabled=false;
        g.transform.SetParent(parent,false);
        g.transform.localPosition=pos;
        g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat(color);
        return g.transform;
    }

    internal static TextMesh Display(Transform parent,Vector3 pos,float scale)
    {
        var m=new GameObject("Quadrante").AddComponent<TextMesh>();
        m.transform.SetParent(parent,false);
        m.transform.localPosition=pos;
        m.font=BottegaUI.Type;
        Testo.Apply(m);
        m.color=new Color(.65f,.91f,.65f);
        m.anchor=TextAnchor.MiddleCenter;
        m.alignment=TextAlignment.Center;
        m.fontSize=56;
        m.characterSize=scale;
        return m;
    }

    /// <summary>Modello del banco (genera_cassa.py) sotto un nodo vuoto.</summary>
    internal static Transform Model(string name,Transform parent,Vector3 pos)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        var prefab=Resources.Load<GameObject>("Models/v5/cassa/"+name);
        if(prefab) Object.Instantiate(prefab,t,false);
        return t;
    }

    /// <summary>Un pezzo di lire, col valore stampato.</summary>
    internal static Transform Money(Transform parent,int cut,Vector3 pos)
    {
        bool paper=cut<Cassa.Banconote;
        int value=Cassa.Tagli[cut];
        var t=Model((paper?"banconota_":"moneta_")+value,parent,pos);
        var text=Display(t,new Vector3(paper?-.02f:0,paper?.002f:.0024f,0),paper?.0022f:.0017f);
        text.transform.localRotation=Quaternion.LookRotation(Vector3.down,Vector3.right);
        text.color=BottegaUI.Ink;
        text.fontStyle=FontStyle.Bold;
        text.text=HUD.Lire(value);
        return t;
    }
}

/// <summary>Qualcosa sul banco che si usa con E.</summary>
public sealed class CounterSpot : Interactable
{
    internal System.Func<string> Label;
    internal System.Action Use;
    internal bool ConOggetto;
    public override bool UsabileConOggetto => ConOggetto;
    public override string Prompt => Label();
    public override bool CanInteract => Label()!=null;
    public override void Interact() => Use();
    internal System.Func<float> Tieni; // presente = va tenuto premuto
    public override bool Tenuto => Tieni != null;
    public override float Avanzamento => Tieni?.Invoke() ?? 0;
    internal Gesto mossa=global::Gesto.Tocca;
    public override Gesto Gesto => mossa;

    internal static CounterSpot Add(Transform t,Vector3 center,Vector3 size,System.Func<string> label,System.Action use)
    {
        var box=t.gameObject.AddComponent<BoxCollider>();
        box.isTrigger=true;
        box.center=center;
        box.size=size;
        var spot=t.gameObject.AddComponent<CounterSpot>();
        spot.Label=label;
        spot.Use=use;
        return spot;
    }
}

// La cassa meccanica: il cliente posa le lire, si ripongono, si prende il resto, si chiude. Le regole stanno in Core/Cassa.cs.
public sealed class TillDrawer : MonoBehaviour
{
    static TillDrawer instance;
    /// <summary>C'è una vendita aperta sul banco.</summary>
    internal static bool Busy => instance && instance.sale!=null;

    NPCManager manager;
    Customer buyer;
    Vendita sale;
    bool open, protested, dirty;
    float slide;
    Transform drawer, contents, table, inHand;
    TextMesh readout;
    readonly BoxCollider[] bins=new BoxCollider[Cassa.Tagli.Length];
    BoxCollider front;

    static Cassa Box => GameState.Current.Cassa;
    Customer First => manager && manager.Queue.Count>0 && manager.Queue[0] && manager.Queue[0].AtFront && !manager.Queue[0].Paid && !manager.Queue[0].ChiedeCredito ? manager.Queue[0] : null;

    public string Prompt => !First ? "Registro di cassa" : open ? "Chiudi il cassetto" : "Apri il cassetto";

    static Vector3 BinPosition(int cut) => cut<Cassa.Banconote
        ? new Vector3(.057f,.006f,.235f-.47f*(cut+.5f)/6)
        : new Vector3(-.101f,.003f,.235f-.47f*(cut-Cassa.Banconote+.5f)/4);

    void Awake()
    {
        instance=this;
        manager=GetComponent<NPCManager>();
        drawer=CounterTools.Model("cassetto",transform,new Vector3(1.265f,.84f,1.1f));
        contents=new GameObject("Contenuto").transform;
        contents.SetParent(drawer,false);
        for(int i=0;i<bins.Length;i++)
        {
            int cut=i;
            var bin=new GameObject("Scomparto "+Cassa.Tagli[i]).transform;
            bin.SetParent(drawer,false);
            bin.localPosition=BinPosition(i);
            var size=i<Cassa.Banconote ? new Vector3(.19f,.03f,.072f) : new Vector3(.10f,.03f,.11f);
            bins[i]=(BoxCollider)CounterSpot.Add(bin,Vector3.up*.008f,size,()=>BinLabel(cut),()=>UseBin(cut)).GetComponent<BoxCollider>();
            bins[i].GetComponent<CounterSpot>().mossa=Gesto.Riponi;
        }
        var handle=new GameObject("Frontale").transform;
        handle.SetParent(drawer,false);
        handle.localPosition=new Vector3(-.19f,.02f,0);
        CounterSpot.Add(handle,Vector3.zero,new Vector3(.04f,.09f,.50f),()=>open?"Chiudi il cassetto":null,CloseDrawer).mossa=Gesto.Cassetto;
        front=handle.GetComponent<BoxCollider>();

        table=new GameObject("Soldi sul banco").transform;
        table.SetParent(transform,false);
        inHand=new GameObject("Soldi in mano").transform;

        var panel=new GameObject("Visore cassa").transform;
        panel.SetParent(transform,false);
        panel.SetPositionAndRotation(new Vector3(1.52f,1.405f,.84f),Quaternion.Euler(14,79,0));
        CounterTools.Part(panel,"Cornice",Vector3.zero,new Vector3(.43f,.19f,.055f),BottegaUI.Ink);
        CounterTools.Part(panel,"Piede",new Vector3(0,-.13f,0),new Vector3(.052f,.08f,.048f),new Color(.18f,.19f,.17f));
        readout=CounterTools.Display(panel,new Vector3(0,0,-.031f),.0042f);
        dirty=true;
    }

    void Start() => GameState.Current.DayEnding+=AutoClose;

    void OnDestroy()
    {
        if(GameState.Current!=null) GameState.Current.DayEnding-=AutoClose;
        if(inHand) Destroy(inHand.gameObject);
    }

    // chi va a dormire senza contare: la quadratura si fa lo stesso
    void AutoClose()
    {
        Cancel();
        Apply(Box.Chiudi());
    }

    static void Apply(int difference)
    {
        if(difference>0) GameState.Current.Money.Earn(difference);
        else GameState.Current.Money.Spend(-difference);
    }

    /// <summary>La spesa è cambiata: soldi restituiti e conto da rifare.</summary>
    internal static void Rifai(Customer c)
    {
        if(instance && instance.sale!=null && instance.buyer==c) instance.Cancel();
    }

    void Cancel()
    {
        sale?.Annulla();
        sale=null;
        buyer=null;
        open=false;
        dirty=true;
    }

    void Update()
    {
        var now=First;
        if(sale!=null && !ReferenceEquals(now,buyer)) Cancel(); // se n'è andato: soldi restituiti, cassetto com'era
        if(sale==null && now)
        {
            buyer=now;
            protested=false;
            int due=Cassa.Arrotonda(now.Due);
            sale=new Vendita(Box,due,Cassa.Pagamento(due,GameState.Current.Rng));
            dirty=true;
        }

        if(sale!=null && !FPSController.InputBlocked && !UIKit.MenuOpen && Near)
        {
            if(open && Tasti.Giu(Azione.Ruota))
            {
                if(!sale.RestoGiusto()) UIKit.Toast("Non ci sono i tagli per il resto giusto.",2.5f);
                dirty=true;
                Braccia.Fai(Gesto.Soldi,drawer.position);
            }
            if(Input.GetKeyDown(KeyCode.Backspace)){Suono.Fai("cassa/moneta",drawer.position,1,4);sale.Rimetti();dirty=true;Braccia.Fai(Gesto.Riponi,drawer.position);}
        }

        slide=Mathf.MoveTowards(slide,open?1:0,Time.deltaTime*4);
        drawer.position=new Vector3(1.265f-slide*.37f,.84f,1.1f);
        bool usable=open && slide>.9f;
        foreach(var bin in bins) bin.enabled=usable;
        front.enabled=usable;
        contents.gameObject.SetActive(slide>0);
    }

    bool Near => WorldAnchors.Player && (WorldAnchors.Player.position-drawer.position).sqrMagnitude<9;

    void LateUpdate()
    {
        var view=Camera.main;
        if(view)
        {
            inHand.SetPositionAndRotation(view.transform.position,view.transform.rotation);
            inHand.gameObject.SetActive(!UIKit.MenuOpen && sale!=null && Near);
        }
        if(dirty) Redraw();
    }

    static void Clear(Transform t)
    {
        for(int i=t.childCount-1;i>=0;i--) Destroy(t.GetChild(i).gameObject);
    }

    // ponytail: ricostruisce i pezzi a ogni mossa, sono qualche decina al massimo
    void Redraw()
    {
        dirty=false;
        Clear(contents); Clear(table); Clear(inHand);
        for(int i=0;i<Cassa.Tagli.Length;i++)
        {
            float step=i<Cassa.Banconote?.0016f:.0028f;
            for(int k=0;k<Mathf.Min(Box.Cassetto[i],6);k++)
                CounterTools.Money(contents,i,BinPosition(i)+new Vector3(k*.001f,k*step,0));
        }
        if(sale!=null && !sale.Chiusa)
        {
            int placed=0;
            var fan=new int[2];
            for(int i=0;i<Cassa.Tagli.Length;i++)
            {
                int cut=i;
                bool paper=i<Cassa.Banconote;
                for(int k=0;k<sale.Banco[i];k++,placed++)
                {
                    var piece=CounterTools.Money(table,i,new Vector3(paper?1.56f+.14f*(placed%2):1.45f,
                        1.002f+.002f*(placed/12),1.22f+.075f*(placed/2%6)));
                    CounterSpot.Add(piece,Vector3.up*.006f,paper?new Vector3(.13f,.016f,.066f):new Vector3(.05f,.016f,.05f),
                        ()=>"Prendi L. "+HUD.Lire(Cassa.Tagli[cut]),()=>{sale.Prendi(cut);dirty=true;Suono.Fai(paper?"cassa/banconota":"cassa/moneta",drawer.position,1,4);}).mossa=Gesto.Soldi;
                }
                // in mano: a destra i soldi del cliente, a sinistra il resto
                for(int side=0;side<2;side++)
                for(int k=0;k<(side==0?sale.Mano:sale.Resto)[i];k++)
                {
                    int n=fan[side]++;
                    var piece=CounterTools.Money(inHand,i,new Vector3((side==0?.17f:-.17f)+.012f*(n%6),-.14f+.014f*(n%6)-.03f*(n/6),.44f-.002f*n));
                    piece.localRotation=Quaternion.Euler(-72,0,0)*Quaternion.Euler(0,90,0);
                    piece.localScale=Vector3.one*.75f;
                    if(n==0) Braccia.Reggi(side==0?1:0,piece,new Vector3(0,-.05f,-.015f)); // la mano sotto il ventaglio
                }
            }
        }
        readout.text=sale==null ? "INCASSO\nL. "+HUD.Lire(GameState.Current.Money.EarnedToday)
            : "DA PAGARE "+HUD.Lire(sale.Dovuto)+"\nDATI "+HUD.Lire(sale.Pagato)+"\nRESTO "+HUD.Lire(sale.DaRendere)
              +(sale.RestoDato ? "  DATO" : "\nIN MANO "+HUD.Lire(Cassa.Valore(sale.Resto))+(open?"\n["+Tasti.Nome(Azione.Ruota)+"] giusto"+(Cassa.Valore(sale.Resto)>0?"  [←] rimetti":""):""));
    }

    string BinLabel(int cut)
    {
        if(sale==null) return null;
        string value="L. "+HUD.Lire(Cassa.Tagli[cut]);
        if(sale.Mano[cut]>0) return "Riponi "+value;
        return !sale.RestoDato && sale.DaRendere>0 && Box.Cassetto[cut]>0 ? "Resto "+value+"  ("+Box.Cassetto[cut]+")" : null;
    }

    void UseBin(int cut){if(sale!=null)Suono.Fai("cassa/scomparto",drawer.position,1,4);sale?.Scomparto(cut);dirty=true;}

    /// <summary>E sul banco: apre, chiude o sfoglia il registro.</summary>
    public void Use()
    {
        Braccia.Fai(sale==null?Gesto.Scrivi:Gesto.Cassetto,drawer.position);
        if(sale==null){Ledger();return;}
        if(open) CloseDrawer();
        else{open=true;dirty=true;Suono.Fai("cassa/cassetto_apri",drawer.position,1,6);}
    }

    void CloseDrawer()
    {
        if(sale==null || slide<.9f) return;
        if(!sale.Chiudi()){UIKit.Toast(sale.Manca,2f);return;}
        Suono.Fai("cassa/cassetto_chiudi",drawer.position,1,6);
        open=false;
        dirty=true;
        var customer=buyer;
        sale=null;
        buyer=null;
        customer.Pay();
    }

    internal static string ChangeFor(Customer c)
    {
        var t=instance;
        if(!t || t.sale==null || t.buyer!=c || !t.open || t.sale.RestoDato || t.sale.DaRendere<=0) return null;
        return "Porgi il resto  L. "+HUD.Lire(Cassa.Valore(t.sale.Resto));
    }

    internal static bool HandChange(Customer c)
    {
        if(ChangeFor(c)==null) return false;
        var t=instance;
        Braccia.Fai(Gesto.Resto);
        Suono.Fai("cassa/resto",t.drawer.position,1,5);
        switch(t.sale.Porgi(GlobalConfig.Instance.tolleranzaResto))
        {
            case EsitoResto.Poco:
                c.Say(Contesto.RestoPoco);
                if(!t.protested){t.protested=true;t.manager.RegisterComplaint();}
                break;
            case EsitoResto.Troppo: c.Say(Contesto.RestoTroppo); break;
            default: c.Say(Contesto.Resto); break;
        }
        t.dirty=true;
        return true;
    }

    // --- registro e quadratura, sulla carta ---

    static void Ledger()
    {
        var s=GameState.Current;
        var lines=new List<string>{
            "Risparmi        L. "+HUD.Lire(s.Money.Savings),
            "Entrate oggi    L. "+HUD.Lire(s.Money.EarnedToday),
            "Uscite oggi     L. "+HUD.Lire(s.Money.SpentToday),
            "Merce buttata   L. "+HUD.Lire(s.Cassa.Scarti),""};
        int retail=0,capital=0;
        lines.Add("Prodotto                Scaf. Mag.  Scade");
        foreach(var p in System.Linq.Enumerable.Concat(Catalog.All,Catalog.Paese))
        {
            int shelf=0,other=0,old=0;
            foreach(var item in ShopItem.All)
            {
                if(item.productId!=p.Id) continue;
                if(ShopStock.OnSale(item)){shelf++;retail+=item.assignedPrice;capital+=TruckOrders.UnitCost(p);}
                else other++;
                if(item.Freschezza!=Freschezza.Buono) old++;
            }
            if(shelf+other>0) lines.Add($"{p.Name,-24}{shelf,4}{other,5}{(old>0?old.ToString():""),6}");
        }
        lines.Add("\nMargine teorico a scaffale  L. "+HUD.Lire(retail-capital));
        UIKit.Choices("Giornale di cassa",string.Join("\n",lines),new[]{"Conta la cassa","Riponi il registro"},
            i=>{if(i==0)Count();else UIKit.CloseMenu();},UIKit.Page.Ledger,UIKit.CloseMenu);
    }

    static void Count()
    {
        Suono.Fai("cassa/registro");
        var box=Box;
        var lines=new List<string>();
        for(int i=0;i<Cassa.Tagli.Length;i++)
            lines.Add($"{HUD.Lire(Cassa.Tagli[i]),8} x {box.Cassetto[i],3}  =  {HUD.Lire(Cassa.Tagli[i]*box.Cassetto[i]),9}");
        int counted=Cassa.Valore(box.Cassetto), diff=counted-box.Atteso;
        lines.Add("\nContato    L. "+HUD.Lire(counted));
        lines.Add("Atteso     L. "+HUD.Lire(box.Atteso)+"   (fondo + vendite)");
        lines.Add(diff==0 ? "La cassa quadra." : (diff<0?"AMMANCO    L. ":"ECCEDENZA  L. ")+HUD.Lire(Mathf.Abs(diff)));
        UIKit.Choices("Chiusura di cassa",string.Join("\n",lines),new[]{"Versa e lascia il fondo","Non ora"},
            i=>
            {
                if(i==0){Apply(box.Chiudi());instance.dirty=true;}
                UIKit.CloseMenu();
            },UIKit.Page.Ledger,UIKit.CloseMenu);
    }
}
