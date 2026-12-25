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
        m.font=UIKit.DefaultFont;
        m.GetComponent<Renderer>().sharedMaterial=m.font.material;
        m.color=new Color(.65f,.91f,.65f);
        m.anchor=TextAnchor.MiddleCenter;
        m.alignment=TextAlignment.Center;
        m.fontSize=56;
        m.characterSize=scale;
        return m;
    }
}

public sealed class TillDrawer : MonoBehaviour
{
    NPCManager manager;
    Customer buyer;
    Transform tray,notes;
    int phase,change;
    int shown=-1, lastPhase=-1, lastChange=-1;
    TextMesh readout;
    readonly int[] cuts={500,100,50,10};
    readonly Transform[] coins=new Transform[4];
    readonly int[] counts=new int[4];
    int Remaining => buyer ? (1000-buyer.Due%1000)%1000/10*10-change : 0;
    void ResetSale(Customer next)
    {
        phase=change=0;
        buyer=next;
        shown=-1;
        System.Array.Clear(counts,0,counts.Length);
    }
    void Select(int slot)
    {
        if(phase!=3 || !buyer || buyer!=Front || cuts[slot]>Remaining)return;
        change+=cuts[slot];
        counts[slot]++;
    }
    void Update()
    {
        if(phase!=3 || FPSController.InputBlocked || UIKit.MenuOpen || !buyer)return;
        if((WorldAnchors.Player.position-tray.position).sqrMagnitude>9)return;
        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))Select(i);
        if(Input.GetKeyDown(KeyCode.Backspace)){change=0;System.Array.Clear(counts,0,4);}
    }
    float slide;
    Customer Front => manager && manager.Queue.Count>0 && manager.Queue[0] && manager.Queue[0].AtFront && !manager.Queue[0].Paid ? manager.Queue[0] : null;
    public string Prompt => !Front ? "Leggi il giornale di cassa" : phase==0 ? "Prendi le lire" : phase==1 ? "Apri il cassetto" : phase==2 ? "Riponi le lire" : Remaining>0 ? "Resto L. "+Remaining+"   ·   1/2/3/4   500/100/50/10" : "Chiudi e incassa";

    void Awake()
    {
        manager=GetComponent<NPCManager>();
        tray=new GameObject("Cassetto").transform;
        tray.SetParent(transform,false);
        var metal=new Color(.18f,.19f,.17f);
        CounterTools.Part(tray,"Fondo",Vector3.zero,new Vector3(.32f,.022f,.47f),BottegaUI.Ink);
        CounterTools.Part(tray,"Frontale",new Vector3(-.16f,.034f,0),new Vector3(.023f,.105f,.49f),metal);
        CounterTools.Part(tray,"Maniglia",new Vector3(-.19f,.035f,0),new Vector3(.04f,.022f,.15f),BottegaUI.Gold);
        for(int i=-2;i<=2;i++) CounterTools.Part(tray,"Divisorio",new Vector3(0,.036f,i*.115f),new Vector3(.31f,.054f,.008f),metal);
        var panel=new GameObject("Visore cassa").transform;
        panel.SetParent(transform,false);
        panel.SetPositionAndRotation(new Vector3(1.52f,1.405f,.84f),Quaternion.Euler(14,79,0));
        CounterTools.Part(panel,"Cornice",Vector3.zero,new Vector3(.41f,.145f,.055f),BottegaUI.Ink);
        CounterTools.Part(panel,"Piede",new Vector3(0,-.116f,0),new Vector3(.052f,.09f,.048f),metal);
        readout=CounterTools.Display(panel,new Vector3(0,0,-.031f),.0046f);
        for(int i=0;i<4;i++)
        {
            var coin=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.GetComponent<Collider>().enabled=false;
            coin.transform.SetParent(tray,false);
            coin.GetComponent<Renderer>().sharedMaterial=i%2==0?WorldBuilder.Mat(new Color(.65f,.68f,.65f)):WorldBuilder.Mat(BottegaUI.Gold);
            coins[i]=coin.transform;
            coins[i].localPosition=new Vector3(-.103f,.027f,(i-1.5f)*.115f);
        }
        notes=new GameObject("Contante").transform;
        notes.SetParent(transform,false);
        for(int i=0;i<3;i++){
            CounterTools.Part(notes,"Banconota",new Vector3(.008f*i,.003f*i,0),new Vector3(.165f,.002f,.081f),i==1?BottegaUI.Paper:new Color(.46f,.58f,.44f));
        }
        CounterTools.Part(notes,"Filigrana",new Vector3(.06f,.008f,0),new Vector3(.014f,.001f,.078f),BottegaUI.Paper);
        notes.gameObject.SetActive(false);
    }
    void LateUpdate()
    {
        var front=Front;
        if(front!=buyer || (!front && (phase!=0 || !ReferenceEquals(buyer,null))))ResetSale(front);
        int value=front?front.Due:GameState.Current.Money.EarnedToday;
        if(shown!=value || lastPhase!=phase || lastChange!=change){
            lastPhase=phase;lastChange=change;
            readout.text=front?"L. "+HUD.Lire(value)+"\n"+(phase==3?"RESTO "+Remaining:"DATI "+HUD.Lire(value+Remaining)):"INCASSO\n"+HUD.Lire(value);
            shown=value;
        }
        for(int i=0;i<4;i++)coins[i].localScale=new Vector3(.062f,Mathf.Max(.002f,.014f-counts[i]*.002f),.062f);
        slide=Mathf.MoveTowards(slide,phase>=2?1:0,Time.deltaTime*4);
        tray.position=new Vector3(1.265f-slide*.32f,.84f,1.1f);
        notes.gameObject.SetActive(front!=null);
        if(!front)return;
        var view=Camera.main.transform;
        notes.position=phase==0?front.transform.position+new Vector3(-.31f,1.13f,0):
            phase==3?tray.position+new Vector3(.04f,.019f,.057f):view.TransformPoint(.19f,-.15f,.46f);
        notes.rotation=phase==1||phase==2?view.rotation*Quaternion.Euler(-28,0,0):Quaternion.identity;
    }
    public void Use()
    {
        var front=Front;
        if(!front){
            var money=GameState.Current.Money;
            int units=0,capital=0,retail=0;
            foreach(var item in ShopItem.All){
                if(!item || item.Product==null || !item.isPlaced)continue;
                units++;
                capital+=TruckOrders.UnitCost(item.Product);
                retail+=item.assignedPrice;
            }
            UIKit.Choices("Giornale di cassa",$"Entrate oggi     L. {HUD.Lire(money.EarnedToday)}\nUscite oggi      L. {HUD.Lire(money.SpentToday)}\n\nPezzi esposti    {units}\nRiacquisto       L. {HUD.Lire(capital)}\nPrezzi esposti   L. {HUD.Lire(retail)}\nMargine teorico  L. {HUD.Lire(retail-capital)}",
                new[]{"Riponi il registro"},null,UIKit.Page.Ledger,UIKit.CloseMenu);
            return;
        }
        if(front!=buyer)ResetSale(front);
        if(phase==2 && slide<.95f)return;
        if(phase==3 && Remaining>0){UIKit.Toast("1   500 L.     2   100 L.     3   50 L.     4   10 L.     Backspace   ricomincia");return;}
        if(++phase==4){front.Pay();ResetSale(null);}
    }
}
