using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game.UI;

public partial class BuildBarPanel : Control
{
    private readonly List<(string Id, PanelContainer Card, Label Title)> _slots = [];
    private StyleBoxFlat _selectedCardStyle = null!;
    private StyleBoxFlat _normalCardStyle = null!;

    public void Initialize(IReadOnlyList<BuildingConfig> buildables)
    {
        _selectedCardStyle = MakeCardStyle(selected: true);
        _normalCardStyle = MakeCardStyle(selected: false);
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        center.OffsetTop = -92;
        center.OffsetBottom = -16;
        AddChild(center);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        center.AddChild(row);

        foreach (var b in buildables)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(126, 62), MouseFilter = MouseFilterEnum.Ignore };
            var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            box.AddThemeConstantOverride("separation", 2);
            card.AddChild(box);

            var title = new Label { Text = $"[{b.Hotkey}] {b.Name}", HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 12);
            box.AddChild(title);

            var costText = b.Cost.Electronics > 0
                ? $"废{b.Cost.Scrap} 零{b.Cost.Parts} 电{b.Cost.Electronics}"
                : (b.Cost.Parts > 0 ? $"废{b.Cost.Scrap} 零{b.Cost.Parts}" : $"废{b.Cost.Scrap}");
            var cost = new Label { Text = costText, HorizontalAlignment = HorizontalAlignment.Center };
            cost.AddThemeFontSizeOverride("font_size", 11);
            cost.AddThemeColorOverride("font_color", new Color(0.95f, 0.82f, 0.44f));
            box.AddChild(cost);

            row.AddChild(card);
            _slots.Add((b.Id, card, title));
        }
    }

    public void Refresh(GameSimulation sim, bool buildMode, string selectedBuildingId)
    {
        Visible = buildMode;
        if (!buildMode) return;

        foreach (var (id, card, title) in _slots)
        {
            var cfg = sim.Shelter.Catalog.GetById(id);
            var selected = string.Equals(id, selectedBuildingId, StringComparison.OrdinalIgnoreCase);
            var affordable = sim.Inventory.CanAfford(cfg.Cost);

            card.AddThemeStyleboxOverride("panel", selected ? _selectedCardStyle : _normalCardStyle);
            title.AddThemeColorOverride("font_color", affordable ? new Color(0.96f, 0.98f, 1f) : new Color(0.95f, 0.44f, 0.40f));
        }
    }

    private static StyleBoxFlat MakeCardStyle(bool selected) => new()
    {
        BgColor = selected ? new Color(0.14f, 0.30f, 0.22f, 0.94f) : new Color(0.06f, 0.09f, 0.14f, 0.88f),
        BorderColor = selected ? new Color(0.32f, 0.96f, 0.56f, 0.95f) : new Color(0.30f, 0.42f, 0.56f, 0.65f),
        BorderWidthBottom = selected ? 2 : 1, BorderWidthTop = selected ? 2 : 1,
        BorderWidthLeft = selected ? 2 : 1, BorderWidthRight = selected ? 2 : 1,
        CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
        ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 5, ContentMarginBottom = 5
    };
}
