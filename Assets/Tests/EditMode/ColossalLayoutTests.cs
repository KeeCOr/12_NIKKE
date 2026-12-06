using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ColossalLayoutTests {
    [Test]
    public void CombatHud_ReservesCentralBattlefieldAndUpperRightEntry() {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
            var canvas = GameObject.Find("Canvas").transform;
            Assert.LessOrEqual(canvas.Find("SquadPanel").GetComponent<RectTransform>().rect.height, 140f);
            Assert.LessOrEqual(canvas.Find("ActionPanel").GetComponent<RectTransform>().rect.height, 140f);
            Assert.LessOrEqual(canvas.Find("BossHpBarPanel").GetComponent<RectTransform>().rect.height, 72f);
            var advisor = canvas.Find("CombatAdvisorPanel").GetComponent<RectTransform>();
            Assert.LessOrEqual(advisor.anchorMax.x, 0.55f, "Advice must leave upper-right enemy entry clear");
        } finally { if (System.Array.Exists(setup, s => s.isActive && s.isLoaded)) EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    [Test]
    public void SquadFormation_FollowsForegroundDiagonalAndSeparatesSilhouettes() {
        for (int i = 1; i < 5; i++) {
            Assert.GreaterOrEqual(GameConfig.SQUAD_SLOT_X[i] - GameConfig.SQUAD_SLOT_X[i-1], 1.35f);
            Assert.Less(GameConfig.SQUAD_SLOT_Y[i], GameConfig.SQUAD_SLOT_Y[i-1]);
        }
    }
}
