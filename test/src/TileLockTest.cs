namespace EternalJourney.UiFx;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class TileLockTest : TestClass
{
    public TileLockTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 未解放の区画は戸が閉まって鍵が付き、解放すると元に戻る
    /// </summary>
    [Test]
    public void LockedBaysCloseTheirShutter()
    {
        var button = new Button { ThemeTypeVariation = "BayButton" };
        TileLock.Apply(button, true);
        TileLock.Apply(button, true);
        button.ThemeTypeVariation.ShouldBe(new StringName("BayShutter"));
        button.GetChildCount().ShouldBe(1);

        TileLock.Apply(button, false);
        button.ThemeTypeVariation.ShouldBe(new StringName("BayButton"));
        button.GetChildCount().ShouldBe(0);
        button.HasThemeColorOverride("font_color").ShouldBeFalse();
        button.Free();
    }

    /// <summary>
    /// 選択画面で使う見た目が、テーマにそろっている
    /// </summary>
    [Test]
    public void ThemeHasEveryBayStyle()
    {
        Theme theme = GD.Load<Theme>("res://assets/theme/GameTheme.tres");
        foreach (string style in new[] { "BayButton", "BayShutter", "BayTab" })
        {
            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            {
                theme.HasStylebox(state, style).ShouldBeTrue($"{style}/{state}");
            }
        }
        theme.HasStylebox("panel", "BayRack").ShouldBeTrue();
        theme.HasStylebox("panel", "BayDeck").ShouldBeTrue();
        // 枠が配置の外へはみ出すと、画面端や隣との余白がなくなる
        foreach (string frame in new[] { "BayRack", "BayDeck" })
        {
            var box = (StyleBoxTexture)theme.GetStylebox("panel", frame);
            foreach (Side side in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
            {
                box.GetExpandMargin(side).ShouldBe(0f);
                box.GetContentMargin(side).ShouldBeGreaterThanOrEqualTo(20f);
            }
        }
    }
}
