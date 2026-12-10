using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CityLightning : MonoBehaviour
{
    [Header("City")]
    [SerializeField] LastStandGame game;
    [SerializeField] Light cityLight;
    [SerializeField] Renderer ground;
    [SerializeField] Transform[] strikePoints;
    [Header("Lightning timing")]
    [SerializeField] Vector2 strikeInterval = new Vector2(9, 20);
    [SerializeField, Min(.1f)] float flashDuration = .48f;
    [Header("Lightning appearance")]
    [SerializeField] Material boltMaterial;
    [SerializeField] Color flashColor = new Color(.75f, .85f, 1f);
    [SerializeField, Min(0)] float flashIntensity = 4.5f;
    [SerializeField, Range(0, 1)] float ambientFlash = .35f;
    [SerializeField, Min(1)] float boltHeight = 35f;
    [SerializeField, Min(.01f)] float boltWidth = .1f;
    [SerializeField, Min(0)] float groundLightIntensity = 45f;
    [SerializeField, Min(1)] float groundLightRange = 28f;
    [Header("Thunder sound")]
    [SerializeField] AudioClip thunder;
    [SerializeField, Range(0, 1)] float thunderVolume = .4f;
    [SerializeField, Min(0)] float thunderDelay = .15f;
    [Header("Lightning easter egg")]
    [SerializeField, Range(0, 100), Tooltip("Percent chance per natural lightning strike during gameplay.")]
    float playerStrikeChance = .5f;

    readonly LineRenderer[] bolts = new LineRenderer[4];
    AudioSource thunderSource;
    Light groundLight;
    float countdown, flashAge, thunderCountdown;
    bool flashing, thunderPending;
    float originalIntensity, originalAmbientIntensity;
    Color originalColor, originalAmbient;
    int lastPoint = -1;
    readonly List<LineRenderer> enemyBolts = new();
    float enemyBoltAge;
    bool enemyStrike;

    void Awake()
    {
        thunderSource = gameObject.AddComponent<AudioSource>();
        thunderSource.playOnAwake = false;
        thunderSource.loop = false;
        thunderSource.spatialBlend = 0;
        if (thunder && thunder.loadState == AudioDataLoadState.Unloaded) thunder.LoadAudioData();
        var lightObject = new GameObject("Ground light");
        lightObject.transform.SetParent(transform, false);
        groundLight = lightObject.AddComponent<Light>();
        groundLight.type = LightType.Point;
        groundLight.shadows = LightShadows.None;
        groundLight.enabled = false;
        for (int i = 0; i < bolts.Length; i++)
        {
            var bolt = new GameObject(i == 0 ? "Lightning bolt" : "Lightning bolt (" + i + ")");
            bolt.transform.SetParent(transform, false);
            var line = bolts[i] = bolt.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = boltMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.enabled = false;
        }
        ScheduleStrike();
    }

    void Update()
    {
        Advance(Time.deltaTime);
    }

    void Advance(float dt)
    {
        thunderSource.volume = Mathf.Clamp01(thunderVolume) * (game ? game.SoundEffectsVolume : 1);
        if (!game || (!game.IsGameplayActive && !game.IsScreenshotMode))
        {
            StopWeather();
            return;
        }
        if (thunderPending)
        {
            thunderCountdown -= dt;
            if (thunderCountdown <= 0)
            {
                thunderPending = false;
                if (thunder) { thunderSource.clip = thunder; thunderSource.Play(); }
            }
        }
        if (enemyStrike)
        {
            enemyBoltAge += dt;
            if (enemyBoltAge >= .35f) HideEnemyBolts();
        }
        if (flashing)
        {
            flashAge += dt;
            if (flashAge >= flashDuration) RestoreLighting();
            else ApplyFlash(flashAge / Mathf.Max(.1f, flashDuration));
        }
        countdown -= dt;
        if (countdown <= 0 && !flashing) Strike();
    }

    void ScheduleStrike()
    {
        float min = Mathf.Max(1, Mathf.Min(strikeInterval.x, strikeInterval.y));
        float max = Mathf.Max(min, Mathf.Max(strikeInterval.x, strikeInterval.y));
        countdown = Random.Range(min, max);
    }

    void Strike()
    {
        ScheduleStrike();
        if (!ground || !cityLight || !boltMaterial || strikePoints == null || strikePoints.Length == 0) return;
        if (game && game.IsGameplayActive && !game.HasLightningPower && Random.value < playerStrikeChance * .01f)
        {
            StrikePlayer();
            return;
        }
        int first = Random.Range(0, strikePoints.Length);
        if (strikePoints.Length > 1 && first == lastPoint) first = (first + 1) % strikePoints.Length;
        for (int i = 0; i < strikePoints.Length; i++)
        {
            int index = (first + i) % strikePoints.Length;
            Transform point = strikePoints[index];
            if (!point) continue;
            Bounds surface = ground.bounds;
            Vector3 impact = point.position;
            if (impact.x < surface.min.x || impact.x > surface.max.x ||
                impact.z < surface.min.z || impact.z > surface.max.z) continue;
            impact.y = surface.max.y;
            lastPoint = index;
            StartFlash(impact + Vector3.up * .04f);
            return;
        }
    }

    bool StartFlash(Vector3 impact)
    {
        if (!cityLight || !boltMaterial) return false;
        RestoreLighting();
        BuildBolt(impact);
        originalIntensity = cityLight.intensity;
        originalColor = cityLight.color;
        originalAmbient = RenderSettings.ambientLight;
        originalAmbientIntensity = RenderSettings.ambientIntensity;
        flashing = true;
        flashAge = 0;
        groundLight.transform.position = impact + Vector3.up * 1.5f;
        groundLight.range = groundLightRange;
        groundLight.color = flashColor;
        thunderPending = true;
        thunderCountdown = thunderDelay;
        ApplyFlash(0);
        return true;
    }

    public void StrikePlayer()
    {
        if (!game || !game.IsGameplayActive) return;
        if (StartFlash(game.transform.position - Vector3.up * .3f)) game.ActivateLightningPower();
        ScheduleStrike();
    }

    public void StrikeEnemies(IReadOnlyList<Vector3> targets)
    {
        if (!game || !game.IsGameplayActive || !game.HasLightningPower || targets.Count == 0) return;
        HideEnemyBolts();
        if (!StartFlash(targets[0])) return;
        enemyStrike = true;
        enemyBoltAge = 0;
        for (int i = 1; i < targets.Count; i++)
        {
            if (enemyBolts.Count < i)
            {
                var child = new GameObject("Enemy bolt (" + i + ")");
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = boltMaterial;
                line.useWorldSpace = true;
                line.positionCount = 15;
                line.startWidth = boltWidth;
                line.endWidth = boltWidth * .45f;
                line.numCapVertices = 2;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                enemyBolts.Add(line);
            }
            var bolt = enemyBolts[i - 1];
            Vector3 impact = targets[i];
            Vector3 top = impact + Vector3.up * Mathf.Max(12, boltHeight - impact.y);
            for (int p = 0; p < 15; p++)
                bolt.SetPosition(p, Vector3.Lerp(top, impact, p / 14f) +
                    (p == 0 || p == 14 ? Vector3.zero : new Vector3(Random.Range(-.6f, .6f), 0, Random.Range(-.6f, .6f))));
            bolt.enabled = true;
        }
    }

    void HideEnemyBolts()
    {
        enemyStrike = false;
        foreach (var bolt in enemyBolts) if (bolt) bolt.enabled = false;
    }

    void BuildBolt(Vector3 impact)
    {
        Vector3 top = impact + Vector3.up * boltHeight + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-3f, 3f));
        const int count = 21;
        var main = bolts[0];
        main.positionCount = count;
        main.startWidth = boltWidth;
        main.endWidth = boltWidth * .45f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            float jitter = i == 0 || i == count - 1 ? 0 : .8f;
            main.SetPosition(i, Vector3.Lerp(top, impact, t) +
                new Vector3(Random.Range(-jitter, jitter), 0, Random.Range(-jitter, jitter)));
        }
        for (int b = 1; b < bolts.Length; b++)
        {
            var branch = bolts[b];
            Vector3 from = main.GetPosition(4 + b * 3);
            Vector3 to = from + new Vector3((b % 2 == 0 ? -1 : 1) * Random.Range(2f, 4f), -Random.Range(3f, 6f), Random.Range(-2f, 2f));
            branch.positionCount = 6;
            branch.startWidth = boltWidth * .5f;
            branch.endWidth = boltWidth * .08f;
            for (int j = 0; j < 6; j++)
                branch.SetPosition(j, Vector3.Lerp(from, to, j / 5f) +
                    (j == 0 || j == 5 ? Vector3.zero : new Vector3(Random.Range(-.35f, .35f), 0, Random.Range(-.35f, .35f))));
        }
    }

    void ApplyFlash(float t)
    {
        float strength = t < .16f ? 1 - t * 3 : t < .3f ? .12f : Mathf.Pow((1 - t) / .7f, 2) * .75f;
        cityLight.intensity = originalIntensity + flashIntensity * strength;
        cityLight.color = Color.Lerp(originalColor, flashColor, strength);
        RenderSettings.ambientLight = Color.Lerp(originalAmbient, flashColor, ambientFlash * strength);
        RenderSettings.ambientIntensity = originalAmbientIntensity + ambientFlash * strength;
        groundLight.intensity = groundLightIntensity * strength;
        groundLight.enabled = true;
        for (int i = 0; i < bolts.Length; i++) bolts[i].enabled = t < .16f || t >= .3f && t < .52f;
    }

    void RestoreLighting()
    {
        if (flashing)
        {
            if (cityLight) { cityLight.intensity = originalIntensity; cityLight.color = originalColor; }
            RenderSettings.ambientLight = originalAmbient;
            RenderSettings.ambientIntensity = originalAmbientIntensity;
            flashing = false;
        }
        if (groundLight) groundLight.enabled = false;
        foreach (var bolt in bolts) if (bolt) bolt.enabled = false;
    }

    void StopWeather()
    {
        HideEnemyBolts();
        RestoreLighting();
        thunderPending = false;
        if (thunderSource && thunderSource.isPlaying) thunderSource.Stop();
    }

    void OnDisable() => StopWeather();

    void OnDrawGizmosSelected()
    {
        if (strikePoints == null) return;
        Gizmos.color = new Color(.6f, .8f, 1);
        foreach (var point in strikePoints)
        {
            if (!point) continue;
            Gizmos.DrawWireSphere(point.position, .5f);
            Gizmos.DrawLine(point.position, point.position + Vector3.up * 3);
        }
    }
}