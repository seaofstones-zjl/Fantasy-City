using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;

namespace RainyNightDefense.Game.UI;

public partial class WorkbenchPanel : Control
{
    private Label _headerLabel = null!;
    private Label _matLabel = null!;
    private Button _dmgBtn = null!;
    private Button _rateBtn = null!;
    private Button _magBtn = null!;
    private Button _apBtn = null!;
    private Button _incBtn = null!;
    private Button _conBtn = null!;
    private bool _isOpen;

    public bool IsOpen => _isOpen;
    public event Action<WeaponUpgradeStat>? OnUpgradeRequested;
    public event Action<WeaponPerk>? OnPerkRequested;
    public event Action? OnSaveRequested;
    public event Action? OnLoadRequested;
    public event Action? OnCloseRequested;

    public override void _Ready()
    {
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(520, 340) };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.09f, 0.14f, 0.95f),
            BorderColor = new Color(0.96f, 0.74f, 0.28f, 0.88f),
            BorderWidthBottom = 2, BorderWidthTop = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 14, ContentMarginBottom = 14
        });
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        panel.AddChild(box);

        _headerLabel = new Label { Text = "装备工作台", HorizontalAlignment = HorizontalAlignment.Center };
        _headerLabel.AddThemeFontSizeOverride("font_size", 18);
        _headerLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.86f, 0.44f));
        box.AddChild(_headerLabel);

        _matLabel = new Label { Text = "废金属 60 | 精密零件 18 | 电子元件 10", HorizontalAlignment = HorizontalAlignment.Center };
        _matLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.90f, 0.98f));
        box.AddChild(_matLabel);

        _dmgBtn = MakeBtn("伤害强化", () => OnUpgradeRequested?.Invoke(WeaponUpgradeStat.Damage));
        _rateBtn = MakeBtn("射速与换弹强化", () => OnUpgradeRequested?.Invoke(WeaponUpgradeStat.FireRate));
        _magBtn = MakeBtn("弹匣扩容", () => OnUpgradeRequested?.Invoke(WeaponUpgradeStat.Magazine));
        box.AddChild(_dmgBtn); box.AddChild(_rateBtn); box.AddChild(_magBtn);

        var perkLabel = new Label { Text = "火力词条模块（可同时装配）", HorizontalAlignment = HorizontalAlignment.Center };
        perkLabel.AddThemeFontSizeOverride("font_size", 13);
        perkLabel.AddThemeColorOverride("font_color", new Color(0.55f, 0.92f, 0.98f));
        box.AddChild(perkLabel);

        var perkRow = new HBoxContainer();
        perkRow.AddThemeConstantOverride("separation", 6);
        box.AddChild(perkRow);
        _apBtn = MakeFlexBtn("穿甲弹", () => OnPerkRequested?.Invoke(WeaponPerk.ArmorPiercing));
        _incBtn = MakeFlexBtn("燃烧弹头", () => OnPerkRequested?.Invoke(WeaponPerk.Incendiary));
        _conBtn = MakeFlexBtn("震荡弹", () => OnPerkRequested?.Invoke(WeaponPerk.Concussive));
        perkRow.AddChild(_apBtn); perkRow.AddChild(_incBtn); perkRow.AddChild(_conBtn);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        box.AddChild(row);
        row.AddChild(MakeFlexBtn("保存进度", () => OnSaveRequested?.Invoke()));
        row.AddChild(MakeFlexBtn("读取存档", () => OnLoadRequested?.Invoke()));
        row.AddChild(MakeFlexBtn("关闭 [U]", () => OnCloseRequested?.Invoke()));
    }

    public void SetOpen(bool open) { _isOpen = open; Visible = open; }

    public void Refresh(GameSimulation sim)
    {
        if (!_isOpen) return;
        var w = sim.ActiveWeapon;
        _headerLabel.Text = $"装备工作台 — {w.Config.Name}{w.Upgrades.FormatPerkBadges()}";
        _matLabel.Text = $"废金属 {sim.Inventory.Scrap}  |  精密零件 {sim.Inventory.Parts}  |  电子元件 {sim.Inventory.Electronics}";
        UpdateStatBtn(_dmgBtn, "伤害 (+20%/级)", WeaponUpgradeStat.Damage, w, sim);
        UpdateStatBtn(_rateBtn, "射速/换弹 (+15%/级)", WeaponUpgradeStat.FireRate, w, sim);
        UpdateStatBtn(_magBtn, "弹匣扩容 (+25%/级)", WeaponUpgradeStat.Magazine, w, sim);
        UpdatePerkBtn(_apBtn, "穿甲弹", WeaponPerk.ArmorPiercing, w, sim);
        UpdatePerkBtn(_incBtn, "燃烧弹头", WeaponPerk.Incendiary, w, sim);
        UpdatePerkBtn(_conBtn, "震荡弹", WeaponPerk.Concussive, w, sim);
    }

    private static void UpdateStatBtn(Button btn, string label, WeaponUpgradeStat stat, WeaponState w, GameSimulation sim)
    {
        var lv = w.Upgrades.GetLevel(stat);
        if (lv >= WeaponUpgradeState.MaxLevel) { btn.Text = $"{label} [MAX]"; btn.Disabled = true; return; }
        var c = UpgradeSystem.GetUpgradeCost(stat, lv);
        btn.Text = $"{label} Lv.{lv}→{lv + 1} (废{c.Scrap} 零{c.Parts} 电{c.Electronics})";
        btn.Disabled = !sim.Inventory.CanAfford(c);
    }

    private static void UpdatePerkBtn(Button btn, string label, WeaponPerk perk, WeaponState w, GameSimulation sim)
    {
        if (w.Upgrades.HasPerk(perk)) { btn.Text = $"✓ {label}"; btn.Disabled = true; return; }
        var c = UpgradeSystem.GetPerkCost(perk);
        btn.Text = $"{label}\n(废{c.Scrap}/零{c.Parts}/电{c.Electronics})";
        btn.Disabled = !sim.Inventory.CanAfford(c);
    }

    private static Button MakeBtn(string text, Action onClick) { var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 34) }; b.Pressed += onClick; return b; }
    private static Button MakeFlexBtn(string text, Action onClick) { var b = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 42) }; b.Pressed += onClick; return b; }
}
