using System.Numerics;

namespace Encourado.Core;

public enum DemoStage { Intro, Training, Mission, Hunt, Done }

/// <summary>Lições no boneco, na ordem.</summary>
public enum Lesson { Peixeira, Facao, Chicote, Esquiva, Investida, Aparar, Execucao, Done }

/// <summary>O que fica guardado entre uma sessão e outra.</summary>
public sealed record DemoSave
{
    public DemoStage Stage { get; set; }
    public int Coins { get; set; }
    public float Clock { get; set; }
    public int Wear { get; set; }
    public bool FreeUpgrades { get; set; }
    public Dictionary<string, int> Upgrades { get; set; } = [];
    public int Garrafas { get; set; }
    public int Charutos { get; set; }
    public int Pembas { get; set; }

    public string ToJson() => System.Text.Json.JsonSerializer.Serialize(this, DemoJson.Default.DemoSave);

    /// <summary>Nulo se o arquivo estiver estragado: melhor recomeçar que travar.</summary>
    public static DemoSave? FromJson(string json)
    {
        try { return System.Text.Json.JsonSerializer.Deserialize(json, DemoJson.Default.DemoSave); }
        catch (System.Text.Json.JsonException) { return null; }
    }
}

/// <summary>
/// A demo em volta da luta: terreiro, treino, missão das moedas, melhorias, relógio, bandos, morte e teleporte.
/// Não conhece a engine; a cena lê o estado e reage aos eventos de World.Events.
/// </summary>
public sealed class DemoSession
{
    public const string DummyId = "boneco";
    public static readonly string[] SceneIds = ["intro", "treino", "missao", "caca", "missao_fim", "balcao"];
    public static readonly string[] CaptionIds =
        ["licao_peixeira", "licao_facao", "licao_chicote", "licao_esquiva", "licao_investida", "licao_aparar", "licao_execucao", "licao_done",
         "porteira", "da_para_comprar", "gastou", "morte_1", "morte_2", "morte_3", "teleporte", "anoitece", "amanhece", "zumbis", "sem_fumo", "sem_pemba", "sem_item", "volte"];

    private sealed class Camp
    {
        public required CampDef Def;
        public int Timer;
        public bool Filled;
    }

    private readonly List<Camp> _camps = [];
    private int _deadTicks, _deaths, _lessonHits;
    private bool _ritual, _hinted;

    public DemoContent Data { get; private set; }
    public CombatWorld World { get; }
    public Satchel Satchel { get; } = new();
    public DemoStage Stage { get; private set; }
    public Lesson Lesson { get; private set; }
    public int LessonHits => _lessonHits;
    public bool GateOpen { get; private set; }
    public int Coins { get; private set; }
    /// <summary>Mortes desde o último conserto, contadas só depois da primeira melhoria.</summary>
    public int Wear { get; private set; }
    public bool Worn => World.Player.Worn;
    public int LevelsOwned => Upgrades.Values.Sum();
    public int LevelsTotal => Data.Economy.Upgrades.Sum(u => u.Prices.Count);
    /// <summary>A missão das moedas só acaba quando o Compadre Fulô não tem mais o que ensinar.</summary>
    public bool MissionReady => Stage == DemoStage.Hunt && LevelsOwned >= LevelsTotal;
    public int RepairPrice => FreeUpgrades ? 0 : LevelsOwned * Data.Economy.RepairPerLevel;
    public bool FreeUpgrades { get; set; }
    /// <summary>Horas corridas desde a meia-noite do primeiro dia.</summary>
    public float Clock { get; private set; }
    public float HourOfDay => Clock % 24;
    public HourDef Hour => HourAt(Clock);
    public Dictionary<string, int> Upgrades => World.Player.Upgrades;
    private DemoRules Rules => World.Rules!;

