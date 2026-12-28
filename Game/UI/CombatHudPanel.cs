using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Director;
using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Game.UI;

public partial class CombatHudPanel : Control
{
    private ProgressBar _hpBar = null!;
    private StyleBoxFlat _hpFill = null!;
    private Label _hpLabel = null!;
    private ProgressBar _rollBar = null!;
    private ProgressBar _coreBar = null!;
    private Label _coreLabel = null!;
    private Label _statsLabel = null!;
    private PanelContainer _topCenterCard = null!;
    private StyleBoxFlat _normalCardStyle = null!;
    private StyleBoxFlat _bloodMoonCardStyle = null!;
    private Label _phaseLabel = null!;
    private Label _phaseSubLabel = null!;
    private Label _survivorTrackLabel = null!;
    private Label _sosSubLabel = null!;
    private Label _fpsLabel = null!;
    private Label _resourceLabel = null!;
    private Label _helpHintLabel = null!;
    private Label _helpDetailLabel = null!;
    private bool _helpExpanded;
    private Label _weaponLabel = null!;
    private Label _ammoLabel = null!;
    private Label _consumableLabel = null!;
    private ProgressBar _reloadBar = null!;
    private Label _interactPrompt = null!;
    private Label _toastLabel = null!;
    private Label _gameOverBanner = null!;
    private float _toastTimer;

    public override void _Ready()
    {
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;

        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 16);
        margin.AddThemeConstantOverride("margin_right", 16);
        margin.AddThemeConstantOverride("margin_top", 12);
        margin.AddThemeConstantOverride("margin_bottom", 12);
        AddChild(margin);

        var root = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        root.AddThemeConstantOverride("separation", 6);
        margin.AddChild(root);

        var topRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        root.AddChild(topRow);
        topRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        topRow.AddChild(BuildTopCenterCard());
        topRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        topRow.AddChild(BuildTopRightCard());

