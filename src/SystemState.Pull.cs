namespace HoldItTogether;

internal partial class SystemState
{
    private int _watcherPull;

    private int _hunterPull;

    private bool _isReinforced;

    private int _rotSpreads;

    private int _weaverEncounters;

    private bool _lastCarryingRot;

    private bool _lastPrinceMet;

    private int _sealedRooms = -1;

    private int _remainingRegions = -1;

    public void UpdatePull(StoryGameSession session)
    {
        MiscWorldSaveData misc = session.saveState.miscWorldSaveData;
        int sealedRooms = misc.roomsSealedByWeaverAbility.Count + misc.roomsSealedByVoidWeaver.Count;
        int change = misc.numberOfSentientRotSpreads - _rotSpreads - (misc.numberOfVoidWeaverEncounters - _weaverEncounters) * 4;

        if (misc.hasVoidWeaverAbility && sealedRooms != _sealedRooms)
        {
            int remainingRegions = session.saveState.RoomsWithWarpsRemainingToBeSealed(true).Select(room => room.Split('_')[0]).Distinct().Count();

            if (_remainingRegions >= 0)
            {
                change -= (_remainingRegions - remainingRegions) * 4;
            }

            _sealedRooms = sealedRooms;
            _remainingRegions = remainingRegions;
        }

        if (session.pendingSentientRotInfectionFromWarp && !_lastCarryingRot)
        {
            change += 2;
        }

        if (session.princeEncounteredThisCycle && !_lastPrinceMet)
        {
            change += 4;
        }

        _rotSpreads = misc.numberOfSentientRotSpreads;
        _weaverEncounters = misc.numberOfVoidWeaverEncounters;
        _lastCarryingRot = session.pendingSentientRotInfectionFromWarp;
        _lastPrinceMet = session.princeEncounteredThisCycle;
        _isReinforced = session.saveState.deathPersistentSaveData.reinforcedKarma;
        _watcherPull = _isReinforced ? 0 : _watcherPull + change;
    }

    private void StartPull(StoryGameSession session)
    {
        SaveState saveState = session.saveState;

        _rotSpreads = saveState.miscWorldSaveData.numberOfSentientRotSpreads;
        _weaverEncounters = saveState.miscWorldSaveData.numberOfVoidWeaverEncounters;
        _hunterPull = session.RedIsOutOfCycles ? saveState.cycleNumber - RedsIllness.RedsCycles(saveState.RedExtraCycles) + 1 : 0;
        _isReinforced = saveState.deathPersistentSaveData.reinforcedKarma;
    }
}
