using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game.UI;

public partial class FullCityMapPanel : Control
{
    private const float MapSize = 460f;

    private sealed partial class FullMapOverlay : Control
    {
        public GameSimulation? Sim;

        public override void _Draw()
        {
            if (Sim is null) return;
            var w = Sim.World;
            var size = Size;
            Vector2 ToPx(Vec2 wp) => new(
                Mathf.Clamp((wp.X / w.WorldWidth + 0.5f) * size.X, 4f, size.X - 4f),
                Mathf.Clamp((wp.Z / w.WorldHeight + 0.5f) * size.Y, 4f, size.Y - 4f));

            // District borders & Chinese labels
            var font = ThemeDB.FallbackFont;
            foreach (var d in w.Districts)
            {
                var rect = new Rect2(
                    d.X / (float)w.Width * size.X,
                    d.Y / (float)w.Height * size.Y,
                    d.W / (float)w.Width * size.X,
                    d.H / (float)w.Height * size.Y);
                var border = d.Theme switch
                {
                    "clinic" => new Color(0.36f, 0.90f, 0.80f, 0.48f),
                    "mart" => new Color(1.0f, 0.82f, 0.34f, 0.55f),
                    "police" => new Color(0.42f, 0.68f, 1.0f, 0.48f),
                    "hardware" => new Color(1.0f, 0.60f, 0.30f, 0.48f),
                    _ => new Color(0.84f, 0.72f, 0.56f, 0.48f)
                };
                DrawRect(rect, border, filled: false, width: 1.5f);

                if (font is not null)
                {
                    var labelPos = new Vector2(rect.Position.X + 8f, rect.Position.Y + 20f);
                    var bg = new Rect2(labelPos.X - 4f, labelPos.Y - 14f, d.Name.Length * 13.5f + 8f, 19f);
                    DrawRect(bg, new Color(0.03f, 0.05f, 0.08f, 0.78f));
                    DrawString(font, labelPos, d.Name, HorizontalAlignment.Left, -1, 13, new Color(0.95f, 0.97f, 1.0f));
                }
            }

            // Base shelter marker
            var corePx = ToPx(w.BaseCenterWorld);
            DrawArc(corePx, 9f, 0f, Mathf.Tau, 18, new Color(0.28f, 0.92f, 1.0f), 2.2f);
            DrawCircle(corePx, 4.5f, new Color(0.28f, 0.92f, 1.0f));

            // Active SOS distress beacon
            if (Sim.Survivors.ActiveDistress is { IsActive: true } sos)
            {
                var sosPx = ToPx(sos.WorldPos);
                DrawArc(sosPx, 8f, 0f, Mathf.Tau, 16, new Color(0.35f, 1.0f, 0.92f), 2.0f);
            }

            // Recruited NPCs
            foreach (var s in Sim.Survivors.All)
            {
                if (s.Status != SurvivorStatus.Recruited) continue;
                DrawCircle(ToPx(s.Position), 3.0f, new Color(0.36f, 0.74f, 1.0f));
            }

            // Player marker + facing arrow
            var pPx = ToPx(Sim.Player.Position);
            var fwd = Vec2.FromAngle(Sim.Player.AimAngle);
            DrawLine(pPx, pPx + new Vector2(fwd.X, fwd.Z) * 14f, new Color(0.45f, 1.0f, 0.62f), 2.6f);
            DrawCircle(pPx, 5.2f, new Color(0.45f, 1.0f, 0.62f));
            DrawArc(pPx, 7.6f, 0f, Mathf.Tau, 16, new Color(0.10f, 0.25f, 0.14f), 1.5f);
        }
    }

    private PanelContainer _modal = null!;
    private Label _titleLabel = null!;
    private TextureRect _mapTex = null!;
    private FullMapOverlay _overlay = null!;
    private float _redrawTimer;

    public bool IsOpen { get; private set; }

    public override void _Ready()
    {
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;

        _modal = new PanelContainer
        {
            CustomMinimumSize = new Vector2(MapSize + 28, MapSize + 80),
            MouseFilter = MouseFilterEnum.Stop
        };
        _modal.SetAnchorsPreset(LayoutPreset.Center);
        _modal.OffsetLeft = -(MapSize + 28) * 0.5f;
        _modal.OffsetRight = (MapSize + 28) * 0.5f;
        _modal.OffsetTop = -(MapSize + 80) * 0.5f + 24f;
        _modal.OffsetBottom = (MapSize + 80) * 0.5f + 24f;
        _modal.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.03f, 0.05f, 0.09f, 0.94f),
            BorderColor = new Color(0.38f, 0.62f, 0.84f, 0.88f),
            BorderWidthBottom = 2, BorderWidthTop = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10
        });
        AddChild(_modal);

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 6);
        _modal.AddChild(col);

        _titleLabel = new Label
        {
            Text = "雨夜大都市 · 全城战术地图",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _titleLabel.AddThemeFontSizeOverride("font_size", 14);
        _titleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.88f, 0.54f));
        col.AddChild(_titleLabel);

        var holder = new Control { CustomMinimumSize = new Vector2(MapSize, MapSize), MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(holder);

        _mapTex = new TextureRect
        {
            Size = new Vector2(MapSize, MapSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore
        };
        holder.AddChild(_mapTex);

        _overlay = new FullMapOverlay { Size = new Vector2(MapSize, MapSize), MouseFilter = MouseFilterEnum.Ignore };
        holder.AddChild(_overlay);

        var legend = new Label
        {
            Text = "●玩家 ◉基地 ◆超市 ✚医院 ★警局 ⚙工业 ⌂住宅 | M/Esc关闭",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        legend.AddThemeFontSizeOverride("font_size", 11);
        legend.AddThemeColorOverride("font_color", new Color(0.78f, 0.88f, 0.96f));
        col.AddChild(legend);
    }

    public void Initialize(WorldGrid world, ImageTexture? sharedTexture)
    {
        _mapTex.Texture = sharedTexture ?? MinimapPanel.BakeWorldTexture(world);
        _titleLabel.Text = $"全城战术地图（{world.Width}×{world.Height} · {world.WorldWidth:0}m×{world.WorldHeight:0}m · {world.EnterableBuildings.Count} 栋可进入建筑）";
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        Visible = open;
        if (open) _overlay.QueueRedraw();
    }

    public void Refresh(GameSimulation sim, double delta)
    {
        if (!IsOpen) return;
        _overlay.Sim = sim;
        _redrawTimer += (float)delta;
        if (_redrawTimer >= 0.12f)
        {
            _redrawTimer = 0f;
            _overlay.QueueRedraw();
        }
    }
}
