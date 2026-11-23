using RWCustom;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotModule
{
    private static CreatureTemplate? _transformedTemplate;

    public bool CanTransform => Stage == SystemState.MaxStage && CanMend;

    public bool CanMend => !_body.slatedForDeletetion && _body.room != null && !_body.inShortcut && _body.abstractCreature.realizedCreature == _body && !_body.abstractCreature.InDen;

    public static bool IsTransformedTemplate(CreatureTemplate? template) => template != null && template == _transformedTemplate;

    public float ScaledStunBonus(float damage, float stunBonus) => (damage * 30f + stunBonus) * (Mathf.InverseLerp(0.5f, 0f, _system.Health) * Random.value + 1.5f) - damage * 30f;

    public void Violence(Creature.DamageType type, float damage)
    {
        CreatureTemplate template = _body.Template;
        float harm = damage / template.baseDamageResistance;

        if (type.Index != -1 && template.damageRestistances[type.Index, 0] > 0f)
        {
            harm /= template.damageRestistances[type.Index, 0];
        }

        _system.Health -= harm;

        if (template.quickDeath && (Random.value < -_system.Health || _system.Health < -1f || (_system.Health < 0f && Random.value < 0.33f)))
        {
            _body.Die();
        }
    }

    public void UpdateTransforming()
    {
        Jolt();
        _system.UpdateTransforming();

        if (!_system.IsTransforming)
        {
            Transform();
        }
    }

    private void Jolt()
    {
        Vector2 push = Custom.RNV();

        foreach (var chunk in _body.bodyChunks)
        {
            push = (Vector2)Vector3.Slerp(-push.normalized, Custom.RNV(), Random.value) * Mathf.Min(3f, Random.value * 3f / Mathf.Lerp(chunk.mass, 1f, 0.5f));
            chunk.pos += push;
            chunk.vel += push * 0.5f;
        }

        if (_body.graphicsModule?.bodyParts is { } parts)
        {
            foreach (var part in parts)
            {
                push = (Vector2)Vector3.Slerp(-push.normalized, Custom.RNV(), Random.value) * (Random.value * 2f);
                part.pos += push;
                part.vel += push;

                if (part is Limb limb)
                {
                    limb.mode = Limb.Mode.Dangle;
                }
            }
        }
    }

    private void Transform()
    {
        _body.AllGraspsLetGoOfThisObject(true);
        AllTentaclesLetGo();
        LoseAllObjects();
        ReleaseAll();

        for (int i = 0; i < MaxTentacles; ++i)
        {
            DropStuckSpears(i);
        }

        Mend();

        for (int i = 0; i < _tentacleHealth.Length; ++i)
        {
            _tentacleHealth[i] = 1f;
        }

        _system.Transform();
        SwitchToDaddyMode();
        _squeeze = 1f;

        if (ModManager.Watcher)
        {
            _body.room.PlaySound(WatcherEnums.WatcherSoundID.RotLiz_Erupt_Tentacles, _body.mainBodyChunk);
        }

        InterruptSpeakers();
    }

    private void AllTentaclesLetGo()
    {
        foreach (var updatable in _body.room.updateList)
        {
            switch (updatable)
            {
                case PoleMimic mimic:
                    for (int i = 0; i < mimic.stickChunks.Length; ++i)
                    {
                        if (mimic.stickChunks[i]?.owner == _body)
                        {
                            mimic.stickChunks[i] = null;
                        }
                    }

                    break;

                case WormGrass grass:
                    foreach (var patch in grass.patches)
                    {
                        patch.trackedCreatures.RemoveAll(tracked => tracked.creature == _body);
                    }

                    break;

                case WormGrass.Worm worm when worm.attachedChunk?.owner == _body:
                    worm.attachedChunk = null;

                    break;

                case Lizard { rotModule: { } rot }:
                    TentaclesLetGo(rot.tentacles);

                    break;

                case DaddyLongLegs daddy:
                    TentaclesLetGo(daddy.tentacles);

                    if (daddy.eatObjects.RemoveAll(eaten => eaten.chunk.owner == _body) > 0)
                    {
                        daddy.graphicsModule?.ReleaseSpecificInternallyContainedObjectSprites(_body);
                    }

                    break;

                case DaddyCorruption corruption:
                    corruption.eatCreatures.RemoveAll(eaten => eaten.creature == _body);

                    break;
            }
        }
    }

    private void TentaclesLetGo(DaddyTentacle[] tentacles)
    {
        foreach (var tentacle in tentacles)
        {
            if (tentacle.grabChunk?.owner == _body)
            {
                tentacle.grabChunk = null;
            }
        }
    }

    private void LoseAllObjects()
    {
        _body.LoseAllGrasps();
        _body.slugOnBack?.DropSlug();
        _body.spearOnBack?.DropSpear();

        if (_body.objectInStomach != null)
        {
            _body.Regurgitate();
        }

        _body.playerState.swallowedItem = null;
    }

    private void Mend()
    {
        _body.dead = false;
        _body.killTag = null;
        _body.killTagCounter = 0;
        _body.stun = 0;
        _body.injectedPoison = 0f;
        _body.airInLungs = 1f;
        _body.lungsExhausted = false;
        _body.aerobicLevel = 0f;
        _body.exhausted = false;
        _body.saintWeakness = 0;
        _body.camoCharge = 0f;
        _body.camoRechargePenalty = 0;
        _body.warpExhausionTime = 0;
        _body.abstractCreature.slatedForDeletion = false;
        _body.playerState.alive = true;
        _body.playerState.permaDead = false;
        _body.playerState.permanentDamageTracking = 0;
        _system.Health = 1f;
    }

    private void InterruptSpeakers()
    {
        Room room = _body.room;

        if (room.game.StoryCharacter == SlugcatStats.Name.Red)
        {
            if (room.updateList.OfType<Oracle>().FirstOrDefault(oracle => oracle.oracleBehavior is SSOracleBehavior { player: not null } && room.ViewedByAnyCamera(oracle.firstChunk.pos, 0f)) is { } pebbles)
            {
                pebbles.oracleBehavior.dialogBox.Interrupt(Translation.Of("...So that is what was growing in you."), 10);
            }

            if (room.updateList.OfType<Oracle>().FirstOrDefault(oracle => oracle.oracleBehavior is SLOracleBehaviorHasMark { deadTalk: true } && room.ViewedByAnyCamera(oracle.firstChunk.pos, 0f)) is { } moon)
            {
                moon.oracleBehavior.dialogBox.Interrupt(Translation.Of("...You're moving? No... that isn't you, is it?"), 10);
            }
        }

        if (room.updateList.OfType<SpinningTop>().FirstOrDefault(top => top.currentConversation != null && !top.conversationFinished) is { } spinningTop)
        {
            spinningTop.currentConversation.Interrupt(Translation.Of("...It gets up again? OA... no. Something else got up."), 10);
        }

        if (room.updateList.OfType<Prince>().FirstOrDefault(candidate => candidate.behavior is { paralyzed: false, AscensionPrince: false } && room.ViewedByAnyCamera(candidate.firstChunk.pos, 0f)) is { } prince)
        {
            prince.behavior.dialogBox.Interrupt(Translation.Of("Rise, friend! ...Friend?"), 10);
        }
    }

    private void UpdateMode()
    {
        if (IsTransformed == _isDaddyMode)
        {
            return;
        }

        ReleaseAll();

        for (int i = 0; i < MaxTentacles; ++i)
        {
            DropStuckSpears(i);
        }

        if (IsTransformed)
        {
            SwitchToDaddyMode();
        }
        else
        {
            SwitchToSlugcatMode();
        }
    }

    private void SwitchToDaddyMode()
    {
        UseTentacleSet();
        _isDaddyMode = true;
        _transformedTemplate ??= TransformedTemplate();
        _transformedTemplate.baseDamageResistance = Config.TransformedHealth.Value;
        _body.abstractCreature.creatureTemplate = _transformedTemplate;
        _body.abstractCreature.tentacleImmune = true;
    }

    private void SwitchToSlugcatMode()
    {
        UseTentacleSet();
        _isDaddyMode = false;
        _body.abstractCreature.creatureTemplate = StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.Slugcat);
        _body.abstractCreature.tentacleImmune = false;
    }

    private static CreatureTemplate TransformedTemplate()
    {
        CreatureTemplate daddy = StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.DaddyLongLegs);

        return new CreatureTemplate(StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.Slugcat))
        {
            daddyCorruptionImmune = true,
            ghostSedationImmune = true,
            baseStunResistance = daddy.baseStunResistance,
            instantDeathDamageLimit = daddy.instantDeathDamageLimit,
            damageRestistances = (float[,])daddy.damageRestistances.Clone()
        };
    }
}
