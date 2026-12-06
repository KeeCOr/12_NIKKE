using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class BossHudSceneTests {
    [Test] public void ActualStatusCellsCanDrawKoreanStateLabels() {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var hud=Object.FindObjectOfType<BossHpBarUI>(true);
        hud.OnBossPartHpChanged(new[]{new BossPartHudState("CORE",100,100,false,false),new BossPartHudState("HEAD",0,100,true,true)});
        var texts=GetPrivateArray<Text>(hud,"partHpTexts");
        foreach(var index in new[]{0,6}){
            Assert.NotNull(texts[index].font);
            texts[index].font.RequestCharactersInTexture("잠금파괴",texts[index].fontSize,FontStyle.Normal);
            foreach(var glyph in "잠금파괴")Assert.IsTrue(texts[index].font.HasCharacter(glyph),"Actual boss status cell font lacks "+glyph);
            Assert.LessOrEqual(texts[index].preferredWidth,texts[index].rectTransform.rect.width+1,"Short Korean state must fit the existing cell.");
        }
    }
    [Test] public void StatusCellsUseShortKoreanStatesAndKeepLivePercent() {
        var root=new GameObject("PartStatusLabelFixture");
        try {
            var hud=root.AddComponent<BossHpBarUI>();
            var texts=new Text[7];
            for(int i=0;i<texts.Length;i++){
                var child=new GameObject("PartText"+i);child.transform.SetParent(root.transform);
                texts[i]=child.AddComponent<Text>();
            }
            typeof(BossHpBarUI).GetField("partHpTexts",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(hud,texts);
            hud.OnBossPartHpChanged(new[]{new BossPartHudState("CORE",100,100,false,false),new BossPartHudState("HEAD",0,100,true,true),new BossPartHudState("CHEST",42,100,true,false)});
            Assert.AreEqual("잠금",texts[6].text);
            Assert.AreEqual("파괴",texts[0].text);
            Assert.AreEqual("42%",texts[5].text);
        } finally {Object.DestroyImmediate(root);}
    }
    [Test]
    public void GameScene_BossHudWiresAllPartHpControls() {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");

        var hud = Object.FindObjectOfType<BossHpBarUI>(true);
        Assert.NotNull(hud, "Game scene must contain BossHpBarUI.");

        var sliders = GetPrivateArray<Slider>(hud, "partHpSliders");
        var texts = GetPrivateArray<Text>(hud, "partHpTexts");

        Assert.That(sliders, Has.Length.EqualTo(7));
        Assert.That(texts, Has.Length.EqualTo(7));
        for (int i = 0; i < 7; i++) {
            Assert.NotNull(sliders[i], $"Missing boss part HP slider at index {i}.");
            Assert.NotNull(texts[i], $"Missing boss part HP text at index {i}.");
        }
    }

    private static T[] GetPrivateArray<T>(BossHpBarUI hud, string fieldName) where T : Object {
        return (T[])typeof(BossHpBarUI)
            .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(hud);
    }
}
