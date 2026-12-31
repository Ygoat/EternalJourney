namespace EternalJourney.InfoPanel;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

/// <summary>
/// 説明欄の1項目（実際に並べて寸法を測る）
/// </summary>
public class InfoEntryViewTest : TestClass
{
    public InfoEntryViewTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 武器選択の説明欄の、中身の幅（px）
    /// </summary>
    private const float WIDTH = 616f;

    /// <summary>
    /// どの武器でも、枠の位置と大きさが同じで、欄からはみ出さない
    /// </summary>
    [Test]
    public async Task EveryWeaponUsesTheSameFrames()
    {
        var holder = new Control { Theme = GD.Load<Theme>("res://assets/theme/GameTheme.tres") };
        TestScene.AddChild(holder);
        var column = new VBoxContainer { Size = new Vector2(WIDTH, 0f) };
        holder.AddChild(column);
        PackedScene scene = GD.Load<PackedScene>("res://src/info_panel/InfoEntryView.tscn");
        var views = new List<(string Name, InfoEntryView View)>();
        foreach (WeaponDefinition def in WeaponCatalog.All)
        {
            var view = scene.Instantiate<InfoEntryView>();
            view.Apply(EquipmentInfo.Weapon(def, "SET / 左上", 5), compact: true);
            column.AddChild(view);
            views.Add((def.Name, view));
        }
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);

        column.Size.X.ShouldBe(WIDTH);
        Rect2[] expected = Frames(views[0].View);
        expected.Length.ShouldBe(5);
        foreach ((string name, InfoEntryView view) in views)
        {
            view.Size.ShouldBe(views[0].View.Size, name);
            Frames(view).ShouldBe(expected, name);
        }
        holder.Free();
    }

    private static Rect2[] Frames(InfoEntryView view) => view.GetNode("%Table").GetChildren().OfType<HBoxContainer>()
        .SelectMany(row => row.GetChildren().OfType<PanelContainer>().Select(chip => new Rect2(row.Position + chip.Position, chip.Size)))
        .ToArray();
}
