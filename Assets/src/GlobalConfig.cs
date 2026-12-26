using UnityEngine;
using System;

/// <summary>
/// Configurazione globale del gioco - Tutte le variabili configurabili dall'Inspector
/// </summary>
public class GlobalConfig : MonoBehaviour
{
    public static GlobalConfig Instance { get; private set; }

    [Header("=== TEMPO E CICLO GIORNO/NOTTE ===")]
    [Tooltip("Velocità del tempo (1 = tempo reale, 60 = 1 minuto reale = 1 ora di gioco)")]
    public float timeScale = 60f;
    
    [Tooltip("Ora in cui il giocatore si sveglia (formato 24h)")]
    public float wakeUpHour = 7f;
    
    [Tooltip("Minuti di sveglia")]
    public float wakeUpMinute = 0f;

    [Header("=== ORARI SUPERMERCATO ===")]
    [Tooltip("Ora di apertura mattutina")]
    public float morningOpenTime = 8f;
    
    [Tooltip("Ora di chiusura pranzo")]
    public float lunchCloseTime = 12.5f; // 12:30
    
    [Tooltip("Ora di riapertura pomeridiana")]
    public float afternoonOpenTime = 15.5f; // 15:30
    
    [Tooltip("Ora di chiusura serale")]
    public float eveningCloseTime = 20f;

    [Header("=== ORARI BAR ===")]
    [Tooltip("Ora di apertura del bar")]
    public float barOpenTime = 20f;
    
    [Tooltip("Ora di chiusura del bar")]
    public float barCloseTime = 24f;

    [Header("=== CASSA E CLIENTI ===")]
    [Tooltip("Massimo numero di persone in fila alla cassa")]
    public int maxQueueSize = 3;
    
    [Tooltip("Tempo massimo di attesa prima di mettersi in fila (minuti di gioco)")]
    public float maxWaitTimeBeforeQueue = 2f;
    
    [Tooltip("Tempo massimo di attesa in fila (minuti di gioco)")]
    public float maxWaitTimeInQueue = 20f;
    
    [Tooltip("Distanza massima per interagire con NPC")]
    public float interactionDistance = 3f;
    
    [Header("=== PREZZI (elasticità) ===")]
    [Tooltip("Sovrapprezzo sul listino che i clienti accettano sempre (0.05 = +5%)")]
    public float priceFreeMargin = 0.05f;

    [Tooltip("Sovrapprezzo a cui nessuno compra più (0.4 = +40%). Tra il margine libero e questo valore la probabilità di acquisto scende linearmente")]
    public float priceZeroAt = 0.4f;

    [Tooltip("Bonus di scelta per i prodotti sotto listino: a -20% il peso sale di 0.2 * questo valore")]
    public float discountWeightBonus = 0.5f;

    [Tooltip("Quanto cala l'afflusso di clienti domani per ogni cliente uscito lamentandosi oggi (0.1 = -10%)")]
    public float gossipPerComplaint = 0.1f;

    [Tooltip("Calo massimo dell'afflusso di clienti dovuto al passaparola (0.5 = al massimo -50%)")]
    public float gossipMaxPenalty = 0.5f;

    [Header("=== NPC UNICI ===")]
    [Tooltip("Numero di NPC unici che entrano nel negozio")]
    public int uniqueNPCCount = 7;
    
    [Tooltip("Numero minimo di NPC al bar la sera")]
    public int minNPCsAtBar = 3;
    
    [Tooltip("Numero massimo di NPC al bar la sera")]
    public int maxNPCsAtBar = 4;

    [Header("=== GIORNO DELLA SETTIMANA ===")]
    [Tooltip("Giorno iniziale (0=Lunedì, 6=Domenica)")]
    public int startDayOfWeek = 0;

    [Header("=== OGGETTI E SCAFFALI ===")]
    [Tooltip("Distanza massima per afferrare oggetti")]
    public float grabDistance = 2.5f;
    
    [Tooltip("Velocità di rotazione degli oggetti tenuti")]
    public float objectRotationSpeed = 100f;
    
