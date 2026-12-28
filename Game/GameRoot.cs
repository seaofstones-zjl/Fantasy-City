using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Math;
using RainyNightDefense.Core.Save;
using RainyNightDefense.Core.World;
using RainyNightDefense.Game.UI;

namespace RainyNightDefense.Game;

public partial class GameRoot : Node3D
{
    private const string SaveFilePath = "user://save_slot_1.json";

    private GameSimulation _simulation = null!;
    private ModelRegistry _models = null!;
    private WorldRenderer _worldRenderer = null!;
    private UrbanInteriorLayer _urbanLayer = null!;
    private ShelterViewLayer _shelterView = null!;
    private IsoCameraRig _cameraRig = null!;
    private InputController _inputController = null!;
    private EntityViewPool _entityPool = null!;
    private NpcViewLayer _npcViewLayer = null!;
    private CombatFeedbackLayer _feedbackLayer = null!;
    private AudioManager _audioManager = null!;
    private HudRoot _hudRoot = null!;
    private SmokeTestRunner? _smokeRunner;

    private IReadOnlyList<BuildingConfig> _buildables = [];
    private bool _buildMode;
    private int _selectedBuildIndex;
    private double _accumulator;
    private double _hitstopTimer;
    private Vec2 _prevPlayerPos;

    public override void _Ready()
    {
        var dataSource = new GodotDataSource("res://Data");
        _smokeRunner = SmokeTestRunner.TryCreateFromCmdline();
        _simulation = new GameSimulation(dataSource);
        _buildables = _simulation.Shelter.Catalog.GetBuildableSorted();
        _models = new ModelRegistry(dataSource);

        _worldRenderer = new WorldRenderer { Name = "WorldRenderer" }; AddChild(_worldRenderer);
        _worldRenderer.BuildArena(_simulation.World, _models);

        _urbanLayer = new UrbanInteriorLayer { Name = "UrbanInteriorLayer" }; AddChild(_urbanLayer);
        _urbanLayer.BuildInteriors(_simulation.World, _models);

        _shelterView = new ShelterViewLayer { Name = "ShelterViewLayer" }; AddChild(_shelterView);
        _shelterView.Initialize(_models);

        _cameraRig = new IsoCameraRig { Name = "IsoCameraRig" }; AddChild(_cameraRig);
        _prevPlayerPos = _simulation.Player.Position;
        _cameraRig.SnapTo(new Vector3(_simulation.Player.Position.X, 0f, _simulation.Player.Position.Z));

        _inputController = new InputController { Name = "InputController" }; AddChild(_inputController);
        _inputController.Initialize(_cameraRig);

        _entityPool = new EntityViewPool { Name = "EntityViewPool" }; AddChild(_entityPool);
        _entityPool.Initialize(_models);
        if (_smokeRunner is not null)
        {
            _smokeRunner.Pool = _entityPool;
            _smokeRunner.WorldRenderer = _worldRenderer;
            _smokeRunner.UrbanLayer = _urbanLayer;
        }

        _npcViewLayer = new NpcViewLayer { Name = "NpcViewLayer" }; AddChild(_npcViewLayer);
        _npcViewLayer.Initialize(_models);

        _feedbackLayer = new CombatFeedbackLayer { Name = "CombatFeedbackLayer" }; AddChild(_feedbackLayer);
        _audioManager = new AudioManager { Name = "AudioManager" }; AddChild(_audioManager);

        _hudRoot = new HudRoot { Name = "HudRoot" }; AddChild(_hudRoot);
        _hudRoot.InitializeBuildables(_buildables);
        _hudRoot.InitializeMinimap(_simulation.World);
        _hudRoot.OnUpgradeRequested += stat => { _simulation.TryUpgradeActiveWeapon(stat); _audioManager.PlayUiClick(); };
        _hudRoot.OnPerkRequested += perk => { _simulation.TryUnlockActiveWeaponPerk(perk); _audioManager.PlayUiClick(); };
        _hudRoot.OnSaveRequested += HandleSaveGame;
        _hudRoot.OnLoadRequested += HandleLoadGame;
        _hudRoot.OnNpcJobChanged += (id, job) => { _simulation.SetNpcJob(id, job); _audioManager.PlayUiClick(); };
        _hudRoot.OnNpcCureRequested += id => { _simulation.TryCureNpc(id); _audioManager.PlayUiClick(); };

        _simulation.OnShotFired += HandleShotFired;
        _simulation.OnZombieHit += HandleZombieHit;
        _simulation.OnZombieKilled += _ => _hitstopTimer = 0.026;
        _simulation.OnPlayerDamaged += _ => _cameraRig.AddShake(0.30f);
        _simulation.OnBuildingDamaged += bd => _feedbackLayer.SpawnDamageNumber(new Vector3(bd.Position.X, 0f, bd.Position.Z), bd.Damage, false, isStructure: true);
        _simulation.OnPhaseChanged += (phase, _) => { _worldRenderer.UpdateDayNightAtmosphere(phase, _simulation.Director.IsBloodMoon); _audioManager.PlayAlert(); };
        _simulation.OnSonicScream += pos => { _feedbackLayer.SpawnScreamWave(pos); _audioManager.PlayAlert(); _cameraRig.AddShake(0.18f); };
        _simulation.OnAcidSpit += (from, to) => _feedbackLayer.SpawnAcidSpit(from, to);
        _simulation.OnToastMessage += msg => _hudRoot.ShowToast(msg);
        _worldRenderer.UpdateDayNightAtmosphere(_simulation.Director.Phase, _simulation.Director.IsBloodMoon);
    }

