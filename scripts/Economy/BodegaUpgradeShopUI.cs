using Encourado.Core;
using Godot;

namespace Encourado.Game;

/// <summary>Balcão da Bodega: três trilhas de melhoria, consumíveis, regeneração do equipamento e a chave de Upgrades Grátis.</summary>
public sealed partial class BodegaUpgradeShopUI : CanvasLayer
{
    private readonly Control _root = new();
    private readonly Label _title = new(), _coins = new(), _about = new();
    private readonly HBoxContainer _tracks = new(), _counter = new();
    private readonly List<(Button Button, UpgradeDef Def)> _upgrades = [];
    private readonly List<(Button Button, ShopItem Item)> _items = [];
    private Button _repair = null!, _free = null!, _leave = null!;
    private DemoSession _session = null!;
    private Action _closed = null!;
    private Func<string> _aboutText = () => "";

    public bool IsOpen => Visible;
    public Vector2 LeaveCenter => _leave.GetGlobalRect().GetCenter();

    private static string Pick(string pt, string en) => TranslationServer.GetLocale().StartsWith("en") ? en : pt;

    public override void _Ready()
    {
        Layer = 4;
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        var shade = new ColorRect { Color = new Color(HudDesktopMobile.Ink, 0.6f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        AddChild(_root);
        _root.Theme = MenuKit.BuildTheme();
        // Comprado até o fim ou caro demais: apagado, mas ainda legível.
        _root.Theme.SetColor("font_disabled_color", "Button", new Color(MenuKit.Bone, 0.5f));
        _root.Theme.SetStylebox("disabled", "Button", _root.Theme.GetStylebox("normal", "Button"));
        _root.Size = new Vector2(620, 340);
        var paper = new Panel { Size = _root.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = HudDesktopMobile.Shade, BorderColor = HudDesktopMobile.Sand, BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3 });
        _root.AddChild(paper);
        Put(_title, 14, 8, 380, 15);
        Put(_coins, 420, 8, 186, 13);
        _coins.HorizontalAlignment = HorizontalAlignment.Right;
        Put(_about, 14, 282, 592, 11);
        _about.AddThemeColorOverride("font_color", HudDesktopMobile.Lamp);
        _about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _tracks.Position = new Vector2(14, 34);
        _tracks.Size = new Vector2(592, 180);
        _tracks.AddThemeConstantOverride("separation", 8);
        _counter.Position = new Vector2(14, 236);
        _counter.Size = new Vector2(592, 34);
        _counter.AddThemeConstantOverride("separation", 8);
        _root.AddChild(_tracks);
        _root.AddChild(_counter);
        var bottom = new HBoxContainer { Position = new Vector2(14, 306), Size = new Vector2(592, 26) };
        bottom.AddThemeConstantOverride("separation", 8);
        _root.AddChild(bottom);
        _repair = MenuKit.Button(bottom, "", () => { _session.Repair(); Refresh(); });
        _free = MenuKit.Button(bottom, "", () => { _session.FreeUpgrades = !_session.FreeUpgrades; Refresh(); });
        _leave = MenuKit.Button(bottom, "SHOP_LEAVE", Close);
        foreach (Button b in new[] { _repair, _free, _leave }) b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Explain(_repair, () => Tr("SHOP_REPAIR_ABOUT").Replace("%d", _session.Data.Economy.WearDeaths.ToString()));
        Explain(_free, () => Tr("SHOP_FREE_ABOUT"));
        Explain(_leave, () => "");
    }

    private void Put(Label l, float x, float y, float w, int size)
    {
        (l.Position, l.Size) = (new Vector2(x, y), new Vector2(w, 20));
        l.AddThemeFontSizeOverride("font_size", size);
        _root.AddChild(l);
    }

    private void Explain(Button b, Func<string> text) => b.FocusEntered += () => { _aboutText = text; _about.Text = text(); };

    public void Open(DemoSession session, Action closed)
    {
        (_session, _closed) = (session, closed);
        Build();
        _root.Position = ((GetViewport().GetVisibleRect().Size - _root.Size) / 2).Round();
        Visible = true;
        GetTree().Paused = true;
        Refresh();
        (session.Worn ? _repair : _upgrades[0].Button).GrabFocus();
    }

    /// <summary>Refeito a cada abertura: F8 pode ter mudado preços e nomes, e o idioma também muda.</summary>
    private void Build()
    {
        foreach (Node n in _tracks.GetChildren().Concat(_counter.GetChildren())) { n.GetParent().RemoveChild(n); n.QueueFree(); }
        _upgrades.Clear();
        _items.Clear();
        foreach (TrackDef t in _session.Data.Economy.Tracks)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1, CustomMinimumSize = new Vector2(192, 0) };
            column.AddThemeConstantOverride("separation", TouchInput.Enabled ? 5 : 6);
            var head = new Label { Text = Pick(t.Pt, t.En), ClipText = true };
            head.AddThemeColorOverride("font_color", HudDesktopMobile.Lamp);
            column.AddChild(head);
            _tracks.AddChild(column);
            foreach (UpgradeDef u in t.Upgrades)
            {
                Button b = MenuKit.Button(column, "", () => { _session.Buy(u); Refresh(); }, 10);
                b.ClipText = true;
                Explain(b, () => Pick(u.DescPt, u.DescEn));
                _upgrades.Add((b, u));
            }
        }
        foreach (ShopItem i in _session.Data.Economy.Shop)
        {
            Button b = MenuKit.Button(_counter, "", () => { _session.Buy(i); Refresh(); }, 10);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Explain(b, () => Tr("SHOP_" + i.Kind.ToString().ToUpperInvariant()));
            _items.Add((b, i));
        }
    }

    private void Refresh()
    {
        DemoSession s = _session;
        _title.Text = Tr("SHOP_TITLE");
        _coins.Text = $"{s.Coins} {Tr("COINS")}";
        foreach ((Button b, UpgradeDef u) in _upgrades)
        {
            int level = s.Upgrades.GetValueOrDefault(u.Id);
            string pips = new string('●', level) + new string('○', u.Prices.Count - level);
            int? price = s.PriceOf(u);
            b.Text = $"{Pick(u.Pt, u.En)} {pips} {(price is null ? "" : price == 0 ? Tr("SHOP_ZERO") : price.ToString())}";
            Afford(b, !s.Worn && price is not null && price <= s.Coins);
        }
        foreach ((Button b, ShopItem i) in _items)
        {
            int price = s.FreeUpgrades ? 0 : i.Price, have = i.Kind switch { PickupKind.Garrafa => s.Satchel.Garrafas, PickupKind.Charuto => s.Satchel.Charutos, _ => s.Satchel.Pembas };
            b.Text = $"{Pick(i.Pt, i.En)} ({have})  {(price == 0 ? Tr("SHOP_ZERO") : price.ToString())}";
            Afford(b, price <= s.Coins);
        }
        _repair.Text = s.Worn ? $"{Tr("SHOP_REPAIR")} {(s.RepairPrice == 0 ? Tr("SHOP_ZERO") : s.RepairPrice.ToString())}"
            : $"{Tr("SHOP_GEAR")} {s.Data.Economy.WearDeaths - s.Wear}/{s.Data.Economy.WearDeaths}" + (s.Wear > 0 ? $"  ({s.RepairPrice})" : "");
        Afford(_repair, s.Wear > 0 && s.RepairPrice <= s.Coins);
        _free.Text = Tr("SHOP_FREE") + ": " + Tr(s.FreeUpgrades ? "ON" : "OFF");
        _about.Text = _aboutText();
    }

    /// <summary>Sem moeda o botão apaga, mas continua recebendo foco: dá para ler o que ele faz.</summary>
    private static void Afford(Button b, bool ok) => b.Modulate = new Color(1, 1, 1, ok ? 1 : 0.5f);

    public void Close()
    {
        if (!Visible) return;
        Visible = false;
        GetTree().Paused = false;
        _closed();
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || !e.IsActionPressed("pause") && !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
