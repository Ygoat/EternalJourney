namespace EternalJourney.Cores.Models.Ui;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.SelectUI.State;
using Godot;
using Shouldly;

public class TileSheetTest : TestClass
{
    public TileSheetTest(Node testScene) : base(testScene) { }

    [Test]
    public void LongNamesBreakWhereTheScriptChanges()
    {
        TileSheet.BreakName("貫通レーザー", 5).ShouldBe("貫通\nレーザー");
        TileSheet.BreakName("クラスター弾", 5).ShouldBe("クラスター\n弾");
        TileSheet.BreakName("ガトリング", 5).ShouldBe("ガトリング");
    }

    /// <summary>
    /// どの武器の名前も、タイルの幅に入る行に分けられる
    /// </summary>
    [Test]
    public void EveryWeaponNameFitsInTheTile() =>
        WeaponCatalog.All
            .SelectMany(w => TileSheet.BreakName(w.Name, SelectWeaponUILogic.TILE_NAME_CHARS).Split('\n'))
            .ShouldAllBe(line => line.Length <= SelectWeaponUILogic.TILE_NAME_CHARS);

    [Test]
    public void ShowCountsSelectionPerTab()
    {
        TileSheet sheet = TileSheet.Create(new List<int> { 0, 0, 1 }, new List<int> { 0, 1 }, i => i, i => $"T{i}", i => new TileView($"{i}", ""));
        TabView view = sheet.Show(1, i => i == 0 ? 2 : 0);
        string.Join("/", view.Labels).ShouldBe("T0 2/T1");
        string.Join("/", view.Visible).ShouldBe("False/False/True");
        view.Marks.ShouldAllBe(mark => mark == MarkTone.None);

        // 相性のよいタイルが入っているタブにも印が付く（効かない印は出さない）
        TabView marked = sheet.Show(0, _ => 0, new[] { new TileMark(MarkTone.Weak), default, new TileMark(MarkTone.Shatter, "粉砕") });
        marked.Marks.ShouldBe(new[] { MarkTone.None, MarkTone.Shatter });
    }
}
