using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;
using Watcher;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal class RotGraphics : DaddyGraphics.IHaveRotGraphics
{
    private const int EyeCount = 3;

    private static readonly ConditionalWeakTable<GraphicsModule, RotGraphics> _graphicsOf = new();

    private readonly PlayerGraphics _graphics;

    private readonly RotModule _module;

    private readonly DaddyGraphics.DaddyLegGraphic[] _tentacleGraphics;

    private readonly int _spriteCount;

    private readonly DaddyGraphics.Eye[] _eyes;

    private readonly Vector2[] _eyePositions = new Vector2[EyeCount];

    private readonly bool[] _isEyeBehind = new bool[EyeCount];

    private int _firstSprite;

    private RoomCamera.SpriteLeaser? _sLeaser;

    private Color _bodyColor = Color.white;

    private bool _isBothSides;

    private float _side;

    private float _lastSide;

    private int _feelSomethingReactionDelay;

    private bool _isEyeCamouflaging;

    private StaticSoundLoop? _digestLoop;

    private RotGraphics(PlayerGraphics graphics, RotModule module)
    {
        Random.State state = Random.state;

        Random.InitState(module.GraphicsSeed);

        _graphics = graphics;
        _module = module;

        _tentacleGraphics = new DaddyGraphics.DaddyLegGraphic[module.RotTentacles.Length];

        for (int i = 0; i < _tentacleGraphics.Length; ++i)
        {
            _tentacleGraphics[i] = new DaddyGraphics.DaddyLegGraphic(graphics, this, i, 0);
            _spriteCount += _tentacleGraphics[i].sprites;
        }

        _eyes = new DaddyGraphics.Eye[EyeCount];

        for (int i = 0; i < EyeCount; ++i)
        {
            _eyePositions[i] = new Vector2(Mathf.Pow(Random.value, 2f) * 0.95f, Random.value);
            _eyes[i] = new DaddyGraphics.Eye(graphics, this, i, EyeRadius(i), false, 0);
            _spriteCount += _eyes[i].sprites;
        }

        Random.state = state;
    }

    public DaddyLongLegs.IHaveRotParts RotPartsOwner => _module;

    public bool ApplyPaletteInDraw => true;

    public float BumpSize => 1f;

    public float Digesting => _module.Digesting;

    public DaddyTentacle[] Tentacles => _module.RotTentacles;

    public DaddyGraphics.Eye[] Eyes => _eyes;

    private static FShader BothSidesShader => RainWorld.TryGetRippleMaskedShaderVariant(-1, "RippleBasic");

    private float Camo => _graphics.player.camoProgress;

    private bool IsCamoMasked => _graphics.player.SlugCatClass == WatcherEnums.SlugcatStatsName.Watcher && !_graphics.useSimpleCamo;

    private bool IsCamouflaging => IsCamoMasked && Camo > 0f;

    private bool HasSprites => _sLeaser != null && _sLeaser.sprites.Length >= _firstSprite + _spriteCount;

    private int StageEyeCount => SystemState.FronterOf(_module.Stage) switch
    {
        Alter.Slugcat => 1,
        Alter.Rot => 3,
        _ => 2
    };

    public static void Attach(PlayerGraphics graphics, RotModule module) => _graphicsOf.Add(graphics, new RotGraphics(graphics, module));

    public static RotGraphics? Of(GraphicsModule? graphics)
    {
        if (graphics == null)
        {
            return null;
        }

        return _graphicsOf.TryGetValue(graphics, out RotGraphics rotGraphics) ? rotGraphics : null;
    }

    public static RotGraphics? Of(GraphicsModule graphics, RoomCamera.SpriteLeaser sLeaser)
    {
        RotGraphics? rotGraphics = Of(graphics);

        return rotGraphics?._sLeaser == sLeaser ? rotGraphics : null;
    }

    public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        _firstSprite = sLeaser.sprites.Length;
        Array.Resize(ref sLeaser.sprites, _firstSprite + _spriteCount);

        int nextSprite = _firstSprite;

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            tentacleGraphic.firstSprite = nextSprite;
            tentacleGraphic.InitiateSprites(sLeaser, rCam);
            nextSprite += tentacleGraphic.sprites;
        }

        foreach (var eye in _eyes)
        {
            eye.firstSprite = nextSprite;
            eye.InitiateSprites(sLeaser, rCam);
            nextSprite += eye.sprites;
        }

        _isBothSides = sLeaser.sprites[1].shader == BothSidesShader;

        if (_isBothSides)
        {
            UseBothSides(sLeaser);
        }

        Reset();

        _sLeaser = sLeaser;
        AddToContainer(sLeaser);
    }

    public void AddToContainer(RoomCamera.SpriteLeaser sLeaser)
    {
        if (!HasSprites)
        {
            return;
        }

        FSprite bodySprite = sLeaser.sprites[0];

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            MoveSprites(sLeaser, tentacleGraphic.firstSprite, tentacleGraphic.sprites, bodySprite.container, bodySprite, isBehind: true);
        }

        ArrangeEyes(sLeaser, 1f);
    }

    public void Update()
    {
        if (!HasSprites)
        {
            return;
        }

        _lastSide = _side;
        _side = Custom.LerpAndTick(_side, _graphics.player.flipDirection, 0.07f, 0.1f);

        if (_feelSomethingReactionDelay > 0)
        {
            --_feelSomethingReactionDelay;
        }

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            tentacleGraphic.Update();
        }

        foreach (var eye in _eyes)
        {
            eye.Update();
        }

        UpdateDigestLoop();
    }

    public void Reset()
    {
        _side = _graphics.player.flipDirection;
        _lastSide = _side;

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            tentacleGraphic.Reset(_graphics.player.mainBodyChunk.pos);
        }
    }

    public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        if (!HasSprites)
        {
            return;
        }

        _bodyColor = sLeaser.sprites[0].color;

        if (ShouldArrangeEyes(timeStacker))
        {
            ArrangeEyes(sLeaser, timeStacker);
        }

        DrawTentacles(sLeaser, rCam, timeStacker, camPos);
        DrawEyes(sLeaser, rCam, timeStacker, camPos);
    }

    public void TentOwnerFeelSomethingWithTentacle(Tracker.CreatureRepresentation? creatureRep, Vector2 feelPos)
    {
        if (_feelSomethingReactionDelay > 0 || _module.IsCarried(creatureRep?.representedCreature.realizedCreature))
        {
            return;
        }

        int index = FindEyeToward(feelPos);

        if (index >= 0)
        {
            _eyes[index].ReactToCreature(creatureRep);
            _graphics.player.room.PlaySound(SoundID.Daddy_React_To_Tentacle_Touch, _graphics.player.mainBodyChunk.pos, _graphics.player.abstractPhysicalObject);

            _feelSomethingReactionDelay = Random.Range(10, 40);
        }
    }

    public float TubeRadius(DaddyGraphics.DaddyTubeGraphic tube) => 2f;

    public Color TubeEffectColor(DaddyGraphics.DaddyTubeGraphic tube) => _module.RotEyeColor;

    public Color TubeBumpColor(DaddyGraphics.DaddyTubeGraphic tube) => _module.RotEyeColor;

    public Color RotBodyColor() => _bodyColor;

    public Vector2 TubeDeadLegPushOutFromPos(DaddyGraphics.DaddyTubeGraphic tube) => _graphics.player.mainBodyChunk.pos;

    public Color EyeBulbColor(int index) => _bodyColor;

    public Vector2 EyePosition(int index, float timeStacker)
    {
        (Vector2 point, Vector2 perpendicular, float radius) = SpinePosition(_eyePositions[index].x, timeStacker);

        return point + perpendicular * (Mathf.Abs(radius + 2f - _eyes[index].rad) * SideAt(_eyePositions[index].x, timeStacker) * _eyePositions[index].y);
    }

    public Vector2 EyePushOutFromPos(int index, float timeStacker)
    {
        (Vector2 point, Vector2 perpendicular, _) = SpinePosition(_eyePositions[index].x, timeStacker);

        return point - perpendicular * (SideAt(_eyePositions[index].x, timeStacker) * _eyePositions[index].y * 200f);
    }

    public int FindEyeToward(Vector2 target)
    {
        Vector2 position = _graphics.player.mainBodyChunk.pos;
        int index = -1;
        float best = float.MinValue;

        for (int i = 0; i < StageEyeCount; ++i)
        {
            float score = Vector2.Dot((EyePosition(i, 1f) - position).normalized, (target - position).normalized)
                - (_eyes[i].soundSource != null ? 1f : 0f)
                - (_eyes[i].creatureRep != null ? 2f : 0f);

            if (score > best)
            {
                best = score;
                index = i;
            }
        }

        return index;
    }

    private float EyeRadius(int index) => Random.value * SpinePosition(_eyePositions[index].x, 1f).Radius * 1.1f + 2f;

    private (Vector2 Point, Vector2 Perpendicular, float Radius) SpinePosition(float share, float timeStacker)
    {
        float bodyLength = _graphics.player.bodyChunkConnections[0].distance;
        float tailLength = _graphics.tail.Sum(segment => segment.connectionRad);
        float bodyShare = bodyLength / (bodyLength + tailLength);
        int from = 0;
        float along = share / bodyShare;

        if (share >= bodyShare)
        {
            float tailAlong = Mathf.InverseLerp(bodyShare, 1f, share) * _graphics.tail.Length;

            from = Math.Min(Mathf.FloorToInt(tailAlong), _graphics.tail.Length - 1) + 1;
            along = tailAlong - (from - 1);
        }

        Vector2 start = SpinePoint(from, timeStacker);
        Vector2 end = SpinePoint(from + 1, timeStacker);
        Vector2 next = SpinePoint(Math.Min(from + 2, _graphics.tail.Length + 1), timeStacker);
        Vector2 direction = Vector2.Lerp(start - end, end - next, along).normalized;

        return (Vector2.Lerp(start, end, along), new Vector2(-direction.y, direction.x), Mathf.Lerp(SpinePointRadius(from), SpinePointRadius(from + 1), along));
    }

    private Vector2 SpinePoint(int index, float timeStacker)
    {
        return index < 2
            ? Vector2.Lerp(_graphics.player.bodyChunks[index].lastPos, _graphics.player.bodyChunks[index].pos, timeStacker)
            : Vector2.Lerp(_graphics.tail[index - 2].lastPos, _graphics.tail[index - 2].pos, timeStacker);
    }

    private float SpinePointRadius(int index) => index < 2 ? _graphics.player.bodyChunks[index].rad : _graphics.tail[index - 2].StretchedRad;

    private void UseBothSides(RoomCamera.SpriteLeaser sLeaser)
    {
        FShader bothSidesCircle = RainWorld.TryGetRippleMaskedShaderVariant(-1, "JaggedCircle");

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            for (int i = tentacleGraphic.firstSprite; i < tentacleGraphic.firstSprite + tentacleGraphic.sprites; ++i)
            {
                sLeaser.sprites[i].shader = BothSidesShader;
            }
        }

        foreach (var eye in _eyes)
        {
            sLeaser.sprites[eye.firstSprite].shader = bothSidesCircle;

            for (int i = eye.firstSprite + 1; i < eye.firstSprite + eye.sprites; ++i)
            {
                sLeaser.sprites[i].shader = BothSidesShader;
            }
        }
    }

    private static FSprite MoveSprites(RoomCamera.SpriteLeaser sLeaser, int first, int count, FContainer container, FSprite anchor, bool isBehind)
    {
        for (int i = first; i < first + count; ++i)
        {
            FSprite sprite = sLeaser.sprites[i];

            sprite.RemoveFromContainer();
            container.AddChild(sprite);

            if (anchor.container == container)
            {
                if (isBehind)
                {
                    sprite.MoveBehindOtherNode(anchor);
                }
                else
                {
                    sprite.MoveInFrontOfOtherNode(anchor);
                }
            }

            if (!isBehind)
            {
                anchor = sprite;
            }
        }

        return anchor;
    }

    private void ArrangeEyes(RoomCamera.SpriteLeaser sLeaser, float timeStacker)
    {
        FSprite bodySprite = sLeaser.sprites[0];
        FSprite frontBulbSprite = sLeaser.sprites[4];
        FSprite frontSlitSprite = sLeaser.sprites[9];

        _isEyeCamouflaging = IsCamouflaging;

        for (int i = 0; i < EyeCount; ++i)
        {
            DaddyGraphics.Eye eye = _eyes[i];

            _isEyeBehind[i] = IsBehindBody(i, timeStacker);

            if (_isEyeBehind[i])
            {
                MoveSprites(sLeaser, eye.firstSprite, eye.sprites, bodySprite.container, bodySprite, isBehind: true);
            }
            else if (_isEyeCamouflaging)
            {
                frontBulbSprite = MoveSprites(sLeaser, eye.firstSprite, 1, bodySprite.container, frontBulbSprite, isBehind: false);
                frontSlitSprite = MoveSprites(sLeaser, eye.firstSprite + 1, eye.sprites - 1, bodySprite.container, frontSlitSprite, isBehind: false);
            }
            else
            {
                frontBulbSprite = MoveSprites(sLeaser, eye.firstSprite, eye.sprites, bodySprite.container, frontBulbSprite, isBehind: false);
            }
        }
    }

    private bool IsBehindBody(int index, float timeStacker)
    {
        float side = Mathf.Abs(SideAt(_eyePositions[index].x, timeStacker));
        float radius = SpinePosition(_eyePositions[index].x, timeStacker).Radius;
        float eyeRadius = _eyes[index].rad;

        return side < 1f && !IsCamouflaging && side * Mathf.Abs(radius + 2f - eyeRadius) * _eyePositions[index].y + eyeRadius <= radius;
    }

    private float SideAt(float share, float timeStacker)
    {
        float side = Side(timeStacker);

        return Mathf.Pow(Mathf.Abs(side), Mathf.Lerp(1.2f, 0.3f, Mathf.Pow(share, 0.5f))) * Mathf.Sign(side);
    }

    private float Side(float timeStacker) => Mathf.Lerp(_lastSide, _side, timeStacker);

    private void UpdateDigestLoop()
    {
        Room room = _graphics.player.room;

        if (_digestLoop == null || _digestLoop.room != room)
        {
            _digestLoop = new StaticSoundLoop(SoundID.Daddy_Digestion_LOOP, _module.MiddleOfBody, room, 0f, 1f);
        }

        _digestLoop.Update();

        if (_digestLoop.volume > 0f)
        {
            _digestLoop.pos = _module.MiddleOfBody;
        }

        _digestLoop.volume = Mathf.Lerp(_digestLoop.volume, Mathf.Pow(_module.Digesting, 0.8f), 0.2f);
    }

    private bool ShouldArrangeEyes(float timeStacker)
    {
        if (IsCamouflaging != _isEyeCamouflaging)
        {
            return true;
        }

        for (int i = 0; i < _isEyeBehind.Length; ++i)
        {
            if (IsBehindBody(i, timeStacker) != _isEyeBehind[i])
            {
                return true;
            }
        }

        return false;
    }

    private void DrawTentacles(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        FShader tentacleShader = Camo > 0f
            ? Custom.rainWorld.Shaders["PlayerSimpleCamo"]
            : _isBothSides
                ? BothSidesShader
                : RainWorld.TryGetRippleMaskedShaderVariant(_graphics.player.abstractPhysicalObject, "RippleBasic");

        for (int i = 0; i < _tentacleGraphics.Length; ++i)
        {
            DaddyGraphics.DaddyLegGraphic tentacleGraphic = _tentacleGraphics[i];
            bool isShown = _module.IsActiveTentacle(i);

            if (isShown)
            {
                tentacleGraphic.DrawSprite(sLeaser, rCam, timeStacker, camPos);
            }

            for (int j = tentacleGraphic.firstSprite; j < tentacleGraphic.firstSprite + tentacleGraphic.sprites; ++j)
            {
                FSprite sprite = sLeaser.sprites[j];

                if (j < tentacleGraphic.firstSprite + tentacleGraphic.bumps.Length + 1)
                {
                    sprite.shader = tentacleShader;
                    sprite.alpha = 1f - Camo;
                    sprite.isVisible = isShown && Camo < 1f;
                }
                else
                {
                    sprite.isVisible = isShown;
                }
            }
        }
    }

    private void DrawEyes(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        for (int i = 0; i < EyeCount; ++i)
        {
            DaddyGraphics.Eye eye = _eyes[i];
            bool isVisible = i < StageEyeCount;

            if (isVisible)
            {
                eye.DrawSprite(sLeaser, rCam, timeStacker, camPos);
            }

            for (int j = eye.firstSprite; j < eye.firstSprite + eye.sprites; ++j)
            {
                sLeaser.sprites[j].isVisible = isVisible;
            }

            if (!IsCamoMasked)
            {
                sLeaser.sprites[eye.firstSprite].isVisible &= Camo < 0.5f;
            }
        }
    }
}