        _toastLabel = MakeLabel("", 15, new Color(1.0f, 0.88f, 0.44f), HorizontalAlignment.Center);
        _toastLabel.AddThemeConstantOverride("outline_size", 5);
        _toastLabel.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.04f, 0.06f, 0.95f));
        _toastLabel.Visible = false;
        root.AddChild(_toastLabel);

        root.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        _interactPrompt = MakeLabel("", 15, new Color(0.55f, 0.96f, 0.72f), HorizontalAlignment.Center);
        _interactPrompt.Visible = false;
        root.AddChild(_interactPrompt);

        var bottomRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        root.AddChild(bottomRow);
        bottomRow.AddChild(BuildBottomLeftCard());
        bottomRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        bottomRow.AddChild(BuildBottomRightCard());

        _gameOverBanner = MakeLabel("庇护所沦陷 — 按 Enter 重新开始", 32, new Color(1.0f, 0.34f, 0.30f), HorizontalAlignment.Center);
        _gameOverBanner.SetAnchorsPreset(LayoutPreset.Center);
        _gameOverBanner.OffsetLeft = -320; _gameOverBanner.OffsetRight = 320;
        _gameOverBanner.OffsetTop = -36; _gameOverBanner.OffsetBottom = 36;
        _gameOverBanner.Visible = false;
        AddChild(_gameOverBanner);
    }

    public void ShowToast(string message) { _toastLabel.Text = message; _toastLabel.Visible = true; _toastTimer = 2.6f; }

    public void ToggleHelpTips()
    {
        _helpExpanded = !_helpExpanded;
        _helpDetailLabel.Visible = _helpExpanded;
        _helpHintLabel.Text = _helpExpanded ? "[H] 收起快捷键说明" : "[H] 展开快捷键说明";
    }

    public void Refresh(GameSimulation sim, bool buildMode, bool workbenchOpen, double delta)
    {
        if (_toastTimer > 0f) { _toastTimer -= (float)delta; if (_toastTimer <= 0f) _toastLabel.Visible = false; }

        var p = sim.Player;
        _hpBar.MaxValue = p.MaxHp; _hpBar.Value = p.Hp;
        var ratio = p.Hp / System.Math.Max(1f, p.MaxHp);
        _hpFill.BgColor = ratio > 0.55f ? new Color(0.24f, 0.80f, 0.44f) : ratio > 0.28f ? new Color(0.95f, 0.72f, 0.18f) : new Color(0.94f, 0.26f, 0.24f);
        _hpLabel.Text = $"生命 {Mathf.CeilToInt(p.Hp)} / {Mathf.CeilToInt(p.MaxHp)}  |  翻滚 {(p.RollReadyProgress >= 0.99f ? "就绪" : "冷却")}";
        _rollBar.Value = p.RollReadyProgress * 100f;

        var core = sim.Shelter.GeneratorBuilding;
        if (core is not null)
        {
            _coreBar.Visible = true; _coreLabel.Visible = true;
            _coreBar.MaxValue = core.MaxHp; _coreBar.Value = core.Hp;
            _coreLabel.Text = $"发电机 {Mathf.CeilToInt(core.Hp)}/{Mathf.CeilToInt(core.MaxHp)}  {(sim.Shelter.IsBasePowered ? "⚡供电中" : "✖已断电")}";
        }
        else { _coreBar.Visible = false; _coreLabel.Visible = false; }

        var indoorRoom = sim.World.FindBuildingContaining(p.Position);
        var subRoom = indoorRoom is not null ? sim.World.FindSubRoomContaining(p.Position) : null;
        var district = sim.World.FindDistrictContaining(p.Position);
        string locTag;
        if (indoorRoom is not null)
        {
            var distPrefix = district is not null ? $"{district.Name} · " : "";
            locTag = subRoom is not null ? $"📍 {distPrefix}{indoorRoom.Name} · {subRoom.Name}" : $"📍 {distPrefix}{indoorRoom.Name}";
        }
        else if (Vec2.Distance(p.Position, sim.World.BaseCenterWorld) <= 13f)
        {
            locTag = district is not null ? $"📍 {district.Name} · 庇护所" : "📍 庇护所安全区";
        }
        else
        {
            locTag = district is not null ? $"📍 {district.Name} · 街头" : "📍 危险街区";
        }
        _statsLabel.Text = $"{locTag}  |  击杀: {sim.KillCount}  |  丧尸: {sim.Zombies.Count}";

        var d = sim.Director;
        var stageTag = $"[阶段{d.ThreatStage}·{d.ThreatStageName}]";
        if (d.Phase == DayPhase.DayPrep)
        {
            _phaseLabel.Text = d.IsBloodMoon ? $"DAY {d.DayNumber:00} · 血月预警 {stageTag}" : $"DAY {d.DayNumber:00} · 白天备战 {stageTag}";
            _phaseLabel.AddThemeColorOverride("font_color", d.IsBloodMoon ? new Color(1.0f, 0.46f, 0.34f) : new Color(0.98f, 0.86f, 0.48f));
            _phaseSubLabel.Text = $"距离尸潮 {Mathf.CeilToInt(d.DayTimeRemaining)}s  |  [T] 提前迎战";
            _topCenterCard.AddThemeStyleboxOverride("panel", _normalCardStyle);
        }
        else
        {
            _phaseLabel.Text = d.IsBloodMoon ? $"DAY {d.DayNumber:00} · 血月大潮! {stageTag}" : $"DAY {d.DayNumber:00} · 尸潮攻城! {stageTag}";
            _phaseLabel.AddThemeColorOverride("font_color", d.IsBloodMoon ? new Color(1.0f, 0.24f, 0.22f) : new Color(1.0f, 0.38f, 0.32f));
            _phaseSubLabel.Text = $"待刷: {d.NightZombiesToSpawn}  |  存活: {sim.Zombies.Count}";
            _topCenterCard.AddThemeStyleboxOverride("panel", d.IsBloodMoon ? _bloodMoonCardStyle : _normalCardStyle);
        }
        var sv = sim.Survivors;
        _survivorTrackLabel.Text = $"基地 NPC: {sv.RecruitedCount}  |  野外存活: {sv.WildAliveCount}  |  已尸变: {sv.TurnedCount}";
        if (sv.ActiveDistress is { IsActive: true } sos)
        {
            var victim = sv.GetById(sos.SurvivorId);
            var dir = NpcRosterPanel.FormatCompassDirection(sos.WorldPos - sim.Player.Position);
            _sosSubLabel.Text = $"📡 求救: {victim?.Name ?? "幸存者"} ({dir}) {Mathf.CeilToInt(sos.TimeRemaining)}s";
            _sosSubLabel.Visible = true;
        }
        else _sosSubLabel.Visible = false;

        var inv = sim.Inventory;
        _fpsLabel.Text = $"FPS: {Engine.GetFramesPerSecond()}";
        _resourceLabel.Text = $"废金属 {inv.Scrap}  |  零件 {inv.Parts}  |  电子 {inv.Electronics}";

        var w = sim.ActiveWeapon;
        var lvTag = w.Upgrades.TotalLevel > 0 ? $" +{w.Upgrades.TotalLevel}" : "";
        _weaponLabel.Text = $"{w.Config.Name}{lvTag}{w.Upgrades.FormatPerkBadges()}";
        var reserve = sim.UseFiniteReserveAmmo ? $" / {inv.ReserveAmmo}" : "";
        _ammoLabel.Text = w.IsReloading ? $"换弹中... {w.AmmoInMagazine}" : $"{w.AmmoInMagazine}{reserve}";
        _reloadBar.Visible = w.IsReloading;
        _reloadBar.Value = w.ReloadProgress * 100f;
        _consumableLabel.Text = $"[Q] 燃烧:{inv.Molotovs}  [E] 诱饵:{inv.Decoys}  [G] 医疗:{inv.Medkits}  [N] 抗生素:{inv.Antibiotics}";

        UpdatePrompt(sim, buildMode, workbenchOpen);
        _gameOverBanner.Visible = sim.IsGameOver;
    }

    private void UpdatePrompt(GameSimulation sim, bool buildMode, bool workbenchOpen)
    {
        if (buildMode) { _interactPrompt.Text = "【建造模式】左键放置 | 右键拆除 | 1-5 切换 | B 退出"; _interactPrompt.Visible = true; return; }
        if (workbenchOpen) { _interactPrompt.Visible = false; return; }
        if (sim.Survivors.ActiveDistress is { IsActive: true } sos && Vec2.Distance(sim.Player.Position, sos.WorldPos) <= 5.5f)
        {
            var victim = sim.Survivors.GetById(sos.SurvivorId);
            _interactPrompt.Text = sim.Survivors.AreDistressGuardsCleared(sim.Zombies)
                ? $"[F] 营救 {victim?.Name ?? "幸存者"}"
                : $"清理求救点周围丧尸后营救 {victim?.Name ?? "幸存者"}";
            _interactPrompt.Visible = true;
            return;
        }
        var loot = sim.FindNearestUnlootedContainer(2.6f);
        if (loot is not null) { _interactPrompt.Text = $"[F] 翻找 {loot.DisplayName}"; _interactPrompt.Visible = true; return; }
        var nearLoot = sim.FindNearestUnlootedContainer(4.0f);
        if (nearLoot is not null) { _interactPrompt.Text = $"靠近按 [F] 翻找 {nearLoot.DisplayName}"; _interactPrompt.Visible = true; }
        else if (sim.IsNearWorkbench()) { _interactPrompt.Text = "[U] 打开装备工作台"; _interactPrompt.Visible = true; }
        else _interactPrompt.Visible = false;
    }

    private PanelContainer BuildTopCenterCard()
    {
        _normalCardStyle = CreateCardStyle(new Color(0.05f, 0.08f, 0.13f, 0.82f), new Color(0.32f, 0.46f, 0.62f, 0.65f));
        _bloodMoonCardStyle = CreateCardStyle(new Color(0.18f, 0.04f, 0.06f, 0.90f), new Color(1.0f, 0.28f, 0.26f, 0.92f));
        _topCenterCard = CreateCard(360);
        _topCenterCard.AddThemeStyleboxOverride("panel", _normalCardStyle);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        _topCenterCard.AddChild(box);
        _phaseLabel = MakeLabel("DAY 01 · 白天备战", 15, new Color(0.98f, 0.86f, 0.48f), HorizontalAlignment.Center);
        _phaseSubLabel = MakeLabel("距离尸潮 180s  |  [T] 提前迎战", 12, new Color(0.86f, 0.90f, 0.96f), HorizontalAlignment.Center);
        _survivorTrackLabel = MakeLabel("基地 NPC: 0  |  野外存活: 18  |  已尸变: 0", 11, new Color(0.72f, 0.86f, 0.96f), HorizontalAlignment.Center);
        _sosSubLabel = MakeLabel("", 11, new Color(0.35f, 0.96f, 1.0f), HorizontalAlignment.Center);
        _sosSubLabel.Visible = false;
        box.AddChild(_phaseLabel); box.AddChild(_phaseSubLabel); box.AddChild(_survivorTrackLabel); box.AddChild(_sosSubLabel);
        return _topCenterCard;
    }

    private PanelContainer BuildTopRightCard()
    {
        var card = CreateCard(220);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        card.AddChild(box);
        _fpsLabel = MakeLabel("FPS: 60", 12, new Color(0.45f, 0.94f, 0.70f), HorizontalAlignment.Right);
        _resourceLabel = MakeLabel("废金属 60  |  零件 18  |  电子 10", 13, new Color(1.0f, 0.88f, 0.56f), HorizontalAlignment.Right);
        _helpHintLabel = MakeLabel("[H] 展开快捷键说明", 11, new Color(0.68f, 0.82f, 0.94f), HorizontalAlignment.Right);
        _helpDetailLabel = MakeLabel("WASD/Space翻滚 | 右键瞄准 | B建造 | M全城地图\nF搜刮营救 | U工作台 | N管理NPC | 1-3切枪", 11, new Color(0.78f, 0.84f, 0.90f), HorizontalAlignment.Right);
        _helpDetailLabel.Visible = false;
        box.AddChild(_fpsLabel); box.AddChild(_resourceLabel); box.AddChild(_helpHintLabel); box.AddChild(_helpDetailLabel);
        return card;
    }

    private PanelContainer BuildBottomLeftCard()
    {
        var card = CreateCard(255);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        card.AddChild(box);
        _hpLabel = MakeLabel("生命 100 / 100  |  翻滚 就绪", 13, new Color(0.95f, 0.97f, 1f));
        _hpFill = new StyleBoxFlat { BgColor = new Color(0.24f, 0.80f, 0.44f), CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3, CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3 };
        _hpBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(225, 13) };
        _hpBar.AddThemeStyleboxOverride("fill", _hpFill);
        _rollBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(225, 6) };
        _rollBar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color(0.95f, 0.78f, 0.28f) });
        _coreLabel = MakeLabel("发电机 500/500  ⚡供电中", 12, new Color(0.45f, 0.88f, 1f));
        _coreBar = new ProgressBar { MinValue = 0, MaxValue = 500, Value = 500, ShowPercentage = false, CustomMinimumSize = new Vector2(225, 9) };
        _coreBar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color(0.24f, 0.74f, 0.96f) });
        _statsLabel = MakeLabel("击杀: 0  |  场上丧尸: 0", 12, new Color(0.76f, 0.84f, 0.94f));
        box.AddChild(_hpLabel); box.AddChild(_hpBar); box.AddChild(_rollBar); box.AddChild(_coreLabel); box.AddChild(_coreBar); box.AddChild(_statsLabel);
        return card;
    }

    private PanelContainer BuildBottomRightCard()
    {
        var card = CreateCard(280);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        card.AddChild(box);
        _weaponLabel = MakeLabel("M4A1 突击步枪", 13, new Color(0.98f, 0.84f, 0.44f), HorizontalAlignment.Right);
        _ammoLabel = MakeLabel("30 / 150", 22, new Color(0.96f, 0.98f, 1f), HorizontalAlignment.Right);
        _reloadBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 0, ShowPercentage = false, Visible = false, CustomMinimumSize = new Vector2(230, 7) };
        _consumableLabel = MakeLabel("[Q] 燃烧瓶:2   [E] 诱饵:2   [G] 医疗:2", 12, new Color(0.84f, 0.92f, 0.98f), HorizontalAlignment.Right);
        box.AddChild(_weaponLabel); box.AddChild(_ammoLabel); box.AddChild(_reloadBar); box.AddChild(_consumableLabel);
        return card;
    }

    private static Label MakeLabel(string text, int fontSize, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var lbl = new Label { Text = text, HorizontalAlignment = align, MouseFilter = MouseFilterEnum.Ignore };
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        return lbl;
    }

    private static PanelContainer CreateCard(float minWidth)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(minWidth, 0), MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", CreateCardStyle(new Color(0.05f, 0.08f, 0.13f, 0.82f), new Color(0.32f, 0.46f, 0.62f, 0.65f)));
        return panel;
    }

    private static StyleBoxFlat CreateCardStyle(Color bg, Color border) => new()
    {
        BgColor = bg, BorderColor = border,
        BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
        CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
        ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 7, ContentMarginBottom = 7
    };
}
