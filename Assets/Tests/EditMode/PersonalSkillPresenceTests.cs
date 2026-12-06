using NUnit.Framework;
public class PersonalSkillPresenceTests {
 [Test] public void PersonalSkillsHaveRunScopedController(){Assert.NotNull(typeof(BattleTactics).Assembly.GetType("CombatAbilities"),"Personal skills have no controller yet");}
 [Test] public void RogueliteHasRunScopedSelectionState(){Assert.NotNull(typeof(BattleTactics).Assembly.GetType("RogueRunState"),"Run upgrades have no state yet");}
}
