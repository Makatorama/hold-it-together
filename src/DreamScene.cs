namespace HoldItTogether;

internal class DreamScene(Dream dream) : UpdatableAndDeletable
{
    private int _time;

    public override void Update(bool eu)
    {
        base.Update(eu);

        if (_time == 0)
        {
            RoomCamera camera = room.game.cameras[0];

            camera.followAbstractCreature = null;
            camera.MoveCamera(dream.Camera);
        }

        ++_time;

        if (_time == Dream.Length)
        {
            room.game.ArtificerDreamEnd();
        }
    }
}
