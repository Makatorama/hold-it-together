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
        IL.Player.Update += IL_Player_Update;
        IL.Player.SleepUpdate += IL_Player_SleepUpdate;
        On.Player.checkInput += On_Player_checkInput;
        On.Player.UpdateBodyMode += On_Player_UpdateBodyMode;
        On.Player.SpitOutOfShortCut += On_Player_SpitOutOfShortCut;
        On.Player.SuperHardSetPosition += On_Player_SuperHardSetPosition;
        On.Player.AllowGrabbingBatflys += On_Player_AllowGrabbingBatflys;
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
        On.Spear.RecreateSticksFromAbstract += On_Spear_RecreateSticksFromAbstract;
        IL.MoreSlugcats.LillyPuck.HitSomething += IL_LillyPuck_HitSomething;
        On.MoreSlugcats.LillyPuck.RecreateSticksFromAbstract += On_LillyPuck_RecreateSticksFromAbstract;
        IL.MoreSlugcats.SingularityBomb.HitSomething += IL_SingularityBomb_HitSomething;

        On.Player.Die += On_Player_Die;
        On.RainWorldGame.GameOver += On_RainWorldGame_GameOver;
        On.RainWorldGame.Update += On_RainWorldGame_Update;
        On.CreatureTemplate.CreatureRelationship_CreatureTemplate += On_CreatureTemplate_CreatureRelationship;
        On.RelationshipTracker.SortCreatureIntoModule += On_RelationshipTracker_SortCreatureIntoModule;
        On.RelationshipTracker.DynamicRelationship.Update += On_DynamicRelationship_Update;
        On.LocustSystem.SwarmScore_CreatureTemplate_bool += On_LocustSystem_SwarmScore;
        On.LocustSystem.CanKill += On_LocustSystem_CanKill;
    }

    public static void Undo()
    {
        On.Creature.HeardNoise -= On_Creature_HeardNoise;
        On.Player.ctor -= On_Player_ctor;
        On.Player.Update -= On_Player_Update;
        IL.Player.Update -= IL_Player_Update;
        IL.Player.SleepUpdate -= IL_Player_SleepUpdate;
        On.Player.checkInput -= On_Player_checkInput;
        On.Player.UpdateBodyMode -= On_Player_UpdateBodyMode;
        On.Player.SpitOutOfShortCut -= On_Player_SpitOutOfShortCut;
        On.Player.SuperHardSetPosition -= On_Player_SuperHardSetPosition;
        On.Player.AllowGrabbingBatflys -= On_Player_AllowGrabbingBatflys;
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
        On.Spear.RecreateSticksFromAbstract -= On_Spear_RecreateSticksFromAbstract;
        IL.MoreSlugcats.LillyPuck.HitSomething -= IL_LillyPuck_HitSomething;
        On.MoreSlugcats.LillyPuck.RecreateSticksFromAbstract -= On_LillyPuck_RecreateSticksFromAbstract;
        IL.MoreSlugcats.SingularityBomb.HitSomething -= IL_SingularityBomb_HitSomething;

        On.Player.Die -= On_Player_Die;
        On.RainWorldGame.GameOver -= On_RainWorldGame_GameOver;
        On.RainWorldGame.Update -= On_RainWorldGame_Update;
        On.CreatureTemplate.CreatureRelationship_CreatureTemplate -= On_CreatureTemplate_CreatureRelationship;
        On.RelationshipTracker.SortCreatureIntoModule -= On_RelationshipTracker_SortCreatureIntoModule;
        On.RelationshipTracker.DynamicRelationship.Update -= On_DynamicRelationship_Update;
        On.LocustSystem.SwarmScore_CreatureTemplate_bool -= On_LocustSystem_SwarmScore;
        On.LocustSystem.CanKill -= On_LocustSystem_CanKill;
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
        RotModule? module = RotModule.Of(self);

        if (module != null)
        {
            BodyStats.Apply(self, module.Stage);
            module.KeepOffClimbables();
        }

        orig(self, eu);

        module?.Update(eu);
    }

    private static void IL_Player_Update(ILContext il) => ChangeInput(il, (module, input) => module.DangerGraspInput(input));

    private static void IL_Player_SleepUpdate(ILContext il) => ChangeInput(il, (module, input) => module.WakeInput(input));

    private static void On_Player_checkInput(On.Player.orig_checkInput orig, Player self)
    {
        RotModule? module = RotModule.Of(self);

        module?.UpdateStandStillOnMap();

        orig(self);

        module?.ReadInput();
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

    private static bool On_Player_AllowGrabbingBatflys(On.Player.orig_AllowGrabbingBatflys orig, Player self) => orig(self) && RotModule.Of(self) is not { CanGrabBatflies: false };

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

    private static void ChangeInput(ILContext il, Func<RotModule, Player.InputPackage, Player.InputPackage> change)
    {
        ILCursor c = new(il);

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchCall(typeof(RWInput), "PlayerInput")
        ))
        {
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player.InputPackage input, Player self) => RotModule.Of(self) is { } module ? change(module, input) : input);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }
}
