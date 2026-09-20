using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace HoldItTogether;

internal static partial class RotHooks
{
    private static void AddTentacleGrasps(ILContext il)
    {
        ILCursor c = new(il);
        int patched = 0;

        while (c.TryGotoNext(
            i => i.MatchCallOrCallvirt<Creature>("get_grasps")
        ))
        {
            c.Emit(OpCodes.Dup);
            ++c.Index;
            c.EmitDelegate(WithTentacleGrasps);

            ++patched;
        }

        if (patched == 0)
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_Grasp_Release(On.Creature.Grasp.orig_Release orig, Creature.Grasp self)
    {
        if (RotModule.IsTentacleGrasp(self))
        {
            RotModule.ReleaseTentacleGrasp(self);
        }
        else
        {
            orig(self);
        }
    }

    private static void On_Player_ReleaseGrasp(On.Player.orig_ReleaseGrasp orig, Player self, int grasp)
    {
        if (grasp < self.grasps.Length)
        {
            orig(self, grasp);
        }
        else if (RotModule.Of(self)?.TentacleGrasps[grasp - self.grasps.Length] is { } tentacleGrasp)
        {
            RotModule.ReleaseTentacleGrasp(tentacleGrasp);
        }
    }

    private static void On_Player_Destroy(On.Player.orig_Destroy orig, Player self)
    {
        RotModule.Of(self)?.ReleaseAll();

        orig(self);
    }

    private static void On_PlayerTracker_Update(On.ScavengerOutpost.PlayerTracker.orig_Update orig, ScavengerOutpost.PlayerTracker self)
    {
        orig(self);

        if (self.inRoom && !self.lastInRoom && self.player.realizedCreature is Player body && RotModule.Of(body) is { } module)
        {
            foreach (var grasp in module.TentacleGrasps)
            {
                if (grasp != null)
                {
                    self.outpost.AddPlayerEnterWithItem(grasp.grabbed.abstractPhysicalObject);
                }
            }
        }
    }

    private static void IL_VultureMask_Update(ILContext il)
    {
        ILCursor c = new(il);

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchIsinst<Player>()
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player? player, VultureMask mask) => RotModule.IsTentacleGrasp(mask.grabbedBy[0]) ? null : player);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_Centipede_Update(On.Centipede.orig_Update orig, Centipede self, bool eu)
    {
        if (self.Small && self.grabbedBy.Any(grasp => grasp != null && RotModule.IsTentacleGrasp(grasp)))
        {
            self.shockCharge = 0f;
        }

        orig(self, eu);
    }

    private static Creature.Grasp?[] WithTentacleGrasps(Creature creature, Creature.Grasp?[] grasps)
    {
        if (creature is Player body && RotModule.Of(body) is { IsHolding: true } module)
        {
            return [.. grasps, .. module.TentacleGrasps];
        }

        return grasps;
    }
}
