using Menu.Remix.MixedUI;
using Menu.Remix.MixedUI.ValueTypes;
using MoreSlugcats;
using UnityEngine;

namespace HoldItTogether;

internal class RemixMenu : OptionInterface
{
    private const float CanvasSize = 600f;

    private const float Padding = 30f;

    private const float Spacing = 30f;

    private const int Columns = 3;

    private const float ColumnWidth = (CanvasSize - Padding * 2) / Columns;

    public static readonly RemixMenu Instance = new();

    private RemixMenu() => Config.Bind(this);

    public override void Initialize()
    {
        base.Initialize();

        OpTab slugcatTab = new(this, Translation.Of("Slugcats"));
        OpTab otherTab = new(this, Translation.Of("Other"));

        Tabs = [slugcatTab, otherTab];

        SlugcatStats.Name[] slugcats = [.. ExtEnum<SlugcatStats.Name>.values.entries
            .Select(entry => new SlugcatStats.Name(entry))
            .Where(name => !SlugcatStats.HiddenOrUnplayableSlugcat(name) || name == MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel)];
        string[] ids = [.. slugcats.Select(slugcat => slugcat.value)];
        string slugcatDescription = Translation.Of("Applies the mod when playing as this slugcat");

        OpTextBox slugcatStore = new(Config.RotSlugcats, Vector2.zero, 30f) { maxLength = 1000 };
        string[] rotIds = Config.IdsOf(slugcatStore.value);

        slugcatTab.AddItems(slugcatStore);
        slugcatStore.Hide();

        int rows = (slugcats.Length + Columns - 1) / Columns;
        float height = rows * Spacing + 20f;
        IHoldUIelements holder = height > CanvasSize ? new OpScrollBox(slugcatTab, height) : slugcatTab;

        for (int i = 0; i < slugcats.Length; ++i)
        {
            string id = ids[i];
            Vector2 position = new(Padding + ColumnWidth * (i % Columns), holder.CanvasSize.y - Spacing * (i / Columns + 1) - 10f);
            OpCheckBox checkBox = new(config.Bind("_Rot" + i, rotIds.Contains(id)), position) { description = slugcatDescription };

            checkBox.OnValueUpdate += (_, _, _) => SetRot(slugcatStore, ids, id, checkBox.GetValueBool());
            slugcatStore.OnValueUpdate += (_, value, _) => checkBox.SetValueBool(Config.IdsOf(value).Contains(id));
            holder.AddItems(
                checkBox,
                new OpLabel(position + new Vector2(Spacing, 0f), new Vector2(ColumnWidth - Spacing, 24f), Translation.Of(SlugcatStats.getSlugcatName(slugcats[i])), FLabelAlignment.Left) { description = slugcatDescription }
            );
        }

        string colorDescription = Translation.Of("Uses custom colors for the rot");

        otherTab.AddItems(
            new OpLabel(new Vector2(Padding, 560f), new Vector2(120f, 30f), Translation.Of("Hallucination volume"), FLabelAlignment.Left),
            new OpFloatSlider(Config.HallucinationVolume, new Vector2(Padding + 120f, 560f), (int)(CanvasSize - Padding * 2 - 120f), 2) { description = Translation.Of("Changes the volume of the hallucination") },
            new OpCheckBox(Config.CustomRotColors, new Vector2(Padding, 525f)) { description = colorDescription },
            new OpLabel(new Vector2(Padding + Spacing, 525f), new Vector2(CanvasSize - Padding * 2 - Spacing, 24f), Translation.Of("Custom rot colors"), FLabelAlignment.Left) { description = colorDescription },
            new OpLabel(new Vector2(Padding, 490f), new Vector2(150f, 24f), Translation.Of("Rot body"), FLabelAlignment.Left) { description = Translation.Of("Colors the rot's body") },
            new OpColorPicker(Config.RotBodyColor, new Vector2(Padding, 335f)),
            new OpLabel(new Vector2(Padding + Spacing + 150f, 490f), new Vector2(150f, 24f), Translation.Of("Rot eyes"), FLabelAlignment.Left) { description = Translation.Of("Colors the rot's eyes") },
            new OpColorPicker(Config.RotEyeColor, new Vector2(Padding + Spacing + 150f, 335f))
        );
    }

    private static void SetRot(OpTextBox slugcatStore, string[] ids, string id, bool hasRot)
    {
        HashSet<string> rotIds = [.. Config.IdsOf(slugcatStore.value)];

        if (hasRot)
        {
            rotIds.Add(id);
        }
        else
        {
            rotIds.Remove(id);
        }

        slugcatStore.value = string.Join(",", ids.Where(rotIds.Contains).Concat(rotIds.Except(ids)));
    }
}
