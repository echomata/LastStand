using System.Collections.Generic;
using UnityEngine;

public partial class LastStandGame
{
    AudioSource fxSource, shotSource, parrySource, rainSource, musicSource;
    double lastShotSoundTime = double.NegativeInfinity;
    double lastSwordSoundTime = double.NegativeInfinity;
    double lastParrySoundTime = double.NegativeInfinity;
    const double ParrySoundGap = .08;
    Page musicPage;
    readonly List<AudioClip> synthesized = new();
    public float SoundEffectsVolume => effects;

    AudioSource Channel(string label, AudioClip clip = null, float volume = 1f)
    {
        var source = Group(label,transform,Vector3.zero).gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = volume;
        if (clip) { source.clip = clip; source.loop = true; source.Play(); }
        return source;
    }

    void BuildAudio()
    {
        var audioConfig = AudioSettings.GetConfiguration();
        if (audioConfig.dspBufferSize > 256)
        {
            audioConfig.dspBufferSize = 256;
            AudioSettings.Reset(audioConfig);
        }
        if (!sniperShot) sniperShot = Synthesize(0,.27f);
        if (!swordStrike) swordStrike = Synthesize(1,.23f);
        if (!parryClash) parryClash = Synthesize(2,.48f);
        if (!rain) rain = Synthesize(3,3);
        fxSource = Channel("Sword audio");
        shotSource = Channel("Sniper audio");
        parrySource = Channel("Parry audio");
        foreach (var clip in new[] { sniperShot, swordStrike, parryClash })
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        shotSource.clip = sniperShot;
        fxSource.clip = swordStrike;
        parrySource.clip = parryClash;
        rainSource = Channel("Rain ambience", volume: rainVolume);
        rainSource.clip = rain;
        rainSource.loop = true;
        rainSource.mute = true;
        rainSource.Play();
        musicSource = Channel("Music");
        musicSource.loop = true;
    }

    void UpdateMusic()
    {
        if (!musicSource) return;
        if (page != Page.Settings && page != Page.Exit) musicPage = page;
        AudioClip clip;
        float volume;
        switch (musicPage)
        {
            case Page.Main:
            case Page.KitSelection:
            case Page.GeneralControls:
            case Page.KitMechanics:
                clip = mainMenuMusic;
                volume = mainMenuMusicVolume;
                break;
            case Page.Victory:
                clip = victoryMusic;
                volume = victoryMusicVolume;
                break;
            case Page.Defeat:
                clip = defeatMusic;
                volume = defeatMusicVolume;
                break;
            default:
                clip = gameplayMusic;
                volume = gameplayMusicVolume;
                break;
        }
        musicSource.volume = Mathf.Clamp01(musicVolume) * Mathf.Clamp01(volume);
        if (musicSource.clip == clip) return;
        musicSource.Stop();
        musicSource.clip = clip;
        if (clip) musicSource.Play();
    }

    AudioClip Synthesize(int kind,float duration)
    {
        const int rate = 24000;
        var samples = new float[Mathf.RoundToInt(duration*rate)];
        var random = new System.Random(104+kind);
        float low = 0;
        for (int i=0;i<samples.Length;i++)
        {
            float t = (float)i/rate, phase = t/duration;
            float n = (float)random.NextDouble()*2-1;
            low = Mathf.Lerp(low,n,.16f);
            float value;
            if (kind==0) value = (.7f*n+.35f*Mathf.Sin(510*t))*Mathf.Exp(-24*t);
            else if (kind==1) value = (low+.24f*n)*Mathf.Sin(Mathf.PI*phase);
            else if (kind==2) value = (.42f*Mathf.Sin(6370*t)+.23f*Mathf.Sin(9850*t)+n*Mathf.Exp(-80*t)) * Mathf.Exp(-9*t);
            else value = .42f*low+.13f*n;
            samples[i] = Mathf.Clamp(value,-1,1);
        }
        var clip = AudioClip.Create(new[]{"Window shot","Blade swing","Steel clash","Rain bed"}[kind],samples.Length,1,rate,false);
        clip.SetData(samples,0);
        synthesized.Add(clip);
        return clip;
    }

    void PlayCombatSound(AudioSource source, AudioClip clip, ref double lastSoundTime)
    {
        if (!clip || !source) return;
        double now = AudioSettings.dspTime;
        if (now >= lastSoundTime && now - lastSoundTime < ParrySoundGap) return;
        lastSoundTime = now;
        if (source.clip != clip) source.clip = clip;
        source.Play();
    }

    void PlayShotSound() => PlayCombatSound(shotSource, sniperShot, ref lastShotSoundTime);
    void PlaySwordSound() => PlayCombatSound(fxSource, swordStrike, ref lastSwordSoundTime);
    void PlayParrySound() => PlayCombatSound(parrySource, parryClash, ref lastParrySoundTime);

    void ApplyVolume()
    {
        AudioListener.volume = master;
        fxSource.volume = effects * Mathf.Clamp01(swordStrikeVolume);
        shotSource.volume = effects * Mathf.Clamp01(sniperShotVolume);
        parrySource.volume = effects * Mathf.Clamp01(parryVolume);
        rainSource.volume = effects * Mathf.Clamp01(rainVolume);
        UpdateMusic();
    }

    void ReleaseAudio()
    {
        foreach (var clip in synthesized) Destroy(clip);
    }
}
