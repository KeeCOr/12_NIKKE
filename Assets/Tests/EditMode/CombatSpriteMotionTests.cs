using System;
using NUnit.Framework;
public class CombatSpriteMotionTests {
    [Test] public void VisualAnimationLayerExists() {
        Assert.NotNull(typeof(SquadMemberController).Assembly.GetType("CombatSpriteMotion"), "Independent sprite animation layer is missing");
    }
}
