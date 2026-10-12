using MoreSlugcats;
using RWCustom;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotModule
{
    private const float TentacleStrength = 1.5f;

    private const float BodySpeedShare = 0.2f;

    private readonly TentacleControl[] _tentacleControls = [.. Enumerable.Range(0, MaxTentacles).Select(_ => new TentacleControl())];

    private readonly Creature.Grasp?[] _tentacleGrasps = new Creature.Grasp?[MaxTentacles];

    private readonly List<HeldStick> _throwOrder = [];

    private Vector2 _aim = Vector2.right;

    private int _reorderCounter;

    public bool IsHolding => _throwOrder.Count > 0;

    public Creature.Grasp?[] TentacleGrasps => _tentacleGrasps;

    private int ThrowingSkill => SystemState.IsCoFronting(Stage) ? _body.slugcatStats.throwingSkill : 0;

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
        StopMeal(false);

        for (int i = 0; i < _tentacleControls.Length; ++i)
        {
            Release(i);
        }
    }

    public bool IsManualTentacle(int number) => IsCurrentTentacle(number) && _tentacleControls[number - _firstTentacle].IsManual;

    private void Control(bool eu)
    {
        if (_body.warpPointCooldown > 0 || _body.dead)
        {
            ReleaseAll();

            return;
        }

        PruneHeld();
        UpdateAim();

        if (_reorderCounter > 0)
        {
            --_reorderCounter;
        }

        if (_rotInput[0].pckp && !_rotInput[1].pckp)
        {
            if (_reorderCounter > 0 && _throwOrder.Count > 1)
            {
                ReorderHeld();
            }
            else if (_throwOrder.Count > 0 && _rotInput.Take(5).All(input => input.y < 0))
            {
                PutDown(_throwOrder[0]);
            }
            else
            {
                _reorderCounter = 15;
                StartReach();
            }
        }

        if (_rotInput[0].thrw && !_rotInput[1].thrw && _throwOrder.Count > 0)
        {
            if (_body.dangerGrasp is { } danger && FindHeldWeapon() is { } stick)
            {
                StabGrabber(stick, danger.grabber, eu);
            }
            else
            {
                Throw(_throwOrder[0], eu);
            }
        }

        UpdateMealHold();
    }

    private void UpdateAim()
    {
        Vector2 direction = HeldDirectionOf(_rotInput[0]);

        if (direction != Vector2.zero)
        {
            _aim = direction.normalized;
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
            && RotView.CanSense(physicalObject)
            && !IsProtected(physicalObject)
            && (IsTransformed ? physicalObject is KarmaFlower || IsDaddyPrey(physicalObject) : IsSlugcatGrabbable(physicalObject))
            && physicalObject != _body.onBack
            && physicalObject is not Player { onBack: not null }
            && (physicalObject is not Creature creature || (!creature.inShortcut && creature.CanBeGrabbed(_body)))
            && !IsHeldOrReached(physicalObject);
    }

    private bool IsHeldOrReached(PhysicalObject physicalObject) => _meal?.Creature == physicalObject || _tentacleControls.Any(control => control.Stick?.Held == physicalObject || control.Reach == physicalObject);

    private static bool IsProtected(PhysicalObject physicalObject) => ModManager.CoopAvailable && !Custom.rainWorld.options.friendlySteal && physicalObject.grabbedBy.Any(grasp => grasp?.grabber is Player);

    private bool IsOnBodyLayer(PhysicalObject physicalObject) => physicalObject.abstractPhysicalObject.IsSameRippleLayer(_body.abstractCreature.rippleLayer) || _body.abstractCreature.rippleBothSides;

    private bool IsSlugcatGrabbable(PhysicalObject physicalObject)
    {
        return physicalObject is not PlayerCarryableItem { forbiddenToPlayer: > 0 }
            && _body.Grabability(physicalObject) != Player.ObjectGrabability.CantGrab
            && !(physicalObject is Spear spear && spear.mode == Weapon.Mode.OnBack)
            && !(physicalObject is Weapon weapon && weapon.mode == Weapon.Mode.Thrown);
    }

    private static bool IsDaddyPrey(PhysicalObject physicalObject)
    {
        return physicalObject is Creature { abstractCreature.tentacleImmune: false, newToRoomInvinsibility: < 1 } creature
            && StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.DaddyLongLegs).CreatureRelationship(creature).type == CreatureTemplate.Relationship.Type.Eats;
    }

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

        for (int i = 0; i < _activeTentacleCount; ++i)
        {
            DaddyTentacle tentacle = _tentacles[i];

            if (_tentacleControls[i].IsManual || tentacle.stun > 0)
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

        if (tentacle.stun > 0)
        {
            --tentacle.stun;
            Release(index);
        }

        if (Mathf.Pow(Random.value, 0.35f) > _tentacleHealth[_firstTentacle + index])
        {
            tentacle.stun = Math.Max(tentacle.stun, (int)Mathf.Lerp(-4f, 14f, Mathf.Pow(Random.value, Mathf.Max(0f, _tentacleHealth[_firstTentacle + index]) * 20f + 0.5f)));
        }

        if (tentacle.stun > 0)
        {
            return;
        }

        if (control.FollowThroughCounter > 0 && control.Thrown is { } thrown)
        {
            Vector2 thrownPosition = thrown.firstChunk.pos;

            if (Vector2.Distance(tentacle.Tip.pos, thrownPosition) < 40f)
            {
                tentacle.Tip.pos = thrownPosition;
            }
            else
            {
                tentacle.Tip.vel += (thrownPosition - tentacle.Tip.pos).normalized * 6f;
            }

            --control.FollowThroughCounter;

            if (control.FollowThroughCounter == 0)
            {
                control.Thrown = null;
            }

            return;
        }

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

    private void Throw(HeldStick stick, bool eu)
    {
        PhysicalObject target = stick.Held;

        if (target is Weapon weapon)
        {
            ThrowWeapon(weapon, eu);
        }
        else if (target is Frog frog)
        {
            ThrowFrog(frog, stick.ChunkIndex, eu);
        }
        else
        {
            Toss(target, stick.ChunkIndex);
        }

        (target as PlayerCarryableItem)?.Forbid();
        Release(stick.TentacleIndex);
        FollowThrough(stick.TentacleIndex, target);
    }

    private void FollowThrough(int index, PhysicalObject thrown)
    {
        _tentacleControls[index].FollowThroughCounter = 5;
        _tentacleControls[index].Thrown = thrown;
    }

    private HeldStick? FindHeldWeapon() => _throwOrder.FirstOrDefault(stick => stick.Held is Spear) ?? _throwOrder.FirstOrDefault(stick => stick.Held is Weapon);

    private void StabGrabber(HeldStick stick, Creature grabber, bool eu)
    {
        Weapon weapon = (Weapon)stick.Held;
        Vector2 bodyPosition = _body.mainBodyChunk.pos;
        BodyChunk chunk = NearestChunk(grabber, bodyPosition);

        weapon.Thrown(_body, bodyPosition, bodyPosition, new IntVector2(bodyPosition.x < chunk.pos.x ? 1 : -1, 0), 1f, eu);

        if (weapon is Spear spear)
        {
            ApplyThrowingSkill(spear);
        }

        weapon.meleeHitChunk = chunk;
        Release(stick.TentacleIndex);
        FollowThrough(stick.TentacleIndex, weapon);
    }

    private void ThrowWeapon(Weapon weapon, bool eu)
    {
        IntVector2 direction = AxisOf(_aim);

        weapon.Thrown(_body, ThrowPosition(weapon.firstChunk), weapon.firstChunk.pos - _aim * 10f, direction, TentacleStrength, eu);
        AimWithBodySpeed(weapon.firstChunk);
        weapon.rotation = _aim;
        weapon.lastRotation = _aim;
        weapon.setRotation = _aim;
        weapon.changeDirCounter = 0;

        if (weapon is Spear spear)
        {
            ApplyThrowingSkill(spear);
        }

        if (_body.animation == Player.AnimationIndex.BellySlide && _body.rollCounter > 8 && _body.rollCounter < 15)
        {
            ApplySlideThrow(weapon, direction);
        }

        Recoil();
    }

    private void ThrowFrog(Frog frog, int chunkIndex, bool eu)
    {
        frog.ImmuneToLatch = _body;
        frog.throwLatch = true;
        frog.jumpStun = 40;

        if (frog.bloodBank)
        {
            Toss(frog, chunkIndex);
        }
        else
        {
            frog.Thrown(_body, ThrowPosition(frog.firstChunk) + new Vector2(0f, 0.5f), frog.firstChunk.pos - _aim * 10f, AxisOf(_aim), TentacleStrength + 0.25f, eu);
            AimWithBodySpeed(frog.firstChunk);
        }
    }

    private void AimWithBodySpeed(BodyChunk chunk)
    {
        chunk.vel = _aim * (chunk.vel.magnitude + Vector2.Dot(_body.mainBodyChunk.vel, _aim) * BodySpeedShare);
    }

    private Vector2 ThrowPosition(BodyChunk chunk) => _body.room.GetTile(chunk.pos).Solid ? _body.mainBodyChunk.pos : chunk.pos;

    private static IntVector2 AxisOf(Vector2 aim) => Mathf.Abs(aim.x) >= Mathf.Abs(aim.y) ? new IntVector2((int)Mathf.Sign(aim.x), 0) : new IntVector2(0, (int)Mathf.Sign(aim.y));

    private void ApplyThrowingSkill(Spear spear)
    {
        if (ThrowingSkill == 0)
        {
            spear.throwModeFrames = 18;
            spear.spearDamageBonus = Mathf.Pow(Random.value, 4f) * 0.3f + 0.6f;
            spear.firstChunk.vel *= 0.77f;
        }
        else if (ThrowingSkill == 2)
        {
            spear.spearDamageBonus = _body.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Gourmand ? 3f : 1.25f;
            spear.firstChunk.vel *= 1.2f;
        }

        if (_body.gourmandExhausted)
        {
            spear.spearDamageBonus = 0.3f;
        }
    }

    private void ApplySlideThrow(Weapon weapon, IntVector2 direction)
    {
        if (direction.x == _body.rollDirection && ThrowingSkill > 0)
        {
            weapon.firstChunk.vel += _aim * 15f;

            if (weapon.HeavyWeapon)
            {
                weapon.floorBounceFrames = 30;
                weapon.firstChunk.goThroughFloors = false;
                weapon.firstChunk.vel.y -= 5f;

                if (weapon is Spear spear)
                {
                    spear.alwaysStickInWalls = true;
                }
            }
        }
        else if (direction.x == -_body.rollDirection && !_body.longBellySlide)
        {
            BodyChunk hipChunk = _body.bodyChunks[1];

            weapon.firstChunk.vel.y += weapon is Spear ? 3f : 5f;
            _body.rollCounter = 8;
            _body.mainBodyChunk.pos.x += _body.rollDirection * 6f;
            _body.room.AddObject(new ExplosionSpikes(_body.room, hipChunk.pos + new Vector2(_body.rollDirection * -40f, 0f), 6, 5.5f, 4f, 4.5f, 21f, new Color(1f, 1f, 1f, 0.25f)));
            hipChunk.pos += new Vector2(_body.rollDirection * 6f, 17f);
            _body.mainBodyChunk.vel.x += _body.rollDirection * 16f;
            hipChunk.vel.x += _body.rollDirection * 16f;
            _body.room.PlaySound(SoundID.Slugcat_Rocket_Jump, _body.mainBodyChunk);
            _body.exitBellySlideCounter = 0;
            _body.longBellySlide = true;
        }
    }

    private void Recoil()
    {
        if (_body.animation == Player.AnimationIndex.ClimbOnBeam && ModManager.MMF && MMF.cfgClimbingGrip.Value)
        {
            _body.bodyChunks[0].vel += _aim * 2f;
            _body.bodyChunks[1].vel -= _aim * 8f;
        }
        else
        {
            _body.bodyChunks[0].vel += _aim * 8f;
            _body.bodyChunks[1].vel -= _aim * 4f;
        }
    }

    private void Toss(PhysicalObject target, int chunkIndex)
    {
        _body.room.PlaySound(target is Creature ? SoundID.Slugcat_Throw_Creature : SoundID.Slugcat_Throw_Misc_Inanimate, target.bodyChunks[chunkIndex]);

        if (target is UrbanToys.SoftToy && chunkIndex > 0)
        {
            return;
        }

        float speed = Custom.LerpMap(target.TotalMass, 0.2f, 0.3f, 12.5f, 8f, 2f);
        float inherited = Vector2.Dot(_body.mainBodyChunk.vel, _aim) * BodySpeedShare;
        Player.ObjectGrabability grabability = _body.Grabability(target);

        if (grabability == Player.ObjectGrabability.OneHand)
        {
            speed *= 2f;
        }

        if (target is PlayerCarryableItem item)
        {
            speed *= item.ThrowPowerFactor;
        }

        if (target is JellyFish jellyFish)
        {
            jellyFish.Tossed(_body);
        }

        if (target is Player)
        {
            speed *= 0.35f;
        }

        if (target is FireEgg fireEgg)
        {
            fireEgg.Tossed(_body);
        }
        else if (target is VultureGrub grub)
        {
            grub.InitiateSignalCountDown();
            speed *= 0.5f;
        }
        else if (target is Hazer hazer)
        {
            hazer.tossed = true;
            speed = Mathf.Max(speed, 9f);
        }

        if (grabability == Player.ObjectGrabability.Drag)
        {
            BodyChunk heldChunk = target.bodyChunks[chunkIndex];

            heldChunk.vel += _aim * (speed / Mathf.Max(0.5f, heldChunk.mass) * TentacleStrength + inherited);
        }
        else
        {
            float weight = Mathf.Lerp(target.TotalMass, 0.4f, 0.2f) * target.bodyChunks.Length;
            float chunkSpeed = Mathf.Clamp(speed / weight, 4f, 14f) * TentacleStrength + inherited;

            foreach (var chunk in target.bodyChunks)
            {
                chunk.vel = _aim * chunkSpeed;
            }

            if (speed > 4f && target is LanternMouse mouse)
            {
                mouse.Stun(20);
            }
        }

        if (target is Snail snail)
        {
            snail.triggerTicker = 40;
        }

        _body.room.socialEventRecognizer.CreaturePutItemOnGround(target, _body);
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

        CancelMotion(index);
    }

    private void CancelMotion(int index)
    {
        CancelReach(index);
        _tentacleControls[index].FollowThroughCounter = 0;
        _tentacleControls[index].Thrown = null;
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

        public int FollowThroughCounter { get; set; }

        public PhysicalObject? Thrown { get; set; }

        public bool IsManual => Reach != null || Stick != null || FollowThroughCounter > 0;
    }

    private class HeldStick(AbstractPhysicalObject body, PhysicalObject held, int chunkIndex, int tentacleIndex) : AbstractPhysicalObject.AbstractObjectStick(body, held.abstractPhysicalObject)
    {
        public PhysicalObject Held { get; } = held;

        public int ChunkIndex { get; } = chunkIndex;

        public int TentacleIndex { get; } = tentacleIndex;
    }
}
