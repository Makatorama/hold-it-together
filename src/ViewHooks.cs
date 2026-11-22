using System.Runtime.CompilerServices;
using UnityEngine;

namespace HoldItTogether;

internal static class ViewHooks
{
    private static readonly ConditionalWeakTable<RoomCamera.SpriteLeaser, FContainer> _liftedOf = new();

    public static void Apply()
    {
        On.HUD.HUD.InitSinglePlayerHud += On_HUD_InitSinglePlayerHud;
        On.RoomCamera.SpriteLeaser.Update += On_SpriteLeaser_Update;
    }

    public static void Undo()
    {
        On.HUD.HUD.InitSinglePlayerHud -= On_HUD_InitSinglePlayerHud;
        On.RoomCamera.SpriteLeaser.Update -= On_SpriteLeaser_Update;
    }

    private static void On_HUD_InitSinglePlayerHud(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD self, RoomCamera cam)
    {
        orig(self, cam);

        if (SystemState.Of(cam.game) != null)
        {
            self.AddPart(new RotView(self, cam));
        }
    }

    private static void On_SpriteLeaser_Update(On.RoomCamera.SpriteLeaser.orig_Update orig, RoomCamera.SpriteLeaser self, float timeStacker, RoomCamera rCam, Vector2 camPos)
    {
        orig(self, timeStacker, rCam, camPos);

        if (self.deleteMeNextFrame)
        {
            return;
        }

        if (RotView.Of(rCam) is { } view && view.ShouldLift(self.drawableObject))
        {
            if (!_liftedOf.TryGetValue(self, out _) || UnliftedNodesOf(self, view.Lifted).Any())
            {
                LiftAbove(self, rCam, view.Lifted);
            }
        }
        else if (_liftedOf.TryGetValue(self, out _))
        {
            _liftedOf.Remove(self);
            self.AddSpritesToContainer(null, rCam);
        }
    }

    private static IEnumerable<FNode> UnliftedNodesOf(RoomCamera.SpriteLeaser sLeaser, FContainer lifted)
    {
        if (sLeaser.containers != null)
        {
            foreach (var container in sLeaser.containers)
            {
                if (IsUnlifted(container, lifted))
                {
                    yield return container;
                }
            }
        }

        foreach (var sprite in sLeaser.sprites)
        {
            if (IsUnlifted(sprite, lifted) && (sLeaser.containers == null || !sLeaser.containers.Contains(sprite.container)))
            {
                yield return sprite;
            }
        }
    }

    private static bool IsUnlifted(FNode? node, FContainer lifted) => node?.container != null && node.container != lifted;

    private static void LiftAbove(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer lifted)
    {
        List<FNode> nodes = [.. UnliftedNodesOf(sLeaser, lifted).OrderBy(node => Array.IndexOf(rCam.SpriteLayers, node.container)).ThenBy(node => node.container.GetChildIndex(node))];

        if (!_liftedOf.TryGetValue(sLeaser, out _))
        {
            _liftedOf.Add(sLeaser, lifted);
        }

        foreach (var node in nodes)
        {
            node.RemoveFromContainer();
            lifted.AddChild(node);
        }
    }
}
