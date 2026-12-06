using NUnit.Framework;
public class CombatFeedbackTests {
    [Test] public void RestartClearsBothFeedbackEventSubscriptions() {
        int hits=0,bombs=0; GameEvents.OnCombatHit += p=>hits++; GameEvents.OnBombActivated += p=>bombs++;
        GameEvents.ClearAllListeners(); GameEvents.RaiseCombatHit(UnityEngine.Vector3.zero); GameEvents.RaiseBombActivated(UnityEngine.Vector2.zero);
        Assert.AreEqual(0,hits); Assert.AreEqual(0,bombs);
    }
    [Test] public void RealCombatFeedbackLayerExists() {
        Assert.NotNull(typeof(SquadMemberController).Assembly.GetType("CombatFeedback"), "Real combat impact/skill feedback is missing");
    }
}

