using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Giulia per mano: cammina accanto al giocatore (a sinistra), passa dove è passato lui quando di fianco non c'è posto,
/// sale sui mezzi col casco e ogni tanto dice una cosa. Sta sullo stesso oggetto di Daughter.
/// </summary>
public sealed class PerMano : MonoBehaviour
{
    static PerMano io;
    public static bool Tenuta => io && io.tenuta;

    bool tenuta, inSella, seduta;
    VillageFigure figura;
    Transform casco;
    Vector3 ultimo;
    float attesa, prossimaFrase;
    readonly List<Vector3> scia = new List<Vector3>(); // dove è passato il giocatore: lì non ci sono muri
    readonly List<(float x, float z)> altri = new List<(float x, float z)>();

    VillageFigure Figura => figura ? figura : figura = GetComponent<VillageFigure>();

    void Awake() => io = this;

    public static void Prendi()
    {
        if (!io || io.tenuta || !WorldAnchors.Player) return;
        Suono.Fai("persone/mano_giulia");
        io.tenuta = true; io.seduta = false;
        io.GetComponent<Collider>().isTrigger = true; // accanto a te non deve mai bloccarti
        io.Figura.Seated = false;
        io.scia.Clear();
        io.ultimo = WorldAnchors.Player.position;
        io.prossimaFrase = Time.time + 25;
        Regia.Mano(io.Figura);
    }

    /// <summary>Si siede accanto a te e ci resta finché non ti alzi.</summary>
    public static void Siede(Vector3 posto, float yaw)
    {
        if (!io) return;
        io.seduta = true;
        io.Figura.Seated = true;
        io.transform.SetPositionAndRotation(posto, Quaternion.Euler(0, yaw, 0));
        Regia.Mano(io.Figura, false);
    }

    public static void InPiedi()
    {
        if (!io || !io.seduta || !io.tenuta) return; // se le hai lasciato la mano resta seduta
        io.seduta = false;
        io.Figura.Seated = false;
        io.Accanto(WorldAnchors.Player);
        Regia.Mano(io.Figura);
    }

    /// <summary>Prima di portarla altrove: se era rimasta seduta, si alza.</summary>
    public static void Raddrizza()
    {
        if (!io || !io.seduta) return;
        io.seduta = false;
        io.Figura.Seated = false;
    }

    public static void Lascia()
    {
        if (!io || !io.tenuta) return;
        Suono.Fai("persone/mano_giulia");
        io.tenuta = false;
        if (io.inSella) io.Sella(false); // sulla panca resta seduta
        Regia.Mano(io.Figura, false);
        io.GetComponent<Collider>().isTrigger = false;
    }

    void Update()
    {
        var p = WorldAnchors.Player;
        if (!tenuta || seduta || !p) return;
        var mezzo = Mezzo.Guida;
        if (mezzo)
        {
            Sella(true);
            // apecar: accanto in cabina; vespina: dietro
            bool ape = mezzo.Id == "apecar";
            transform.SetPositionAndRotation(mezzo.transform.TransformPoint(ape ? new Vector3(.27f, .3f, .34f) : new Vector3(0, .36f, -.6f)), mezzo.transform.rotation);
            return;
        }
        if (inSella) { Sella(false); Accanto(p); Regia.Mano(Figura); }
        if ((p.position - ultimo).sqrMagnitude > 9) Accanto(p); // passata una porta
        ultimo = p.position;
        if (scia.Count == 0 || (scia[scia.Count - 1] - p.position).sqrMagnitude > .06f) scia.Add(p.position);
        if (scia.Count > 24) scia.RemoveAt(0);
        Cammina(p);
        if (Time.time >= prossimaFrase && !UIKit.MenuOpen)
        {
            prossimaFrase = Time.time + Random.Range(30f, 55f);
            Figura.Parla(Frase());
        }
    }

