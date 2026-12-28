using Godot;

namespace RainyNightDefense.Game;

public partial class AudioManager : Node
{
    private const int MaxCombatVoices = 8;

    private readonly List<AudioStreamPlayer> _combatPool = [];
    private AudioStreamPlayer _uiPlayer = null!;
    private AudioStreamPlayer _alertPlayer = null!;
    private AudioStream _shotM4 = null!;
    private AudioStream _shotShotgun = null!;
    private AudioStream _shotPistol = null!;
    private AudioStream _hitSound = null!;
    private AudioStream _uiClick = null!;
    private AudioStream _alertHorn = null!;
    private int _combatCursor;

    public override void _Ready()
    {
        EnsureBus("Ambient", -10f);
        EnsureBus("Combat", 0f);
        EnsureBus("Alert", 2f);
        EnsureBus("UI", -4f);

        for (var i = 0; i < MaxCombatVoices; i++)
        {
            var p = new AudioStreamPlayer { Bus = "Combat" };
            AddChild(p);
            _combatPool.Add(p);
        }

        _uiPlayer = new AudioStreamPlayer { Bus = "UI" };
        _alertPlayer = new AudioStreamPlayer { Bus = "Alert" };
        AddChild(_uiPlayer);
        AddChild(_alertPlayer);

        _shotM4 = TryLoadAudio("res://Assets/Audio/Impact/impactMetal_light_001.ogg") ?? SynthesizeTone(0.085f, 180f, 65f, 0.35f, noiseMix: 0.72f);
        _shotShotgun = SynthesizeTone(0.18f, 120f, 38f, 0.55f, noiseMix: 0.85f);
        _shotPistol = TryLoadAudio("res://Assets/Audio/Impact/impactPlate_light_001.ogg") ?? SynthesizeTone(0.055f, 320f, 110f, 0.22f, noiseMix: 0.50f);
        _hitSound = TryLoadAudio("res://Assets/Audio/Impact/impactPunch_heavy_000.ogg") ?? SynthesizeTone(0.05f, 140f, 50f, 0.24f, noiseMix: 0.40f);
        _uiClick = TryLoadAudio("res://Assets/Audio/UI/click2.wav") ?? SynthesizeTone(0.045f, 760f, 520f, 0.16f, noiseMix: 0.05f);
        _alertHorn = SynthesizeTone(0.45f, 220f, 165f, 0.30f, noiseMix: 0.12f);
    }

    public void PlayShot(string weaponId)
    {
        var stream = weaponId switch
        {
            "shotgun_870" => _shotShotgun,
            "silenced_pistol" => _shotPistol,
            _ => _shotM4
        };
        PlayCombat(stream);
    }

    public void PlayHit() => PlayCombat(_hitSound);
    public void PlayUiClick() { _uiPlayer.Stream = _uiClick; _uiPlayer.Play(); }
    public void PlayAlert() { _alertPlayer.Stream = _alertHorn; _alertPlayer.Play(); }

    private void PlayCombat(AudioStream stream)
    {
        var player = _combatPool[_combatCursor];
        _combatCursor = (_combatCursor + 1) % _combatPool.Count;
        player.Stream = stream;
        player.Play();
    }

    private static void EnsureBus(string busName, float volumeDb)
    {
        if (AudioServer.GetBusIndex(busName) >= 0) return;
        var idx = AudioServer.BusCount;
        AudioServer.AddBus(idx);
        AudioServer.SetBusName(idx, busName);
        AudioServer.SetBusVolumeDb(idx, volumeDb);
    }

    private static AudioStream? TryLoadAudio(string resPath) =>
        ResourceLoader.Exists(resPath) ? ResourceLoader.Load<AudioStream>(resPath) : null;

    private static AudioStreamWav SynthesizeTone(float duration, float startFreq, float endFreq, float amp, float noiseMix)
    {
        const int sampleRate = 22050;
        var sampleCount = (int)(duration * sampleRate);
        var bytes = new byte[sampleCount * 2];
        var rng = new Random(1337);
        var phase = 0.0;

        for (var i = 0; i < sampleCount; i++)
        {
            var t = i / (float)Math.Max(1, sampleCount - 1);
            var freq = startFreq + (endFreq - startFreq) * t;
            phase += 2.0 * Math.PI * freq / sampleRate;
            var env = MathF.Pow(1f - t, 1.8f);
            var tone = MathF.Sin((float)phase);
            var noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            var sample = Math.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * amp, -1f, 1f);
            var pcm = (short)(sample * short.MaxValue);
            bytes[i * 2] = (byte)(pcm & 0xFF);
            bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = false,
            Data = bytes
        };
    }
}
