using RWCustom;

namespace HoldItTogether;

internal static class DialogueHooks
{
    private const string UntransformedMarker = "HoldItTogetherUntransformed";

    private const string TransformedMarker = "HoldItTogetherTransformed";

    private const string EndMarker = "HoldItTogetherEnd";

    public static void Apply()
    {
        On.Conversation.LoadEventsFromFile_int_Name_bool_int += On_Conversation_LoadEventsFromFile;
    }

    public static void Undo()
    {
        On.Conversation.LoadEventsFromFile_int_Name_bool_int -= On_Conversation_LoadEventsFromFile;
    }

    private static void On_Conversation_LoadEventsFromFile(On.Conversation.orig_LoadEventsFromFile_int_Name_bool_int orig, Conversation self, int fileName, SlugcatStats.Name saveFile, bool oneRandomLine, int randomSeed)
    {
        int start = self.events.Count;

        orig(self, fileName, saveFile, oneRandomLine, randomSeed);

        List<Conversation.DialogueEvent> kept = KeepBranch(self.events.Skip(start), Custom.rainWorld.processManager.currentMainLoop is RainWorldGame game && SystemState.Of(game) is { IsTransformed: true });

        self.events.RemoveRange(start, self.events.Count - start);
        self.events.AddRange(kept);
    }

    private static List<Conversation.DialogueEvent> KeepBranch(IEnumerable<Conversation.DialogueEvent> events, bool isTransformed)
    {
        List<Conversation.DialogueEvent> kept = [];
        bool isKept = true;

        foreach (var dialogueEvent in events)
        {
            string? marker = (dialogueEvent as Conversation.SpecialEvent)?.eventName;

            if (marker == UntransformedMarker)
            {
                isKept = !isTransformed;
            }
            else if (marker == TransformedMarker)
            {
                isKept = isTransformed;
            }
            else if (marker == EndMarker)
            {
                isKept = true;
            }
            else if (isKept)
            {
                kept.Add(dialogueEvent);
            }
        }

        return kept;
    }
}
