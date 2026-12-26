using System;
using System.IO;
using System.Linq;
using UnityEngine;

// Snapshot tra la risoluzione della notte e la prima azione del giorno.
[Serializable]
internal sealed class MorningSave
{
    [Serializable] class Person
    {
        public string id;
        public float mark, natural;
        public bool taken, warned, derided, hasNatural;
        public int takenDay, veri;
        public float fiducia, tendenza;
        public bool hasFede; // false nei salvataggi vecchi
        public int[] toni;
    }
    [Serializable] class Item
    {
        public string id;
        public int price;
        public Vector3 position;
        public Quaternion rotation;
        public bool placed, held;
        public int arrived; // 0 nei salvataggi vecchi
    }
    [Serializable] class Order { public string id; public int count; }

    const int Version = 2; // 1 = partita da 28 giorni
    public int version, day, seed, starting, savings, fragments, industrial, natural, nights;
    public int sweets, totalSweets, drawings, complaints, alliance; // alliance 0 nei salvataggi vecchi
    public bool met, prologo;
    public string[] clues;
    public string news;
    [SerializeField] Person[] people;
    [SerializeField] Item[] items;
    [SerializeField] Order[] orders;
    [SerializeField] Order[] prices; // listino; assente nei salvataggi vecchi
    // chiesa e botteghe; assenti nei salvataggi vecchi
    [SerializeField] Order[] offerte; // id = giorno, count = lire
    [SerializeField] int[] candele;
    public int offerteSetta;
    [SerializeField] Order[] presi; // pezzi comprati al banco nel giorno giornoBotteghe
    [SerializeField] string[] fatti;
    public int giornoBotteghe;
    // quaderno degli acquisti, crediti, banco del taglio e vetrina; assenti nei salvataggi vecchi
    [Serializable] class Riga { public int giorno, mossa; public string chi, cosa; public float segno; }
    [Serializable] class Aperto { public string id; public int grammi, arrivo; }
    [SerializeField] Riga[] acquisti;
    [SerializeField] Order[] debiti;
    [SerializeField] Aperto[] aperti;
    public string vetrina;
    public int vetrinaArrivo, vetrinaPrezzo;
    public Mezzo.Salvato[] mezzi;    // dove sono i mezzi (il carico e' tra gli items); assente nei salvataggi vecchi

    internal static MorningSave Loaded { get; private set; }
    internal static bool ReadError { get; private set; }
    internal static bool Vecchio { get; private set; }
    internal static int LastSavedDay { get; private set; }
    static string FileName => Path.Combine(Application.persistentDataPath, "risveglio.json");

