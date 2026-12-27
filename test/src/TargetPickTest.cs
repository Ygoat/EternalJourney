namespace EternalJourney.Ship;

using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class TargetPickTest : TestClass
{
    public TargetPickTest(Node testScene) : base(testScene) { }

    [Test]
    public void ShipSceneHasEightHiddenMarkersAndPicksNearest()
    {
        var ship = GD.Load<PackedScene>("res://src/ship/Ship.tscn").Instantiate<Node2D>();
        var parent = ship.GetNode<Node2D>("TargetMarkers");
        Marker2D[] markers = parent.GetChildren().OfType<Marker2D>().ToArray();

        parent.Visible.ShouldBeFalse();
        markers.Length.ShouldBe(8);
        Vector2[] points = markers.Select(marker => marker.Position).ToArray();
        foreach ((Vector2 from, string expected) in new[]
        {
            (new Vector2(-400, -600), "TopLeft"), (new Vector2(0, -600), "Top"), (new Vector2(400, -600), "TopRight"),
            (new Vector2(500, 0), "Right"), (new Vector2(400, 600), "BottomRight"), (new Vector2(0, 600), "Bottom"),
            (new Vector2(-400, 600), "BottomLeft"), (new Vector2(-500, 0), "Left"),
        })
        {
            ((string)markers[TargetPick.NearestIndex(from, points)].Name).ShouldBe(expected);
        }
        ship.Free();
    }
}
