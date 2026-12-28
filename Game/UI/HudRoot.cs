using Godot;
using RainyNightDefense.Core;
using RainyNightDefense.Core.Combat;
using RainyNightDefense.Core.Npc;
using RainyNightDefense.Core.World;

namespace RainyNightDefense.Game.UI;

public partial class HudRoot : CanvasLayer
{
    private CombatHudPanel _combatHud = null!;
    private MinimapPanel _minimap = null!;
    private FullCityMapPanel _fullMap = null!;
    private BuildBarPanel _buildBar = null!;
    private WorkbenchPanel _workbench = null!;
    private NpcRosterPanel _npcPanel = null!;

    public bool IsWorkbenchOpen => _workbench.IsOpen;
    public bool IsNpcPanelOpen => _npcPanel.IsOpen;
    public bool IsMapOpen => _fullMap.IsOpen;
    public event Action<WeaponUpgradeStat>? OnUpgradeRequested;
    public event Action<WeaponPerk>? OnPerkRequested;
    public event Action? OnSaveRequested;
    public event Action? OnLoadRequested;
    public event Action<int, NpcJob>? OnNpcJobChanged;
    public event Action<int>? OnNpcCureRequested;

    public override void _Ready()
    {
        Layer = 10;
        _combatHud = new CombatHudPanel { Name = "CombatHudPanel" };
        _minimap = new MinimapPanel { Name = "MinimapPanel" };
        _fullMap = new FullCityMapPanel { Name = "FullCityMapPanel" };
        _buildBar = new BuildBarPanel { Name = "BuildBarPanel" };
        _workbench = new WorkbenchPanel { Name = "WorkbenchPanel" };
        _npcPanel = new NpcRosterPanel { Name = "NpcRosterPanel" };
        AddChild(_combatHud);
        AddChild(_minimap);
        AddChild(_buildBar);
        AddChild(_workbench);
        AddChild(_npcPanel);
        AddChild(_fullMap);

        SyncViewportSizes();
        GetViewport().SizeChanged += SyncViewportSizes;

        _workbench.OnUpgradeRequested += stat => OnUpgradeRequested?.Invoke(stat);
        _workbench.OnPerkRequested += perk => OnPerkRequested?.Invoke(perk);
        _workbench.OnSaveRequested += () => OnSaveRequested?.Invoke();
        _workbench.OnLoadRequested += () => OnLoadRequested?.Invoke();
        _workbench.OnCloseRequested += () => _workbench.SetOpen(false);
        _npcPanel.OnJobChanged += (id, job) => OnNpcJobChanged?.Invoke(id, job);
        _npcPanel.OnCureRequested += id => OnNpcCureRequested?.Invoke(id);
        _npcPanel.OnCloseRequested += () => _npcPanel.SetOpen(false);
    }

    public override void _ExitTree()
    {
        if (GetViewport() is not null) GetViewport().SizeChanged -= SyncViewportSizes;
    }

    public void InitializeBuildables(IReadOnlyList<BuildingConfig> buildables) => _buildBar.Initialize(buildables);
    public void InitializeMinimap(WorldGrid world)
    {
        _minimap.Initialize(world);
        _fullMap.Initialize(world, _minimap.FullMapTexture);
    }
    public void SetWorkbenchOpen(bool open) => _workbench.SetOpen(open);
    public void SetNpcPanelOpen(bool open) => _npcPanel.SetOpen(open);
    public void SetMapOpen(bool open) => _fullMap.SetOpen(open);
    public void ToggleHelpTips() => _combatHud.ToggleHelpTips();
    public void ShowToast(string message) => _combatHud.ShowToast(message);

    public void Refresh(GameSimulation sim, bool buildMode, string selectedBuildingId, double delta)
    {
        _combatHud.Refresh(sim, buildMode, _workbench.IsOpen || _npcPanel.IsOpen || _fullMap.IsOpen, delta);
        _minimap.Refresh(sim, delta);
        _fullMap.Refresh(sim, delta);
        _buildBar.Refresh(sim, buildMode, selectedBuildingId);
        _workbench.Refresh(sim);
        _npcPanel.Refresh(sim);
    }

    private void SyncViewportSizes()
    {
        var vpSize = GetViewport().GetVisibleRect().Size;
        foreach (var panel in new Control[] { _combatHud, _minimap, _fullMap, _buildBar, _workbench, _npcPanel })
        {
            panel.Position = Vector2.Zero;
            panel.Size = vpSize;
        }
    }
}