    public DemoSession(DemoContent data, int seed)
    {
        Data = data;
        FreeUpgrades = data.Economy.FreeUpgrades;
        World = new CombatWorld(new CombatContent(data.Combat, data.Region.ToEncounter(false)), seed)
        {
            SpawningEnabled = false, Satchel = Satchel, SafeZone = data.Region.SafeZone,
        };
        Clock = Rules.Clock.StartHour;
        (Satchel.Garrafas, Satchel.Charutos, Satchel.Pembas) = (data.Economy.Start.Garrafas, data.Economy.Start.Charutos, data.Economy.Start.Pembas);
        Refill();
        foreach (CampDef c in data.Region.Camps) _camps.Add(new Camp { Def = c });
        Enemy dummy = World.SpawnEnemy(DummyId, data.Region.Boneco.Vector);
        dummy.Enter(ActorState.Free);
        dummy.Facing = Vector2.UnitY;
        World.Player.Arrive(data.Region.PontoRiscado.Vector, ArrivalKind.Pieces, Rules.Spawns.PiecesTicks);
    }

    public void Step(in InputFrame input)
    {
        World.Step(input);
        // Cópia: reagir a um evento pode emitir outros.
        foreach (SimEvent e in World.Events.ToArray()) React(e);
        UpdateLesson(input);
        AdvanceClock(CombatWorld.Dt * 3 / Rules.Clock.SecondsPerBlock);
        UpdateCamps();
        UpdateDeath();
        if (_ritual) Teleport();
    }

    /// <summary>F8: troca os números sem tirar o jogador da luta.</summary>
    public void Reload(DemoContent data)
    {
        var content = new CombatContent(data.Combat, data.Region.ToEncounter(GateOpen));
        bool toggled = data.Economy.FreeUpgrades != Data.Economy.FreeUpgrades;
        Data = data;
        if (toggled) FreeUpgrades = data.Economy.FreeUpgrades;
        World.SafeZone = data.Region.SafeZone;
        World.Retune(content, Tuned(content.Player));
        ApplyHour();
    }

    // ---- Relógio

    public HourDef HourAt(float clock)
    {
        List<HourDef> hours = Rules.Clock.Hours;
        int now = (int)MathF.Floor(clock % 24 / 3) * 3;
        return hours.Find(h => h.Hour == now) ?? hours[0];
    }

    private void AdvanceClock(float hours)
    {
        HourDef before = Hour;
        Clock += hours;
        HourDef after = Hour;
        if (before.Hour == after.Hour) return;
        ApplyHour();
        World.Emit(new(SimEventKind.HourChanged, World.Player.Position, Value: after.Hour));
        if (after.Zombies && !before.Zombies) Caption("zumbis");
        else if (after.Palette == "entardecer") Caption("anoitece");
        else if (before.Zombies && !after.Zombies) Caption("amanhece");
    }

    private void ApplyHour()
    {
        foreach (Enemy e in World.Enemies) Curse(e);
    }

    /// <summary>De noite, o mesmo bicho volta zumbificado: mais dano e, no xique-xique, leque de espinhos.</summary>
    private void Curse(Enemy e)
    {
        if (e.Def.Immortal) return;
        e.Zombie = Hour.Zombies;
        e.DamageScale = Hour.EnemyDamage;
    }

    // ---- Bandos

    private void UpdateCamps()
    {
        for (int i = 0; i < _camps.Count; i++)
        {
            Camp camp = _camps[i];
            var at = new Vector2(camp.Def.X, camp.Def.Y);
            if (camp.Filled)
            {
                if (World.Enemies.Any(e => e.Camp == i && e.Alive)) continue;
                camp.Filled = false;
                camp.Timer = Rules.Spawns.CampRespawnTicks;
                continue;
            }
            if (camp.Timer > 0) { camp.Timer--; continue; }
            // Bicho nunca brota na frente do Lu, a não ser na primeira carga do mapa.
            if (Vector2.Distance(at, World.Player.Position) < Rules.Spawns.CampFarFrom && !World.InSafeZone(World.Player.Position)) continue;
            Fill(i, camp, at);
        }
    }

