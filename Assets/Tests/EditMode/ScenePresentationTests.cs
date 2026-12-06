using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class ScenePresentationTests {
    [Test]
    public void ResultScene_WiresOutcomeReasonAndNextActionToVisibleText() {
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/Result.unity");
            var ui=Object.FindObjectOfType<ResultUI>();
            var so=new SerializedObject(ui);
            foreach(var field in new[]{"reasonText","nextAdjustmentText"}) {
                var text=so.FindProperty(field).objectReferenceValue as Text;
                Assert.That(text,Is.Not.Null,field+" must be wired in the delivered scene");
                Assert.That(text.gameObject.activeInHierarchy,Is.True);
                Assert.That(text.rectTransform.rect.height,Is.GreaterThan(text.fontSize*2));
            }
            var panel=ui.transform.Find("CenterPanel");
            var next=panel.Find("NextAdjustmentText").GetComponent<RectTransform>();
            var retry=panel.Find("RetryBtn").GetComponent<RectTransform>();
            var corners=new Vector3[4];next.GetWorldCorners(corners);float bottom=corners[0].y;
            retry.GetWorldCorners(corners);Assert.That(bottom,Is.GreaterThan(corners[1].y),"next action must sit above retry");
        } finally {
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
    [Test]
    public void CombatScene_AirstrikeHasVisibleIconWithoutBlockingTheButton() {
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
            var root=GameObject.Find("Canvas").transform;
            var button=root.Find("ActionPanel/BombBtn").GetComponent<Button>();
            var icon=button.transform.Find("AirstrikeIcon").GetComponent<Image>();
            Assert.That(icon.sprite,Is.Not.Null);
            Assert.That(icon.raycastTarget,Is.False);
            Assert.That(button.gameObject.activeInHierarchy,Is.True);
            Assert.That(root.GetComponent<UIManager>(),Is.Not.Null);
        } finally {
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