    // il gioco si chiamava «My project (5)»: chi aveva una partita la ritrova
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Trasloco()
    {
        try
        {
            var vecchio = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "..", "..", "DefaultCompany", "My project (5)", "risveglio.json"));
            if (!File.Exists(FileName) && File.Exists(vecchio)) File.Copy(vecchio, FileName);
        }
        catch (Exception e) { Debug.LogWarning("Salvataggio vecchio non copiato: " + e.Message); }
    }

    internal static bool Write(GameState s, string news)
    {
        try
        {
            var daughter = UnityEngine.Object.FindAnyObjectByType<Daughter>();
            var customers = UnityEngine.Object.FindAnyObjectByType<NPCManager>();
            var save = new MorningSave {
                mezzi=Mezzo.Stato(),
                version=Version, day=s.Day, news=news, seed=s.Rng.Next(),
                starting=s.Money.StartingSavings, savings=s.Money.Savings,
                fragments=s.SymbolFragments, clues=s.Clues.ToArray(), met=s.MetConspiracist, prologo=s.PrologoVisto,
                industrial=s.IndustrialSoldTotal, natural=s.NaturalSoldTotal, nights=s.NightsDaughterAlone,
                sweets=daughter.sweetsLastNight, totalSweets=daughter.sweetsTotal, drawings=daughter.drawings,
                complaints=customers.complaintsToday, alliance=s.Alleanza,
                people=s.Everyone().Select(v=>new Person {
                    id=v.Id, mark=v.Mark, taken=v.Taken, takenDay=v.TakenOnDay, warned=v.Warned, derided=v.Derided,
                    hasFede=true, fiducia=v.Fiducia, tendenza=v.Tendenza, veri=v.PastiVeri, toni=v.Toni,
                    hasNatural=v.Habits.TryGetValue(FoodKind.Natural,out float weight), natural=weight
                }).ToArray(),
                items=ShopItem.All.Where(i=>i && i.Product!=null).Select(i=>new Item {
                    id=i.productId, price=i.assignedPrice, position=i.transform.position,
                    rotation=i.transform.rotation, placed=i.isPlaced, held=i.isBeingHeld, arrived=i.arrivedDay
                }).ToArray(),
                orders=s.PendingOrder.Select(o=>new Order { id=o.Key,count=o.Value }).ToArray(),
                prices=s.Prices.Select(o=>new Order { id=o.Key,count=o.Value }).ToArray(),
                offerte=s.Botteghe.Offerte.Select(o=>new Order { id=o.giorno.ToString(),count=o.lire }).ToArray(),
                candele=s.Botteghe.Candele.ToArray(),
                offerteSetta=s.Botteghe.OfferteSetta,
                giornoBotteghe=s.Botteghe.Giorno,
                presi=s.Botteghe.Presi.Select(o=>new Order { id=o.Key,count=o.Value }).ToArray(),
                fatti=s.Botteghe.Fatti.ToArray(),
                acquisti=s.Registro.Righe.Select(r=>new Riga { giorno=r.Giorno,mossa=(int)r.Mossa,chi=r.Chi,cosa=r.Cosa,segno=r.Segno }).ToArray(),
                debiti=s.Registro.Debiti.Select(o=>new Order { id=o.Key,count=o.Value }).ToArray(),
                aperti=s.Registro.Aperti.Select(o=>new Aperto { id=o.Key,grammi=o.Value.grammi,arrivo=o.Value.arrivo }).ToArray(),
                vetrina=s.Registro.Vetrina, vetrinaArrivo=s.Registro.VetrinaArrivo, vetrinaPrezzo=s.Registro.VetrinaPrezzo
            };
            s.Rng = new System.Random(save.seed);
            s.Seed = save.seed;
            string path=FileName;
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(save));
            if(File.Exists(path)) File.Replace(path+".tmp",path,null);
            else File.Move(path+".tmp",path);
            LastSavedDay=s.Day;
            return true;
        }
        catch(Exception e) { Debug.LogWarning("Salvataggio fallito. "+e.Message); return false; }
    }

    internal static GameState Read(GameState fresh)
    {
        Loaded=null;
        ReadError=false;
        Vecchio=false;
        LastSavedDay=0;
        if(!File.Exists(FileName)) return fresh;
        try
        {
            var a=JsonUtility.FromJson<MorningSave>(File.ReadAllText(FileName));
            if(a.version==1) { Vecchio=true; ReadError=true; return fresh; }
            if(a.version!=Version || a.day<2 || a.day>GameState.LastDay || a.savings<0 || a.starting<0 ||
                a.items.Any(i=>Catalog.Get(i.id)==null || i.price<0 || i.held && i.placed) ||
                a.items.Count(i=>i.held)>1 || a.orders.Any(o=>Catalog.Get(o.id)==null || o.count<=0) ||
                a.clues.Any(string.IsNullOrEmpty)) throw new InvalidDataException();
            var s=new GameState(a.seed,a.starting) {
                Day=a.day, SymbolFragments=a.fragments, MetConspiracist=a.met, PrologoVisto=a.prologo,
                IndustrialSoldTotal=a.industrial, NaturalSoldTotal=a.natural, NightsDaughterAlone=a.nights,
                Alleanza=a.alliance, Par=fresh.Par
            };
            Roster.Populate(s);
            s.Money.Spend(a.starting);
            s.Money.Earn(a.savings);
            s.Money.EndDay();
            s.Clues.UnionWith(a.clues);
            foreach(var o in a.orders) s.PendingOrder.Add(o.id,o.count);
            if(a.prices!=null) foreach(var o in a.prices) s.Prices[o.id]=o.count;
            var b=s.Botteghe;
            if(a.offerte!=null) foreach(var o in a.offerte) b.Offerte.Add((int.Parse(o.id),o.count));
            if(a.candele!=null) b.Candele.UnionWith(a.candele);
            b.Giorno=a.giornoBotteghe;
            b.OfferteSetta=a.offerteSetta;
            if(a.presi!=null) foreach(var o in a.presi) b.Presi[o.id]=o.count;
            if(a.fatti!=null) b.Fatti.UnionWith(a.fatti);
            var reg=s.Registro;
            if(a.acquisti!=null) foreach(var r in a.acquisti) reg.Righe.Add(new Acquisto { Giorno=r.giorno,Mossa=(Mossa)r.mossa,Chi=r.chi,Cosa=r.cosa,Segno=r.segno });
            if(a.debiti!=null) foreach(var o in a.debiti) reg.Debiti[o.id]=o.count;
            if(a.aperti!=null) foreach(var o in a.aperti) reg.Aperti[o.id]=(o.grammi,o.arrivo);
            if(!string.IsNullOrEmpty(a.vetrina) && Catalog.Get(a.vetrina)!=null) { reg.Vetrina=a.vetrina; reg.VetrinaArrivo=a.vetrinaArrivo; reg.VetrinaPrezzo=a.vetrinaPrezzo; }
            foreach(var v in s.Everyone())
            {
                var p=a.people.Single(x=>x.id==v.Id);
                v.Mark=p.mark; v.Taken=p.taken; v.TakenOnDay=p.takenDay;
                v.Warned=p.warned; v.Derided=p.derided;
                if(p.hasFede) Fede.Ripristina(v, p.fiducia, p.tendenza, p.veri, p.toni);
                if(p.hasNatural) v.Habits[FoodKind.Natural]=p.natural;
            }
            Loaded=a;
            LastSavedDay=a.day;
            return s;
        }
        catch(Exception e)
        {
            ReadError=true;
            Debug.LogWarning("Salvataggio illeggibile. "+e.Message);
            return fresh;
        }
    }

    internal void RestoreStock()
    {
        foreach(var i in items)
        {
            var item=ShopItem.Spawn(Catalog.Get(i.id),i.position);
            item.transform.SetPositionAndRotation(i.position,i.rotation);
            item.assignedPrice=i.price;
            if(i.arrived>0) item.arrivedDay=i.arrived; // vecchio salvataggio: resta il giorno di oggi
            if(i.placed) item.OnPlace();
            else if(i.held) WorldAnchors.Player.GetComponent<PlayerInteraction>().GrabItem(item);
        }
    }

    internal static bool Clear()
    {
        try { File.Delete(FileName); LastSavedDay=0; return true; }
        catch(Exception e) { Debug.LogWarning(e.Message); return false; }
    }
}
