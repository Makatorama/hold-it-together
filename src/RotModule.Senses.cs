using RWCustom;

namespace HoldItTogether;

internal partial class RotModule
{
    private const int RevealLength = 10;

    private readonly Dictionary<PhysicalObject, int> _revealCounters = [];

    public bool IsRevealed(PhysicalObject physicalObject) => _revealCounters.ContainsKey(physicalObject);

    private void UpdateRevealed(Room room)
    {
        foreach (var physicalObject in _revealCounters.Keys.ToList())
        {
            --_revealCounters[physicalObject];

            if (_revealCounters[physicalObject] <= 0 || physicalObject.room != room || physicalObject.slatedForDeletetion)
            {
                _revealCounters.Remove(physicalObject);
            }
        }

        foreach (var control in _tentacleControls)
        {
            if (control.Stick != null)
            {
                _revealCounters[control.Stick.Held] = RevealLength;
            }
        }

        if (_meal != null)
        {
            _revealCounters[_meal.Creature] = RevealLength;
        }

        foreach (var grasp in _body.grabbedBy)
        {
            if (grasp != null)
            {
                _revealCounters[grasp.grabber] = RevealLength;
            }
        }

        if (IsTransformed && _activeTentacleCount > 0)
        {
            foreach (var layer in room.physicalObjects)
            {
                foreach (var physicalObject in layer)
                {
                    if (physicalObject != _body && IsTouched(physicalObject))
                    {
                        _revealCounters[physicalObject] = RevealLength;
                    }
                }
            }
        }
    }

    private bool IsTouched(PhysicalObject physicalObject)
    {
        if (!IsOnBodyLayer(physicalObject) || (physicalObject is Creature creature && (creature.inShortcut || creature.abstractCreature.tentacleImmune)))
        {
            return false;
        }

        for (int i = 0; i < _activeTentacleCount; ++i)
        {
            foreach (var tentacleChunk in _tentacles[i].tChunks)
            {
                foreach (var chunk in physicalObject.bodyChunks)
                {
                    if (Custom.DistLess(tentacleChunk.pos, chunk.pos, tentacleChunk.rad + chunk.rad))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
