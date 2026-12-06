using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class ColossalBattlefieldPlayTests {
    [UnityTearDown] public IEnumerator CleanScene() {
        Time.timeScale = 1;
        SceneManager.LoadScene("Result"); yield return null;
    }
    [UnityTest] public IEnumerator OpeningAndNearTargetsFitAt720p() { yield return CheckFrame(1280,720); }
    [UnityTest] public IEnumerator OpeningAndNearTargetsFitAt1080p() { yield return CheckFrame(1920,1080); }
    [UnityTest] public IEnumerator OpeningAndNearTargetsFitAt16By10() { yield return CheckFrame(1600,1000); }

    [UnityTest] public IEnumerator ActualApproachShowsContinuousPerspectiveGrowthAndStopsWhenStationary() {
        SceneManager.LoadScene("Game"); yield return null; yield return null;
        foreach (var member in Object.FindObjectsOfType<SquadMemberController>()) member.enabled = false;
        var waves = Object.FindObjectOfType<WaveSystem>();
        waves.StopAllCoroutines(); waves.enabled = false;
        foreach (var bullet in Object.FindObjectsOfType<Bullet>()) Object.Destroy(bullet.gameObject);
        // Remove real roadblock HP through the production terrain API, so this checks walking,
        // not the deliberately stationary obstacle-attack phases. Combat data/assets stay unchanged.
        var terrain = Object.FindObjectOfType<TerrainManager>();
        foreach (var sr in GameObject.Find("Terrain").GetComponentsInChildren<SpriteRenderer>())
            if (sr.name.StartsWith("RoadBlock")) terrain.BossSmashBlock(new TerrainBlock { position = sr.transform.position },10000);
        var boss = Object.FindObjectOfType<BossController>();
        float first = boss.transform.localScale.x;
        float priorScale = first, priorX = boss.transform.position.x;
        float started = Time.time;
        Time.timeScale = 8;
        var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
        var camera = Camera.main;
        var target = new RenderTexture(1280,720,24); camera.targetTexture = target;
        camera.GetComponent<BattlefieldCameraFrame>().Fit();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
        Capture(camera,1280,720,"approach-far");
        bool capturedMiddle = false;
        while (boss.transform.position.x > GameConfig.BOSS_STOP_X && Time.time-started < 80) {
            yield return null;
            float scale = boss.transform.localScale.x, x = boss.transform.position.x;
            Assert.GreaterOrEqual(scale,priorScale-.00001f,"Walking toward squad cannot shrink the boss");
            Assert.LessOrEqual(scale-priorScale,(priorX-x)*.25f+.002f,"Perspective must be continuous per travelled distance");
            if (!capturedMiddle && x <= 9.5f) { Capture(camera,1280,720,"approach-middle"); capturedMiddle = true; }
            priorScale = scale; priorX = x;
        }
        Assert.IsTrue(capturedMiddle);
        Assert.LessOrEqual(boss.transform.position.x,GameConfig.BOSS_STOP_X);
        Assert.GreaterOrEqual(boss.transform.localScale.x/first,1.55f,"Growth needs to be perceptible across an actual approach");
        CheckTargets(camera,boss);
        Capture(camera,1280,720,"approach-near");
        // Keep Update running while boss is attacking at the wall: size must follow distance, not time.
        float atWall = boss.transform.localScale.x;
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(atWall,boss.transform.localScale.x,.0001f);
        camera.targetTexture = null; target.Release(); Object.Destroy(target);
    }

    [UnityTest] public IEnumerator NearAirstrikeAndWeakspotFollowVisibleTorso() {
        SceneManager.LoadScene("Game"); yield return null; yield return null;
        foreach (var member in Object.FindObjectsOfType<SquadMemberController>()) member.enabled = false;
        var boss = Object.FindObjectOfType<BossController>(); boss.enabled = false;
        boss.transform.position = new Vector3(5,2.1f,0);
        typeof(BossController).GetMethod("UpdatePerspectiveScale",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(boss,null);
        Physics2D.SyncTransforms();
        Vector2 bombPosition = Vector2.negativeInfinity;
        System.Action<Vector2> handler = p => bombPosition = p;
        GameEvents.OnBombActivated += handler;
        try {
            GameObject.Find("Canvas/ActionPanel/BombBtn").GetComponent<Button>().onClick.Invoke();
            Assert.Less(Vector2.Distance(bombPosition,boss.GetPart("CHEST").transform.position),.01f,"Airstrike must hit the visible torso, not map root");
            typeof(BossController).GetMethod("SpawnWeakspot",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(boss,null);
            var weakspot = Object.FindObjectOfType<BossWeakspot>();
            Assert.Less(Vector2.Distance(weakspot.transform.position,boss.GetPart("CHEST").transform.position),1.1f);
        } finally { GameEvents.OnBombActivated -= handler; }
    }

    [UnityTest] public IEnumerator HiddenCrosshairCannotStealSelection() {
        SceneManager.LoadScene("Game"); yield return null; yield return null;
        var members = Object.FindObjectsOfType<SquadMemberController>();
        var alpha = System.Array.Find(members,m=>m.name=="Alpha");
        var bravo = System.Array.Find(members,m=>m.name=="Bravo");
        InputManager.Instance.SelectMember(alpha);
        alpha.GetComponent<AimController>().SetFreeAimTarget(new Vector2(8,8));
        bravo.GetComponent<AimController>().SetFreeAimTarget(new Vector2(10,6));
        int hit = (int)typeof(InputManager).GetMethod("GetAimIndicatorAt",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(InputManager.Instance,new object[]{new Vector2(10,6)});
        Assert.AreEqual(-1,hit,"A hidden reticle must not be selectable");
        var spriteBounds = alpha.GetComponent<SpriteRenderer>().bounds;
        var upperBody = new Vector2(spriteBounds.center.x,Mathf.Lerp(spriteBounds.center.y,spriteBounds.max.y,.8f));
        int bodyHit = (int)typeof(InputManager).GetMethod("GetSquadMemberAt",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(InputManager.Instance,new object[]{upperBody});
        Assert.GreaterOrEqual(bodyHit,0,"Visible upper body must be selectable");
        alpha.TakeDamage(999999);
        bodyHit = (int)typeof(InputManager).GetMethod("GetSquadMemberAt",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(InputManager.Instance,new object[]{upperBody});
        Assert.AreEqual(-1,bodyHit,"Dead members must not intercept selection");
    }

    [UnityTest] public IEnumerator RealBattleDealsDamageAndReachesResultWithoutStalling() {
        SceneManager.LoadScene("Game"); yield return null; yield return null;
        Time.timeScale = 6;
        var boss = Object.FindObjectOfType<BossController>();
        yield return new WaitForSeconds(3);
        Assert.Less(boss.Hp,boss.MaxHp,"Actual bullets must reach enlarged boss colliders");
        float started = Time.time;
        while (GameManager.Instance.State == GameManager.GameState.Playing && Time.time-started < 150) yield return null;
        Assert.AreNotEqual(GameManager.GameState.Playing,GameManager.Instance.State,"Run must reach a real outcome");
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual("Result",SceneManager.GetActiveScene().name);
    }

    [UnityTest] public IEnumerator CardsAimAirstrikeAndRetryKeepWorking() {
        SceneManager.LoadScene("Game"); yield return null; yield return null;
        var canvas = GameObject.Find("Canvas").transform;
        var members = Object.FindObjectsOfType<SquadMemberController>();
        var alpha = System.Array.Find(members,m=>m.name=="Alpha");
        canvas.Find("SquadPanel/Col_ALPHA").GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(alpha.IsSelected);
        var boss = Object.FindObjectOfType<BossController>();
        var aim = alpha.GetComponent<AimController>();
        aim.SetUserTargetPart(boss.GetPart("HEAD")); yield return null;
        Assert.AreEqual("HEAD",aim.TargetPartId);
        Assert.IsTrue(BombingSystem.Instance.IsReady);
        canvas.Find("ActionPanel/BombBtn").GetComponent<Button>().onClick.Invoke(); yield return null;
        Assert.IsFalse(BombingSystem.Instance.IsReady);
        Assert.IsFalse(canvas.Find("ActionPanel/BombBtn").GetComponent<Button>().interactable);
        GameManager.Instance.TriggerDefenseBroken(); yield return new WaitForSeconds(1.4f);
        Assert.AreEqual("Result",SceneManager.GetActiveScene().name);
        GameObject.Find("Canvas/CenterPanel/RetryBtn").GetComponent<Button>().onClick.Invoke(); yield return null; yield return null;
        Assert.AreEqual("Game",SceneManager.GetActiveScene().name);
        Assert.AreEqual(GameManager.GameState.Playing,GameManager.Instance.State);
        Assert.AreEqual(5,Object.FindObjectsOfType<SquadMemberController>().Length);
    }

    IEnumerator CheckFrame(int width, int height) {
        SceneManager.LoadScene("Game");
        yield return null; yield return null;
        var camera = Camera.main;
        var target = new RenderTexture(width,height,24);
        camera.targetTexture = target;
        camera.GetComponent<BattlefieldCameraFrame>().Fit();
        var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
        Canvas.ForceUpdateCanvases();
        var members = Object.FindObjectsOfType<SquadMemberController>();
        Assert.AreEqual(5,members.Length);
        foreach (var member in members) {
            Assert.Greater(member.GetComponent<SpriteRenderer>().sortingOrder,9,"Foreground squad heads must clear same-depth cover");
            var bounds = member.GetComponent<SpriteRenderer>().bounds;
            Assert.Greater(camera.WorldToViewportPoint(bounds.min).y, .126f, member.Id+" feet must clear bottom cards");
            Assert.Greater(camera.WorldToViewportPoint(bounds.min).x, 0);
            Assert.Less(camera.WorldToViewportPoint(bounds.max).x, 1);
            member.enabled = false; // Preserve enemies for the framing sample.
        }
        var boss = Object.FindObjectOfType<BossController>();
        Assert.GreaterOrEqual(boss.transform.localScale.x,1f);
        var body=(SpriteRenderer)typeof(BossController).GetField("bodyRenderer",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(boss);
        Assert.Greater(camera.WorldToViewportPoint(body.bounds.max).y-camera.WorldToViewportPoint(body.bounds.min).y,.25f,"Entry boss must retain a colossal silhouette");
        Assert.NotNull(boss.GetComponent<ColossalBossPresence>());
        boss.enabled = false;
        foreach (var bullet in Object.FindObjectsOfType<Bullet>()) Object.Destroy(bullet.gameObject);
        CheckTargets(camera,boss);
        Capture(camera,width,height,"opening");
        boss.transform.position = new Vector3(GameConfig.BOSS_STOP_X,GameConfig.BOSS_STOP_Y,0);
        typeof(BossController).GetMethod("UpdatePerspectiveScale",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(boss,null);
        Assert.Greater(boss.transform.localScale.x,1.4f);
        Assert.Greater(camera.WorldToViewportPoint(boss.transform.TransformPoint(boss.PresentationOffset)).x,.55f,"Near boss must keep looming from the right");
        CheckTargets(camera,boss);
        yield return null;
        var headScreen = camera.WorldToScreenPoint(boss.GetPart("HEAD").transform.position);
        var advisor=GameObject.Find("Canvas/CombatAdvisorPanel");
        if(advisor.GetComponent<CanvasGroup>()==null||advisor.GetComponent<CanvasGroup>().alpha>0)
            Assert.IsFalse(RectTransformUtility.RectangleContainsScreenPoint(advisor.GetComponent<RectTransform>(),headScreen,camera),"Visible advice must not hide near head");
        Capture(camera,width,height,"near");
        camera.targetTexture = null; target.Release(); Object.Destroy(target);
        SceneManager.LoadScene("Result"); yield return null;
    }
    static void CheckTargets(Camera camera,BossController boss) {
        Physics2D.SyncTransforms();
        foreach (string id in new[]{"HEAD","CHEST","ARM_L","ARM_R","LEG_L","LEG_R","CORE"}) {
            var part = boss.GetPart(id); var p = camera.WorldToViewportPoint(part.transform.position);
            Assert.That(p.x,Is.InRange(.03f,.97f),id+" horizontal aim point");
            Assert.That(p.y,Is.InRange(.14f,.93f),id+" must clear both HUD bars");
            if (part.IsActive) Assert.IsTrue(part.GetComponent<Collider2D>().bounds.Contains(part.transform.position),id+" hitbox follows enlarged body");
        }
    }
    static void Capture(Camera camera,int width,int height,string phase) {
        var dir = System.Environment.GetEnvironmentVariable("SVM_CAPTURE_DIR");
        if (string.IsNullOrEmpty(dir) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Directory.CreateDirectory(dir); Canvas.ForceUpdateCanvases(); camera.Render();
        var prior = RenderTexture.active; RenderTexture.active = camera.targetTexture;
        var tex = new Texture2D(width,height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,width,height),0,0); tex.Apply();
        File.WriteAllBytes(Path.Combine(dir,$"{phase}-{width}.png"),tex.EncodeToPNG());
        Object.Destroy(tex); RenderTexture.active = prior;
    }
}
