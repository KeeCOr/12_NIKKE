using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MapGroundingPlayTests {
    [UnityTearDown] public IEnumerator Clean() { SceneManager.LoadScene("Result"); yield return null; }
    [UnityTest] public IEnumerator BarricadeDamageKeepsIndustrialFamilyAndFootprint() {
        SceneManager.LoadScene("Game"); yield return new WaitForSeconds(.15f);
        var manager=Object.FindObjectOfType<TerrainManager>();
        var sr=GameObject.Find("Barricade0").GetComponent<SpriteRenderer>();
        var root=sr.transform.position; float width=sr.bounds.size.x;
        Assert.AreEqual("industrial_intact",sr.sprite.name); Capture("barrier-intact");
        manager.MinionDamage(root,140); yield return null;
        Assert.AreEqual("industrial_damaged",sr.sprite.name);
        Assert.AreEqual(width,sr.bounds.size.x,.01f); Assert.AreEqual(root.y,sr.bounds.min.y,.01f); Capture("barrier-damaged");
        manager.MinionDamage(root,70); yield return null;
        Assert.AreEqual("industrial_critical",sr.sprite.name);
        Assert.AreEqual(width,sr.bounds.size.x,.01f); Assert.AreEqual(root.y,sr.bounds.min.y,.01f); Capture("barrier-critical");
        var road=GameObject.Find("RoadBlock0").GetComponent<SpriteRenderer>();
        manager.BossSmashBlock(new TerrainBlock {position=road.transform.position},150);
        Assert.AreEqual("industrial_damaged",road.sprite.name);
        manager.MinionDamage(root,1000); yield return null; yield return null;
        Assert.IsFalse(sr.enabled);
        Assert.IsFalse(GameObject.Find("Terrain").transform.Find("ContactShadow_Barricade0").GetComponent<SpriteRenderer>().enabled);
        Assert.AreEqual(root,sr.transform.position);
    }
    static void Capture(string name) {
        var dir=System.Environment.GetEnvironmentVariable("SVM_CAPTURE_DIR");
        if(string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var camera=Camera.main; var oldTarget=camera.targetTexture; var target=new RenderTexture(1280,720,24); camera.targetTexture=target;
        camera.GetComponent<BattlefieldCameraFrame>().Fit();
        var canvas=GameObject.Find("Canvas").GetComponent<Canvas>(); var mode=canvas.renderMode; var oldCamera=canvas.worldCamera; var distance=canvas.planeDistance;
        canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
        Canvas.ForceUpdateCanvases(); camera.Render(); var active=RenderTexture.active; RenderTexture.active=target;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
        System.IO.Directory.CreateDirectory(dir); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),image.EncodeToPNG());
        RenderTexture.active=active; camera.targetTexture=oldTarget; canvas.renderMode=mode; canvas.worldCamera=oldCamera; canvas.planeDistance=distance;
        target.Release(); Object.Destroy(target); Object.Destroy(image);
    }
    [UnityTest] public IEnumerator ContactShadowTracksActualPropWithoutChangingItsTargetPosition() {
        SceneManager.LoadScene("Game"); yield return new WaitForSeconds(.15f);
        var terrain=GameObject.Find("Terrain");
        Assert.NotNull(terrain.GetComponent<TerrainContactShadows>());
        var source=GameObject.Find("RoadBlock0").GetComponent<SpriteRenderer>();
        var shadow=terrain.transform.Find("ContactShadow_RoadBlock0").GetComponent<SpriteRenderer>();
        Assert.IsNull(shadow.GetComponent<Collider2D>());
        Assert.Less(shadow.sortingOrder,source.sortingOrder);
        Assert.That(shadow.transform.position.y,Is.EqualTo(source.bounds.min.y+.025f).Within(.01f));
        Assert.AreEqual(new Vector3(8.5f,3.42f,0),source.transform.position);
        source.enabled=false; yield return null; yield return null;
        Assert.IsFalse(shadow.enabled,"Destroyed/hidden terrain must not leave a floating shadow");
        source.enabled=true; yield return null; yield return null; Assert.IsTrue(shadow.enabled);
    }
}
