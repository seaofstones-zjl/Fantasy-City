using System.Text.Json.Serialization;

namespace RainyNightDefense.Core.Director;

public enum DayPhase
{
    DayPrep = 0,
    NightHorde = 1
}

public sealed class WaveDefinition
{
    [JsonPropertyName("day")]
    public int Day { get; set; } = 1;

    [JsonPropertyName("prepSeconds")]
    public float PrepSeconds { get; set; } = 180f;

    [JsonPropertyName("isBloodMoon")]
    public bool IsBloodMoon { get; set; }

    [JsonPropertyName("hpScale")]
    public float HpScale { get; set; } = 1.0f;

    [JsonPropertyName("speedScale")]
    public float SpeedScale { get; set; } = 1.0f;

    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; } = 16;

    [JsonPropertyName("spawnIntervalSeconds")]
    public float SpawnIntervalSeconds { get; set; } = 1.25f;

    [JsonPropertyName("composition")]
    public Dictionary<string, float> Composition { get; set; } = new() { ["walker"] = 1.0f };
}

public sealed class HordeDirector
{
    private readonly List<WaveDefinition> _definitions;
    private float _spawnTimer;

    public int DayNumber { get; private set; } = 1;
    public DayPhase Phase { get; private set; } = DayPhase.DayPrep;
    public float DayTimeRemaining { get; private set; }
    public int NightZombiesToSpawn { get; private set; }
    public bool Enabled { get; set; } = true;
    public WaveDefinition CurrentWave => ResolveWaveForDay(DayNumber);
    public bool IsBloodMoon => CurrentWave.IsBloodMoon;
    public int ThreatStage => DayNumber switch { <= 2 => 1, <= 5 => 2, <= 11 => 3, _ => 4 };
    public string ThreatStageName => ThreatStage switch { 1 => "散兵期", 2 => "破障期", 3 => "战术包抄", _ => "攻城领主" };

    public event Action<DayPhase, int>? OnPhaseChanged;
    public event Action<int>? OnDaySurvived;

    public HordeDirector(List<WaveDefinition> definitions)
    {
        _definitions = definitions.OrderBy(w => w.Day).ToList();
        DayTimeRemaining = CurrentWave.PrepSeconds;
    }

    public WaveDefinition ResolveWaveForDay(int day)
    {
        var exact = _definitions.FirstOrDefault(w => w.Day == day);
        if (exact is not null) return exact;

        var fallback = _definitions.LastOrDefault(w => w.Day < day) ?? _definitions[0];
        var delta = System.Math.Max(0, day - fallback.Day);
        return new WaveDefinition
        {
            Day = day,
            PrepSeconds = fallback.PrepSeconds,
            IsBloodMoon = day % 3 == 0,
            HpScale = fallback.HpScale + delta * 0.14f,
            SpeedScale = fallback.SpeedScale + delta * 0.03f,
            TotalCount = fallback.TotalCount + delta * 6,
            SpawnIntervalSeconds = MathF.Max(0.55f, fallback.SpawnIntervalSeconds - delta * 0.05f),
            Composition = fallback.Composition
        };
    }

    public string RollZombieType(Random rng)
    {
        var comp = CurrentWave.Composition;
        if (comp.Count == 0) return "walker";
        var total = comp.Values.Sum();
        var roll = (float)rng.NextDouble() * MathF.Max(0.01f, total);
        var acc = 0f;
        foreach (var kv in comp)
        {
            acc += kv.Value;
            if (roll <= acc) return kv.Key;
        }
        return comp.Keys.First();
    }

    public void Tick(float dt, int aliveZombieCount, Action<int, WaveDefinition> spawnBatch)
    {
        if (!Enabled) return;
        if (Phase == DayPhase.DayPrep)
        {
            DayTimeRemaining = MathF.Max(0f, DayTimeRemaining - dt);
            if (DayTimeRemaining <= 0f) BeginNightHorde();
            return;
        }

        if (NightZombiesToSpawn > 0)
        {
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                var batch = System.Math.Min(3, NightZombiesToSpawn);
                NightZombiesToSpawn -= batch;
                _spawnTimer = CurrentWave.SpawnIntervalSeconds;
                spawnBatch(batch, CurrentWave);
            }
        }
        else if (aliveZombieCount == 0)
        {
            var survivedDay = DayNumber;
            DayNumber++;
            Phase = DayPhase.DayPrep;
            DayTimeRemaining = CurrentWave.PrepSeconds;
            OnDaySurvived?.Invoke(survivedDay);
            OnPhaseChanged?.Invoke(Phase, DayNumber);
        }
    }

    public bool TriggerNightEarly()
    {
        if (!Enabled || Phase != DayPhase.DayPrep) return false;
        BeginNightHorde();
        return true;
    }

    public void RestoreState(int dayNumber, DayPhase phase, float dayTimeRemaining, int nightToSpawn)
    {
        DayNumber = System.Math.Max(1, dayNumber);
        Phase = phase;
        DayTimeRemaining = System.Math.Clamp(dayTimeRemaining, 0f, CurrentWave.PrepSeconds);
        NightZombiesToSpawn = System.Math.Max(0, nightToSpawn);
        _spawnTimer = 0.25f;
    }

    public void Reset()
    {
        DayNumber = 1;
        Phase = DayPhase.DayPrep;
        DayTimeRemaining = CurrentWave.PrepSeconds;
        NightZombiesToSpawn = 0;
        _spawnTimer = 0f;
    }

    private void BeginNightHorde()
    {
        Phase = DayPhase.NightHorde;
        DayTimeRemaining = 0f;
        NightZombiesToSpawn = CurrentWave.TotalCount;
        _spawnTimer = 0.1f;
        OnPhaseChanged?.Invoke(Phase, DayNumber);
    }
}
