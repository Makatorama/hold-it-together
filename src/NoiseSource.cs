using UnityEngine;

namespace HoldItTogether;

internal class NoiseSource(Vector2 position, Color color) : DaddyGraphics.DaddyBubbleOwner
{
    public Color GetColor() => color;

    public Color GetEyeColor() => color;

    public Vector2 GetPosition() => position;
}
