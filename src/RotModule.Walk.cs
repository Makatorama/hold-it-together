using RWCustom;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotModule
{
    private const float TentaclePull = 0.6f;

    private const float GravityLift = 1.2f;

    private const int StuckLevel = 100;

    private const int MaxStuck = 200;

    private readonly List<IntVector2> _pastPositions = [];

    private int _stuckCounter;

    private void Walk()
    {
        if (!IsTentacleWalking || _activeTentacleCount == 0 || _body.bodyMode == Player.BodyModeIndex.CorridorClimb)
        {
            _stuckCounter = 0;
            _pastPositions.Clear();

            return;
        }

        int legsGrabbing = 0;
        float grip = 0f;
        float forward = 0f;
        float forwardFloor = Custom.LerpMap(_stuckCounter, 0f, StuckLevel, -0.1f, -1f);

        for (int i = 0; i < _activeTentacleCount; ++i)
        {
            DaddyTentacle tentacle = _tentacles[i];

            if (!tentacle.neededForLocomotion)
            {
                continue;
            }

            float chunkGrip = Mathf.Pow(tentacle.chunksGripping, 0.5f);

            if (tentacle.atGrabDest)
            {
                ++legsGrabbing;
            }

            if (tentacle.atGrabDest && tentacle.grabDest != null)
            {
                Vector2 toGrip = (tentacle.floatGrabDest!.Value - _body.mainBodyChunk.pos).normalized;

                forward += Mathf.Pow(Mathf.InverseLerp(forwardFloor, 0.85f, Vector2.Dot(toGrip, _moveDirection)), 0.8f);
                chunkGrip = Mathf.Lerp(chunkGrip, 1f, 0.75f);
            }

            grip += chunkGrip;
        }

        UpdateStuckCounter(legsGrabbing);

        if (_stuckCounter > StuckLevel)
        {
            ShakeBody();
        }

        if ((IsSteering && CanFullySupport(legsGrabbing - 1)) || _stuckCounter > StuckLevel)
        {
            Regrip();
        }

        float support = Mathf.Max(CanFullySupport(legsGrabbing) ? 1f : Mathf.Pow(grip / _activeTentacleCount, 0.3f), _squeeze);
        float pushExponent = Custom.LerpMap(_stuckCounter, StuckLevel, MaxStuck, 0.8f, 0.1f);
        float push = Mathf.Pow(forward / _activeTentacleCount * grip / _activeTentacleCount, pushExponent);
        float lift = Mathf.Min((GravityLift - 1f) * _steering.y + 1f, support * GravityLift);
        float maxSpeed = _body.slugcatStats.runspeedFac * 4.2f;
        Vector2 direction = _steering.normalized;
        float meltSupport = _body.room.roomSettings.GetEffectAmount(RoomSettings.RoomEffect.Type.VoidMelt) * 0.5f;
        bool isTurning = IsSteering && _body.bodyMode == Player.BodyModeIndex.Default && _body.animation == Player.AnimationIndex.None;

        for (int i = 0; i < _body.bodyChunks.Length; ++i)
        {
            BodyChunk chunk = _body.bodyChunks[i];

            chunk.vel *= Mathf.Lerp(1f, 0.95f, support);
            chunk.vel.y += (_body.gravity * (1f - meltSupport * (1f - chunk.submersion)) - _body.buoyancy * chunk.submersion) * lift;

            if (IsSteering && Vector2.Dot(chunk.vel, direction) < maxSpeed)
            {
                chunk.vel += direction * (TentaclePull * push * (i == 0 ? 1.25f : 1f));
            }

            if (isTurning)
            {
                chunk.vel += direction * (i == 0 ? 0.5f : -0.5f);
            }
        }

        if (_steering.y < -0.5f)
        {
            _body.GoThroughFloors = true;
        }
    }

    private bool CanFullySupport(int legsGrabbing) => legsGrabbing > 0 && legsGrabbing * 3 >= _activeTentacleCount;

    private void UpdateStuckCounter(int legsGrabbing)
    {
        int nearby = 0;

        if (IsSteering && legsGrabbing > 0)
        {
            IntVector2 tile = _body.abstractCreature.pos.Tile;

            _pastPositions.Insert(0, tile);

            if (_pastPositions.Count > 80)
            {
                _pastPositions.RemoveAt(_pastPositions.Count - 1);
            }

            for (int i = 40; i < _pastPositions.Count; ++i)
            {
                if (Custom.DistLess(tile, _pastPositions[i], 4f))
                {
                    ++nearby;
                }
            }
        }

        _stuckCounter = Custom.IntClamp(nearby > 30 ? _stuckCounter + 1 : _stuckCounter - 2, 0, MaxStuck);
    }

    private void ShakeBody()
    {
        foreach (var chunk in _body.bodyChunks)
        {
            chunk.vel += Custom.RNV() * (Mathf.InverseLerp(StuckLevel, MaxStuck, _stuckCounter) * Random.value * 3f);
        }
    }

    private void Regrip()
    {
        DaddyTentacle? climber = null;
        float best = float.MinValue;

        for (int i = 0; i < _activeTentacleCount; ++i)
        {
            DaddyTentacle tentacle = _tentacles[i];
            float score = tentacle.ReleaseScore();

            if (tentacle.neededForLocomotion && tentacle.atGrabDest && score > best)
            {
                best = score;
                climber = tentacle;
            }
        }

        if (climber != null)
        {
            List<IntVector2>? path = null;

            climber.UpdateClimbGrabPos(ref path);
        }
    }
}
