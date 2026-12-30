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
        TabView view = sheet.Show(new TilePlace(1), i => i == 0 ? 2 : 0);
        string.Join("/", view.Labels).ShouldBe("T0 2/T1");
        string.Join("/", view.Visible).ShouldBe("False/False/True");
        view.Marks.ShouldAllBe(mark => mark == MarkTone.None);

        // 相性のよいタイルが入っているタブにも印が付く（効かない印は出さない）
        TabView marked = sheet.Show(default, _ => 0, new[] { new TileMark(MarkTone.Weak), default, new TileMark(MarkTone.Detonation, "粉砕") });
        marked.Marks.ShouldBe(new[] { MarkTone.None, MarkTone.Detonation });
    }

    /// <summary>
    /// 1ページに入りきらない分は次のページへ送り、端まで来たら反対の端へ回る
    /// </summary>
    [Test]
    public void PagesSplitAndWrapAround()
    {
        int[] groups = Enumerable.Repeat(0, TileSheet.PER_PAGE + 2).Append(1).ToArray();
        TileSheet sheet = TileSheet.Create(groups, new List<int> { 0, 1 }, i => i, i => $"T{i}", i => new TileView($"{i}", ""));
        sheet.PagesOf(0).ShouldBe(2);
        sheet.PagesOf(1).ShouldBe(1);
        sheet.PlaceOf(TileSheet.PER_PAGE).ShouldBe(new TilePlace(0, 1));
        sheet.PlaceOf(groups.Length - 1).ShouldBe(new TilePlace(1, 0));

        TabView view = sheet.Show(new TilePlace(0, 1), _ => 0);
        view.Visible.Count(visible => visible).ShouldBe(2);
        view.Page.ShouldBe(1);
        view.Pages.ShouldBe(2);

        sheet.Turn(new TilePlace(0, 1), 1).Page.ShouldBe(0);
        sheet.Turn(new TilePlace(0, 0), -1).Page.ShouldBe(1);
        sheet.Turn(new TilePlace(1, 0), 1).Page.ShouldBe(0);
    }
}