    private void Fill(int index, Camp camp, Vector2 at)
    {
        camp.Filled = true;
        IEnumerable<KeyValuePair<string, int>> groups = Hour.Zombies ? camp.Def.Enemies.Concat(camp.Def.Night) : camp.Def.Enemies;
        int n = 0;
        foreach ((string id, int count) in groups)
            for (int k = 0; k < count; k++, n++)
            {
                float angle = n * 2.4f, reach = 14 + 17 * MathF.Sqrt(n);
                Vector2 p = at + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
                float radius = World.Content.Enemies[id].Radius;
                foreach (ObstacleDef o in World.Content.Encounter.Obstacles) Geometry.ResolveCircleBox(ref p, radius + 2, o.Box);
                Geometry.ClampInside(ref p, radius, World.Arena);
                Curse(World.SpawnEnemy(id, p, index));
            }
    }

    private void ResetCamps()
    {
        World.ClearHostiles();
        foreach (Camp c in _camps) (c.Filled, c.Timer) = (false, 0);
    }

    // ---- Eventos da luta

    private void React(in SimEvent e)
    {
        switch (e.Kind)
        {
            case SimEventKind.Kill: Loot(e.ActorId); break;
            case SimEventKind.PickedUp: PickUp(Enum.Parse<PickupKind>(e.Tag!), e.Value); break;
            case SimEventKind.RitualDone: _ritual = true; break;
            case SimEventKind.ItemRefused:
                if (e.Value == 0 && Satchel.Goles > 0) break;
                Caption(e.Value != 3 ? "sem_item" : Satchel.Pembas == 0 ? "sem_pemba" : "sem_fumo");
                break;
        }
        if (Stage == DemoStage.Training) Teach(e);
    }

    private void Loot(int id)
    {
        Enemy? e = World.Enemies.FirstOrDefault(x => x.Id == id);
        if (e is null) return;
        if (Data.Economy.Coins.TryGetValue(e.Def.Id, out CoinRange? range))
        {
            int total = (int)MathF.Round(World.Random.Next(range.Min, range.Max + 1) * Hour.Coins);
            int pieces = Math.Clamp(total, 0, 6);
            for (int i = 0; i < pieces; i++) World.Drop(PickupKind.Moeda, total / pieces + (i < total % pieces ? 1 : 0), e.Position);
        }
        DropChances d = Data.Economy.Drops;
        foreach ((PickupKind kind, float chance) in new[] { (PickupKind.Erva, d.Erva), (PickupKind.Charuto, d.Charuto), (PickupKind.Garrafa, d.Garrafa), (PickupKind.Pemba, d.Pemba) })
            if (World.Random.NextSingle() < chance) World.Drop(kind, 1, e.Position);
    }

    private void PickUp(PickupKind kind, int value)
    {
        if (kind == PickupKind.Erva) World.Player.Heal(Rules.Items.ErvaHeal);
        if (kind != PickupKind.Moeda) { Satchel.Add(kind, value); return; }
        Coins += value;
        if (_hinted || Stage != DemoStage.Hunt || !CanAffordSomething) return;
        _hinted = true;
        Caption("da_para_comprar");
    }

    private void Caption(string id) => World.Emit(new(SimEventKind.Caption, World.Player.Position, Tag: id));

    // ---- Treino

    private void Teach(in SimEvent e)
    {
        bool Dummy(int id) => World.Enemies.Any(x => x.Id == id && x.Def.Immortal);
        bool hit = e.Kind == SimEventKind.Hit && e.Attack is not null && Dummy(e.ActorId);
        switch (Lesson)
        {
            case Lesson.Peixeira when hit && e.Attack!.Weapon == "peixeira" && ++_lessonHits >= 3:
            case Lesson.Facao when e.Kind == SimEventKind.Detonated && Dummy(e.ActorId):
            case Lesson.Chicote when hit && e.Attack!.Weapon == "chicote":
            case Lesson.Esquiva when e.Kind == SimEventKind.Dodge:
            case Lesson.Aparar when e.Kind == SimEventKind.Parried:
            case Lesson.Execucao when e.Kind == SimEventKind.Devoured:
                NextLesson();
                break;
        }
    }

    private void UpdateLesson(in InputFrame input)
    {
        if (Stage != DemoStage.Training) return;
        if (Lesson == Lesson.Investida && World.Player.State == ActorState.Dashing && World.Player.StateFrame > 20) NextLesson();
        World.DummyStrikes = Lesson == Lesson.Aparar;
    }

