using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using STS2_WineFox.Character;

namespace STS2_WineFox.VFX
{
    public static class MagicWandVfxOrigin
    {
        private const string WandGemBoneName = "法杖宝石";

        public static bool TryResolveWandOrigin(NCreature? casterNode, out Vector2 origin)
        {
            if (casterNode != null &&
                GodotObject.IsInstanceValid(casterNode) &&
                casterNode.Visuals is MagicWineFoxCreatureVisuals visuals &&
                GodotObject.IsInstanceValid(visuals) &&
                visuals.HasSpineAnimation &&
                visuals.SpineBody is { } spineBody)
            {
                using var skeleton = spineBody.GetSkeleton();
                using var bone = skeleton?.FindBone(WandGemBoneName);
                if (bone != null && spineBody.GetGlobalBoneTransform(WandGemBoneName) is { } boneTransform)
                {
                    origin = boneTransform.Origin;
                    return true;
                }
            }

            origin = default;
            return false;
        }

        public static Vector2 Resolve(NCreature casterNode)
        {
            if (TryResolveWandOrigin(casterNode, out var wandOrigin))
                return wandOrigin;

            return casterNode.VfxSpawnPosition;
        }

        public static NHyperbeamVfx? CreateHyperbeam(Creature caster, Creature target)
        {
            var room = NCombatRoom.Instance;
            var casterNode = room?.GetCreatureNode(caster);
            var targetNode = room?.GetCreatureNode(target);

            if (casterNode != null && targetNode != null && TryResolveWandOrigin(casterNode, out var wandOrigin))
                return NHyperbeamVfx.Create(wandOrigin, targetNode.VfxSpawnPosition);

            return NHyperbeamVfx.Create(caster, target);
        }
    }
}
