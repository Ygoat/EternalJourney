namespace EternalJourney.UiFx;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using Godot;
using Shouldly;

public class PixelIconsTest : TestClass
{
    public PixelIconsTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 何度作っても、元の絵も、できた絵も大きくなっていかない（元の絵を直接大きくすると、作るたびにメモリが4倍になる）
    /// </summary>
    [Test]
    public void EnlargingNeverTouchesTheOriginal()
    {
        foreach (string path in Paths())
        {
            Vector2I size = GD.Load<Texture2D>(path).GetImage().GetSize();
            for (int i = 0; i < 3; i++)
            {
                PixelIcons.Load(path, 2).GetSize().ShouldBe((Vector2)size * 2f, path);
                PixelIcons.Load(path, 2, 200).GetHeight().ShouldBe(200, path);
            }
            GD.Load<Texture2D>(path).GetImage().GetSize().ShouldBe(size, path);
        }
    }

    private static string[] Paths() => new[]
    {
        "res://assets/icons/ui/menu.tres",
        CrewCatalog.Commanders[0].IconPath,
    };
}
