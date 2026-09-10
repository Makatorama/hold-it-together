using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;

namespace HoldItTogether;

internal class RotGraphics : DaddyGraphics.IHaveRotGraphics
{
    private static readonly ConditionalWeakTable<GraphicsModule, RotGraphics> _graphicsOf = new();

    private readonly PlayerGraphics _graphics;

    private readonly RotModule _module;

    private readonly DaddyGraphics.DaddyLegGraphic[] _tentacleGraphics;

    private readonly int _spriteCount;

    private int _firstSprite;

    private RoomCamera.SpriteLeaser? _sLeaser;

    private Color _bodyColor = Color.white;

    private bool _isBothSides;

    private RotGraphics(PlayerGraphics graphics, RotModule module)
    {
        _graphics = graphics;
        _module = module;

        _tentacleGraphics = new DaddyGraphics.DaddyLegGraphic[module.RotTentacles.Length];

        for (int i = 0; i < _tentacleGraphics.Length; ++i)
        {
            _tentacleGraphics[i] = new DaddyGraphics.DaddyLegGraphic(graphics, this, i, 0);
            _spriteCount += _tentacleGraphics[i].sprites;
        }
    }

    public DaddyLongLegs.IHaveRotParts RotPartsOwner => _module;

    public bool ApplyPaletteInDraw => true;

    public float BumpSize => 1f;

    public float Digesting => 0f;

    public DaddyTentacle[] Tentacles => _module.RotTentacles;

    public DaddyGraphics.Eye[] Eyes => [];

    private static FShader BothSidesShader => RainWorld.TryGetRippleMaskedShaderVariant(-1, "RippleBasic");

    private float Camo => _graphics.player.camoProgress;

    private bool HasSprites => _sLeaser != null && _sLeaser.sprites.Length >= _firstSprite + _spriteCount;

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
            MoveSprites(sLeaser, tentacleGraphic.firstSprite, tentacleGraphic.sprites, bodySprite.container, bodySprite);
        }
    }

    public void Update()
    {
        if (!HasSprites)
        {
            return;
        }

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            tentacleGraphic.Update();
        }
    }

    public void Reset()
    {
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
        DrawTentacles(sLeaser, rCam, timeStacker, camPos);
    }

    public void TentOwnerFeelSomethingWithTentacle(Tracker.CreatureRepresentation? creatureRep, Vector2 feelPos)
    {
    }

    public float TubeRadius(DaddyGraphics.DaddyTubeGraphic tube) => 2f;

    public Color TubeEffectColor(DaddyGraphics.DaddyTubeGraphic tube) => _module.RotEyeColor;

    public Color TubeBumpColor(DaddyGraphics.DaddyTubeGraphic tube) => _module.RotEyeColor;

    public Color RotBodyColor() => _bodyColor;

    public Vector2 TubeDeadLegPushOutFromPos(DaddyGraphics.DaddyTubeGraphic tube) => _graphics.player.mainBodyChunk.pos;

    public Color EyeBulbColor(int index) => _bodyColor;

    public Vector2 EyePosition(int index, float timeStacker) => _graphics.player.mainBodyChunk.pos;

    public Vector2 EyePushOutFromPos(int index, float timeStacker) => _graphics.player.mainBodyChunk.pos;

    private void UseBothSides(RoomCamera.SpriteLeaser sLeaser)
    {
        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            for (int i = tentacleGraphic.firstSprite; i < tentacleGraphic.firstSprite + tentacleGraphic.sprites; ++i)
            {
                sLeaser.sprites[i].shader = BothSidesShader;
            }
        }
    }

    private static void MoveSprites(RoomCamera.SpriteLeaser sLeaser, int first, int count, FContainer container, FSprite anchor)
    {
        for (int i = first; i < first + count; ++i)
        {
            FSprite sprite = sLeaser.sprites[i];

            sprite.RemoveFromContainer();
            container.AddChild(sprite);

            if (anchor.container == container)
            {
                sprite.MoveBehindOtherNode(anchor);
            }
        }
    }

    private void DrawTentacles(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        FShader tentacleShader = Camo > 0f
            ? Custom.rainWorld.Shaders["PlayerSimpleCamo"]
            : _isBothSides
                ? BothSidesShader
                : RainWorld.TryGetRippleMaskedShaderVariant(_graphics.player.abstractPhysicalObject, "RippleBasic");

        foreach (var tentacleGraphic in _tentacleGraphics)
        {
            tentacleGraphic.DrawSprite(sLeaser, rCam, timeStacker, camPos);

            for (int i = tentacleGraphic.firstSprite; i < tentacleGraphic.firstSprite + tentacleGraphic.bumps.Length + 1; ++i)
            {
                FSprite sprite = sLeaser.sprites[i];

                sprite.shader = tentacleShader;
                sprite.alpha = 1f - Camo;
                sprite.isVisible = Camo < 1f;
            }
        }
    }
}
