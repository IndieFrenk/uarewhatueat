using UnityEngine;

/// <summary>Bordo del mondo percorribile: avviso narrativo, poi barriera. Fa anche da rete di sicurezza se si cade sotto il terreno.</summary>
public sealed class Confine : MonoBehaviour
{
    public Rect area;   // x, z in metri (chiave "confine" di canolo_nuova.json)

    float prossimoAvviso, prossimoControllo;
    Vector3 ultimo;
    bool haUltimo;

    public void Costruisci()
    {
        void Muro(float x, float z, float w, float d)
        {
            var go = new GameObject("Barriera") { layer = 2 };
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, 0, z);
            go.AddComponent<BoxCollider>().size = new Vector3(w, 300, d);
        }
        Muro(area.center.x, area.yMin, area.width, 1);
        Muro(area.center.x, area.yMax, area.width, 1);
        Muro(area.xMin, area.center.y, 1, area.height);
        Muro(area.xMax, area.center.y, 1, area.height);
    }

    void Update()
    {
        if (Time.time < prossimoControllo) return;
        prossimoControllo = Time.time + .25f;
        var player = WorldAnchors.Player;
        if (!player) return;
        var p = player.position;
        var dove = new Vector2(p.x, p.z);
        if (!area.Contains(dove)) return;   // le stanze di casa e bar stanno fuori

        if (Time.time >= prossimoAvviso && Mathf.Min(p.x - area.xMin, area.xMax - p.x, p.z - area.yMin, area.yMax - p.z) < 10)
        {
            prossimoAvviso = Time.time + 30;
            UIKit.Toast("Meglio non allontanarsi: la bottega aspetta.");
        }

        var cc = player.GetComponent<CharacterController>();
        float suolo = Canolo.GroundAt(p.x, p.z);
        if (haUltimo && p.y < suolo - 2.5f)
        {
            cc.enabled = false;
            player.position = ultimo + Vector3.up * .2f;
            cc.enabled = true;
        }
        else if (cc && cc.isGrounded && p.y > suolo - .5f) { ultimo = p; haUltimo = true; }
    }
}
