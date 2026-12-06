using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RunRestartTests {
    [Test]
    public void LoadingANewBattleAfterVictory_AllowsASecondOutcome() {
        var go=new GameObject("RestartRegression");
        var manager=go.AddComponent<GameManager>();
        var type=typeof(GameManager);
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        try {
            var reset=type.GetMethod("HandleSceneLoaded",Private);
            // Use the actual named Game scene so the production scene-loaded condition is exercised.
            var game=SceneManager.GetSceneByName("Game");
            bool created=!game.IsValid();
            if(created) game=SceneManager.CreateScene("Game");
            try {
                reset.Invoke(manager,new object[]{game,LoadSceneMode.Single});
                var end=type.GetMethod("EndGame",Private);
                var first=(IEnumerator)end.Invoke(manager,new object[]{GameManager.GameState.Win,.8f});
                Assert.That(first.MoveNext(),Is.True);
                Assert.That(manager.State,Is.EqualTo(GameManager.GameState.Win));
                reset.Invoke(manager,new object[]{game,LoadSceneMode.Single});
                Assert.That(manager.State,Is.EqualTo(GameManager.GameState.Playing));
                Assert.That(type.GetField("_endingGame",Private).GetValue(manager),Is.EqualTo(false));
                Assert.That(type.GetField("_deadMemberCount",Private).GetValue(manager),Is.EqualTo(0));
                var second=(IEnumerator)end.Invoke(manager,new object[]{GameManager.GameState.Lose,1.2f});
                Assert.That(second.MoveNext(),Is.True);
                Assert.That(manager.State,Is.EqualTo(GameManager.GameState.Lose));
            } finally {if(created) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(game,true);}
        } finally {Object.DestroyImmediate(go);}
    }
}
