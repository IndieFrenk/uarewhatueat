using System.Collections.Generic;
using UnityEngine;

// Cartellini solidali col bordo del ripiano. Il testo segue la merce presente.
public sealed class ShelfPrice : MonoBehaviour
{
    static readonly List<ShelfPrice> tags=new List<ShelfPrice>();
    TextMesh label;
    int lastPrice=-1;
    string lastProduct;
    Freschezza lastState;

    internal static void Create(Transform slot,Vector3 outward)
    {
        var tag=slot.gameObject.AddComponent<ShelfPrice>();
        var paper=WorldBuilder.Box("Prezzo",slot,slot.position+outward*.239f-Vector3.up*.025f,
            new Vector3(.35f,.049f,.004f),BottegaUI.Paper);
        Object.DestroyImmediate(paper.GetComponent<Collider>());
        paper.transform.rotation=Quaternion.LookRotation(-outward);
        tag.label=new GameObject("Lire").AddComponent<TextMesh>();
        var t=tag.label.transform;
        t.SetParent(slot,false);
        t.SetPositionAndRotation(paper.transform.position+outward*.004f,paper.transform.rotation);
        tag.label.font=UIKit.DefaultFont;
        tag.label.GetComponent<MeshRenderer>().sharedMaterial=tag.label.font.material;
        tag.label.anchor=TextAnchor.MiddleCenter;
        tag.label.fontStyle=FontStyle.Bold;
        tag.label.fontSize=64;
        tag.label.color=BottegaUI.Ink;
        tag.label.characterSize=.0035f;
        tags.Add(tag);
    }

    void OnDestroy() => tags.Remove(this);

    internal static void Refresh()
    {
        foreach(var tag in tags)
        {
            ShopItem item=null;
            foreach(var candidate in ShopItem.All)
            {
                if(!candidate.isPlaced) continue;
                var delta=candidate.transform.position-tag.transform.position;
                if(delta.y<0 || delta.y>.21f || delta.x*delta.x+delta.z*delta.z>.015f) continue;
                item=candidate;
                break;
            }
            int price=item?item.assignedPrice:0;
            string id=item?item.productId:null;
            var state=item?item.Freschezza:Freschezza.Buono;
            if(price==tag.lastPrice && id==tag.lastProduct && state==tag.lastState) continue;
            tag.lastState=state;
            tag.label.color=state==Freschezza.Buono?BottegaUI.Ink:BottegaUI.Red;
            tag.lastPrice=price;
            tag.lastProduct=id;
            tag.label.text=!item ? "" : item.itemName+(state==Freschezza.Scaduto ? "   SCADUTO" :
                (price>0 ? "   L. "+HUD.Lire(price) : "")+(state==Freschezza.InScadenza ? "   SCADE" : ""));
            tag.label.characterSize=.0035f*Mathf.Min(1,24f/Mathf.Max(1,tag.label.text.Length));
        }
    }
}
