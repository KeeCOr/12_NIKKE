using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MapViewTests {
    [Test] public void BarricadesUseOneIndustrialDamageFamily() {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var terrain=Object.FindObjectOfType<TerrainManager>(); var so=new SerializedObject(terrain);
        foreach(string field in new[]{"barricadeSprites","roadBlockSprites"}) {
            var states=so.FindProperty(field); Assert.AreEqual(3,states.arraySize);
            string[] suffix={"intact","damaged","critical"};
            for(int i=0;i<3;i++) {
                var sprite=states.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
                Assert.That(sprite.name,Is.EqualTo("industrial_"+suffix[i]));
                Assert.That(sprite.pivot.y,Is.EqualTo(0).Within(.1f));
            }
        }
    }
    [Test] public void CombatMapUsesDiagonalBackgroundAndGroundedProps() {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var background=GameObject.Find("Background").GetComponent<SpriteRenderer>();
        Assert.That(AssetDatabase.GetAssetPath(background.sprite),Is.EqualTo("Assets/Resources/UI/Campaign/bg_command.png"));
        Assert.That(background.sprite,Is.SameAs(Resources.Load<CampaignRoster>("Campaign/Roster").battlefield),"Battle and campaign share the one retained diagonal background");
        Assert.That(background.sprite.pixelsPerUnit,Is.EqualTo(100));
        Assert.That(background.sprite.pivot.x/background.sprite.rect.width,Is.EqualTo(.5f).Within(.001f));
        Assert.That(background.sprite.pivot.y/background.sprite.rect.height,Is.EqualTo(.5f).Within(.001f));
        foreach(var sr in GameObject.Find("Terrain").GetComponentsInChildren<SpriteRenderer>()) {
            Assert.That(sr.sprite.pivot.y,Is.EqualTo(0).Within(.1f),sr.name+" needs a floor pivot");
            Assert.Greater(sr.transform.localScale.x,0);
        }
        Assert.NotNull(typeof(BossController).Assembly.GetType("TerrainContactShadows"));
        Assert.AreEqual(new Vector3(8.5f,3.42f,0),GameObject.Find("RoadBlock0").transform.position);
        Assert.AreEqual(new Vector3(7.1f,3.04f,0),GameObject.Find("Barricade2").transform.position);
    }
    [Test] public void MapKeepsAllExistingSpawnLanes() {
        var map=AssetDatabase.LoadAssetAtPath<MapConfigSO>("Assets/Configs/MapConfig.asset");
        Assert.AreEqual(3,map.spawnZones.Length);
        Assert.AreEqual(11.8f,map.spawnZones[0].xMin); Assert.AreEqual(3.05f,map.spawnZones[0].yMin);
        Assert.AreEqual(13.5f,map.spawnZones[2].xMax); Assert.AreEqual(5.75f,map.spawnZones[2].yMax);
        Assert.AreEqual(1.3f,map.destX); Assert.AreEqual(.64f,map.destY);
    }
}
