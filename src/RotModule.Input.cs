using UnityEngine;

namespace HoldItTogether;

internal partial class RotModule
{
    private Player.InputPackage _slugcatInput;

    private readonly Player.InputPackage[] _rotInput = new Player.InputPackage[10];

    private Vector2 _steering;

    private bool HasInput => !_body.dead && _body.controller == null;

    private bool IsSteering => _steering != Vector2.zero;

    public Player.InputPackage DangerGraspInput(Player.InputPackage input)
    {
        return HandsAlter switch
        {
            Alter.Slugcat => input,
            Alter.Rot => _rotInput[0],
            _ => default
        };
    }

    public Player.InputPackage WakeInput(Player.InputPackage input) => CurrentFronter == Alter.Rot ? _rotInput[0] : input;

    public void UpdateStandStillOnMap()
    {
        _body.standStillOnMapButton = CurrentFronter != Alter.Rot && !IsTransformed;
    }

    public void ReadInput()
    {
        RainWorld rainWorld = _body.abstractCreature.world.game.rainWorld;

        if (!rainWorld.options.controls[RotSlot].GetActive())
        {
            rainWorld.ActivatePlayer(RotSlot);
        }

        _system.UpdateSwitch(_body.room.world.rainCycle, HasInput);

        _slugcatInput = _body.input[0];

        for (int i = _rotInput.Length - 1; i > 0; --i)
        {
            _rotInput[i] = _rotInput[i - 1];
        }

        _rotInput[0] = !HasInput ? default
            : _system.SwitchedFronter == Alter.Slugcat ? _slugcatInput
            : RWInput.PlayerInput(RotSlot);

        if (HasInput && CurrentFronter == Alter.Rot && !IsTransformed)
        {
            _body.mapInput = _rotInput[0];

            if (_rotInput[0].mp && (!ModManager.CoopAvailable || !_body.jollyButtonDown))
            {
                _rotInput[0] = _rotInput[0] with { x = 0, y = 0, analogueDir = Vector2.zero, jmp = false, thrw = false, pckp = false, spec = false };
                _eyesClosed = Math.Max(_eyesClosed, 5);
            }
        }

        Steer();

        if (HasInput)
        {
            if (_system.SwitchedFronter == Alter.Rot)
            {
                _body.input[0] = _rotInput[0];
            }
            else if (LeadsWithoutTentacles)
            {
                _body.input[0] = WithoutHands(_rotInput[0]);
            }
            else if (IsRotLeading)
            {
                _body.input[0] = LegInput();
            }
            else if (IsTentacleWalking)
            {
                _body.input[0] = WithDirection(_slugcatInput, _steering);
            }
        }

        if (!ModManager.MSC && _body.showKarmaFoodRainTime > 0)
        {
            --_body.showKarmaFoodRainTime;
        }

        if (IsTransformed && _body.input[0].mp)
        {
            _body.input[0].mp = false;
            _body.showKarmaFoodRainTime = Math.Max(_body.showKarmaFoodRainTime, 2);
        }
    }

    public void KeepOffClimbables()
    {
        if (!IsRotLeading || LeadsWithoutTentacles)
        {
            return;
        }

        _body.noGrabCounter = Math.Max(_body.noGrabCounter, 2);
        _body.vineGrabDelay = Math.Max(_body.vineGrabDelay, 2);

        if (_body.animation == Player.AnimationIndex.ZeroGPoleGrab)
        {
            _body.animation = Player.AnimationIndex.ZeroGSwim;
        }
        else if (_body.bodyMode == Player.BodyModeIndex.ClimbingOnBeam || _body.animation == Player.AnimationIndex.VineGrab)
        {
            _body.animation = Player.AnimationIndex.None;
            _body.bodyMode = Player.BodyModeIndex.Default;
            _body.vinePos = null;
            _body.vineGrabDelay = Math.Max(_body.vineGrabDelay, 10);
        }
    }

    private void Steer()
    {
        Vector2 direction = HeldDirectionOf(SystemState.IsSlugcatSide(Stage) ? _slugcatInput : _rotInput[0]);

        IsTentacleWalking = HasInput && _activeTentacleCount > 0 && !_body.monkAscension && (IsRotLeading || _rotInput[0].jmp);
        _steering = IsTentacleWalking ? Vector2.ClampMagnitude(direction, 1f) : Vector2.zero;
    }

    private Player.InputPackage LegInput() => WithoutHands(WithDirection(_slugcatInput, _steering)) with { jmp = false, mp = _rotInput[0].mp };

    private static Player.InputPackage WithoutHands(Player.InputPackage input) => input with { pckp = false, thrw = false, spec = false };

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