    [Tooltip("Offset dell'oggetto tenuto rispetto alla mano")]
    public Vector3 handOffset = new Vector3(0.3f, -0.3f, 0.5f);
    
    [Tooltip("Distanza minima scaffale per posizionare oggetti")]
    public float shelfPlacementDistance = 2f;
    
    [Tooltip("Distanza minima tra oggetti sullo scaffale")]
    public float minItemDistance = 0.2f;
    
    [Tooltip("Moltiplicatore per il prezzo suggerito (variazione casuale ±%)")]
    public float priceSuggestionVariation = 0.1f;
    
    [Tooltip("Forza del lancio degli oggetti")]
    public float throwForce = 10f;
    
    [Tooltip("Forza verso l'alto del lancio")]
    public float throwUpwardForce = 2f;

    [Header("=== PULIZIE (Venerdì) ===")]
    [Tooltip("Costo per chiamare la signora delle pulizie")]
    public float cleaningServiceCost = 50f;

    [Header("=== LIGHTING ===")]
    [Tooltip("Colore della luce diurna")]
    public Color dayLightColor = Color.white;
    
    [Tooltip("Intensità della luce diurna")]
    public float dayLightIntensity = 1f;
    
    [Tooltip("Colore della luce notturna")]
    public Color nightLightColor = new Color(0.2f, 0.2f, 0.4f);
    
    [Tooltip("Intensità della luce notturna")]
    public float nightLightIntensity = 0.3f;

    [Header("=== SOLDI ===")]
    [Tooltip("Risparmi di partenza in lire (la X della trama)")]
    public int startingSavings = 500000;

[Tooltip("Costo di un ingrediente messo da parte per il pranzo di Natale")]
public int ingredienteNatale = 15000;

    [Tooltip("Affitto giornaliero della bottega in lire, addebitato a fine giornata")]
    public int dailyRent = 12000;

    [Tooltip("Bollette giornaliere (luce, riscaldamento) in lire, addebitate a fine giornata")]
    public int dailyBills = 7000;

    [Tooltip("Costo in lire di un giro offerto al bar (beve l'altro, non tu)")]
    public int barRoundCost = 3000;

    [Header("=== FIGLIA ===")]
    [Tooltip("Probabilità che la figlia mangi dolci di nascosto se ce ne sono in negozio (0-1)")]
    public float daughterSweetProbability = 0.6f;

    [Tooltip("Quantità di Industrial che la figlia aggiunge quando mangia dolci")]
    public int daughterSweets = 1;


    [Tooltip("Notti da stare a casa affinché la figlia risponda sinceramente")]
    public int daughterNightsHome = 2;

    [Tooltip("Probabilità giornaliera che la figlia disegni il marchio")]
    public float daughterDrawProbability = 0.4f;

    [Header("=== CAMION ===")]
    [Tooltip("Sconto per i prodotti industriali al camion (0.4 = pagati il 60% del listino di costo)")]
    public float truckIndustrialDiscount = 0.4f;

    [Tooltip("Ricarico sui freschi/naturali al camion (0.12 = pagati il 112% del costo): tiene stretto il margine del naturale")]
    public float truckSurchargeNatural = 0.12f;

    [Tooltip("Pezzi per ordine")]
    public int truckOrderQuantity = 5;
    [Header("=== CLIENTI ===")]
    [Tooltip("Secondi reali minimi tra un ingresso e l'altro")]
    public float customerSpawnMin = 15f;

    [Tooltip("Secondi reali massimi tra un ingresso e l'altro")]
    public float customerSpawnMax = 35f;

    [Tooltip("Clienti contemporanei nel negozio")]
    public int maxCustomersInShop = 4;

    [Tooltip("Velocità di camminata dei clienti (m/s)")]
    public float customerSpeed = 1.6f;
    [Header("=== FLUSSO GIORNATA ===")]
    [Tooltip("Oltre questa distanza dal punto d'ingresso del negozio, all'apertura compare 'vai al negozio' (metri)")]
    public float shopFarDistance = 15f;
    [Header("=== MONDO ===")]
    [Tooltip("Durata (s) di ciascuna metà della dissolvenza nera quando si attraversa una porta")]
    public float doorFadeSeconds = 0.35f;