    void Cammina(Transform p)
    {
        Vector3 qui = transform.position, fianco = p.position - p.right * .55f;
        Vector3 meta = DaQui(qui, fianco) ? fianco : Dietro(.7f, p.position);
        Vector3 d = meta - qui; d.y = 0;
        float dist = d.magnitude;
        if (dist > 3.5f) { Accanto(p); return; }
        float x = qui.x, z = qui.z;
        if (dist > .06f)
        {
            float passo = Mathf.Min(2.8f, dist * 5) * Time.deltaTime; // al passo del giocatore, anche di corsa
            VillageDay.Others(transform, altri);
            altri.RemoveAll(o => (o.x - p.position.x) * (o.x - p.position.x) + (o.z - p.position.z) * (o.z - p.position.z) < .01f);
            if (Precedenza.Step(ref x, ref z, meta.x, meta.z, passo, altri, (a, b) => VillageDay.Free(a, b, qui.y))) attesa = 0;
            else if ((attesa += Time.deltaTime) > 1) { x = Mathf.MoveTowards(x, meta.x, passo); z = Mathf.MoveTowards(z, meta.z, passo); } // mai in stallo
        }
        var nuovo = new Vector3(x, Quota(x, z, p.position.y), z);
        var verso = dist > .25f ? new Vector3(d.x, 0, d.z) : p.forward;
        transform.SetPositionAndRotation(nuovo, Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(verso, Vector3.up)), 360 * Time.deltaTime));
        // se è rimasta indietro la mano si stacca, invece di allungare il braccio
        Regia.Mano(Figura, (nuovo - p.position).sqrMagnitude < 1.4f);
    }

    static bool DaQui(Vector3 da, Vector3 a) =>
        VillageDay.Free(a.x, a.z, a.y) && !Physics.Linecast(da + Vector3.up * .6f, a + Vector3.up * .6f, ~0, QueryTriggerInteraction.Ignore);

    Vector3 Dietro(float metri, Vector3 da)
    {
        for (int i = scia.Count - 1; i >= 0; i--)
        {
            metri -= Vector3.Distance(da, scia[i]);
            da = scia[i];
            if (metri <= 0) break;
        }
        return da;
    }

    void Accanto(Transform p)
    {
        var a = p.position - p.right * .55f;
        if (!VillageDay.Free(a.x, a.z, a.y)) a = p.position - p.forward * .5f;
        a.y = Quota(a.x, a.z, p.position.y);
        transform.SetPositionAndRotation(a, Quaternion.Euler(0, p.eulerAngles.y, 0));
        scia.Clear(); ultimo = p.position;
    }

    // il piano sotto i suoi piedi, cercato da poco sopra quelli del giocatore
    static float Quota(float x, float z, float piedi) =>
        Physics.Raycast(new Vector3(x, piedi + .7f, z), Vector3.down, out var h, 2f, ~0, QueryTriggerInteraction.Ignore)
        && !(h.collider is CharacterController) ? h.point.y : piedi;

    void Sella(bool si)
    {
        inSella = si;
        Figura.Seated = si;
        Mezzo.Passeggera = si ? transform : null;
        if (si) Regia.Mano(Figura, false);
        if (si && !casco && Figura.Testa)
        {
            casco = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            casco.name = "Casco";
            Destroy(casco.GetComponent<Collider>());
            casco.SetParent(Figura.Testa, false);
            casco.localPosition = new Vector3(0, .1f, -.015f);
            casco.localScale = new Vector3(.27f, .2f, .29f);
            casco.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(.72f, .1f, .09f));
        }
        if (casco) casco.gameObject.SetActive(si);
    }

    static string Frase()
    {
        var s = GameState.Current;
        if (Mezzo.Guidato) return "Piano nelle curve!";
        if (NovenaScena.InCorso) return new[] { "Ho freddo ai piedi.", "Mamma cantava piano.", "Quella panca era piena.", "Posso tenere io il libretto?" }[Random.Range(0, 4)];
        string[] frasi = Giornata.AspettaScuola(s)
            ? new[] { "La cartella pesa.", "Mi vieni a prendere tu?", "Oggi c'è la tabellina del sette." }
            : s.Phase == GamePhase.Evening
                ? new[] { "Si sente la campana.", "Hai le mani fredde.", "Andiamo dove vuoi tu.", "Guarda quante finestre spente." }
                : new[] { "Ho le mani fredde.", "Mamma camminava da questa parte.", "Quanto manca a Natale?", "Non lasciarmi la mano sulla strada." };
        return frasi[Random.Range(0, frasi.Length)];
    }

    void OnDestroy() { Mezzo.Passeggera = null; if (io == this) io = null; }
}
