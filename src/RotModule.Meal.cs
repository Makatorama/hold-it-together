using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal partial class RotModule
{
    private Meal? _meal;

    private int _mealHoldTime;

    public float Digesting { get; private set; }

    public Vector2 MiddleOfBody => (_body.bodyChunks[0].pos + _body.bodyChunks[1].pos) / 2f;

    public void Feed(Alter alter)
    {
        _system.ForcedAlter = alter;
        _body.AddFood(1);
        _system.ForcedAlter = null;
    }

    private void UpdateMealHold()
    {
        if (!_rotInput[0].pckp || _meal != null || FindHeldEdible() is not { } stick || !_body.room.VisualContact(_body.mainBodyChunk.pos, stick.Held.firstChunk.pos))
        {
            _mealHoldTime = 0;

            return;
        }

        ++_mealHoldTime;

        if (_mealHoldTime > 20)
        {
            _mealHoldTime = 0;
            Release(stick.TentacleIndex);

            if (stick.Held is Creature creature)
            {
                StartMeal(creature);
            }
            else if (stick.Held is KarmaFlower flower)
            {
                EatKarmaFlower(flower);
            }
        }
    }

    private HeldStick? FindHeldEdible() => _throwOrder.FirstOrDefault(stick => stick.Held is (Creature and not Player) or KarmaFlower);

    private void StartMeal(Creature creature)
    {
        BodyChunk chunk = NearestChunk(creature, MiddleOfBody);

        _meal = new Meal(creature, chunk, Vector2.Distance(MiddleOfBody, chunk.pos), creature.collisionLayer, [.. creature.bodyChunkConnections.Select(connection => connection.type)]);
        creature.SetKillTag(_body.abstractCreature);
        _body.room.PlaySound(SoundID.Daddy_Digestion_Init, _body.mainBodyChunk);
    }

    private void EatKarmaFlower(KarmaFlower flower)
    {
        _body.room.PlaySound(SoundID.Daddy_Digestion_Init, _body.mainBodyChunk);

        DeathPersistentSaveData data = _body.room.game.GetStorySession.saveState.deathPersistentSaveData;

        if (!data.reinforcedKarma)
        {
            data.reinforcedKarma = true;

            if (data.maximumRippleLevel >= 1f)
            {
                _body.SetRippleSpawnEggReveal(600f);
            }

            foreach (var camera in _body.room.game.cameras)
            {
                camera.hud?.karmaMeter.reinforceAnimation = 0;
            }
        }

        flower.Destroy();
    }

    private void UpdateMeal(bool eu)
    {
        Digesting = Mathf.Lerp(Digesting, _meal == null ? 0f : Mathf.Clamp01(Mathf.Pow(_meal.Progress, 0.5f)), 0.1f);

        if (_meal != null)
        {
            Creature creature = _meal.Creature;

            if (creature.slatedForDeletetion)
            {
                _meal = null;
            }
            else if (creature.room != _body.room)
            {
                StopMeal(false);
            }
            else if (_body.enteringShortCut != null)
            {
                StopMeal(true);
            }
            else if (_meal.Progress > 1f)
            {
                _meal = null;
                Consume(creature);
            }
            else
            {
                PullIn(_meal, eu);
            }
        }
    }

    private void StopMeal(bool shouldHold)
    {
        if (_meal == null)
        {
            return;
        }

        Creature creature = _meal.Creature;

        creature.ChangeCollisionLayer(_meal.CollisionLayer);

        for (int i = 0; i < creature.bodyChunkConnections.Length; ++i)
        {
            creature.bodyChunkConnections[i].type = _meal.ConnectionTypes[i];
        }

        _meal = null;

        if (shouldHold)
        {
            int index = NearestFreeTentacle(creature.firstChunk.pos);

            if (index >= 0)
            {
                TakeHold(index, creature);
            }
        }
    }

    private void Consume(Creature creature)
    {
        _ai.tracker.ForgetCreature(creature.abstractCreature);
        _body.SessionRecord?.AddEat(creature);
        _system.EatingAlter = Alter.Rot;

        if (creature is IPlayerEdible { Edible: true } edible)
        {
            int quarters = SlugcatStats.NourishmentOfObjectEaten(SlugcatStats.Name.Red, edible);

            _body.AddFood(quarters / 4);

            for (int i = 0; i < quarters % 4; ++i)
            {
                _body.AddQuarterFood();
            }
        }
        else
        {
            _body.AddFood(creature.State.meatLeft);
        }

        _system.EatingAlter = Alter.Slugcat;

        creature.Destroy();
    }

    private void PullIn(Meal meal, bool eu)
    {
        Creature creature = meal.Creature;

        _eyesClosed = Math.Max(_eyesClosed, 15);

        if (meal.Time % 5 == 0)
        {
            Vector2 jolt = Custom.RNV() * 3f;

            _body.mainBodyChunk.pos += jolt;
            _body.mainBodyChunk.vel += jolt;
        }

        ++meal.Time;

        if (creature.collisionLayer != 0)
        {
            creature.ChangeCollisionLayer(0);
        }

        creature.enteringShortCut = null;

        float lastProgress = meal.Progress;

        meal.Progress += 0.0125f;

        if (lastProgress <= 0.5f && meal.Progress > 0.5f)
        {
            creature.Die();

            foreach (var connection in creature.bodyChunkConnections)
            {
                connection.type = PhysicalObject.BodyChunkConnection.Type.Pull;
            }
        }

        Vector2 middle = MiddleOfBody;
        float distance = meal.Distance * (1f - meal.Progress);

        meal.Chunk.vel = Vector2.zero;
        meal.Chunk.MoveFromOutsideMyUpdate(eu, middle + (meal.Chunk.pos - middle).normalized * distance);

        foreach (var chunk in creature.bodyChunks)
        {
            chunk.vel *= 1f - meal.Progress;
            chunk.MoveFromOutsideMyUpdate(eu, Vector2.Lerp(chunk.pos, middle + (chunk.pos - middle).normalized * distance, meal.Progress));
        }

        if (creature.graphicsModule?.bodyParts is { } parts)
        {
            foreach (var part in parts)
            {
                part.vel *= 1f - meal.Progress;
                part.pos = Vector2.Lerp(part.pos, middle, meal.Progress);
            }
        }
    }

    private class Meal(Creature creature, BodyChunk chunk, float distance, int collisionLayer, PhysicalObject.BodyChunkConnection.Type[] connectionTypes)
    {
        public Creature Creature { get; } = creature;

        public BodyChunk Chunk { get; } = chunk;

        public float Distance { get; } = distance;

        public int CollisionLayer { get; } = collisionLayer;

        public PhysicalObject.BodyChunkConnection.Type[] ConnectionTypes { get; } = connectionTypes;

        public float Progress { get; set; }

        public int Time { get; set; }
    }
}
