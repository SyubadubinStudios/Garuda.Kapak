using Blitz.Net.Audio;

namespace GarudaKapak.Core.Audio;

public enum NusantaraMusicTrack
{
    TitleLegend,
    UrbanArcade,
    MysticNusantara,
    BossBattle,
    KalaNagaInferno,
    VictoryCredits
}

public enum CombatSfxId
{
    LightHit,
    HeavyHit,
    SlashWhoosh,
    Jump,
    ParryCounter,
    GrabThrow,
    SkillCast,
    UltimateRoar,
    MountCall,
    EnemyDefeat,
    BossTransform,
    PickupFood,
    PickupGold,
    UiHover,
    UiConfirm,
    MeteorCrash
}

/// <summary>
/// Allocation-free procedural Nusantara Gamelan-Synth (Slendro / Pelog pentatonic) + Arcade Beat 'em Up SFX engine
/// built directly on Blitz.Net.Audio.
/// </summary>
public sealed class NusantaraAudioEngine : IDisposable
{
    public AudioMixer Mixer { get; }
    private readonly Dictionary<NusantaraMusicTrack, AudioClip> _bgm = new();
    private readonly Dictionary<CombatSfxId, AudioClip> _sfx = new();
    private NusantaraMusicTrack? _currentTrack;
    private IAudioOutput? _output;

    public bool IsMuted
    {
        get => Mixer.Master.Muted;
        set => Mixer.Master.Muted = value;
    }

    public float MusicVolume
    {
        get => Mixer.Music.Volume;
        set => Mixer.Music.Volume = Math.Clamp(value, 0f, 1f);
    }

    public float SfxVolume
    {
        get => Mixer.Sfx.Volume;
        set => Mixer.Sfx.Volume = Math.Clamp(value, 0f, 1f);
    }

    public NusantaraAudioEngine(int sampleRate = 48000)
    {
        Mixer = new AudioMixer(sampleRate: sampleRate, maxVoices: 64);
        Mixer.Music.Volume = 0.42f;
        Mixer.Sfx.Volume = 0.72f;
        Mixer.Ui.Volume = 0.65f;

        // Warm Indonesian temple hall ambience on SFX bus
        Mixer.Sfx.AddEffect(new Reverb(roomSize: 0.48f, damping: 0.55f, wet: 0.14f, dry: 0.90f));
        Mixer.Music.AddEffect(new Reverb(roomSize: 0.55f, damping: 0.50f, wet: 0.18f, dry: 0.88f));

        BuildSoundBank();
        BuildMusicBank();
    }

    public void AttachOutput(IAudioOutput output)
    {
        _output?.Dispose();
        _output = output;
    }

    private void BuildSoundBank()
    {
        int sr = Mixer.SampleRate;
        RegisterSfx(CombatSfxId.LightHit, SfxSynth.Generate(SfxPreset.Hit, seed: 212, sampleRate: sr));
        RegisterSfx(CombatSfxId.HeavyHit, SfxSynth.Generate(SfxPreset.Explosion, seed: 404, sampleRate: sr));
        RegisterSfx(CombatSfxId.SlashWhoosh, SfxSynth.Generate(SfxPreset.Laser, seed: 108, sampleRate: sr));
        RegisterSfx(CombatSfxId.Jump, SfxSynth.Generate(SfxPreset.Jump, seed: 77, sampleRate: sr));
        RegisterSfx(CombatSfxId.ParryCounter, SfxSynth.Generate(SfxPreset.Powerup, seed: 888, sampleRate: sr));
        RegisterSfx(CombatSfxId.GrabThrow, SfxSynth.Generate(SfxPreset.Hit, seed: 911, sampleRate: sr));
        RegisterSfx(CombatSfxId.SkillCast, SfxSynth.Generate(SfxPreset.Laser, seed: 2120, sampleRate: sr));
        RegisterSfx(CombatSfxId.UltimateRoar, SfxSynth.Generate(SfxPreset.Explosion, seed: 7777, sampleRate: sr));
        RegisterSfx(CombatSfxId.MountCall, SfxSynth.Generate(SfxPreset.Powerup, seed: 303, sampleRate: sr));
        RegisterSfx(CombatSfxId.EnemyDefeat, SfxSynth.Generate(SfxPreset.Explosion, seed: 55, sampleRate: sr));
        RegisterSfx(CombatSfxId.BossTransform, SfxSynth.Generate(SfxPreset.Explosion, seed: 9999, sampleRate: sr));
        RegisterSfx(CombatSfxId.PickupFood, SfxSynth.Generate(SfxPreset.Powerup, seed: 12, sampleRate: sr));
        RegisterSfx(CombatSfxId.PickupGold, SfxSynth.Generate(SfxPreset.Coin, seed: 21, sampleRate: sr));
        RegisterSfx(CombatSfxId.UiHover, SfxSynth.Generate(SfxPreset.Blip, seed: 4, sampleRate: sr));
        RegisterSfx(CombatSfxId.UiConfirm, SfxSynth.Generate(SfxPreset.Coin, seed: 88, sampleRate: sr));
        RegisterSfx(CombatSfxId.MeteorCrash, SfxSynth.Generate(SfxPreset.Explosion, seed: 6661, sampleRate: sr));
    }

