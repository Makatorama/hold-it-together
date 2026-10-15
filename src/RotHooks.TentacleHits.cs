using Mono.Cecil.Cil;
using MonoMod.Cil;
using MoreSlugcats;
using UnityEngine;

namespace HoldItTogether;

internal static partial class RotHooks
{
    private static readonly Dictionary<Type, bool> _vanillaHitByType = [];

    private static void IL_SharedPhysics_TraceProjectileAgainstBodyChunks(ILContext il)
    {
        ILCursor c = new(il);
        int index = -1;

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchLdloc(out index),
            i => i.MatchLdfld<PhysicalObject.Appendage>("canBeHit")
        ))
        {
            c.Emit(OpCodes.Ldloc, il.Body.Variables[index]);
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((bool canBeHit, PhysicalObject.Appendage appendage, SharedPhysics.IProjectileTracer? tracer) => canBeHit && (appendage.ownerApps is not RotModule || HasVanillaHit(tracer)));
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_Creature_Violence(On.Creature.orig_Violence orig, Creature self, BodyChunk source, Vector2? directionAndMomentum, BodyChunk hitChunk, PhysicalObject.Appendage.Pos hitAppendage, Creature.DamageType type, float damage, float stunBonus)
    {
        if (self is not Player body || RotModule.Of(body) is not { } module)
        {
            orig(self, source, directionAndMomentum, hitChunk, hitAppendage, type, damage, stunBonus);

            return;
        }

        if (hitAppendage?.appendage.ownerApps == module)
        {
            if (self.RippleViolenceCheck(source))
            {
                module.Hit(hitAppendage, damage, stunBonus);

                if (directionAndMomentum is { } momentum && hitChunk == null)
                {
                    module.ApplyForceOnAppendage(hitAppendage, momentum);
                }
            }

            damage = 0f;
            stunBonus = 0f;
        }
        else if (!body.dead && module.IsTransformed && self.RippleViolenceCheck(source))
        {
            orig(self, source, directionAndMomentum, hitChunk, hitAppendage, type, damage, module.ScaledStunBonus(damage, stunBonus));

            module.Violence(type, damage);

            return;
        }

        orig(self, source, directionAndMomentum, hitChunk, hitAppendage, type, damage, stunBonus);
    }

    private static void IL_Weapon_Update(ILContext il)
    {
        ILCursor c = new(il);

        if (c.TryGotoNext(
            i => i.MatchIsinst<PhysicalObject.IHaveAppendages>()
        ))
        {
            c.Emit(OpCodes.Dup);
            ++c.Index;
            c.EmitDelegate((PhysicalObject owner, PhysicalObject.IHaveAppendages? apps) => apps ?? (owner is Player body ? RotModule.Of(body) : null));
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void IL_Spear_HitSomething(ILContext il)
    {
        ILCursor c = new(il);

        SkipPermanentDamage(c);

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchIsinst<DaddyLongLegs>()
        ))
        {
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((object? daddy, SharedPhysics.CollisionResult result) => daddy ?? (IsRotHit(result) ? result.obj : null));
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static void On_Spear_RecreateSticksFromAbstract(On.Spear.orig_RecreateSticksFromAbstract orig, Spear self)
    {
        orig(self);

        DropFromInactiveTentacle(self, self.stuckInAppendage);
    }

    private static void IL_LillyPuck_HitSomething(ILContext il) => SkipPermanentDamage(new ILCursor(il));

    private static void On_LillyPuck_RecreateSticksFromAbstract(On.MoreSlugcats.LillyPuck.orig_RecreateSticksFromAbstract orig, LillyPuck self)
    {
        orig(self);

        DropFromInactiveTentacle(self, self.stuckInAppendage);
    }

    private static void IL_SingularityBomb_HitSomething(ILContext il)
    {
        ILCursor c = new(il);

        if (c.TryGotoNext(MoveType.After,
            i => i.MatchIsinst<PhysicalObject.IHaveAppendages>()
        ))
        {
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((PhysicalObject.IHaveAppendages? owner, SharedPhysics.CollisionResult result) => owner ?? result.onAppendagePos.appendage.ownerApps);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static bool HasVanillaHit(SharedPhysics.IProjectileTracer? tracer)
    {
        if (tracer is not Weapon weapon)
        {
            return false;
        }

        Type type = weapon.GetType();

        if (!_vanillaHitByType.TryGetValue(type, out bool hasVanillaHit))
        {
            hasVanillaHit = type.GetMethod(nameof(Weapon.HitSomething), [typeof(SharedPhysics.CollisionResult), typeof(bool)]).DeclaringType.Assembly == typeof(Weapon).Assembly;
            _vanillaHitByType[type] = hasVanillaHit;
        }

        return hasVanillaHit;
    }

    private static void SkipPermanentDamage(ILCursor c)
    {
        if (c.TryGotoNext(
                i => i.MatchCallvirt<Creature>("Violence")
            )
            && c.TryGotoNext(MoveType.After,
                i => i.MatchIsinst<Player>()
            ))
        {
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((Player? player, SharedPhysics.CollisionResult result) => IsRotHit(result) ? null : player);
        }
        else
        {
            Plugin.LogNotPatched(c);
        }
    }

    private static bool IsRotHit(SharedPhysics.CollisionResult result) => result.onAppendagePos?.appendage.ownerApps is RotModule;

    private static void DropFromInactiveTentacle(Weapon weapon, PhysicalObject.Appendage.Pos? stuckInAppendage)
    {
        if (stuckInAppendage?.appendage is { ownerApps: RotModule module } appendage && !module.IsActiveTentacle(appendage.appIndex))
        {
            weapon.ChangeMode(Weapon.Mode.Free);
        }
    }
}
