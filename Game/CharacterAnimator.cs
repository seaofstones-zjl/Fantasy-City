using Godot;

namespace RainyNightDefense.Game;

public sealed class CharacterAnimator
{
    private readonly AnimationPlayer? _player;
    private readonly HashSet<string> _availableClips;
    private string _currentClip = string.Empty;
    private float _speedScale = 1.0f;
    private float _throttleAccum;
    private int _currentLodTier;

    public bool HasAnimations => _player is not null && _availableClips.Count > 0;
    public Skeleton3D? Skeleton { get; }

    public CharacterAnimator(Node root, float speedScale = 1.0f)
    {
        _speedScale = speedScale;
        _player = FindNode<AnimationPlayer>(root);
        Skeleton = FindNode<Skeleton3D>(root);
        _availableClips = [];

        if (_player is not null)
        {
            foreach (var name in _player.GetAnimationList())
            {
                _availableClips.Add(name);
                if (ShouldLoopClip(name) && _player.GetAnimation(name) is { } anim)
                {
                    anim.LoopMode = Animation.LoopModeEnum.Linear;
                }
            }
            _player.SpeedScale = _speedScale;
        }
    }

    public void PlayBest(string preferred, params string[] fallbacks)
    {
        if (_player is null || _availableClips.Count == 0) return;

        var chosen = ResolveClip(preferred);
        if (chosen is null)
        {
            foreach (var fb in fallbacks)
            {
                chosen = ResolveClip(fb);
                if (chosen is not null) break;
            }
        }

        if (chosen is null || string.Equals(chosen, _currentClip, StringComparison.Ordinal)) return;
        _currentClip = chosen;
        _player.Play(chosen, 0.14);
    }

    public void SetSpeedScale(float speedScale)
    {
        _speedScale = speedScale;
        if (_player is not null) _player.SpeedScale = speedScale;
    }

    public void SetLodMode(int tier, float dt)
    {
        if (_player is null || _availableClips.Count == 0) return;
        if (tier == 0)
        {
            if (_currentLodTier != 0) _player.Active = true;
            _throttleAccum = 0f;
        }
        else if (tier == 1)
        {
            if (_currentLodTier == 0) _player.Active = false;
            _throttleAccum += dt;
            if (_throttleAccum >= 0.08f)
            {
                _player.Advance(_throttleAccum * _speedScale);
                _throttleAccum = 0f;
            }
        }
        else
        {
            if (_currentLodTier != 2) _player.Active = false;
            _throttleAccum = 0f;
        }
        _currentLodTier = tier;
    }

    public BoneAttachment3D? CreateRightHandAttachment()
    {
        if (Skeleton is null) return null;
        var boneName = FindRightHandBone(Skeleton);
        if (boneName is null) return null;

        var attachment = new BoneAttachment3D
        {
            Name = "RightHandWeaponAttachment",
            BoneName = boneName
        };
        Skeleton.AddChild(attachment);
        return attachment;
    }

    private string? ResolveClip(string target)
    {
        if (_availableClips.Contains(target)) return target;
        foreach (var clip in _availableClips)
        {
            if (clip.EndsWith("/" + target, StringComparison.OrdinalIgnoreCase)
                || string.Equals(clip, target, StringComparison.OrdinalIgnoreCase))
            {
                return clip;
            }
        }
        return null;
    }

    private static string? FindRightHandBone(Skeleton3D skel)
    {
        var count = skel.GetBoneCount();
        string[] candidates = ["Wrist.R", "Hand.R", "RightHand", "LowerArm.R", "hand_r"];
        foreach (var c in candidates)
        {
            for (var i = 0; i < count; i++)
            {
                var name = skel.GetBoneName(i);
                if (name.Contains(c, StringComparison.OrdinalIgnoreCase)) return name;
            }
        }
        return null;
    }

    public static Node3D? FindChildByName(Node root, string name)
    {
        if (root is Node3D n3d && string.Equals(n3d.Name, name, StringComparison.OrdinalIgnoreCase)) return n3d;
        foreach (var child in root.GetChildren())
        {
            var found = FindChildByName(child, name);
            if (found is not null) return found;
        }
        return null;
    }

    public static void HideAllBuiltInWeapons(Node root)
    {
        string[] weaponNames = ["Knife", "WoodenBat_Saw", "WoodenBat_Barbed", "Rifle", "Shotgun", "Axe", "Spear", "Guitar", "Shovel", "Crowbar"];
        HideMatchingNodes(root, weaponNames);
    }

    private static bool ShouldLoopClip(string name)
    {
        string[] oneShot = ["Death", "HitReact", "Jump_Land", "Punch", "Slash", "Stab", "Wave", "Yes", "No"];
        if (oneShot.Any(o => name.Contains(o, StringComparison.OrdinalIgnoreCase))) return false;
        string[] looping = ["Idle", "Walk", "Run", "Duck", "Eat"];
        return looping.Any(l => name.Contains(l, StringComparison.OrdinalIgnoreCase));
    }

    private static void HideMatchingNodes(Node node, string[] names)
    {
        if (node is Node3D n3d && names.Any(w => string.Equals(n3d.Name, w, StringComparison.OrdinalIgnoreCase)))
        {
            n3d.Visible = false;
            return;
        }
        foreach (var child in node.GetChildren())
        {
            HideMatchingNodes(child, names);
        }
    }

    private static T? FindNode<T>(Node root) where T : Node
    {
        if (root is T match) return match;
        foreach (var child in root.GetChildren())
        {
            var found = FindNode<T>(child);
            if (found is not null) return found;
        }
        return null;
    }
}
