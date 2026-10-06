using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotModule
{
    private static CreatureTemplate? _transformedTemplate;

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

    private void SwitchToDaddyMode()
    {
        UseTentacleSet();
        _transformedTemplate ??= TransformedTemplate();
        _body.abstractCreature.creatureTemplate = _transformedTemplate;
        _body.abstractCreature.tentacleImmune = true;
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
