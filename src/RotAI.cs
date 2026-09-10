using UnityEngine;

namespace HoldItTogether;

internal class RotAI : ArtificialIntelligence
{
    public RotAI(Player body) : base(body.abstractCreature, body.abstractCreature.world)
    {
        AddModule(new Tracker(this, 10, 10, -1, 0.25f, 50, 1, 1));
        AddModule(new NoiseTracker(this, tracker));
    }

    public override void NewRoom(Room room)
    {
        foreach (var module in modules)
        {
            module.NewRoom(room);
        }
    }

    public override float VisualScore(Vector2 lookAtPoint, float bonus) => 0f;
}
