using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal partial class RotModule
{
    private const float TentacleStrength = 1.5f;

    private readonly TentacleControl[] _tentacleControls = [.. Enumerable.Range(0, MaxTentacles).Select(_ => new TentacleControl())];

    private readonly Creature.Grasp?[] _tentacleGrasps = new Creature.Grasp?[MaxTentacles];

    private readonly List<HeldStick> _throwOrder = [];

    private Vector2 _aim = Vector2.right;

    private int _reorderCounter;

    public bool IsHolding => _throwOrder.Count > 0;

    public Creature.Grasp?[] TentacleGrasps => _tentacleGrasps;

    public static bool IsTentacleGrasp(Creature.Grasp grasp) => grasp.graspUsed >= grasp.grabber.grasps.Length;

    public static void ReleaseTentacleGrasp(Creature.Grasp grasp)
    {
        int index = grasp.graspUsed - grasp.grabber.grasps.Length;

        if (grasp.grabber is Player body && Of(body) is { } module && module._tentacleGrasps[index] == grasp)
        {
            module.Release(index);
        }
    }

    public void ReleaseAll()
    {
        for (int i = 0; i < _tentacleControls.Length; ++i)
        {
            Release(i);
        }
    }

    public bool IsManualTentacle(int number) => _tentacleControls[number].IsManual;

    private void Control()
    {
        if (_body.warpPointCooldown > 0 || _body.dead)
        {
            ReleaseAll();

            return;
        }

        PruneHeld();
        _aim = new Vector2(_body.flipDirection, 0f);

        if (_reorderCounter > 0)
        {
            --_reorderCounter;
        }

        Player.InputPackage[] input = _body.input;

        if (input[0].pckp && !input[1].pckp)
        {
            if (_reorderCounter > 0 && _throwOrder.Count > 1)
            {
                ReorderHeld();
            }
            else if (_throwOrder.Count > 0 && _body.input.Take(5).All(input => input.y < 0))
            {
                PutDown(_throwOrder[0]);
            }
            else
            {
                _reorderCounter = 15;
                StartReach();
            }
        }
    }

    private void StartReach()
    {
        if (NearestGrabTarget(out int tentacleIndex) is { } target)
        {
            _tentacles[tentacleIndex].neededForLocomotion = false;
            _tentacleControls[tentacleIndex].Reach = target;
        }
    }

    private PhysicalObject? NearestGrabTarget(out int tentacleIndex)
    {
        PhysicalObject? target = null;
        float best = float.MaxValue;

        tentacleIndex = -1;

        foreach (var layer in _body.room.physicalObjects)
        {
            foreach (var physicalObject in layer)
            {
                if (!CanGrab(physicalObject))
                {
                    continue;
                }

                BodyChunk chunk = NearestChunk(physicalObject, _body.mainBodyChunk.pos);
                float distance = Vector2.Distance(chunk.pos, _body.mainBodyChunk.pos) - chunk.rad;

                if (distance >= best)
                {
                    continue;
                }

                int index = NearestFreeTentacle(chunk.pos);

                if (index >= 0)
                {
                    target = physicalObject;
                    tentacleIndex = index;
                    best = distance;
                }
            }
        }

        return target;
    }

    private bool CanGrab(PhysicalObject physicalObject)
    {
        return physicalObject != _body
            && !physicalObject.slatedForDeletetion
            && IsOnBodyLayer(physicalObject)
            && physicalObject is not PlayerCarryableItem { forbiddenToPlayer: > 0 }
            && _body.Grabability(physicalObject) != Player.ObjectGrabability.CantGrab
            && !IsProtected(physicalObject)
            && !(physicalObject is Spear spear && spear.mode == Weapon.Mode.OnBack)
            && physicalObject != _body.onBack
            && physicalObject is not Player { onBack: not null }
            && !(physicalObject is Weapon weapon && weapon.mode == Weapon.Mode.Thrown)
            && (physicalObject is not Creature creature || (!creature.inShortcut && creature.CanBeGrabbed(_body)))
            && !IsHeldOrReached(physicalObject);
    }

    private bool IsHeldOrReached(PhysicalObject physicalObject) => _tentacleControls.Any(control => control.Stick?.Held == physicalObject || control.Reach == physicalObject);

    private static bool IsProtected(PhysicalObject physicalObject) => ModManager.CoopAvailable && !Custom.rainWorld.options.friendlySteal && physicalObject.grabbedBy.Any(grasp => grasp?.grabber is Player);

    private bool IsOnBodyLayer(PhysicalObject physicalObject) => physicalObject.abstractPhysicalObject.IsSameRippleLayer(_body.abstractCreature.rippleLayer) || _body.abstractCreature.rippleBothSides;

    private static BodyChunk NearestChunk(PhysicalObject physicalObject, Vector2 position)
    {
        BodyChunk chunk = physicalObject.firstChunk;
        float best = Vector2.Distance(chunk.pos, position);

        for (int i = 1; i < physicalObject.bodyChunks.Length; ++i)
        {
            float distance = Vector2.Distance(physicalObject.bodyChunks[i].pos, position);

            if (distance < best)
            {
                chunk = physicalObject.bodyChunks[i];
                best = distance;
            }
        }

        return chunk;
    }

    private int NearestFreeTentacle(Vector2 position)
    {
        int best = -1;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < MaxTentacles; ++i)
        {
            DaddyTentacle tentacle = _tentacles[i];

            if (_tentacleControls[i].IsManual)
            {
                continue;
            }

            float distance = Vector2.Distance(tentacle.Tip.pos, position);

            if (distance < bestDistance && Vector2.Distance(tentacle.FloatBase, position) < tentacle.idealLength + 40f)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }

    private void UpdateManualTentacle(int index)
    {
        DaddyTentacle tentacle = _tentacles[index];
        TentacleControl control = _tentacleControls[index];

        tentacle.Update();

        Vector2 goal = GoalOf(index);

        tentacle.MoveGrabDest(goal, ref tentacle.scratchPath);

        for (int i = 0; i < tentacle.tChunks.Length; ++i)
        {
            Tentacle.TentacleChunk chunk = tentacle.tChunks[i];

            chunk.vel *= 0.9f;

            if (tentacle.backtrackFrom == -1 || tentacle.backtrackFrom > i)
            {
                chunk.vel += Vector2.ClampMagnitude(PullPoint(tentacle, chunk) - chunk.pos, 20f) / 20f * 1.2f;
            }
        }

        if (control.Stick != null)
        {
            UpdateHold(tentacle, control.Stick, goal);
        }
        else if (control.Reach != null)
        {
            UpdateReach(index, control.Reach, goal);
        }
    }

    private Vector2 GoalOf(int index)
    {
        TentacleControl control = _tentacleControls[index];

        if (control.Stick != null)
        {
            return HoldPoint(control.Stick);
        }

        if (control.Reach != null)
        {
            return NearestChunk(control.Reach, _tentacles[index].Tip.pos).pos;
        }

        return _tentacles[index].Tip.pos;
    }

    private void UpdateReach(int index, PhysicalObject target, Vector2 goal)
    {
        DaddyTentacle tentacle = _tentacles[index];

        if (target.slatedForDeletetion || target.room != _body.room || Vector2.Distance(goal, tentacle.FloatBase) > tentacle.idealLength * 1.5f || IsProtected(target))
        {
            CancelReach(index);
        }
        else if (Vector2.Distance(tentacle.Tip.pos, goal) < tentacle.Tip.rad + NearestChunk(target, tentacle.Tip.pos).rad)
        {
            TakeHold(index, target);
        }
    }

    private Vector2 HoldPoint(HeldStick stick)
    {
        Vector2 start = _body.mainBodyChunk.pos;
        Vector2 direction = Custom.DegToVec(Custom.VecToDeg(_aim) + _throwOrder.IndexOf(stick) * 360f / _throwOrder.Count);
        float reach = TentacleStrength * 20f;
        Vector2 end = start + direction * reach;
        List<IntVector2> tiles = [];

        SharedPhysics.RayTracedTilesArray(start, end, tiles);

        int index = tiles.FindIndex(1, tile => _body.room.GetTile(tile).Terrain is Room.Tile.TerrainType.Solid or Room.Tile.TerrainType.Slope);

        if (index >= 0)
        {
            FloatRect hit = Custom.RectCollision(end, start, _body.room.TileRect(tiles[index]));

            reach = Mathf.Max(0f, Vector2.Distance(start, new Vector2(hit.left, hit.bottom)) - stick.Held.bodyChunks[stick.ChunkIndex].rad);
        }

        return start + direction * reach;
    }

    private void UpdateHold(DaddyTentacle tentacle, HeldStick stick, Vector2 goal)
    {
        BodyChunk chunk = stick.Held.bodyChunks[stick.ChunkIndex];

        if (_body.HeavyCarry(stick.Held))
        {
            if (tentacle.tChunks.Any(tentacleChunk => tentacleChunk.phase > -1f || _body.room.HasAnySolid(_body.room.GetTilePosition(tentacleChunk.pos))))
            {
                _body.room.PlaySound(SoundID.Daddy_And_Bro_Tentacle_Release_Creature, chunk);
                Release(stick.TentacleIndex);

                return;
            }

            Vector2 direction = (chunk.pos - tentacle.Tip.pos).normalized;
            float gap = Vector2.Distance(tentacle.Tip.pos, chunk.pos) - (tentacle.Tip.rad + chunk.rad) / 4f;
            float tipShare = chunk.mass / (chunk.mass + 0.01f);
            Vector2 tipMove = direction * (gap * tipShare);
            Vector2 chunkMove = direction * (gap * (1f - tipShare));

            tentacle.Tip.pos += tipMove;
            tentacle.Tip.vel += tipMove;
            chunk.pos -= chunkMove;
            chunk.vel -= chunkMove;
            chunk.vel += (Vector2)Vector3.Slerp((goal - chunk.pos).normalized, (tentacle.tChunks[tentacle.tChunks.Length - 2].pos - tentacle.Tip.pos).normalized, 0.5f) * Custom.LerpMap(tentacle.grabPath.Count, 3f, 18f, 0.65f, 0.25f) / chunk.mass;
        }
        else
        {
            chunk.vel = tentacle.Tip.vel;
            chunk.MoveFromOutsideMyUpdate(_body.evenUpdate, tentacle.Tip.pos);
        }

        if (stick.Held is Weapon weapon)
        {
            weapon.rotationSpeed = 0f;
            weapon.setRotation = _aim;
        }
    }

    private Vector2 PullPoint(DaddyTentacle tentacle, Tentacle.TentacleChunk chunk)
    {
        if (tentacle.floatGrabDest is { } dest && _body.room.VisualContact(chunk.pos, dest))
        {
            return dest;
        }

        return _body.room.MiddleOfTile(tentacle.segments[chunk.currentSegment]);
    }

    private void TakeHold(int index, PhysicalObject target)
    {
        CancelReach(index);

        foreach (var otherGrasp in target.grabbedBy.ToList())
        {
            if (otherGrasp == null)
            {
                continue;
            }

            otherGrasp.grabber.GrabbedObjectSnatched(target, _body);
            otherGrasp.grabber.ReleaseGrasp(otherGrasp.graspUsed);
        }

        if (target is IHaveAStalk stalked)
        {
            stalked.DetatchStalk();
        }

        BodyChunk chunk = NearestChunk(target, _tentacles[index].Tip.pos);
        HeldStick stick = new(_body.abstractPhysicalObject, target, chunk.index, index);
        Creature.Grasp grasp = new(_body, target, _body.grasps.Length + index, chunk.index, Creature.Grasp.Shareability.CanOnlyShareWithNonExclusive, 0.5f, IsPacifiedWhenHeld(target));

        _body.room.PlaySound(SoundID.Daddy_And_Bro_Tentacle_Grab_Creature, _tentacles[index].Tip.pos, _body.abstractPhysicalObject);
        _tentacleControls[index].Stick = stick;
        _tentacleGrasps[index] = grasp;
        _throwOrder.Add(stick);
        (target as PlayerCarryableItem)?.PickedUp(_body);
        target.Grabbed(grasp);
    }

    private bool IsPacifiedWhenHeld(PhysicalObject target)
    {
        if (!ModManager.MMF && !ModManager.CoopAvailable)
        {
            return target is not Cicada and not JetFish;
        }

        return target is not Creature creature || (!_body.IsCreatureImmuneToPlayerGrabStun(creature) && (creature.dead || _body.IsCreatureLegalToHoldWithoutStun(creature)));
    }

    private void ReorderHeld()
    {
        _body.room.PlaySound(SoundID.Slugcat_Switch_Hands_Init, _body.mainBodyChunk);
        _reorderCounter = 0;
        _throwOrder.Add(_throwOrder[0]);
        _throwOrder.RemoveAt(0);
    }

    private void PutDown(HeldStick stick)
    {
        PhysicalObject target = stick.Held;

        _body.room.PlaySound(target is Creature ? SoundID.Slugcat_Lay_Down_Creature : SoundID.Slugcat_Lay_Down_Object, target.bodyChunks[stick.ChunkIndex]);
        _body.room.socialEventRecognizer.CreaturePutItemOnGround(target, _body);
        (target as PlayerCarryableItem)?.Forbid();
        Release(stick.TentacleIndex);
    }

    private void CancelReach(int index)
    {
        _tentacleControls[index].Reach = null;
    }

    private void Release(int index)
    {
        TentacleControl control = _tentacleControls[index];

        if (control.Stick != null)
        {
            Creature.Grasp grasp = _tentacleGrasps[index]!;

            _body.room?.PlaySound(SoundID.Slugcat_Lose_Grasp, _body.mainBodyChunk);
            grasp.discontinued = true;
            control.Stick.Held.grabbedBy.Remove(grasp);
            _tentacleGrasps[index] = null;
            control.Stick.Deactivate();
            _throwOrder.Remove(control.Stick);
            control.Stick = null;
        }

        CancelReach(index);
    }

    private void PruneHeld()
    {
        for (int i = _throwOrder.Count - 1; i >= 0; --i)
        {
            PhysicalObject held = _throwOrder[i].Held;

            if (held.slatedForDeletetion || held is Creature { enteringShortCut: not null } || held.room != _body.room || !IsOnBodyLayer(held) || held.grabbedBy.Any(grasp => grasp != null && !IsTentacleGrasp(grasp)))
            {
                Release(_throwOrder[i].TentacleIndex);
            }
        }
    }

    private class TentacleControl
    {
        public PhysicalObject? Reach { get; set; }

        public HeldStick? Stick { get; set; }

        public bool IsManual => Reach != null || Stick != null;
    }

    private class HeldStick(AbstractPhysicalObject body, PhysicalObject held, int chunkIndex, int tentacleIndex) : AbstractPhysicalObject.AbstractObjectStick(body, held.abstractPhysicalObject)
    {
        public PhysicalObject Held { get; } = held;

        public int ChunkIndex { get; } = chunkIndex;

        public int TentacleIndex { get; } = tentacleIndex;
    }
}
