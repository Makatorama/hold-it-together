using Noise;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal class RotAI : ArtificialIntelligence, IAINoiseReaction
{
    private readonly Player _body;

    private int _reactionSoundDelay;

    public RotAI(Player body) : base(body.abstractCreature, body.abstractCreature.world)
    {
        _body = body;
        AddModule(new Tracker(this, 10, 10, -1, 0.25f, 50, 1, 1));
        AddModule(new NoiseTracker(this, tracker));
        noiseTracker.hearingSkill = 2f;
        noiseTracker.ignoreSeenNoises = false;
        noiseTracker.forgetTime = 320;
    }

    public override void Update()
    {
        base.Update();

        if (_reactionSoundDelay > 0)
        {
            --_reactionSoundDelay;
        }
    }

    public override void NewRoom(Room room)
    {
        foreach (var module in modules)
        {
            module.NewRoom(room);
        }
    }

    public override float VisualScore(Vector2 lookAtPoint, float bonus) => 0f;

    public void ReactToNoise(NoiseTracker.TheorizedSource source, InGameNoise noise)
    {
        if (RotGraphics.Of(_body.graphicsModule) is not { } graphics)
        {
            return;
        }

        int index = graphics.FindEyeToward(noise.pos);

        if (index >= 0)
        {
            float interest = InterestOf(source, noise);

            graphics.Eyes[index].ReactToSound(source);

            if (interest * 40f > _reactionSoundDelay)
            {
                BurstBubbles(graphics, index, noise, interest);
            }
        }
    }

    private static float InterestOf(NoiseTracker.TheorizedSource source, InGameNoise noise)
    {
        float interest = Mathf.Clamp01((Mathf.InverseLerp(150f, 400f, noise.strength) + noise.interesting * 0.5f + 0.5f) / 3f);

        if (source.creatureRep is { VisualContact: true })
        {
            interest *= 0.1f;
        }

        return Mathf.Max(interest, Mathf.InverseLerp(1f, 4f, noise.interesting));
    }

    private void BurstBubbles(RotGraphics graphics, int index, InGameNoise noise, float interest)
    {
        Room room = _body.room;
        DaddyGraphics.Eye eye = graphics.Eyes[index];
        Vector2 position = _body.mainBodyChunk.pos;
        Vector2 eyePosition = graphics.EyePosition(index, 1f);
        Vector2 direction = (noise.pos - eyePosition).normalized;
        float intensity = (interest * 3f + Mathf.InverseLerp(4f, 16f, eye.rad) + Mathf.InverseLerp(1200f, 800f, Vector2.Distance(position, noise.pos)) + Random.value) / 6f;

        for (int i = 0; i < (int)Mathf.Lerp(2f, 9f, intensity); ++i)
        {
            room.AddObject(new DaddyBubble(eye, direction * 12f / (i * 0.2f + 1f), 1f, Random.value, 0f));
        }

        Color color = RotModule.RotColor(room);

        room.AddObject(new DaddyRipple(eye, noise.pos, default, intensity, color));
        room.AddObject(new DaddyRipple(new NoiseSource(noise.pos, color), position, default, intensity, color));
        room.PlaySound(SoundID.Daddy_React_To_Noise, position, _body.abstractPhysicalObject);

        _reactionSoundDelay = Math.Max(_reactionSoundDelay, Random.Range(10, 40));
    }
}
