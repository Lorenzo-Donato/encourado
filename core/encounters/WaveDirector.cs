namespace Encourado.Core;

/// <summary>Decide quando e o quê nasce. Ao fim da lista, repete a última onda cada vez maior.</summary>
public sealed class WaveDirector(EncounterDef encounter)
{
    private readonly List<string> _pending = [];
    private int _timer;

    public int WaveIndex { get; private set; }
    public bool Fighting { get; private set; }
    public int Remaining => _pending.Count;
    public WaveDef Current => encounter.Waves[Math.Min(WaveIndex, encounter.Waves.Count - 1)];
    public int MaxAttackers => Current.MaxAttackers + Extra / 2;
    private int Extra => Math.Max(0, WaveIndex - encounter.Waves.Count + 1);

    public void StartAt(int wave)
    {
        WaveIndex = Math.Max(0, wave);
        Fighting = false;
        _pending.Clear();
        _timer = encounter.Intermission / 2;
    }

    public void Update(CombatWorld world)
    {
        if (!Fighting)
        {
            if (--_timer <= 0) Begin(world);
            return;
        }
        int alive = world.AliveEnemies;
        if (_pending.Count == 0)
        {
            if (alive > 0) return;
            world.Emit(new(SimEventKind.WaveCleared, world.Player.Position, Value: WaveIndex + 1));
            world.HealPlayer(encounter.IntermissionHeal);
            WaveIndex++;
            Fighting = false;
            _timer = encounter.Intermission;
            return;
        }
        if (--_timer > 0 || alive >= Current.MaxAlive) return;
        string enemy = _pending[^1];
        _pending.RemoveAt(_pending.Count - 1);
        world.SpawnEnemy(enemy);
        _timer = Current.SpawnInterval;
    }

    private void Begin(CombatWorld world)
    {
        Fighting = true;
        _timer = 0;
        float scale = 1 + encounter.EndlessGrowth * Extra;
        foreach (SpawnGroup g in Current.Groups)
            for (int i = 0; i < (int)MathF.Round(g.Count * scale); i++) _pending.Add(g.Enemy);
        for (int i = _pending.Count - 1; i > 0; i--)
        {
            int j = world.Random.Next(i + 1);
            (_pending[i], _pending[j]) = (_pending[j], _pending[i]);
        }
        world.Emit(new(SimEventKind.WaveStarted, world.Player.Position, Value: WaveIndex + 1));
    }
}
