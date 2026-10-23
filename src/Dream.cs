using Menu;
using MoreSlugcats;
using UnityEngine;
using Watcher;

namespace HoldItTogether;

internal class Dream
{
    public const int Length = 10 * 40;

    public static readonly Dream Stars = new(0, "WSSR_PORTHOLES", "WSSR", 2, needsWatcher: true);

    public static readonly Dream RotWorms = new(1, "WRSA_PRINCE03", "WRSA", 0, needsWatcher: true);

    public static readonly Dream Can = new(2, "Chal_AI", null, 0, needsWatcher: false);

    public static readonly Dream[] All = [Stars, RotWorms, Can];

    private readonly DreamsState.DreamID _id;

    private readonly string? _regionName;

    private readonly bool _needsWatcher;

    private Dream(int index, string roomName, string? regionName, int camera, bool needsWatcher)
    {
        Bit = 1 << index;
        _id = new DreamsState.DreamID($"HoldItTogether.{roomName}", true);
        RoomName = roomName;
        _regionName = regionName;
        Camera = camera;
        _needsWatcher = needsWatcher;
    }

    public static Dream? Pending { get; set; }

    public static SlugcatStats.Name? Dreamer { get; private set; }

    public int Bit { get; }

    public string RoomName { get; }

    public int Camera { get; }

    public bool IsAvailable => ModManager.MSC && (!_needsWatcher || ModManager.Watcher);

    private static PlacedObject.Type[] PrinceRoomParts => field ??= [PlacedObject.Type.FloatingDebris, WatcherEnums.PlacedObjectType.PrinceBulb, PlacedObject.Type.Corruption, PlacedObject.Type.PassiveCorruption, PlacedObject.Type.CorruptionDarkness, PlacedObject.Type.CorruptionTube, PlacedObject.Type.GooDrips];

    private int Number => _id.Index - MoreSlugcatsEnums.DreamID.ArtificerFamilyA.Index;

    public static Dream? Of(RainWorldGame game) => game.wasAnArtificerDream ? Of(game.manager.artificerDreamNumber) : null;

    public static Dream? Of(int number) => All.FirstOrDefault(dream => dream.Number == number);

    public static void End(RainWorldGame game, SlugcatStats.Name dreamer)
    {
        List<AbstractCreature> players = [.. game.session.Players];

        game.manager.artificerDreamNumber = -1;
        game.manager.menuSetup.startGameCondition = ProcessManager.MenuSetup.StoryGameInitCondition.Load;
        game.session = new StoryGameSession(dreamer, game)
        {
            Players = players
        };
        game.manager.musicPlayer?.FadeOutAllSongs(20f);
        game.manager.RequestMainProcessSwitch(ProcessManager.ProcessID.SleepScreen, 10f);
    }

    public void Start(ProcessManager manager, KarmaLadderScreen.SleepDeathScreenDataPackage package)
    {
        Pending = null;
        Dreamer = package.saveState.saveStateNumber;
        manager.dataBeforeArtificerDream = package;
        manager.artificerDreamNumber = Number;
        manager.menuSetup.startGameCondition = ProcessManager.MenuSetup.StoryGameInitCondition.New;
        manager.RequestMainProcessSwitch(ProcessManager.ProcessID.Game);
    }

    public void Prepare(Room room)
    {
        if (this == Can)
        {
            room.roomSettings = new RoomSettings("Challenge70", null, false, false, room.game.TimelinePoint, room.game);

            return;
        }

        room.roomSettings.FindParent(room.game.overWorld.GetRegion(_regionName, false));

        if (this == Stars)
        {
            room.roomSettings.effects.Add(new RoomSettings.RoomEffect(WatcherEnums.RoomEffectType.OuterRimView, 1f, false));
        }
        else if (this == RotWorms)
        {
            room.roomSettings.pal = 24;
            room.roomSettings.fadePalette = null;
            room.roomSettings.effects.Clear();
            room.roomSettings.effects.Add(new RoomSettings.RoomEffect(RoomSettings.RoomEffect.Type.ZeroGSpecks, 1f, false));
            room.roomSettings.effects.Add(new RoomSettings.RoomEffect(WatcherEnums.RoomEffectType.FlowerWind, 0f, false) { extraAmounts = [0.444f, 0.848f] });
            room.roomSettings.placedObjects.RemoveAll(placedObject => PrinceRoomParts.Contains(placedObject.type));

            foreach (var placedObject in room.roomSettings.placedObjects)
            {
                if (placedObject.type == WatcherEnums.PlacedObjectType.KarmaFlowerPatch)
                {
                    placedObject.active = true;
                }
            }
        }
    }

    public void Decorate(Room room)
    {
        if (this == Stars)
        {
            Vector2 center = room.cameraPositions[Camera] + room.game.rainWorld.screenSize / 2f;
            RoomSettings princeRoom = new(RotWorms.RoomName, room.game.overWorld.GetRegion(RotWorms._regionName, false), false, false, room.game.TimelinePoint, room.game);

            foreach (var placedObject in princeRoom.placedObjects)
            {
                if (placedObject.data is FloatingDebrisData { type: "Stardust" } data)
                {
                    placedObject.pos = center;

                    if (FloatingDebris.TrySpawnFloatingDebris(room, placedObject) is { } stardust)
                    {
                        room.AddObject(stardust);
                        data.obj = stardust;
                    }
                }
            }
        }
        else if (this == RotWorms)
        {
            RotWormScene scene = new(room);

            scene.elements.RemoveAll(element => element is RotWormScene.PebbsGrid);

            foreach (var element in scene.elements)
            {
                if (element is RotWorm worm)
                {
                    worm.volumeConfigs = [new RotWorm.RotWormVolumeConfig(RoomName, Camera, 0.5f)];
                }
            }

            room.AddObject(scene);
        }

        room.AddObject(new DreamScene(this));
    }
}
