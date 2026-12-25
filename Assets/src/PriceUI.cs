using System;
using UnityEngine;

// Prezzatrice manuale: il prezzo si legge e si regola sul suo visore, l'etichetta parte dalla bocchetta.
public class PriceUI : MonoBehaviour
{
    /// <summary>Oggetto puntato o in mano e prezzo di listino.</summary>
    public static Action<ShopItem, int> ShowPriceMenu;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        if (FindAnyObjectByType<PriceUI>() == null) new GameObject(nameof(PriceUI)).AddComponent<PriceUI>();
    };

    void OnEnable() => ShowPriceMenu += Show;
    void OnDisable() => ShowPriceMenu -= Show;

    const float Flight=.3f;
    ShopItem target;
    bool held;
    Transform gun,sticker;
    TextMesh dial,stickerText;
    int list,price,frame;
    float fired=-1;
    Vector3 from,to;

    void Show(ShopItem item, int basePrice)
    {
        if (item == null || basePrice <= 0) return;
        if(target || fired>=0 || UIKit.MenuOpen)return;
        target=item;
        held=item.isBeingHeld;
        list=basePrice;
        price=item.HasPrice()?item.assignedPrice:GameState.Current.PriceFor(item.Product);
        if(!gun)
        {
            gun=CounterTools.Model("pistola",Camera.main.transform,new Vector3(-.166f,.004f,.46f));
            gun.localRotation=Quaternion.Euler(-10,-15,0);
            dial=CounterTools.Display(gun,new Vector3(0,0,-.088f),.0024f);
        }
        gun.gameObject.SetActive(true);
        Braccia.Reggi(0,gun,new Vector3(-.012f,-.085f,-.02f)); // impugnata da sotto: il visore resta libero
        FPSController.InputBlocked=true;
        frame=Time.frameCount;
        Refresh();
    }

    void Refresh()
    {
        int cost=TruckOrders.UnitCost(target.Product);
        var state=target.Freschezza;
        dial.text="L. "+HUD.Lire(price)+"\nCOSTO "+HUD.Lire(cost)+
            (state==Freschezza.Scaduto?"\nSCADUTO":state==Freschezza.InScadenza?"\nSCADE: SCONTA":"")+
            "\n<> 100  MAIUSC 50\nINVIO  ESC";
    }

    void LateUpdate()
    {
        if(fired>=0){Fly();return;}
        if(!gun || !gun.gameObject.activeSelf || Time.frameCount==frame)return;
        bool cancel=!target || !target.isActiveAndEnabled || held && !target.isBeingHeld || UIKit.MenuOpen || Input.GetKeyDown(KeyCode.Escape);
        if(cancel || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.P))
        {
            if(cancel) gun.gameObject.SetActive(false);
            else Confirm();
            target=null;
            if(!UIKit.MenuOpen)FPSController.InputBlocked=false;
            return;
        }
        float scroll=Input.mouseScrollDelta.y;
        int d=scroll>0 || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow)?1
            :scroll<0 || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.DownArrow)?-1:0;
        if(d==0)return;
        Suono.Fai("bottega/prezzatrice_scatto", null, 1, 14, d>0?1.08f:.92f);
        price=Mathf.Clamp(price+d*(Input.GetKey(KeyCode.LeftShift)?50:100),50,2*list);
        Refresh();
    }

    // Il cartellino vale per tutti i pezzi di quel prodotto nelle stesse condizioni:
    // sul fresco in scadenza è uno sconto, il listino resta quello.
    void Confirm()
    {
        var state=target.Freschezza;
        foreach(var item in ShopItem.All)
            if(item.productId==target.productId && item.Freschezza==state) item.SetPrice(price);
        if(state==Freschezza.Buono) GameState.Current.Prices[target.productId]=price;
        ShopStock.Refresh();

        if(!sticker)
        {
            sticker=new GameObject("Etichetta").transform;
            CounterTools.Part(sticker,"Carta",Vector3.zero,new Vector3(.06f,.032f,.001f),BottegaUI.C(0xf0882a));
            stickerText=CounterTools.Display(sticker,new Vector3(0,0,-.002f),.0018f);
            stickerText.color=BottegaUI.Ink;
        }
        stickerText.text=HUD.Lire(price);
        sticker.gameObject.SetActive(true);
        Braccia.Fai(Gesto.Prezzatrice);
        Suono.Fai("bottega/prezzatrice_stampa", gun.position, 1, 5);
        from=gun.TransformPoint(0,-.028f,.14f);
        to=target.transform.position;
        fired=0;
        Fly();
    }

    void Fly()
    {
        fired+=Time.deltaTime;
        float k=Mathf.Clamp01(fired/Flight);
        var eye=Camera.main.transform;
        var end=to+(eye.position-to).normalized*.14f; // davanti al pezzo, non dentro
        sticker.SetPositionAndRotation(Vector3.Lerp(from,end,k)+Vector3.up*.04f*Mathf.Sin(k*Mathf.PI),eye.rotation);
        if(fired<Flight+.35f)return;
        fired=-1;
        sticker.gameObject.SetActive(false);
        gun.gameObject.SetActive(false);
    }
}
