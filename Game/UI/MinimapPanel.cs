using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Npc;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game.UI;

public partial class MinimapPanel : Control
{
    private const int LocalWindowCells = 112;

    private sealed partial class RadarOverlay : Control
    {
        public GameSimulation? Sim;
        public Rect2 ViewCells;

        public override void _Draw()
        {
            if (Sim is null) return;
            var w = Sim.World;
            var size = Size;
            var vw = MathF.Max(1f, ViewCells.Size.X);
            var vh = MathF.Max(1f, ViewCells.Size.Y);

            Vector2 ToPx(Vec2 wp, out bool clamped)
            {
                var gx = (wp.X + w.WorldWidth * 0.5f) / w.CellSize;
                var gy = (wp.Z + w.WorldHeight * 0.5f) / w.CellSize;
                var rawX = (gx - ViewCells.Position.X) / vw * size.X;
                var rawY = (gy - ViewCells.Position.Y) / vh * size.Y;
                clamped = rawX < 3f || rawX > size.X - 3f || rawY < 3f || rawY > size.Y - 3f;
                return new Vector2(Mathf.Clamp(rawX, 3f, size.X - 3f), Mathf.Clamp(rawY, 3f, size.Y - 3f));
            }

            // Shelter core marker (clamped to radar edge if far away)
            var corePx = ToPx(w.BaseCenterWorld, out var coreOut);
            DrawCircle(corePx, coreOut ? 4.2f : 3.6f, new Color(0.28f, 0.90f, 1.0f));
            if (coreOut) DrawArc(corePx, 5.4f, 0f, Mathf.Tau, 12, new Color(0.28f, 0.90f, 1.0f, 0.8f), 1.2f);

            // Active distress SOS beacon
            if (Sim.Survivors.ActiveDistress is { IsActive: true } sos)
            {
                var sosPx = ToPx(sos.WorldPos, out _);
                DrawArc(sosPx, 5.0f, 0f, Mathf.Tau, 12, new Color(0.32f, 1.0f, 0.96f), 1.6f);
            }

            // Base NPCs
            foreach (var s in Sim.Survivors.All)
            {
                if (s.Status != SurvivorStatus.Recruited) continue;
                var np = ToPx(s.Position, out var npcOut);
                if (!npcOut) DrawCircle(np, 2.3f, new Color(0.36f, 0.72f, 1.0f));
            }

            // Zombies within local radar view (cap visual dots to 90)
            var count = 0;
            foreach (var z in Sim.Zombies)
            {
                if (z.IsDead) continue;
                var zp = ToPx(z.Position, out var zOut);
                if (zOut) continue;
                DrawCircle(zp, z.IsEliteTurned ? 2.8f : 1.7f, new Color(1.0f, 0.28f, 0.24f));
                if (++count >= 90) break;
            }

            // Player dot + aim direction tick
            var pPx = ToPx(Sim.Player.Position, out _);
            var fwd = Vec2.FromAngle(Sim.Player.AimAngle);
            DrawLine(pPx, pPx + new Vector2(fwd.X, fwd.Z) * 7.5f, new Color(0.45f, 1.0f, 0.62f), 1.8f);
            DrawCircle(pPx, 3.2f, new Color(0.45f, 1.0f, 0.62f));
        }
    }

    private TextureRect _mapTex = null!;
    private AtlasTexture? _atlasTex;
    private RadarOverlay _overlay = null!;
    private WorldGrid? _world;
    private bool _useLocalWindow;
    private float _redrawTimer;

    public ImageTexture? FullMapTexture { get; private set; }

