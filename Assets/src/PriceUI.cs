using System;
using UnityEngine;

// Prezzatrice manuale con quadrante sul corpo.
public class PriceUI : MonoBehaviour
{
    /// <summary>Oggetto in mano e prezzo di listino.</summary>
    public static Action<ShopItem, int> ShowPriceMenu;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        if (FindAnyObjectByType<PriceUI>() == null) new GameObject(nameof(PriceUI)).AddComponent<PriceUI>();
    };

    void OnEnable() => ShowPriceMenu += Show;
    void OnDisable() => ShowPriceMenu -= Show;

    void Show(ShopItem item, int basePrice)
    {
        if (item == null) return;
        if (basePrice <= 0) { UIKit.Toast("Questo prodotto non ha un prezzo di listino."); return; }

        if(target || UIKit.MenuOpen)return;
        target=item;
        list=basePrice;
        price=item.HasPrice()?item.assignedPrice:list;
        if(!gun)
        {
            gun=new GameObject("Prezzatrice").transform;
            gun.SetParent(Camera.main.transform,false);
            gun.localPosition=new Vector3(-.166f,.004f,.42f);
            gun.localRotation=Quaternion.Euler(-10,-15,0);
            CounterTools.Part(gun,"Guscio",Vector3.zero,new Vector3(.195f,.105f,.17f),BottegaUI.Red);
            CounterTools.Part(gun,"Presa",new Vector3(0,-.116f,0),new Vector3(.074f,.15f,.08f),BottegaUI.Ink);
            CounterTools.Part(gun,"Grilletto",new Vector3(0,-.075f,.058f),new Vector3(.045f,.04f,.04f),BottegaUI.Gold);
            CounterTools.Part(gun,"LCD",new Vector3(0,0,-.087f),new Vector3(.18f,.09f,.005f),BottegaUI.Ink);
            dial=CounterTools.Display(gun,new Vector3(0,0,-.091f),.0028f);
        }
        gun.gameObject.SetActive(true);
        FPSController.InputBlocked=true;
        UIKit.Toast("Frecce ±100   ·   Maiusc ±10   ·   Invio stampa   ·   Esc annulla");
        frame=Time.frameCount;
        Refresh();
    }
    ShopItem target;
    Transform gun;
    TextMesh dial;
    int list,price,frame;
    void Refresh()
    {
        int cost=target.Product==null?0:TruckOrders.UnitCost(target.Product);
        dial.text="L. "+HUD.Lire(price)+"\nCOSTO "+HUD.Lire(cost);
    }
    void LateUpdate()
    {
        if(!gun || !gun.gameObject.activeSelf || Time.frameCount==frame)return;
        bool cancel=!target || !target.isBeingHeld || UIKit.MenuOpen || Input.GetKeyDown(KeyCode.Escape);
        if(cancel || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.P))
        {
            if(!cancel){target.SetPrice(price);ShopStock.Refresh();}
            target=null;
            gun.gameObject.SetActive(false);
            if(!UIKit.MenuOpen)FPSController.InputBlocked=false;
            return;
        }
        float scroll=Input.mouseScrollDelta.y;
        int d=scroll>0 || Input.GetKeyDown(KeyCode.RightArrow)?1:scroll<0 || Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
        if(d==0)return;
        price=Mathf.Clamp(price+d*(Input.GetKey(KeyCode.LeftShift)?10:100),10,2*list);
        Refresh();
    }
}
