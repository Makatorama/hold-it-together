using System.Runtime.CompilerServices;
using Noise;
using RWCustom;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal partial class RotModule : DaddyLongLegs.IHaveRotParts, DaddyLongLegs.IHaveTentacleHealthState
{
    private const int MaxTentacles = 9;

    private static readonly ConditionalWeakTable<Player, RotModule> _modulesOf = new();

    private readonly Player _body;

    private readonly RotAI _ai;

    private readonly DaddyTentacle[] _tentacles;

    private readonly float[] _tentacleHealth = [.. Enumerable.Repeat(1f, MaxTentacles)];

    private Room? _room;

    private Vector2 _moveDirection = Vector2.down;

    private float _squeeze;

    private int _eyesClosed;

    private RotModule(Player body)
    {
        Random.State state = Random.state;

        Random.InitState(body.SlugCatClass.value.GetHashCode());
        GraphicsSeed = Random.Range(0, int.MaxValue);

        _body = body;
        _ai = new RotAI(body);
        _tentacles = new DaddyTentacle[MaxTentacles];

        float length = Mathf.Lerp(1440f, MaxTentacles * 192f, 0.5f) / MaxTentacles;

        for (int i = 0; i < MaxTentacles; ++i)
        {
            _tentacles[i] = new DaddyTentacle(body, this, body.bodyChunks[i % body.bodyChunks.Length], length, i, RestDirection(i)) { neededForLocomotion = true };
        }

        Random.state = state;
    }

    public int GraphicsSeed { get; }

    public DaddyGraphics.IHaveRotGraphics RotGraphicsOwner => RotGraphics.Of(_body.graphicsModule)!;

    public DaddyTentacle[] RotTentacles => _tentacles;

    public ArtificialIntelligence RotAI => _ai;

    public Vector2 RotMoveDirection => _moveDirection;

    public bool RotSizeClass => true;

    public Color RotEyeColor => RotColor(_body.room);

    public int RotEyesClose => _eyesClosed;

    public bool RotDigesting => _meal != null;

    public int RotStuckCounter => _stuckCounter;

    public float[] TentacleHealth => _tentacleHealth;

    public bool IsTentacleWalking { get; private set; }

    public static void Attach(Player player)
    {
        RainWorldGame game = player.abstractCreature.world.game;

        if (game.IsStorySession && !game.wasAnArtificerDream && !player.isNPC && player.playerState.playerNumber == 0)
        {
            _modulesOf.Add(player, new RotModule(player));
        }
    }

    public static RotModule? Of(Player player) => _modulesOf.TryGetValue(player, out RotModule module) ? module : null;

    public static Color RotColor(Room? room) => room?.world.region?.regionParams.corruptionEffectColor ?? new Color(0f, 0f, 1f);

    public void Update(bool eu)
    {
        if (_tentacleGrasps.Any(grasp => grasp?.grabbed is VultureMask { maskGfx.ScavKing: true }))
        {
            _body.scavengerImmunity = 2400;
        }

        if (_body.room is not { } room)
        {
            _squeeze = 1f;
            StopMeal(false);

            return;
        }

        UpdateRoom(room);
        _ai.Update();

        Control(eu);
        UpdateMoveDirection();
        UpdateSqueeze();
        UpdateTentacles();
        UpdateEyes();
        UpdateMeal(eu);
        Walk();
    }

    public bool IsCarried(PhysicalObject? physicalObject) => physicalObject != null && (physicalObject.grabbedBy.Any(grasp => grasp?.grabber == _body) || physicalObject == _body.slugOnBack?.slugcat);

    public void Hear(InGameNoise noise)
    {
        if (_room != null && _room == _body.room && noise.sourceObject is { room: not null } source && source != _body && !IsHeldOrReached(source) && !IsCarried(source))
        {
            _ai.noiseTracker.HeardNoise(noise);
        }
    }

    public void ResetTentacles()
    {
        foreach (var tentacle in _tentacles)
        {
            tentacle.Reset(tentacle.connectedChunk.pos);
        }
    }

    private void UpdateMoveDirection()
    {
        if (IsTentacleWalking && !IsSteering)
        {
            return;
        }

        Vector2 intent = new(_body.input[0].x, _body.input[0].y);
        Vector2 pull = IsSteering ? _steering.normalized * 0.2f
            : intent != Vector2.zero ? intent.normalized * 0.2f
            : Vector2.down * (TentaclePull / 10f);

        _moveDirection = (_moveDirection + pull).normalized;
    }

    private void UpdateRoom(Room room)
    {
        if (room == _room)
        {
            return;
        }

        _room = room;
        _pastPositions.Clear();

        for (int i = 0; i < MaxTentacles; ++i)
        {
            _tentacles[i].NewRoom(room);
            CancelMotion(i);
        }

        _ai.NewRoom(room);
    }

    private void UpdateTentacles()
    {
        for (int i = 0; i < MaxTentacles; ++i)
        {
            if (_tentacleControls[i].IsManual)
            {
                UpdateManualTentacle(i);
            }
            else
            {
                _tentacles[i].neededForLocomotion = true;
                _tentacles[i].Update();
            }
        }
    }

    private void UpdateSqueeze()
    {
        if (_body.enteringShortCut != null || _body.bodyMode == Player.BodyModeIndex.CorridorClimb)
        {
            _squeeze = Mathf.Min(1f, _squeeze + 0.15f);
        }
        else
        {
            _squeeze = Mathf.Max(0f, _squeeze - 1f / 30f);
        }

        foreach (var tentacle in _tentacles)
        {
            tentacle.retractFac = _squeeze;

            if (_squeeze <= 0.8f)
            {
                continue;
            }

            foreach (var chunk in tentacle.tChunks)
            {
                chunk.pos = Vector2.Lerp(chunk.pos, _body.mainBodyChunk.pos, Custom.LerpMap(_squeeze, 0.8f, 1f, 0f, 0.5f));
            }
        }
    }

    private void UpdateEyes()
    {
        if (_eyesClosed > 0)
        {
            --_eyesClosed;
        }
    }

    private static Vector2 RestDirection(int index) => Custom.DegToVec(index * 360f / MaxTentacles);
}