    [Tooltip("Intensità delle luci a soffitto (negozio, casa, bar)")]
    public float shopLightIntensity = 2f;

    [Tooltip("Raggio delle luci a soffitto")]
    public float shopLightRange = 7f;

    [Tooltip("Intensità dei lampioni di Viale Europa (spot verso il basso, range ~15 m, accesi dalla sera)")]
    public float streetLampIntensity = 28f;
    [Header("=== ATMOSFERA ===")]
    [Tooltip("Densità minima nebbia (di giorno: velo lieve come nelle foto)")]
    public float fogDensityMin = 0.004f;

    [Tooltip("Nebbia volumetrica bassa all'esterno. Zero disattiva il passaggio.")]
    [Range(0f,2f)] public float mistStrength = .85f;

    [Tooltip("Diffusione della luce dei lampioni nella nebbia")]
    [Range(0f,.05f)] public float lampScatter = .009f;

    [Tooltip("Anisotropia Henyey-Greenstein dei lampioni (0 = uguale in tutte le direzioni, >0 = alone verso chi guarda controluce)")]
    [Range(0f,.9f)] public float lampScatterG = .45f;

    [Tooltip("Alone attorno alla testa dei lampioni, visibile anche da lontano")]
    [Range(0f,2f)] public float lampHalo = .35f;

    [Tooltip("Quanto si scurisce ancora il cielo a notte fonda (1 = solo nightSkyExposure)")]
    [Range(.05f,1f)] public float nightSkyDeep = .7f;

    [Tooltip("Densità massima nebbia (notte profonda)")]
    public float fogDensityMax = 0.05f;

    [Tooltip("Nebbia extra aggiunta alla densità nella notte profonda (si somma a fogDensityMax)")]
    public float nightFogExtra = 0.04f;

    [Tooltip("Colore della nebbia di notte (scuro, quasi nero)")]
    public Color nightFogColor = new Color(0.03f, 0.04f, 0.07f);

    [Tooltip("Intensità della luce ambientale di notte (1 = come di giorno)")]
    public float nightAmbientIntensity = 0.45f;

    [Tooltip("Scala la nebbia che si somma alla densità minima di notte (1 = come da fogDensity*, 0.45 = cupa ma si leggono ancora gli edifici)")]
    [Range(0.1f, 1f)] public float nightFogScale = 0.45f;

    [Tooltip("Esposizione del cielo di notte rispetto al giorno (1 = invariata, 0.25 = cielo scuro ma non nero)")]
    [Range(0.02f, 1f)] public float nightSkyExposure = 0.25f;

    [Tooltip("Moltiplicatore della luce direzionale di notte (si applica a nightLightIntensity)")]
    public float nightSunMultiplier = 1.3f;

    [Tooltip("Moltiplicatore densità nebbia per ogni giorno passato")]
    public float fogDensityDayMultiplier = 0.005f;

    [Tooltip("Probabilità tremolio luci negozio (0-1)")]
    public float shopLightFlickerChance = 0.04f;

    [Tooltip("Durata del tremolio in secondi")]
    public float shopLightFlickerDuration = 0.1f;

    [Tooltip("Moltiplicatore frequenza tremolio dal giorno 3+")]
    public float flickerFrequencyMultiplierDay3Plus = 2f;

    [Tooltip("Intensità della luce nel cielo per le prese")]
    public float skyLightIntensity = 3f;

    [Tooltip("Durata della luce nel cielo in secondi")]
    public float skyLightDuration = 3f;

    [Tooltip("Clip audio opzionale per le notti di presa")]
    public AudioClip humClip;

    [Header("=== POST-PROCESSING (PostFx.cs) ===")]
    [Tooltip("Attiva il Volume globale di post-processing creato da codice")]
    public bool postFxEnabled = true;

