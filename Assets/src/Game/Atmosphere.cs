using UnityEngine;
using System.Collections;

/// <summary>
/// Gestisce l'atmosfera del gioco: nebbia progressiva, tremolio luci, luce nel cielo per le prese.
/// </summary>
public class Atmosphere : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(Atmosphere)).AddComponent<Atmosphere>();

    private GlobalConfig cfg;
    private float lastFlickerTime;
    private float nextFlickerInterval;
    private AudioSource audioSource;
    private Color dayFogColor;
    private Material skyMat;
    private float dayExposure;
    private float dayReflections;
    private Material originalSky;
    Camera view;
    float originalFar;
    float nextStockCheck;
    Vector3 lastView;

    void Start()
    {
        view = Camera.main;
        if (view) originalFar = view.farClipPlane;
        cfg = GlobalConfig.Instance;
        gameObject.AddComponent<ValleyMist>();
        RenderSettings.fog = true;
        dayFogColor = RenderSettings.fogColor;
        dayReflections = RenderSettings.reflectionIntensity;
        originalSky = RenderSettings.skybox;
        // Il sole proietta ombre morbide su balconi, pensiline e pini.
        var sun = RenderSettings.sun;
        if (sun == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) { sun.shadows = LightShadows.Soft; sun.shadowStrength = .72f; }
        // copia in memoria: così di notte si scurisce il cielo senza toccare l'asset
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
        {
            skyMat = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyMat;
            // cielo meno saturo (nelle foto e' velato): nello shader Procedural un tinta piu' calda sul rosso e piu' bassa sul blu riduce lo scattering del blu rispetto al rosso
            // (con (.5,.5,.5) il blu domina 3,4 a 1: con questa tinta circa 1,7 a 1) e un'esposizione piu' bassa spegne il colore
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(.68f, .52f, .34f));
            dayExposure = skyMat.GetFloat("_Exposure") * .8f;
            skyMat.SetFloat("_Exposure", dayExposure);
        }

        // Iscriviti agli eventi
        if (GameState.Current != null)
            GameState.Current.VillagerTaken += OnVillagerTaken;

        // Setup audio source per le notti di presa
        if (cfg.humClip != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = cfg.humClip;
            audioSource.volume = 0.3f;
            audioSource.playOnAwake = false;
            Suono.Instrada(audioSource, Canale.Effetti);
        }

        ComputeNextFlickerInterval();
    }

    void Update()
    {
        UpdateFog();
        UpdateShopLights();
    }

    void LateUpdate()
    {
        if (!view) return;
        var eye = view.transform.position;
        bool room = (WorldAnchors.HomeSpawn && (eye - WorldAnchors.HomeSpawn.position).sqrMagnitude < 576f)
                 || (WorldAnchors.BarSpawn && (eye - WorldAnchors.BarSpawn.position).sqrMagnitude < 576f);
        float far = originalFar;
        if (room) far = Mathf.Min(far, 35f);
        else if (RenderSettings.fog && RenderSettings.fogMode == FogMode.ExponentialSquared && RenderSettings.fogDensity > 0)
        {
            // Oltre tre lunghezze di attenuazione resta circa lo 0,01% del colore.
            far = Mathf.Min(far, Mathf.Max(260f, 3f / RenderSettings.fogDensity));
        }
        if (Mathf.Abs(view.farClipPlane - far) > .01f) view.farClipPlane = far;

        if (Time.unscaledTime < nextStockCheck && (eye - lastView).sqrMagnitude < 4f) return;
        nextStockCheck = Time.unscaledTime + .2f;
        lastView = eye;
        foreach (var item in ShopItem.All) item.UpdateVisibility(eye);
    }

    void UpdateFog()
    {
        if (cfg == null) return;

        float hour = cfg.currentHour + cfg.currentMinute / 60f;
        float dayMultiplier = (GameState.Current.Day - 1) * cfg.fogDensityDayMultiplier;

        // Nebbia principalmente di sera e al primo mattino.
        float fogIntensity = 0f;

        if (hour >= 17f || hour < 8f)
        {
            // Foschia residua al risveglio, banco di nebbia già visibile alla chiusura.
            if (hour >= 17f)
                fogIntensity = Mathf.InverseLerp(17f, 23f, hour);
            else
                fogIntensity = Mathf.InverseLerp(8f, 3f, hour);

            fogIntensity = Mathf.Clamp01(fogIntensity);
        }

        // notte profonda: nebbia più fitta, scura, e luce ambientale che cala (cresce con l'ora, quindi col bar)
        float deep = fogIntensity * fogIntensity;
        float max = cfg.fogDensityMax + cfg.nightFogExtra * deep + dayMultiplier;
        float density = Mathf.Lerp(cfg.fogDensityMin, cfg.fogDensityMax, fogIntensity) + cfg.nightFogExtra * deep + dayMultiplier;
        density = cfg.fogDensityMin + (density - cfg.fogDensityMin) * cfg.nightFogScale; // più nebbia = meno leggibile: la scala la tiene a bada
        RenderSettings.fogDensity = Mathf.Clamp(density, cfg.fogDensityMin, max);
        RenderSettings.fogColor = Color.Lerp(dayFogColor, cfg.nightFogColor, fogIntensity);
        RenderSettings.ambientIntensity = Mathf.Lerp(1f, cfg.nightAmbientIntensity, fogIntensity);
        RenderSettings.reflectionIntensity = Mathf.Lerp(dayReflections, dayReflections * .18f, fogIntensity);
        if (skyMat != null) skyMat.SetFloat("_Exposure", Mathf.Lerp(dayExposure, dayExposure * cfg.nightSkyExposure, fogIntensity)
            * Mathf.Lerp(1f, cfg.nightSkyDeep, deep)); // a notte fonda il fondo resta buio
    }

    void UpdateShopLights()
    {
        if (WorldAnchors.ShopLights == null || WorldAnchors.ShopLights.Length == 0) return;

        float now = Time.time;

        // Tempo trascorso da ultimo tremolio
        if (now - lastFlickerTime >= nextFlickerInterval)
        {
            lastFlickerTime = now;

            // Probabilità di tremolio
            float chance = cfg.shopLightFlickerChance;

            // Dal giorno 3+ aumenta la frequenza
            if (GameState.Current.Day >= 3)
                chance *= cfg.flickerFrequencyMultiplierDay3Plus;

            // Se qualcuno è stato preso la notte prima, aumenta
            if (GameState.Current.Day > 1)
                chance *= 1.3f;

            if (Random.value < chance)
                if (!Opzioni.MenoLampi) StartCoroutine(FlickerLights());

            ComputeNextFlickerInterval();
        }
    }

    void ComputeNextFlickerInterval()
    {
        // Intervallo casuale tra tremolii (minimo 3 secondi)
        nextFlickerInterval = Random.Range(3f, 8f);
    }

    IEnumerator FlickerLights()
    {
        Suono.Fai("bottega/neon_sfarfallio", WorldAnchors.ShopLights.Length > 0 ? (Vector3?)WorldAnchors.ShopLights[0].transform.position : null, 1, 6);
        // Salva intensità originali
        float[] originalIntensities = new float[WorldAnchors.ShopLights.Length];
        for (int i = 0; i < WorldAnchors.ShopLights.Length; i++)
        {
            if (WorldAnchors.ShopLights[i] != null)
                originalIntensities[i] = WorldAnchors.ShopLights[i].intensity;
        }

        // Tremolio: abbassa per la durata
        float elapsed = 0f;
        while (elapsed < cfg.shopLightFlickerDuration)
        {
            elapsed += Time.deltaTime;
            float factor = 0.3f + Random.Range(0f, 0.2f); // 0.3-0.5 della luminosità originale

            for (int i = 0; i < WorldAnchors.ShopLights.Length; i++)
            {
                if (WorldAnchors.ShopLights[i] != null)
                    WorldAnchors.ShopLights[i].intensity = originalIntensities[i] * factor;
            }

            yield return null;
        }

        // Ripristina
        for (int i = 0; i < WorldAnchors.ShopLights.Length; i++)
        {
            if (WorldAnchors.ShopLights[i] != null)
                WorldAnchors.ShopLights[i].intensity = originalIntensities[i];
        }
    }

    void OnVillagerTaken(Villager v)
    {
        // Luce nel cielo quando qualcuno viene preso
        StartCoroutine(SkyLight());

        // Riproduci audio se disponibile
        if (!Suono.Fai("eventi/preso_ronzio") && audioSource != null && !audioSource.isPlaying)
            audioSource.PlayOneShot(cfg.humClip);
    }

    IEnumerator SkyLight()
    {
        // Crea GameObject con Light nel cielo
        GameObject skyLightObj = new GameObject("SkyLight_Taking");
        Light skyLight = skyLightObj.AddComponent<Light>();

        // Posiziona in alto sopra la valle
        Vector3 playerPos = WorldAnchors.Player != null ? WorldAnchors.Player.position : Vector3.zero;
        skyLightObj.transform.position = playerPos + Vector3.up * 200f + Random.insideUnitSphere * 50f;

        // Setup light
        skyLight.type = LightType.Point;
        skyLight.range = 300f;
        skyLight.intensity = 0f;
        skyLight.color = new Color(0.8f, 0.8f, 1f); // Colore pallido bluastro

        // Accendi lentamente
        float elapsed = 0f;
        float riseTime = cfg.skyLightDuration * 0.3f;

        while (elapsed < riseTime)
        {
            elapsed += Time.deltaTime;
            skyLight.intensity = Mathf.Lerp(0f, cfg.skyLightIntensity, elapsed / riseTime);
            yield return null;
        }

        skyLight.intensity = cfg.skyLightIntensity;

        // Mantieni acceso
        yield return new WaitForSeconds(cfg.skyLightDuration * 0.4f);

        // Svanisci
        elapsed = 0f;
        float fadeTime = cfg.skyLightDuration * 0.3f;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            skyLight.intensity = Mathf.Lerp(cfg.skyLightIntensity, 0f, elapsed / fadeTime);
            yield return null;
        }

        Destroy(skyLightObj);
    }

    void OnDestroy()
    {
        if (view) view.farClipPlane = originalFar;
        foreach (var item in ShopItem.All) item.RestoreVisibility();
        RenderSettings.reflectionIntensity = dayReflections;
        if (skyMat != null)
        {
            if (RenderSettings.skybox == skyMat) RenderSettings.skybox = originalSky;
            Destroy(skyMat);
        }
        if (GameState.Current != null)
            GameState.Current.VillagerTaken -= OnVillagerTaken;
    }
}
