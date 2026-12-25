using UnityEngine;

public static partial class PasseggiataScena
{
    // dalla porta di casa alla strada principale (z = -6), poi giù per via Manzoni (punti di passeggiata.json)
    static readonly Vector2[] punti = { new Vector2(12.2f, -1.6f), new Vector2(12.2f, -5.9f), new Vector2(3f, -5.97f), new Vector2(3.34f, -20.77f), new Vector2(3.89f, -44.46f), new Vector2(4.5f, -71.11f) };

    /// <summary>Il percorso della passeggiata, appoggiato a terra. Lo usa anche il prologo (quadro 6).</summary>
    public static Vector3[] Percorso
    {
        get
        {
            var via = new Vector3[punti.Length];
            for (int i = 0; i < via.Length; i++)
                via[i] = new Vector3(punti[i].x, VillageDay.Ground(punti[i].x, punti[i].y, Canolo.GroundAt(punti[i].x, punti[i].y)), punti[i].y);
            return via;
        }
    }
}