    private void NextLesson()
    {
        _lessonHits = 0;
        Lesson++;
        Caption("licao_" + Lesson.ToString().ToLowerInvariant());
        if (Lesson != Lesson.Done) return;
        Stage = DemoStage.Mission;
        World.DummyStrikes = false;
    }

    // ---- Conversa e balcão

    public bool NearFulo => Near(Data.Region.Fulo);
    public bool NearCounter => Near(Data.Region.Balcao);

    private bool Near(Point p) => World.Player.Alive && World.Player.State == ActorState.Free
        && Vector2.Distance(World.Player.Position, p.Vector) < Data.Region.TalkRange;

    /// <summary>Diálogo que o botão contextual abre agora, ou nulo. A execução tem preferência.</summary>
    public string? Talk()
    {
        if (World.FindDevourable() is not null) return null;
        if (NearFulo)
            return Stage switch
            {
                DemoStage.Intro => "intro",
                DemoStage.Training => "treino",
                DemoStage.Mission => "missao",
                DemoStage.Hunt => MissionReady ? "missao_fim" : "caca",
                _ => "balcao",
            };
        return NearCounter && Stage != DemoStage.Intro ? "balcao" : null;
    }

    /// <summary>Encerra um diálogo. Devolve verdadeiro se a loja deve abrir em seguida.</summary>
    public bool Finish(string scene, string? action = null)
    {
        Refill();
        switch (scene)
        {
            case "intro" when Stage == DemoStage.Intro:
                Stage = DemoStage.Training;
                Caption("licao_peixeira");
                return false;
            case "treino" when action == "pular":
                Lesson = Lesson.Done;
                Stage = DemoStage.Mission;
                World.DummyStrikes = false;
                StartHunt();
                return false;
            case "missao" when Stage == DemoStage.Mission: StartHunt(); return false;
            case "missao_fim" when MissionReady: Stage = DemoStage.Done; return false;
        }
        return action == "loja" || scene == "balcao";
    }

    private void StartHunt()
    {
        Stage = DemoStage.Hunt;
        OpenGate();
        World.Emit(new(SimEventKind.GateOpened, Data.Region.Porteira.Vector));
        Caption("porteira");
    }

    private void OpenGate()
    {
        GateOpen = true;
        World.Content.Encounter.Obstacles.RemoveAll(o => o.Kind == RegionDef.GateKind);
    }

    /// <summary>A Bodega enche cachaça e cachimbo de graça.</summary>
    public void Refill()
    {
        Satchel.Goles = Rules.Items.CachacaGoles + World.Player.Level("cachaca_goles");
        Satchel.Cachimbo = Rules.Items.CachimboCargas;
    }

    /// <summary>Preço do próximo nível, ou nulo se já está no máximo.</summary>
    public int? PriceOf(UpgradeDef u)
    {
        int level = Upgrades.GetValueOrDefault(u.Id);
        return level >= u.Prices.Count ? null : FreeUpgrades ? 0 : u.Prices[level];
    }

    public bool Buy(UpgradeDef u)
    {
        // Equipamento gasto se regenera antes: melhoria nova não entraria em efeito.
        if (Worn || PriceOf(u) is not { } price || price > Coins) return false;
        Coins -= price;
        _hinted = false;
        Upgrades[u.Id] = Upgrades.GetValueOrDefault(u.Id) + 1;
        World.Player.Retune(Tuned(World.Content.Player));
        Refill();
        return true;
    }

    public bool CanAffordSomething => Worn ? RepairPrice <= Coins : Data.Economy.Upgrades.Any(u => PriceOf(u) <= Coins);

    /// <summary>Regenera o equipamento gasto e devolve o efeito das melhorias.</summary>
    public bool Repair()
    {
        if (Wear == 0 || RepairPrice > Coins) return false;
        Coins -= RepairPrice;
        SetWear(0);
        Refill();
        return true;
    }