    [Tooltip("Peso dell'inquietudine che cresce coi giorni (0 = giorno 1, 1 = ultimo giorno)")]
    [Range(0f, 1f)] public float postFxDayWeight = 0.6f;

    [Tooltip("Peso dell'inquietudine di notte/al bar (si somma a quella dei giorni)")]
    [Range(0f, 1f)] public float postFxNightWeight = 0.4f;

    [Tooltip("Secondi che impiega l'inquietudine a spostarsi verso il nuovo valore (cambio fase)")]
    public float postFxSmoothTime = 3f;

    [Tooltip("Durata in secondi del picco quando qualcuno viene preso")]
    public float postFxSpikeDuration = 2.5f;

    [Tooltip("Quanta inquietudine aggiunge il picco al suo massimo (0-1)")]
    [Range(0f, 1f)] public float postFxSpikeAmount = 0.5f;

    [Tooltip("Vignetta a inquietudine 0 e 1")]
    public Vector2 postFxVignette = new Vector2(0.18f, 0.5f);

    [Tooltip("Colore della vignetta")]
    public Color postFxVignetteColor = new Color(0.02f, 0.01f, 0.02f);

    [Tooltip("Grana della pellicola a inquietudine 0 e 1")]
    public Vector2 postFxGrain = new Vector2(0.1f, 0.55f);

    [Tooltip("Saturazione (-100..100) a inquietudine 0 e 1: scende per desaturare")]
    public Vector2 postFxSaturation = new Vector2(-5f, -45f);

    [Tooltip("Aberrazione cromatica a inquietudine 0 e 1 (tienila minima)")]
    public Vector2 postFxChromatic = new Vector2(0f, 0.2f);

    [Tooltip("Intensità del bloom (insegne, finestre emissive)")]
    public float postFxBloomIntensity = 0.6f;

    [Tooltip("Soglia del bloom: più alta = brillano solo le luci forti")]
    public float postFxBloomThreshold = 1.0f;

    [Tooltip("Stile PS1: abbassa la risoluzione di rendering (renderScale dell'asset URP). Disattivo di default")]
    public bool postFxPs1Style = false;

    [Tooltip("Render scale dello stile PS1 (0.25-1)")]
    [Range(0.25f, 1f)] public float postFxPs1RenderScale = 0.4f;