    public override void _Process(double delta)
    {
        if (_simulation.IsGameOver && _inputController.ConsumeRestartPressed())
        {
            _simulation.Reset();
            _entityPool.ClearAllZombies();
            _npcViewLayer.ClearAll();
            _worldRenderer.UpdateDayNightAtmosphere(_simulation.Director.Phase, _simulation.Director.IsBloodMoon);
            _hudRoot.SetWorkbenchOpen(false);
            _hudRoot.SetNpcPanelOpen(false);
            _buildMode = false;
            _accumulator = 0.0;
        }

        if (_smokeRunner is null) HandleModeToggles();
        else _smokeRunner.ApplyScriptedActions(_simulation, ref _buildMode, ref _selectedBuildIndex, _hudRoot);

        var aimPoint = _smokeRunner is not null ? _smokeRunner.LastAimWorldPoint : _inputController.LastAimWorldPoint;
        var hoverGrid = _simulation.World.WorldToGrid(new Vec2(aimPoint.X, aimPoint.Z));
        var selectedBuildId = _buildables.Count > 0 ? _buildables[_selectedBuildIndex].Id : "wood_barricade";

        if (_smokeRunner is null && _buildMode && !_hudRoot.IsWorkbenchOpen && !_hudRoot.IsNpcPanelOpen && !_hudRoot.IsMapOpen)
        {
            var (leftJust, rightJust) = _inputController.ConsumeBuildMouseClicks();
            if (leftJust) { _simulation.TryPlaceBuilding(selectedBuildId, hoverGrid); _audioManager.PlayUiClick(); }
            else if (rightJust) { _simulation.TryDemolishBuilding(hoverGrid); _audioManager.PlayUiClick(); }
        }

        var blockCombat = _buildMode || _hudRoot.IsWorkbenchOpen || _hudRoot.IsNpcPanelOpen || _hudRoot.IsMapOpen;
        var simDelta = _hitstopTimer > 0.0 ? delta * 0.25 : delta;
        if (_hitstopTimer > 0.0) _hitstopTimer = System.Math.Max(0.0, _hitstopTimer - delta);

        _accumulator += System.Math.Min(simDelta, 0.1);
        const double fixedStep = GameSimulation.FixedDt;
        var stepped = false;
        while (_accumulator >= fixedStep)
        {
            var input = _smokeRunner is not null
                ? _smokeRunner.BuildInputFrame(_simulation)
                : _inputController.BuildInputFrame(_simulation.Player.Position, blockCombat);
            _simulation.Step(input);
            _accumulator -= fixedStep;
            stepped = true;
        }

        var alpha = stepped ? (float)(_accumulator / fixedStep) : 1f;
        var playerPos3D = new Vector3(_simulation.Player.Position.X, 0f, _simulation.Player.Position.Z);
        if (Vec2.DistanceSquared(_simulation.Player.Position, _prevPlayerPos) > 25f * 25f)
        {
            _cameraRig.SnapTo(playerPos3D);
            _worldRenderer.ForceSyncStreaming(playerPos3D);
            _urbanLayer.ForceSyncAround(playerPos3D);
        }
        _prevPlayerPos = _simulation.Player.Position;

        _worldRenderer.UpdateStreaming(playerPos3D);
        _urbanLayer.SyncAll(_simulation);
        _shelterView.SyncAll(_simulation, _buildMode, selectedBuildId, hoverGrid, delta);
        _entityPool.SyncViews(_simulation, alpha, aimPoint, !blockCombat, delta);
        _npcViewLayer.SyncAll(_simulation, alpha, delta);
        _feedbackLayer.SyncAll(_simulation, aimPoint, !blockCombat, delta);
        _cameraRig.UpdateFollow(playerPos3D, delta);
        _worldRenderer.UpdateRainFollow(playerPos3D);
        _hudRoot.Refresh(_simulation, _buildMode, selectedBuildId, delta);
        _smokeRunner?.OnFrameRendered(GetViewport(), GetTree(), _simulation);
    }

