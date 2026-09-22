using Mono.Cecil.Cil;
using MonoMod.Cil;
using Noise;
using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal static partial class RotHooks
{
    public static void Apply()
    {
        On.Creature.HeardNoise += On_Creature_HeardNoise;
        On.Player.ctor += On_Player_ctor;
        On.Player.Update += On_Player_Update;
        On.Player.ThrowToGetFree += On_Player_ThrowToGetFree;
        On.Player.MovementUpdate += On_Player_MovementUpdate;
        On.Player.UpdateBodyMode += On_Player_UpdateBodyMode;
        On.Player.SpitOutOfShortCut += On_Player_SpitOutOfShortCut;
        On.Player.SuperHardSetPosition += On_Player_SuperHardSetPosition;
        IL.DaddyTentacle.Update += IL_DaddyTentacle_Update;
        On.PlayerGraphics.ctor += On_PlayerGraphics_ctor;
        On.PlayerGraphics.InitiateSprites += On_PlayerGraphics_InitiateSprites;
        On.PlayerGraphics.AddToContainer += On_PlayerGraphics_AddToContainer;
        On.PlayerGraphics.Update += On_PlayerGraphics_Update;
        On.PlayerGraphics.Reset += On_PlayerGraphics_Reset;
        On.PlayerGraphics.DrawSprites += On_PlayerGraphics_DrawSprites;

        IL.Room.Update += AddTentacleGrasps;
        IL.PhysicalObject.Update += AddTentacleGrasps;
        IL.SaveState.BringUpToDate += AddTentacleGrasps;
        IL.OracleBehavior.FindPlayer += AddTentacleGrasps;
        IL.SSOracleBehavior.SeePlayer += AddTentacleGrasps;
        IL.SSOracleBehavior.Update += AddTentacleGrasps;
        IL.SLOracleBehaviorHasMark.Update += AddTentacleGrasps;
        IL.SLOracleBehaviorNoMark.Update += AddTentacleGrasps;
        IL.LizardAI.IUseARelationshipTracker_UpdateDynamicRelationship += AddTentacleGrasps;
        IL.ScavengerAI.IUseARelationshipTracker_UpdateDynamicRelationship += AddTentacleGrasps;
        IL.ScavengerOutpost.PlayerTracker.Update += AddTentacleGrasps;
        IL.Watcher.BigMothAI.IUseARelationshipTracker_UpdateDynamicRelationship += AddTentacleGrasps;
        On.Creature.Grasp.Release += On_Grasp_Release;
        On.Player.ReleaseGrasp += On_Player_ReleaseGrasp;
        On.Player.Destroy += On_Player_Destroy;
        On.ScavengerOutpost.PlayerTracker.Update += On_PlayerTracker_Update;
        IL.VultureMask.Update += IL_VultureMask_Update;
        On.Centipede.Update += On_Centipede_Update;

        IL.SharedPhysics.TraceProjectileAgainstBodyChunks += IL_SharedPhysics_TraceProjectileAgainstBodyChunks;
        On.Creature.Violence += On_Creature_Violence;
        IL.Weapon.Update += IL_Weapon_Update;
        IL.Spear.HitSomething += IL_Spear_HitSomething;
        IL.MoreSlugcats.LillyPuck.HitSomething += IL_LillyPuck_HitSomething;
        IL.MoreSlugcats.SingularityBomb.HitSomething += IL_SingularityBomb_HitSomething;
    }

    public static void Undo()
    {
        On.Creature.HeardNoise -= On_Creature_HeardNoise;
        On.Player.ctor -= On_Player_ctor;
        On.Player.Update -= On_Player_Update;
        On.Player.ThrowToGetFree -= On_Player_ThrowToGetFree;
        On.Player.MovementUpdate -= On_Player_MovementUpdate;
        On.Player.UpdateBodyMode -= On_Player_UpdateBodyMode;
        On.Player.SpitOutOfShortCut -= On_Player_SpitOutOfShortCut;
        On.Player.SuperHardSetPosition -= On_Player_SuperHardSetPosition;
        IL.DaddyTentacle.Update -= IL_DaddyTentacle_Update;
        On.PlayerGraphics.ctor -= On_PlayerGraphics_ctor;
        On.PlayerGraphics.InitiateSprites -= On_PlayerGraphics_InitiateSprites;
        On.PlayerGraphics.AddToContainer -= On_PlayerGraphics_AddToContainer;
        On.PlayerGraphics.Update -= On_PlayerGraphics_Update;
        On.PlayerGraphics.Reset -= On_PlayerGraphics_Reset;
        On.PlayerGraphics.DrawSprites -= On_PlayerGraphics_DrawSprites;

        IL.Room.Update -= AddTentacleGrasps;
        IL.PhysicalObject.Update -= AddTentacleGrasps;
        IL.SaveState.BringUpToDate -= AddTentacleGrasps;
        IL.OracleBehavior.FindPlayer -= AddTentacleGrasps;
        IL.SSOracleBehavior.SeePlayer -= AddTentacleGrasps;
        IL.SSOracleBehavior.Update -= AddTentacleGrasps;
        IL.SLOracleBehaviorHasMark.Update -= AddTentacleGrasps;
        IL.SLOracleBehaviorNoMark.Update -= AddTentacleGrasps;
        IL.LizardAI.IUseARelationshipTracker_UpdateDynamicRelationship -= AddTentacleGrasps;
        IL.ScavengerAI.IUseARelationshipTracker_UpdateDynamicRelationship -= AddTentacleGrasps;
        IL.ScavengerOutpost.PlayerTracker.Update -= AddTentacleGrasps;
        IL.Watcher.BigMothAI.IUseARelationshipTracker_UpdateDynamicRelationship -= AddTentacleGrasps;
        On.Creature.Grasp.Release -= On_Grasp_Release;
        On.Player.ReleaseGrasp -= On_Player_ReleaseGrasp;
        On.Player.Destroy -= On_Player_Destroy;
        On.ScavengerOutpost.PlayerTracker.Update -= On_PlayerTracker_Update;
        IL.VultureMask.Update -= IL_VultureMask_Update;
        On.Centipede.Update -= On_Centipede_Update;

        IL.SharedPhysics.TraceProjectileAgainstBodyChunks -= IL_SharedPhysics_TraceProjectileAgainstBodyChunks;
        On.Creature.Violence -= On_Creature_Violence;
        IL.Weapon.Update -= IL_Weapon_Update;
        IL.Spear.HitSomething -= IL_Spear_HitSomething;
        IL.MoreSlugcats.LillyPuck.HitSomething -= IL_LillyPuck_HitSomething;
        IL.MoreSlugcats.SingularityBomb.HitSomething -= IL_SingularityBomb_HitSomething;
    }

    private static void On_Creature_HeardNoise(On.Creature.orig_HeardNoise orig, Creature self, InGameNoise noise)
    {
        orig(self, noise);

        if (self is Player player)
        {
            RotModule.Of(player)?.Hear(noise);
        }
    }

    private static void On_Player_ctor(On.Player.orig_ctor orig, Player self, AbstractCreature abstractCreature, World world)
    {
        orig(self, abstractCreature, world);

        RotModule.Attach(self);
    }

    private static void On_Player_Update(On.Player.orig_Update orig, Player self, bool eu)
    {
        orig(self, eu);

        RotModule.Of(self)?.Update(eu);
    }

    private static void On_Player_ThrowToGetFree(On.Player.orig_ThrowToGetFree orig, Player self, bool eu)
    {
        if (!self.grasps.Any(grasp => grasp?.grabbed is Weapon) && RotModule.Of(self) is { HasHeldWeapon: true } module)
        {
            module.StabGrabber(eu);
        }
        else
        {
            orig(self, eu);
        }
    }

    private static void On_Player_MovementUpdate(On.Player.orig_MovementUpdate orig, Player self, bool eu)
    {
        RotModule.Of(self)?.Steer(self.input[0]);

        orig(self, eu);
    }

    private static void On_Player_UpdateBodyMode(On.Player.orig_UpdateBodyMode orig, Player self)
    {
        if (RotModule.Of(self) is { IsTentacleWalking: true } && self.animation == Player.AnimationIndex.None)
        {
            self.standing = false;
        }

        orig(self);
    }

    private static void On_Player_SpitOutOfShortCut(On.Player.orig_SpitOutOfShortCut orig, Player self, IntVector2 pos, Room newRoom, bool spitOutAllSticks)
    {
        orig(self, pos, newRoom, spitOutAllSticks);

        RotModule.Of(self)?.ResetTentacles();
    }

    private static void On_Player_SuperHardSetPosition(On.Player.orig_SuperHardSetPosition orig, Player self, Vector2 pos)
    {
        orig(self, pos);

        RotModule.Of(self)?.ResetTentacles();
    }

    private static void IL_DaddyTentacle_Update(ILContext il)
    {
        ILCursor c = new(il);
        ILLabel label = c.DefineLabel();

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchCall<Tentacle>("Update")
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((DaddyTentacle tentacle) => tentacle.rotOwner is RotModule module && module.IsManualTentacle(tentacle.tentacleNumber));
            c.Emit(OpCodes.Brfalse, label);
            c.Emit(OpCodes.Ret);
            c.MarkLabel(label);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }

        int patched = 0;

        while (c.TryGotoNext(MoveType.After,
            i => i.MatchIsinst<DaddyLongLegs.IHaveTentacleHealthState>()
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((DaddyLongLegs.IHaveTentacleHealthState? state, DaddyTentacle tentacle) => state ?? tentacle.rotOwner as RotModule);

            ++patched;
        }

        if (patched == 0)
        {
            Plugin.LogNotPatched(c);
        }

        patched = 0;

        while (c.TryGotoNext(MoveType.After,
            i => i.MatchCall<DaddyTentacle>("get_daddy"),
            i => i.MatchCallvirt<Creature>("get_Consious")
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((bool isConscious, DaddyTentacle tentacle) => isConscious || (tentacle.rotOwner is RotModule && !tentacle.daddy.dead));

            ++patched;
        }

        if (patched == 0)
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_PlayerGraphics_ctor(On.PlayerGraphics.orig_ctor orig, PlayerGraphics self, PhysicalObject ow)
    {
        orig(self, ow);

        if (RotModule.Of(self.player) is { } module)
        {
            RotGraphics.Attach(self, module);
        }
    }

    private static void On_PlayerGraphics_InitiateSprites(On.PlayerGraphics.orig_InitiateSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        orig(self, sLeaser, rCam);

        RotGraphics.Of(self)?.InitiateSprites(sLeaser, rCam);
    }

    private static void On_PlayerGraphics_AddToContainer(On.PlayerGraphics.orig_AddToContainer orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
    {
        orig(self, sLeaser, rCam, newContatiner);

        RotGraphics.Of(self, sLeaser)?.AddToContainer(sLeaser);
    }

    private static void On_PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
    {
        orig(self);

        RotGraphics.Of(self)?.Update();
    }

    private static void On_PlayerGraphics_Reset(On.PlayerGraphics.orig_Reset orig, PlayerGraphics self)
    {
        orig(self);

        RotGraphics.Of(self)?.Reset();
    }

    private static void On_PlayerGraphics_DrawSprites(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        orig(self, sLeaser, rCam, timeStacker, camPos);

        RotGraphics.Of(self, sLeaser)?.DrawSprites(sLeaser, rCam, timeStacker, camPos);
    }

}
