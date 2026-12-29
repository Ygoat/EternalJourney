namespace EternalJourney.Weapon.Laser;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class BranchTargetsTest : TestClass
{
    public BranchTargetsTest(Node testScene) : base(testScene) { }

    private static readonly int[] NearestTwo = { 1, 3 };

    private static readonly int[] AllInRange = { 1, 3, 0 };

    [Test]
    public void PicksTheNearestTargetsInRange()
    {
        var candidates = new[] { new Vector2(150f, 0f), new Vector2(0f, 40f), new Vector2(500f, 0f), new Vector2(-80f, 0f) };

        BranchTargets.Pick(Vector2.Zero, candidates, 170f, 2).ShouldBe(NearestTwo);
        BranchTargets.Pick(Vector2.Zero, candidates, 170f, 9).ShouldBe(AllInRange);
        BranchTargets.Pick(Vector2.Zero, System.Array.Empty<Vector2>(), 170f, 2).ShouldBeEmpty();
    }
}