    private void HandleModeToggles()
    {
        if (_inputController.ConsumeToggleHelp())
        {
            _hudRoot.ToggleHelpTips();
            _audioManager.PlayUiClick();
        }
        if (_inputController.ConsumeEscapePressed())
        {
            if (_hudRoot.IsMapOpen) _hudRoot.SetMapOpen(false);
            else if (_hudRoot.IsWorkbenchOpen) _hudRoot.SetWorkbenchOpen(false);
            else if (_hudRoot.IsNpcPanelOpen) _hudRoot.SetNpcPanelOpen(false);
            else if (_buildMode) _buildMode = false;
            _audioManager.PlayUiClick();
        }
        if (_inputController.ConsumeToggleMap())
        {
            var next = !_hudRoot.IsMapOpen;
            if (next) { _buildMode = false; _hudRoot.SetWorkbenchOpen(false); _hudRoot.SetNpcPanelOpen(false); }
            _hudRoot.SetMapOpen(next);
            _audioManager.PlayUiClick();
        }
        if (_inputController.ConsumeToggleBuild())
        {
            _buildMode = !_buildMode;
            if (_buildMode) { _hudRoot.SetWorkbenchOpen(false); _hudRoot.SetNpcPanelOpen(false); _hudRoot.SetMapOpen(false); }
            _audioManager.PlayUiClick();
        }
        if (_inputController.ConsumeToggleWorkbench())
        {
            if (_hudRoot.IsWorkbenchOpen) _hudRoot.SetWorkbenchOpen(false);
            else if (_simulation.IsNearWorkbench()) { _buildMode = false; _hudRoot.SetNpcPanelOpen(false); _hudRoot.SetMapOpen(false); _hudRoot.SetWorkbenchOpen(true); }
            else _hudRoot.ShowToast("请先靠近庇护所工作台再按 U");
            _audioManager.PlayUiClick();
        }
        if (_inputController.ConsumeToggleNpcPanel())
        {
            var next = !_hudRoot.IsNpcPanelOpen;
            if (next) { _buildMode = false; _hudRoot.SetWorkbenchOpen(false); _hudRoot.SetMapOpen(false); }
            _hudRoot.SetNpcPanelOpen(next);
            _audioManager.PlayUiClick();
        }
        var slot = _inputController.ConsumeBuildSlot();
        if (_buildMode && slot.HasValue && slot.Value >= 0 && slot.Value < _buildables.Count)
        {
            _selectedBuildIndex = slot.Value;
            _inputController.ClearWeaponSwitch();
        }
    }

    private void HandleSaveGame()
    {
        using var file = Godot.FileAccess.Open(SaveFilePath, Godot.FileAccess.ModeFlags.Write);
        if (file is null) { _hudRoot.ShowToast("存档失败"); return; }
        file.StoreString(SaveSystem.Serialize(_simulation));
        _hudRoot.ShowToast($"已保存进度（第 {_simulation.Director.DayNumber} 天）");
        _audioManager.PlayUiClick();
    }

    private void HandleLoadGame()
    {
        if (!Godot.FileAccess.FileExists(SaveFilePath)) { _hudRoot.ShowToast("暂无存档记录"); return; }
        using var file = Godot.FileAccess.Open(SaveFilePath, Godot.FileAccess.ModeFlags.Read);
        if (file is null) return;
        SaveSystem.Restore(_simulation, file.GetAsText());
        _entityPool.ClearAllZombies();
        _npcViewLayer.ClearAll();
        _worldRenderer.UpdateDayNightAtmosphere(_simulation.Director.Phase, _simulation.Director.IsBloodMoon);
        _audioManager.PlayUiClick();
    }

    private void HandleShotFired(ShotFiredEvent shot)
    {
        _entityPool.SpawnShotEffect(shot);
        _feedbackLayer.SpawnShellCasing(shot);
        _audioManager.PlayShot(shot.WeaponId);
        if (shot.WeaponId != "sentry_turret") _cameraRig.AddShake(shot.WeaponId == "shotgun_870" ? 0.22f : 0.07f);
    }

    private void HandleZombieHit(ZombieHitEvent hit)
    {
        _feedbackLayer.SpawnDamageNumber(new Vector3(hit.HitPosition.X, 0f, hit.HitPosition.Z), hit.Damage, hit.IsCritical);
        if (hit.WeaponId != "fire") _audioManager.PlayHit();
        if (hit.IsCritical) _hitstopTimer = 0.022;
    }
}