    // VARIABILI RUNTIME (non modificabili dall'inspector)
    [HideInInspector] public float currentHour = 7f;
    [HideInInspector] public float currentMinute = 0f;
    [HideInInspector] public int currentDayOfWeek = 0;
    [HideInInspector] public bool isShopOpen = false;
    [HideInInspector] public bool isBarOpen = false;
    [HideInInspector] public bool playerIsAwake = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        currentDayOfWeek = startDayOfWeek;
        currentHour = wakeUpHour;
        currentMinute = wakeUpMinute;
    }

    /// <summary>
    /// Returns the current day of the week name
    /// </summary>
    public string GetDayName()
    {
        string[] days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        return days[currentDayOfWeek];
    }

    /// <summary>
    /// Advances to the next day
    /// </summary>
    public void NextDay()
    {
        currentDayOfWeek = (currentDayOfWeek + 1) % 7;
    }

    /// <summary>
    /// Checks if it's Friday
    /// </summary>
    public bool IsFriday()
    {
        return currentDayOfWeek == 4;
    }

    [Header("=== BANCO E CASSA ===")]
    [Tooltip("Secondi in più che il primo in fila concede per contare soldi e resto")]
    public float attesaAllaCassa = 90f;

    [Tooltip("Resto mancante (lire) che il cliente non nota: resta in cassetto come eccedenza")]
    public int tolleranzaResto = 100;
    [Range(0f, 1f), Tooltip("Quanti clienti si fermano al banco del taglio, se c'è qualcosa da affettare")]
    public float clientiAlTaglio = .45f;
    [Tooltip("Secondi che un cliente aspetta davanti al banco del taglio")]
    public float attesaAlTaglio = 60f;
    [Range(0f, 1f), Tooltip("Quanti chiedono di segnare la spesa sul libretto")]
    public float clientiACredito = .12f;
    [Header("=== VITA DI PAESE ===")]
    [Tooltip("Stesso seme = stesse abitudini")]
    public int villageSeed = 1994;
    public float villageWalkSpeed = 1.05f;
    public float villageOldWalkSpeed = .72f;
    [Tooltip("Oltre questa distanza i paesani non si disegnano")]
    public float villageHideDistance = 100f;
    public float villageSaluteDistance = 4.5f;
    [Header("Bosco (Understory.cs)")]
    [Tooltip("Raggio (m) dal paese entro cui crescono alberi veri; serve ricuocere il mondo")]
    public float boscoRaggio = 420f;
    [Range(0.3f, 2f)] public float boscoDensitaAlberi = 1f;
    [Range(0.2f, 2f)] public float boscoDensitaSottobosco = 1.25f;
    [Tooltip("Alberi a pieno dettaglio entro questa distanza (m)")]
    public float boscoLod0 = 32f;
    [Tooltip("Alberi semplificati fino a questa distanza, poi sagome")]
    public float boscoLod1 = 100f;
    [Tooltip("Oltre questa distanza (o meno, se la nebbia e' fitta) non si disegna nulla")]
    public float boscoVistaMax = 300f;
    [Range(0f, 3f)] public float boscoVento = 1f;

    [Header("=== FUMETTI E VOCI ===")]
    [Range(0f, 1f)] public float voceVolume = .35f;
    [Tooltip("Oltre questa distanza (m) niente nuvolette")]
    public float fumettoDistanza = 10f;
    [Tooltip("Oltre fumettoDistanza e fin qui si vede la nuvoletta vuota: qualcuno parla, ma non si legge (m)")]
    public float fumettoVuotoDistanza = 22f;
    [Tooltip("Secondi tra una battuta spontanea e l'altra: il paese deve restare silenzioso")]
    public float chiacchiereMin = 25f;
    public float chiacchiereMax = 60f;

    [Header("=== BOTTEGHE E CHIESA ===")]
    [Tooltip("Prezzo al banco delle botteghe: listino x ricarico, mai meno di listino + sovrapprezzo (così rivendere non rende)")]
    public float botteghePrezzoRicarico = 1.15f;
    public int botteghePrezzoMinimo = 300;
    [Tooltip("Pezzi per volta che macellaio e fioraia mandano in magazzino")]
    public int botteghePezziFornitura = 3;
    public int candelaPrezzo = 500;
    public int caffePrezzo = 1000;
    public int bibitaPrezzo = 1500;
    public int piattoPrezzo = 6000;

    [Header("=== SPECCHIO E BRACCIA ===")]
    [Tooltip("Altezza in pixel del riflesso (la larghezza segue lo schermo)")]
    public int specchioRisoluzione = 720;
    [Tooltip("Oltre questa distanza (m) lo specchio non riflette")]
    public float specchioDistanza = 6f;
    [Tooltip("Guardandosi: distanza dal vetro (m) e campo visivo (gradi)")]
    public float specchioPosa = .65f;
    public float specchioCampo = 50f;
    public bool bracciaAttive = true;

    [Header("=== IL MESE: PRESE, SETTA, DISCORSI ===")]
    public ParametriMese feste = new ParametriMese(); // nome nuovo: nella scena restano i valori dei 28 giorni

    [Header("=== MEZZI (Mezzi.cs) ===")]
    public float vespinaVelocita = 8.3f;   // m/s, circa 30 km/h
    public float apecarVelocita = 6.9f;    // circa 25 km/h
    public float vespinaSpunto = 3.2f;     // accelerazione, m/s2
    public float apecarSpunto = 2.0f;
    public float mezziFreno = 6f;
    [Range(0f, 1f), Tooltip("Inclinazione della visuale in curva con lo scooter: 0 = ferma del tutto")]
    public float mezziInclinazioneVisuale = .12f;
    [Range(0f, 1f)] public float motoreVolume = .22f;
}