    private void SetWear(int deaths)
    {
        Wear = deaths;
        World.Player.Worn = Data.Economy.WearDeaths > 0 && deaths >= Data.Economy.WearDeaths;
        World.Player.Retune(Tuned(World.Content.Player));
    }

    public bool Buy(ShopItem item)
    {
        int price = FreeUpgrades ? 0 : item.Price;
        if (price > Coins) return false;
        Coins -= price;
        Satchel.Add(item.Kind, 1);
        return true;
    }

    private PlayerDef Tuned(PlayerDef def) => def with
    {
        Stamina = def.Stamina + Data.Economy.StaminaPerLevel * World.Player.Level("folego"),
        StaminaRegen = def.StaminaRegen * (1 + Data.Economy.RegenPerLevel * World.Player.Level("respiro")),
    };

    // ---- Morte e teleporte

    private void UpdateDeath()
    {
        if (World.Player.Alive) { _deadTicks = 0; return; }
        if (++_deadTicks < Rules.Spawns.DeathTicks) return;
        _deadTicks = 0;
        int lost = (int)MathF.Floor(Coins * Data.Economy.DeathCoinLoss);
        Coins -= lost;
        bool wasWorn = Worn;
        if (LevelsOwned > 0 && !wasWorn) SetWear(Wear + 1);
        Return(ArrivalKind.Pieces, Rules.Spawns.PiecesTicks);
        World.Emit(new(SimEventKind.Respawned, World.Player.Position, Value: lost));
        Caption(Worn && !wasWorn ? "gastou" : "morte_" + (_deaths++ % 3 + 1));
    }

    private void Teleport()
    {
        _ritual = false;
        if (!World.Player.Alive) return;
        Return(ArrivalKind.Smoke, Rules.Spawns.SmokeTicks);
        World.Emit(new(SimEventKind.Teleported, World.Player.Position));
        Caption("teleporte");
    }

    private void Return(ArrivalKind kind, int ticks)
    {
        ResetCamps();
        World.ClearPickups();
        World.Player.Arrive(Data.Region.PontoRiscado.Vector, kind, ticks);
        AdvanceClock(Rules.Clock.JumpHours);
        Refill();
    }

    // ---- Progresso guardado

    public DemoSave Export() => new()
    {
        Stage = Stage, Coins = Coins, Clock = Clock, Wear = Wear, Upgrades = new(Upgrades), FreeUpgrades = FreeUpgrades,
        Garrafas = Satchel.Garrafas, Charutos = Satchel.Charutos, Pembas = Satchel.Pembas,
    };

    /// <summary>Retoma o progresso no Ponto Riscado. O treino incompleto recomeça do primeiro golpe.</summary>
    public void Import(DemoSave save)
    {
        Coins = Math.Max(0, save.Coins);
        Clock = Math.Max(0, save.Clock);
        FreeUpgrades = save.FreeUpgrades;
        foreach (UpgradeDef u in Data.Economy.Upgrades)
            if (save.Upgrades.GetValueOrDefault(u.Id) is > 0 and var level) Upgrades[u.Id] = Math.Min(level, u.Prices.Count);
        (Satchel.Garrafas, Satchel.Charutos, Satchel.Pembas) = (save.Garrafas, save.Charutos, save.Pembas);
        SetWear(save.Wear);
        Refill();
        if (save.Stage >= DemoStage.Mission) { Lesson = Lesson.Done; Stage = DemoStage.Mission; }
        if (save.Stage < DemoStage.Hunt) return;
        Stage = save.Stage;
        OpenGate();
    }

    // ---- Atalhos de desenvolvimento e testes

    public void DebugCoins(int amount) => Coins += amount;
    public void DebugKill()
    {
        World.KillAllEnemies();
        foreach (SimEvent e in World.Events.ToArray()) React(e);
    }
    public void DebugJump(float hours) => AdvanceClock(hours);
    public void DebugRefill() => ResetCamps();
    public void DebugSkip()
    {
        if (Stage >= DemoStage.Hunt) return;
        Lesson = Lesson.Done;
        Stage = DemoStage.Mission;
        World.DummyStrikes = false;
        StartHunt();
    }
}