    public override void _Ready()
    {
        Size = GetViewport().GetVisibleRect().Size;
        MouseFilter = MouseFilterEnum.Ignore;

        var frame = new PanelContainer
        {
            Position = new Vector2(16, 12),
            CustomMinimumSize = new Vector2(164, 182),
            MouseFilter = MouseFilterEnum.Ignore
        };
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.06f, 0.10f, 0.88f),
            BorderColor = new Color(0.32f, 0.48f, 0.64f, 0.78f),
            BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6, CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 4, ContentMarginBottom = 3
        });
        AddChild(frame);

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        col.AddThemeConstantOverride("separation", 2);
        frame.AddChild(col);

        var holder = new Control { CustomMinimumSize = new Vector2(156, 156), MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(holder);

        _mapTex = new TextureRect
        {
            Size = new Vector2(156, 156),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore
        };
        holder.AddChild(_mapTex);

        _overlay = new RadarOverlay { Size = new Vector2(156, 156), MouseFilter = MouseFilterEnum.Ignore };
        holder.AddChild(_overlay);

        var hint = new Label
        {
            Text = "[M] 全城地图",
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        hint.AddThemeFontSizeOverride("font_size", 11);
        hint.AddThemeColorOverride("font_color", new Color(0.76f, 0.88f, 0.98f));
        col.AddChild(hint);
    }

    public void Initialize(WorldGrid world)
    {
        _world = world;
        _useLocalWindow = world.Width > 160 || world.Height > 160;
        FullMapTexture = BakeWorldTexture(world);

        if (_useLocalWindow)
        {
            _atlasTex = new AtlasTexture
            {
                Atlas = FullMapTexture,
                Region = new Rect2(
                    Mathf.Clamp(world.BaseCenter.X - LocalWindowCells * 0.5f, 0f, world.Width - LocalWindowCells),
                    Mathf.Clamp(world.BaseCenter.Y - LocalWindowCells * 0.5f, 0f, world.Height - LocalWindowCells),
                    LocalWindowCells, LocalWindowCells)
            };
            _mapTex.Texture = _atlasTex;
            _overlay.ViewCells = _atlasTex.Region;
        }
        else
        {
            _atlasTex = null;
            _mapTex.Texture = FullMapTexture;
            _overlay.ViewCells = new Rect2(0, 0, world.Width, world.Height);
        }
    }

    public void Refresh(GameSimulation sim, double delta)
    {
        _overlay.Sim = sim;
        _redrawTimer += (float)delta;
        if (_redrawTimer >= 0.10f)
        {
            _redrawTimer = 0f;
            if (_useLocalWindow && _atlasTex is not null && _world is not null)
            {
                var pGrid = _world.WorldToGrid(sim.Player.Position);
                var rx = Mathf.Clamp(pGrid.X - LocalWindowCells * 0.5f, 0f, _world.Width - LocalWindowCells);
                var ry = Mathf.Clamp(pGrid.Y - LocalWindowCells * 0.5f, 0f, _world.Height - LocalWindowCells);
                _atlasTex.Region = new Rect2(rx, ry, LocalWindowCells, LocalWindowCells);
                _overlay.ViewCells = _atlasTex.Region;
            }
            _overlay.QueueRedraw();
        }
    }

    public static ImageTexture BakeWorldTexture(WorldGrid world)
    {
        var img = Image.CreateEmpty(world.Width, world.Height, false, Image.Format.Rgba8);
        for (var y = 0; y < world.Height; y++)
        {
            for (var x = 0; x < world.Width; x++)
            {
                var c = world.GetCell(x, y) switch
                {
                    CellType.BoundaryWall => new Color(0.10f, 0.12f, 0.15f),
                    CellType.Cover => new Color(0.28f, 0.30f, 0.34f),
                    CellType.Road => new Color(0.19f, 0.23f, 0.29f),
                    CellType.Sidewalk => new Color(0.29f, 0.33f, 0.38f),
                    CellType.BaseZone => new Color(0.24f, 0.34f, 0.40f),
                    CellType.BuildingWall => new Color(0.56f, 0.48f, 0.40f),
                    CellType.IndoorFloor => new Color(0.36f, 0.28f, 0.22f),
                    _ => new Color(0.10f, 0.14f, 0.13f)
                };
                img.SetPixel(x, y, c);
            }
        }

        foreach (var b in world.EnterableBuildings)
        {
            var tint = b.Theme switch
            {
                "clinic" => new Color(0.36f, 0.84f, 0.74f),
                "mart" => new Color(0.95f, 0.76f, 0.28f),
                "police" => new Color(0.38f, 0.64f, 0.98f),
                "hardware" => new Color(0.92f, 0.54f, 0.26f),
                _ => new Color(0.74f, 0.58f, 0.44f)
            };
            for (var dy = 1; dy < b.H - 1; dy++)
                for (var dx = 1; dx < b.W - 1; dx++)
                    if (world.GetCell(b.X + dx, b.Y + dy) == CellType.IndoorFloor)
                        img.SetPixel(b.X + dx, b.Y + dy, tint * 0.78f);
        }

        return ImageTexture.CreateFromImage(img);
    }
}