    private void RegisterSfx(CombatSfxId id, AudioClip clip)
    {
        Mixer.Prepare(clip);
        _sfx[id] = clip;
    }

    private void BuildMusicBank()
    {
        int sr = Mixer.SampleRate;

        // 1. Title Legend — Heroic Pelog/Slendro pentatonic brass + kendang pulse
        var title = new StepSequencer(bpm: 118);
        title.AddTrack(Waveform.Triangle, 0.24f).SetPattern(
            "D5 . F5 . G5 _ A5 . C6 . A5 . G5 _ F5 . D5 . E5 . G5 _ A5 . G5 . F5 . D5 _ _ .");
        title.AddTrack(Waveform.Sine, 0.22f).SetPattern(
            "D4 _ . A4 _ . D4 _ . G4 _ . C4 _ . G4 _ . D4 _ . A3 _ . D4 _ . A4 _ . D4 _");
        title.AddTrack(Waveform.Square, 0.14f).SetPattern(
            "D2 _ _ _ D2 _ _ _ Bb1 _ _ _ C2 _ _ _ D2 _ _ _ A1 _ _ _ C2 _ _ _ D2 _ _ _");
        title.AddTrack(Waveform.Noise, 0.08f).SetPattern(
            "X . . x X . x . X . . x X . x x X . . x X . x . X . x . X . X .");
        RegisterMusic(NusantaraMusicTrack.TitleLegend, title.Render(sr));

        // 2. Urban Arcade (Jakarta / Pasar Malam — Streets of Rage punchy synth groove)
        var urban = new StepSequencer(bpm: 134);
        urban.AddTrack(Waveform.Square, 0.16f).SetPattern(
            "E5 . G5 . A5 . G5 . B5 . A5 . G5 . E5 . D5 . E5 . G5 . A5 . G5 . E5 . D5 . E5 .");
        urban.AddTrack(Waveform.Sawtooth, 0.16f).SetPattern(
            "E2 . E2 . E3 . E2 . G2 . G2 . A2 . G2 . C2 . C2 . D2 . D2 . E2 . G2 . A2 . B2 .");
        urban.AddTrack(Waveform.Noise, 0.11f).SetPattern(
            "X . x . X . x x X . x . X . x . X . x . X . x x X . X . x . X .");
        RegisterMusic(NusantaraMusicTrack.UrbanArcade, urban.Render(sr));

        // 3. Mystic Nusantara (Borobudur / Kalimantan / Pantai Selatan — Slendro Saron interlocking)
        var mystic = new StepSequencer(bpm: 122);
        mystic.AddTrack(Waveform.Triangle, 0.22f).SetPattern(
            "C5 D5 E5 G5 A5 G5 E5 D5 C5 E5 G5 A5 C6 A5 G5 E5 D5 E5 G5 A5 G5 E5 D5 C5 D5 E5 G5 E5 D5 C5 . .");
        mystic.AddTrack(Waveform.Sine, 0.20f).SetPattern(
            "C4 . G4 . A4 . G4 . C4 . E4 . G4 . E4 . D4 . A4 . G4 . E4 . C4 . G4 . C4 _ _ .");
        mystic.AddTrack(Waveform.Triangle, 0.26f).SetPattern(
            "C2 _ _ _ G2 _ _ _ A1 _ _ _ E2 _ _ _ D2 _ _ _ A2 _ _ _ G2 _ _ _ C2 _ _ _");
        mystic.AddTrack(Waveform.Noise, 0.08f).SetPattern(
            "X . x . . x X . X . x . x . X . X . x . . x X . X . x x X . x .");
        RegisterMusic(NusantaraMusicTrack.MysticNusantara, mystic.Render(sr));

        // 4. Boss Battle — Driving dark Pelog battle anthem
        var boss = new StepSequencer(bpm: 148);
        boss.AddTrack(Waveform.Sawtooth, 0.17f).SetPattern(
            "D5 . Eb5 . G5 . A5 . Bb5 . A5 . G5 . Eb5 . D5 . G5 . A5 . Bb5 . C6 . Bb5 . A5 . G5 .");
        boss.AddTrack(Waveform.Square, 0.18f).SetPattern(
            "D2 D2 D3 D2 Eb2 Eb2 G2 Eb2 D2 D2 A2 G2 Bb1 Bb1 C2 C2");
        boss.AddTrack(Waveform.Noise, 0.13f).SetPattern(
            "X x X x X . X x X x X x X X x X");
        RegisterMusic(NusantaraMusicTrack.BossBattle, boss.Render(sr));

        // 5. Kala Naga Phase 3 Inferno — Relentless apocalyptic tempo
        var inferno = new StepSequencer(bpm: 164);
        inferno.AddTrack(Waveform.Sawtooth, 0.19f).SetPattern(
            "C5 Db5 F5 G5 Ab5 G5 F5 Db5 C5 G5 Ab5 C6 B5 Ab5 G5 F5");
        inferno.AddTrack(Waveform.Square, 0.20f).SetPattern(
            "C2 C2 C3 C2 Db2 Db2 G2 Db2 F2 F2 Ab2 F2 G2 G2 B2 G2");
        inferno.AddTrack(Waveform.Noise, 0.14f).SetPattern(
            "X X x X X x X X X X x X X X X x");
        RegisterMusic(NusantaraMusicTrack.KalaNagaInferno, inferno.Render(sr));

        // 6. Victory & Side-Scrolling Credits — Triumphant warm Nusantara sunrise march
        var credits = new StepSequencer(bpm: 112);
        credits.AddTrack(Waveform.Triangle, 0.24f).SetPattern(
            "G5 . A5 . B5 _ D6 . C6 . B5 . A5 _ G5 . E5 . G5 . A5 _ B5 . A5 . G5 . G5 _ _ .");
        credits.AddTrack(Waveform.Sine, 0.22f).SetPattern(
            "G4 _ B4 _ D5 _ B4 _ C5 _ E5 _ D5 _ B4 _ E4 _ G4 _ A4 _ C5 _ D5 _ A4 _ G4 _ _ .");
        credits.AddTrack(Waveform.Triangle, 0.26f).SetPattern(
            "G2 _ _ _ D2 _ _ _ C2 _ _ _ G2 _ _ _ E2 _ _ _ C2 _ _ _ D2 _ _ _ G2 _ _ _");
        credits.AddTrack(Waveform.Noise, 0.06f).SetPattern(
            "X . . . x . . . X . . . x . x . X . . . x . . . X . . . x . X .");
        RegisterMusic(NusantaraMusicTrack.VictoryCredits, credits.Render(sr));
    }

    private void RegisterMusic(NusantaraMusicTrack track, AudioClip clip)
    {
        Mixer.Prepare(clip);
        _bgm[track] = clip;
    }

    public void PlayMusic(NusantaraMusicTrack track, float crossfade = 0.6f)
    {
        if (_currentTrack == track) return;
        _currentTrack = track;
        if (_bgm.TryGetValue(track, out var clip))
        {
            Mixer.PlayMusic(clip, volume: 1f, crossfadeSeconds: crossfade, loop: true);
        }
    }

    public void PlaySfx(CombatSfxId id, float volume = 0.85f, float pitch = 1f, float pan = 0f, bool uiBus = false)
    {
        if (!_sfx.TryGetValue(id, out var clip)) return;
        var bus = uiBus ? Mixer.Ui : Mixer.Sfx;
        Mixer.Play(clip, volume: volume, pan: Math.Clamp(pan, -1f, 1f), pitch: Math.Clamp(pitch, 0.5f, 2f), loop: false, bus: bus);
    }

    public void Dispose()
    {
        _output?.Dispose();
        _output = null;
    }
}
