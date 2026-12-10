using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class LastStandGame
{
    [Header("Lightning power")]
    [SerializeField] CityLightning lightningWeather;
    [SerializeField] GameObject lightningBallPrefab;
    [SerializeField] GameObject lightningAuraPrefab;
    [SerializeField, Tooltip("Held ball position relative to the camera. X moves right, Y moves up, Z moves farther away.")]
    Vector3 lightningBallPosition = new Vector3(.75f, -.3f, .85f);
    [SerializeField] Key lightningTestKey = Key.F10;
    GameObject lightningBall, lightningAura;
    public bool HasLightningPower { get; private set; }

    public void ActivateLightningPower()
    {
        if (!IsGameplayActive || HasLightningPower || !lightningBallPrefab || !lightningAuraPrefab) return;
        HasLightningPower = true;
        lightningBall = Instantiate(lightningBallPrefab, transform);
        lightningBall.name = "Lightning ball";
        lightningBall.transform.localPosition = lightningBallPosition;
        lightningBall.transform.localRotation = Quaternion.identity;
        var sparks = Instantiate(lightningAuraPrefab, lightningBall.transform);
        sparks.name = "Ball sparks";
        sparks.transform.localPosition = Vector3.zero;
        sparks.transform.localScale = Vector3.one * .22f;
        lightningAura = Instantiate(lightningAuraPrefab, transform);
        lightningAura.name = "Lightning aura";
        UpdateLightningAura();
        UpdateLightningVisibility(true);
    }

    void UpdateLightningAura()
    {
        if (lightningBall) lightningBall.transform.localPosition = lightningBallPosition;
        if (lightningAura)
            lightningAura.transform.SetPositionAndRotation(transform.position - Vector3.up * 1.4f,
                Quaternion.Euler(-90, 0, 0));
    }

    void UpdateLightningVisibility(bool play)
    {
        blade.gameObject.SetActive(play && !HasLightningPower);
        if (lightningBall) lightningBall.SetActive(play && HasLightningPower);
        if (lightningAura) lightningAura.SetActive(play && HasLightningPower);
    }

    void ResetLightningPower()
    {
        HasLightningPower = false;
        if (lightningBall) { lightningBall.SetActive(false); Destroy(lightningBall); }
        if (lightningAura) { lightningAura.SetActive(false); Destroy(lightningAura); }
        lightningBall = lightningAura = null;
    }

    void LightningAttack()
    {
        if (!IsGameplayActive) return;
        var targets = new List<Vector3>(snipers.Count + fighters.Count);
        foreach (var sniper in snipers) targets.Add(sniper.root.position);
        foreach (var fighter in fighters) targets.Add(FighterCenter(fighter));
        if (lightningWeather) lightningWeather.StrikeEnemies(targets);
        ClearSnipers();
        foreach (var fighter in fighters.ToArray())
        {
            if (!fighters.Contains(fighter)) continue;
            DamageFighter(fighter, fighter.boss ? eliteSlayerBossDamage : fighter.hp);
            if (page != Page.Play) break;
        }
    }
}