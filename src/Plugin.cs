using System.Security.Permissions;
using BepInEx;
using MonoMod.Cil;
using UnityEngine;

#pragma warning disable CS0618
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace HoldItTogether;

[BepInPlugin(GUID, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string GUID = "pjhgamma.holdittogether";

    public const string Name = "Hold It Together";

    public const string Version = "0.1.0";

    public static void LogNotPatched(ILCursor c) => Debug.LogError($"[{Name}] {c.Method.FullName} was not patched");

    private void OnEnable()
    {
        RotHooks.Apply();
        FoodHooks.Apply();
        ViewHooks.Apply();
        StageHooks.Apply();
        EndingHooks.Apply();
        DreamHooks.Apply();
        VoidSeaHooks.Apply();
        DialogueHooks.Apply();
    }

    private void OnDisable()
    {
        RotHooks.Undo();
        FoodHooks.Undo();
        ViewHooks.Undo();
        StageHooks.Undo();
        EndingHooks.Undo();
        DreamHooks.Undo();
        VoidSeaHooks.Undo();
        DialogueHooks.Undo();
    }
}
