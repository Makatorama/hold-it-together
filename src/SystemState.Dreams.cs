namespace HoldItTogether;

internal partial class SystemState
{
    private int _dueDreams;

    private int _seenDreams;

    public Dream? DueDream => Dream.All.FirstOrDefault(dream => dream.IsAvailable && (_dueDreams & dream.Bit) != 0);

    public void MarkDreamSeen(Dream dream)
    {
        _dueDreams &= ~dream.Bit;
        _seenDreams |= dream.Bit;
    }

    private void MarkDreamDue(Dream dream)
    {
        if ((_seenDreams & dream.Bit) == 0)
        {
            _dueDreams |= dream.Bit;
        }
    }
}
