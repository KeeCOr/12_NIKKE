using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ArticulatedAnimationPlayTests {
    [UnityTearDown] public IEnumerator Clean() { Time.timeScale=1; SceneManager.LoadScene("Result"); yield return null; }

    [UnityTest] public IEnumerator SquadAndBossHaveIndependentDeformableArtwork() {
        SceneManager.LoadScene("Game"); yield return new WaitForSeconds(.35f);
        foreach (var member in Object.FindObjectsOfType<SquadMemberController>()) {
            var motion=member.GetComponent<CombatSpriteMotion>();
            var filter=motion.Visual.GetComponentInChildren<MeshFilter>();
            Assert.NotNull(filter,"Squad needs articulated artwork, not only full-sprite rotation");
            Assert.Greater(filter.sharedMesh.vertexCount,100);
            var actorPos=member.transform.position; var bounds=member.GetComponent<SpriteRenderer>().bounds;
            var before=filter.sharedMesh.vertices;
            GameEvents.RaiseFireBullet(new BulletData {ownerId=member.Id}); yield return null;
            var after=filter.sharedMesh.vertices; float movement=0;
            for(int i=0;i<before.Length;i++) movement=Mathf.Max(movement,Vector3.Distance(before[i],after[i]));
            Assert.Greater(movement,.001f,"Firing must deform local weapon/upper body");
            Assert.AreEqual(actorPos,member.transform.position); Assert.AreEqual(bounds,member.GetComponent<SpriteRenderer>().bounds);
            member.enabled=false;
        }
        var boss=Object.FindObjectOfType<BossController>();
        Assert.NotNull(boss.GetComponent<CombatSpriteMotion>().Visual.GetComponentInChildren<MeshFilter>());
    }

    [UnityTest] public IEnumerator BossAnticipatesBeforeActualWallImpact() {
        SceneManager.LoadScene("Game"); yield return new WaitForSeconds(.35f);
        foreach(var m in Object.FindObjectsOfType<SquadMemberController>()) m.enabled=false;
        foreach(var b in Object.FindObjectsOfType<Bullet>()) Object.Destroy(b.gameObject);
        var boss=Object.FindObjectOfType<BossController>();
        var property=typeof(BossController).GetProperty("AttackWindup01");
        Assert.NotNull(property,"Attack animation needs the real pre-impact timer");
        boss.transform.position=new Vector3(5,2.1f,0);
        typeof(BossController).GetField("_attackTimer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(boss,.6f);
        int impacts=0; System.Action onImpact=()=>impacts++; GameEvents.OnBossAttack+=onImpact;
        try {
            yield return new WaitForSeconds(.16f);
            Assert.Greater((float)property.GetValue(boss),.1f);
            Assert.AreEqual(0,impacts,"Windup cannot deal early damage");
            yield return new WaitForSeconds(.5f);
            Assert.AreEqual(1,impacts);
            Assert.AreEqual(0f,(float)property.GetValue(boss),.001f);
        } finally { GameEvents.OnBossAttack-=onImpact; }
    }

    [UnityTest] public IEnumerator RenderedBattleKeepsArtColorFlipAndShowsAttackCycle() {
        SceneManager.LoadScene("Game"); yield return new WaitForSeconds(.35f);
        var boss=Object.FindObjectOfType<BossController>();
        boss.transform.position=new Vector3(5,2.1f,0);
        typeof(BossController).GetField("_attackTimer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(boss,1.4f);
        var camera=Camera.main; var target=new RenderTexture(1280,720,24); camera.targetTexture=target;
        camera.GetComponent<BattlefieldCameraFrame>().Fit();
        var canvas=GameObject.Find("Canvas").GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var dir=System.Environment.GetEnvironmentVariable("SVM_ANIMATION_CAPTURE_DIR");
        if(!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
        int attacks=0; System.Action count=()=>attacks++; GameEvents.OnBossAttack+=count;
        try {
            for(int i=0;i<48;i++) {
                yield return new WaitForSeconds(1f/12);
                if(i==10) foreach(var member in Object.FindObjectsOfType<SquadMemberController>())
                    typeof(SquadMemberController).GetField("<CurrentAmmo>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(member,0);
                if(camera==null) break;
                if(!string.IsNullOrEmpty(dir) && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null) {
                    Canvas.ForceUpdateCanvases(); camera.Render(); var prior=RenderTexture.active; RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,$"pose-{i:000}.png"),image.EncodeToPNG()); RenderTexture.active=prior;
                }
            }
            Assert.GreaterOrEqual(attacks,1,"Real attack timer must complete with animation attached");
        } finally {
            GameEvents.OnBossAttack-=count;
            if(camera!=null) camera.targetTexture=null;
            target.Release(); Object.Destroy(target); Object.Destroy(image);
        }
    }
}
