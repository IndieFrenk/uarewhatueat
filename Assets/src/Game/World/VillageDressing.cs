using UnityEngine;

/// <summary>
/// Colori comuni del paese e punto d'ingresso del "Fuori". La piazza finta (facciate, arredo, chiesa, barriere) non c'e' piu': l'area giocabile e' Canolo Nuova vera
/// (Viale Europa, bottega, chiosco-bar, pineta) e la costruisce Canolo da Resources/canolo_nuova.json. L'esterno della bottega (bottega_esterno, bottega_arredo) lo posa
/// WorldBuilder nel gruppo Negozio; qui resta solo il vecchio modello v5 "bottega" come ripiego se quelli nuovi mancano.
/// Si chiama in fondo a WorldBuilder.Build().
/// </summary>
public static class VillageDressing
{
    internal static readonly Color Stone = new Color(.55f, .53f, .5f), Frame = new Color(.88f, .85f, .78f), Dark = new Color(.1f, .12f, .16f),
        Lit = new Color(.35f, .26f, .12f), WoodD = new Color(.28f, .18f, .1f), Asphalt = new Color(.4f, .4f, .39f);   // grigio chiaro e consumato come nelle foto (R2 A3)
    internal static readonly Color[] Walls = { new Color(.78f, .7f, .58f), new Color(.72f, .62f, .5f), new Color(.8f, .76f, .68f), new Color(.62f, .55f, .5f), new Color(.85f, .8f, .7f), new Color(.75f, .6f, .5f) };
    internal static readonly Color[] Roofs = { new Color(.5f, .25f, .2f), new Color(.42f, .22f, .18f), new Color(.35f, .3f, .3f) };

    public static void Build()
    {
        if (Resources.Load<GameObject>("Models/v5/nuova/bottega_esterno") == null) // ripiego: guscio v5 della vecchia piazza, in coordinate del negozio (centro x 3, fronte z -0,45, yaw 180)
        {
            var prefab = Resources.Load<GameObject>("Models/v5/bottega");
            if (prefab != null)
            {
                var g = Object.Instantiate(prefab, WorldBuilder.Group("Modelli"), false);
                foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                g.transform.localPosition = new Vector3(3, 0, -.45f);
                g.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }
        }
        Canolo.Build(); // il "Fuori": Canolo Nuova vera (rilievo, edifici, strade, area giocabile, pineta)
    }
}
