using Watcher;

namespace HoldItTogether;

internal partial class RotView
{
    public FContainer Lifted { get; } = new();

    private bool IsTransformed => SystemState.Of(_camera.game) is { IsTransformed: true };

    public static bool CanSense(PhysicalObject physicalObject)
    {
        foreach (var camera in physicalObject.room.game.cameras)
        {
            if (Of(camera) is { } view && camera.room == physicalObject.room && !view.IsSensed(physicalObject))
            {
                return false;
            }
        }

        return true;
    }

    public bool ShouldLift(IDrawable drawable)
    {
        if (!IsShown)
        {
            return false;
        }

        if (drawable is KarmaFlower flower)
        {
            return flower.room == _camera.room;
        }

        if (!IsTransformed)
        {
            return false;
        }

        if (drawable is DaddyRipple { owner: DaddyGraphics.Eye { rotOwner: RotGraphics } or NoiseSource } or DaddyBubble { owner: DaddyGraphics.Eye { rotOwner: RotGraphics } })
        {
            return true;
        }

        if (drawable is UpdatableAndDeletable roomObject and (DaddyCorruption or Ghost or VoidWeaver))
        {
            return roomObject.room == _camera.room;
        }

        PhysicalObject? owner = drawable switch
        {
            GraphicsModule graphics => graphics.owner,
            PhysicalObject physicalObject => physicalObject,
            _ => null
        };

        return owner != null && owner.room == _camera.room && (IsRevealed(owner) || IsAlwaysSensed(owner));
    }

    private static bool IsAlwaysSensed(PhysicalObject physicalObject) => physicalObject is Player or IRippleSpawn or DaddyLongLegs or Lizard { rotModule: not null } or KarmaFlower;

    private bool IsSensed(PhysicalObject physicalObject) => !IsTransformed || !IsShown || IsAlwaysSensed(physicalObject) || IsRevealed(physicalObject);

    private bool IsRevealed(PhysicalObject physicalObject) => _module != null && _module.IsRevealed(physicalObject);
}
