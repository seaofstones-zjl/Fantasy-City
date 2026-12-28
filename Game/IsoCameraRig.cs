using Godot;

namespace RainyNightDefense.Game;

public partial class IsoCameraRig : Node3D
{
    private const float MinZoom = 14f;
    private const float MaxZoom = 44f;
    private const float ZoomStep = 2.2f;
    private const float PitchDegrees = 48f;
    private const float YawDegrees = 45f;
    private const float FollowLerpSpeed = 9.0f;
    private const float ShakeDecay = 11.0f;

    private Camera3D _camera = null!;
    private float _targetDistance = 24f;
    private float _currentDistance = 24f;
    private float _shakeIntensity;
    private readonly RandomNumberGenerator _rng = new();

    public Camera3D Camera => _camera;

    public override void _Ready()
    {
        _rng.Randomize();
        _camera = new Camera3D
        {
            Name = "IsoCamera3D",
            Fov = 32f,
            Current = true,
            Near = 0.5f,
            Far = 280f
        };
        AddChild(_camera);
        ApplyCameraTransform(0f);
    }

    public void SnapTo(Vector3 targetPosition)
    {
        GlobalPosition = targetPosition;
        ApplyCameraTransform(0f);
    }

    public void AddZoomInput(float deltaSteps)
    {
        _targetDistance = Mathf.Clamp(_targetDistance - deltaSteps * ZoomStep, MinZoom, MaxZoom);
    }

    public void AddShake(float amount)
    {
        _shakeIntensity = Mathf.Clamp(_shakeIntensity + amount, 0f, 0.85f);
    }

    public void UpdateFollow(Vector3 targetPosition, double delta)
    {
        var dt = (float)delta;
        var t = 1f - Mathf.Exp(-FollowLerpSpeed * dt);
        GlobalPosition = GlobalPosition.Lerp(targetPosition, t);
        _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, t);

        _shakeIntensity = Mathf.Max(0f, _shakeIntensity - ShakeDecay * dt);
        ApplyCameraTransform(_shakeIntensity);
    }

    private void ApplyCameraTransform(float shake)
    {
        // Classic 48-degree pitch, 45-degree yaw isometric perspective showing character & building facades
        var pitchRad = Mathf.DegToRad(PitchDegrees);
        var yawRad = Mathf.DegToRad(YawDegrees);
        var horiz = Mathf.Cos(pitchRad);
        var dir = new Vector3(horiz * Mathf.Cos(yawRad), Mathf.Sin(pitchRad), horiz * Mathf.Sin(yawRad));
        var shakeOffset = Vector3.Zero;
        if (shake > 0.001f)
        {
            shakeOffset = new Vector3(
                _rng.RandfRange(-shake, shake),
                _rng.RandfRange(-shake * 0.5f, shake * 0.5f),
                _rng.RandfRange(-shake, shake));
        }

        _camera.Position = dir * _currentDistance + shakeOffset;
        _camera.LookAt(GlobalPosition, Vector3.Up);
    }
}
