using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Math;

namespace RainyNightDefense.Game;

public partial class InputController : Node
{
    public const float MuzzleAimPlaneY = 1.2f;

    private Camera3D _camera = null!;
    private IsoCameraRig _cameraRig = null!;
    private bool _prevFireHeld;
    private bool _prevRightHeld;
    private int? _pendingWeaponSwitch;
    private int? _pendingBuildSlot;
    private bool _pendingReload;
    private bool _pendingRestart;
    private bool _pendingInteract;
    private bool _pendingToggleBuild;
    private bool _pendingToggleWorkbench;
    private bool _pendingToggleNpcPanel;
    private bool _pendingToggleMap;
    private bool _pendingToggleHelp;
    private bool _pendingEscape;
    private bool _pendingHeal;
    private bool _pendingTriggerNight;
    private bool _pendingRoll;
    private bool _pendingMolotov;
    private bool _pendingDecoy;

    public Vector3 LastAimWorldPoint { get; private set; } = Vector3.Zero;

    public void Initialize(IsoCameraRig cameraRig)
    {
        _cameraRig = cameraRig;
        _camera = cameraRig.Camera;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb && mb.Pressed)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _cameraRig.AddZoomInput(1f);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _cameraRig.AddZoomInput(-1f);
        }
        else if (@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            switch (key.Keycode)
            {
                case Key.Key1: _pendingWeaponSwitch = 0; _pendingBuildSlot = 0; break;
                case Key.Key2: _pendingWeaponSwitch = 1; _pendingBuildSlot = 1; break;
                case Key.Key3: _pendingWeaponSwitch = 2; _pendingBuildSlot = 2; break;
                case Key.Key4: _pendingBuildSlot = 3; break;
                case Key.Key5: _pendingBuildSlot = 4; break;
                case Key.R: _pendingReload = true; break;
                case Key.F: _pendingInteract = true; break;
                case Key.B: _pendingToggleBuild = true; break;
                case Key.U: _pendingToggleWorkbench = true; break;
                case Key.N: _pendingToggleNpcPanel = true; break;
                case Key.M: _pendingToggleMap = true; break;
                case Key.H: _pendingToggleHelp = true; break;
                case Key.Escape: _pendingEscape = true; break;
                case Key.Q: _pendingMolotov = true; break;
                case Key.E: _pendingDecoy = true; break;
                case Key.G: _pendingHeal = true; break;
                case Key.T: _pendingTriggerNight = true; break;
                case Key.Space: _pendingRoll = true; break;
                case Key.Enter:
                case Key.KpEnter: _pendingRestart = true; break;
            }
        }
    }

    public bool ConsumeRestartPressed() => Consume(ref _pendingRestart);
    public bool ConsumeToggleBuild() => Consume(ref _pendingToggleBuild);
    public bool ConsumeToggleWorkbench() => Consume(ref _pendingToggleWorkbench);
    public bool ConsumeToggleNpcPanel() => Consume(ref _pendingToggleNpcPanel);
    public bool ConsumeToggleMap() => Consume(ref _pendingToggleMap);
    public bool ConsumeToggleHelp() => Consume(ref _pendingToggleHelp);
    public bool ConsumeEscapePressed() => Consume(ref _pendingEscape);

    public int? ConsumeBuildSlot()
    {
        var v = _pendingBuildSlot;
        _pendingBuildSlot = null;
        return v;
    }

    public void ClearWeaponSwitch() => _pendingWeaponSwitch = null;

    public (bool LeftJustPressed, bool RightJustPressed) ConsumeBuildMouseClicks()
    {
        var left = Input.IsMouseButtonPressed(MouseButton.Left);
        var right = Input.IsMouseButtonPressed(MouseButton.Right);
        var leftJust = left && !_prevFireHeld;
        var rightJust = right && !_prevRightHeld;
        _prevFireHeld = left;
        _prevRightHeld = right;
        return (leftJust, rightJust);
    }

    public PlayerInputFrame BuildInputFrame(Vec2 playerPosition, bool blockCombatInput)
    {
        var moveInput = ReadCameraRelativeMove();
        var aimDir = ReadMuzzlePlaneAim(playerPosition);

        var leftDown = Input.IsMouseButtonPressed(MouseButton.Left);
        var rightDown = Input.IsMouseButtonPressed(MouseButton.Right);
        var fireHeld = !blockCombatInput && leftDown;
        var fireJustPressed = !blockCombatInput && fireHeld && !_prevFireHeld;
        if (!blockCombatInput)
        {
            _prevFireHeld = leftDown;
            _prevRightHeld = rightDown;
        }

        var switchIdx = blockCombatInput ? null : _pendingWeaponSwitch;
        if (!blockCombatInput) _pendingWeaponSwitch = null;

        return new PlayerInputFrame(
            moveInput,
            aimDir,
            fireHeld,
            fireJustPressed,
            !blockCombatInput && Consume(ref _pendingReload),
            switchIdx,
            Consume(ref _pendingInteract),
            Consume(ref _pendingHeal),
            Consume(ref _pendingTriggerNight),
            !blockCombatInput && Consume(ref _pendingRoll),
            !blockCombatInput && rightDown,
            !blockCombatInput && Consume(ref _pendingMolotov),
            !blockCombatInput && Consume(ref _pendingDecoy));
    }

    private Vec2 ReadCameraRelativeMove()
    {
        var fwd = (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up) ? 1f : 0f)
                - (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down) ? 1f : 0f);
        var right = (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right) ? 1f : 0f)
                  - (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left) ? 1f : 0f);
        if (Mathf.IsZeroApprox(fwd) && Mathf.IsZeroApprox(right)) return Vec2.Zero;

        var basis = _camera.GlobalBasis;
        var camFwd = new Vector3(basis.Z.X, 0f, basis.Z.Z).Normalized() * -1f;
        var camRight = new Vector3(basis.X.X, 0f, basis.X.Z).Normalized();
        var dir = camFwd * fwd + camRight * right;
        return new Vec2(dir.X, dir.Z).Normalized();
    }

    private Vec2 ReadMuzzlePlaneAim(Vec2 playerPosition)
    {
        var mousePos = GetViewport().GetMousePosition();
        var hit = new Plane(Vector3.Up, MuzzleAimPlaneY).IntersectsRay(
            _camera.ProjectRayOrigin(mousePos), _camera.ProjectRayNormal(mousePos));
        if (hit.HasValue)
        {
            LastAimWorldPoint = hit.Value;
            var dir = new Vec2(hit.Value.X - playerPosition.X, hit.Value.Z - playerPosition.Z);
            if (dir.LengthSquared > 1e-4f) return dir.Normalized();
        }
        return Vec2.UnitZ;
    }

    private static bool Consume(ref bool flag) { var v = flag; flag = false; return v; }
}
