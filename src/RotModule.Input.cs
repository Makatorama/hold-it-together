using UnityEngine;

namespace HoldItTogether;

internal partial class RotModule
{
    private readonly Player.InputPackage[] _rotInput = new Player.InputPackage[10];

    private Vector2 _steering;

    private bool IsSteering => _steering != Vector2.zero;

    public void ReadInput()
    {
        RainWorld rainWorld = _body.abstractCreature.world.game.rainWorld;

        if (!rainWorld.options.controls[RotSlot].GetActive())
        {
            rainWorld.ActivatePlayer(RotSlot);
        }

        for (int i = _rotInput.Length - 1; i > 0; --i)
        {
            _rotInput[i] = _rotInput[i - 1];
        }

        _rotInput[0] = !_body.dead && _body.controller == null ? RWInput.PlayerInput(RotSlot) : default;
    }

    public void Steer()
    {
        Player.InputPackage input = _rotInput[0];

        IsTentacleWalking = _activeTentacleCount > 0 && input.jmp && !_body.monkAscension;
        _steering = IsTentacleWalking ? Vector2.ClampMagnitude(HeldDirectionOf(input), 1f) : Vector2.zero;

        if (IsTentacleWalking)
        {
            _body.input[0] = WithDirection(_body.input[0], _steering);
        }
    }

    private static Player.InputPackage WithDirection(Player.InputPackage input, Vector2 direction)
    {
        input.x = Mathf.Abs(direction.x) > 0.5f ? Math.Sign(direction.x) : 0;
        input.y = Mathf.Abs(direction.y) > 0.5f ? Math.Sign(direction.y) : 0;
        input.analogueDir = direction;
        input.downDiagonal = direction.y >= -0.05f ? 0
            : direction.x < -0.05f ? -1
            : direction.x > 0.05f ? 1
            : 0;

        return input;
    }

    private static Vector2 HeldDirectionOf(Player.InputPackage input)
    {
        if (input.x == 0 && input.y == 0)
        {
            return Vector2.zero;
        }

        return DirectionOf(input);
    }

    private static Vector2 DirectionOf(Player.InputPackage input) => input.analogueDir != Vector2.zero ? input.analogueDir : new Vector2(input.x, input.y);
}
