using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;

namespace RainyNightDefense.Game.UI;

public partial class NpcRosterPanel : Control
{
    private Label _summaryLabel = null!;
    private Label _distressLabel = null!;
    private VBoxContainer _listBox = null!;
    private Label _emptyHint = null!;
    private bool _isOpen;
    private string _lastSignature = string.Empty;

    public bool IsOpen => _isOpen;
    public event Action<int, NpcJob>? OnJobChanged;
    public event Action<int>? OnCureRequested;
    public event Action? OnCloseRequested;

    public override void _Ready()
    {
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(680, 420) };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.08f, 0.13f, 0.96f),
            BorderColor = new Color(0.36f, 0.86f, 0.98f, 0.88f),
            BorderWidthBottom = 2, BorderWidthTop = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 14, ContentMarginBottom = 14
        });
        center.AddChild(panel);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        panel.AddChild(root);

        var title = new Label { Text = "基地 NPC 管理面板", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 18);
        title.AddThemeColorOverride("font_color", new Color(0.55f, 0.94f, 1.0f));
        root.AddChild(title);

        _summaryLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _summaryLabel.AddThemeFontSizeOverride("font_size", 13);
        _summaryLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.94f, 0.98f));
        root.AddChild(_summaryLabel);

        _distressLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _distressLabel.AddThemeFontSizeOverride("font_size", 12);
        _distressLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.84f, 0.40f));
        root.AddChild(_distressLabel);

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(640, 250), SizeFlagsVertical = SizeFlags.ExpandFill };
        root.AddChild(scroll);

        _listBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _listBox.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_listBox);

        _emptyHint = new Label
        {
            Text = "尚无基地 NPC — 白天前往无线电求救光柱清理丧尸并靠近营救！",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Word
        };
        _emptyHint.AddThemeColorOverride("font_color", new Color(0.76f, 0.84f, 0.92f));
        root.AddChild(_emptyHint);

        var closeBtn = new Button { Text = "关闭 [N]", CustomMinimumSize = new Vector2(140, 36), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        closeBtn.Pressed += () => OnCloseRequested?.Invoke();
        root.AddChild(closeBtn);
    }

    public void SetOpen(bool open)
    {
        _isOpen = open;
        Visible = open;
        if (open) _lastSignature = string.Empty;
    }

    public void Refresh(GameSimulation sim)
    {
        if (!_isOpen) return;
        var pool = sim.Survivors;
        _summaryLabel.Text = $"基地: {pool.RecruitedCount}  |  野外存活: {pool.WildAliveCount}  |  已尸变: {pool.TurnedCount}  |  抗生素: {sim.Inventory.Antibiotics}  |  拾荒加成: +{Mathf.RoundToInt((pool.LootBonusMultiplier - 1f) * 100)}%";

        if (pool.ActiveDistress is { IsActive: true } d)
        {
            var victim = pool.GetById(d.SurvivorId);
            var dir = FormatCompassDirection(d.WorldPos - sim.Player.Position);
            _distressLabel.Text = $"📡 当前求救：{victim?.Name ?? "未知"}（{victim?.RoleDisplayName ?? ""}）· {dir}方向 · 剩余 {Mathf.CeilToInt(d.TimeRemaining)}s";
            _distressLabel.Visible = true;
        }
        else
        {
            _distressLabel.Visible = false;
        }

        var recruited = pool.All.Where(s => s.Status == SurvivorStatus.Recruited).ToList();
        _emptyHint.Visible = recruited.Count == 0;

        var sig = string.Join("|", recruited.Select(s => $"{s.Id}:{s.Job}:{(int)s.Hp}:{(int)s.Infection}")) + $"|{sim.Inventory.Antibiotics}";
        if (sig == _lastSignature) return;
        _lastSignature = sig;

        foreach (var child in _listBox.GetChildren()) child.QueueFree();
        foreach (var s in recruited) _listBox.AddChild(BuildSurvivorRow(s, sim.Inventory.Antibiotics));
    }

    private PanelContainer BuildSurvivorRow(SurvivorRecord s, int antibiotics)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = s.Infection >= 40f ? new Color(0.24f, 0.08f, 0.08f, 0.90f) : new Color(0.09f, 0.13f, 0.20f, 0.90f),
            BorderColor = s.Infection >= 40f ? new Color(1.0f, 0.34f, 0.28f, 0.85f) : new Color(0.28f, 0.42f, 0.56f, 0.70f),
            BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5, CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6
        });

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        card.AddChild(row);

        var infText = s.Infection > 0.1f ? $"⚠ 感染 {Mathf.CeilToInt(s.Infection)}%" : "健康";
        var info = new Label
        {
            Text = $"{s.Name}（{s.RoleDisplayName}）  HP {Mathf.CeilToInt(s.Hp)}/{Mathf.CeilToInt(s.MaxHp)}  ·  {infText}",
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        info.AddThemeFontSizeOverride("font_size", 13);
        info.AddThemeColorOverride("font_color", s.Infection >= 40f ? new Color(1.0f, 0.56f, 0.48f) : new Color(0.95f, 0.97f, 1.0f));
        row.AddChild(info);

        row.AddChild(MakeJobBtn(s.Id, NpcJob.Guard, "警戒", s.Job == NpcJob.Guard));
        row.AddChild(MakeJobBtn(s.Id, NpcJob.Repair, "维修", s.Job == NpcJob.Repair));
        row.AddChild(MakeJobBtn(s.Id, NpcJob.Medic, "医疗", s.Job == NpcJob.Medic));

        var cureBtn = new Button { Text = "抗生素救治", CustomMinimumSize = new Vector2(92, 30), Disabled = s.Infection <= 0.1f || antibiotics <= 0 };
        var id = s.Id;
        cureBtn.Pressed += () => OnCureRequested?.Invoke(id);
        row.AddChild(cureBtn);

        return card;
    }

    private Button MakeJobBtn(int survivorId, NpcJob job, string text, bool active)
    {
        var btn = new Button { Text = active ? $"[{text}]" : text, CustomMinimumSize = new Vector2(56, 30), Disabled = active };
        btn.Pressed += () => OnJobChanged?.Invoke(survivorId, job);
        return btn;
    }

    public static string FormatCompassDirection(Vec2 delta)
    {
        var angle = Mathf.RadToDeg(MathF.Atan2(delta.X, delta.Z));
        return angle switch
        {
            >= -22.5f and < 22.5f => "南",
            >= 22.5f and < 67.5f => "东南",
            >= 67.5f and < 112.5f => "东",
            >= 112.5f and < 157.5f => "东北",
            >= -67.5f and < -22.5f => "西南",
            >= -112.5f and < -67.5f => "西",
            >= -157.5f and < -112.5f => "西北",
            _ => "北"
        };
    }
}
