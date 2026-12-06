using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Explicit real-engine fixtures; natural player input is verified separately in ReleaseQa.
public class PartFeedbackPresentationPlayTests {
    GameObject root, bossObject;
    CombatFeedback feedback;
    BossController boss;
    BossConfigSO config;
    string directory;
    ParticleSystem[] Effects(string name) => Object.FindObjectsOfType<ParticleSystem>().Where(p => p.name == name).ToArray();
    [UnitySetUp] public IEnumerator SetUp() {
        if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);
        yield return null;
        directory=Path.Combine(Path.GetTempPath(),"part-feedback-tests-"+System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);CampaignRuntime.SavePathOverride=Path.Combine(directory,"campaign-v1.json");
        yield return SceneManager.LoadSceneAsync("Lobby");
        foreach (var old in Object.FindObjectsOfType<CombatFeedback>()) old.enabled = false;
        GameEvents.ClearAllListeners();
        root = new GameObject("PartPresentationFixture");
        if (VFXSystem.Instance == null) root.AddComponent<VFXSystem>();
        feedback = root.AddComponent<CombatFeedback>();
        config = ScriptableObject.CreateInstance<BossConfigSO>();
        config.maxHp = 1000;
        config.parts = new[] {
            Part("HEAD",true), Part("CHEST",true), Part("CORE",false)
        };
        bossObject = new GameObject("PartPresentationBoss");
        bossObject.SetActive(false);
        boss = bossObject.AddComponent<BossController>();
        typeof(BossController).GetField("config",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(boss,config);
        bossObject.SetActive(true);
        boss.enabled = false; // Stationary test target; real TakeDamage/event/activation paths remain intact.
        yield return null;
    }
    static BossPartConfig Part(string id,bool active) => new BossPartConfig {id=id,hp=100,damageMult=1,activeOnStart=active,offset=Vector2.zero,size=Vector2.one};
    [UnityTearDown] public IEnumerator TearDown() {
        if (root != null) Object.Destroy(root);
        if (bossObject != null) Object.Destroy(bossObject);
        if (config != null) Object.Destroy(config);
        if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);
        foreach (var effect in Object.FindObjectsOfType<ParticleSystem>())
            if (effect.name.StartsWith("VFX")) Object.Destroy(effect.gameObject);
        yield return null;
        CampaignRuntime.SavePathOverride=null;
        if(Directory.Exists(directory)){
            Assert.That(Path.GetFullPath(directory),Does.StartWith(Path.GetFullPath(Path.GetTempPath())));
            Directory.Delete(directory,true);
        }
    }
    [UnityTest] public IEnumerator ActualChestDestructionShowsDistinctPartAndCoreCuesOnce() {
        Assert.IsFalse(boss.GetPart("CORE").IsActive);
        float applied = boss.TakeDamage("CHEST",101);
        Assert.Greater(applied,0);
        Assert.IsTrue(boss.GetPart("CHEST").IsDestroyed);
        Assert.IsTrue(boss.GetPart("CORE").IsActive);
        Assert.AreEqual(2,Effects("VFX_PartDestroyed").Length,"Confirmed initial destruction needs its own short cue.");
        Assert.AreEqual(2,Effects("VFX_CoreExposed").Length,"Actual inactive-to-active CORE transition needs a distinct cue.");
        var core=Effects("VFX_CoreExposed");
        foreach(var effect in core) Assert.AreEqual(boss.GetPart("CORE").transform.position,effect.transform.position);
        var state = Random.state;
        float hp=boss.Hp,coreHp=boss.GetPart("CORE").Hp;
        for(int n=0;n<50;n++) GameEvents.RaiseBossPartHpChanged(new[]{new BossPartHudState("CORE",coreHp,100,true,false)});
        Assert.AreEqual(2,Effects("VFX_CoreExposed").Length,"Repeated HP snapshots must not retrigger exposure.");
        Assert.AreEqual(state,Random.state,"Presentation must not consume gameplay RNG.");
        Assert.AreEqual(hp,boss.Hp);Assert.AreEqual(coreHp,boss.GetPart("CORE").Hp);
        yield return new WaitForSeconds(1.65f);
        Assert.AreEqual(0,Effects("VFX_PartDestroyed").Length);Assert.AreEqual(0,Effects("VFX_CoreExposed").Length);
    }
    [UnityTest] public IEnumerator AlreadyActiveFirstSnapshotAndDisabledObserverDoNotInventExposure() {
        feedback.enabled=false;
        boss.TakeDamage("CHEST",101);
        Assert.AreEqual(0,Effects("VFX_CoreExposed").Length);
        Assert.AreEqual(0,Effects("VFX_PartDestroyed").Length);
        feedback.enabled=true;
        GameEvents.RaiseBossPartHpChanged(new[]{new BossPartHudState("CORE",100,100,true,false)});
        Assert.AreEqual(0,Effects("VFX_CoreExposed").Length,"A fresh observer cannot infer a transition from an active snapshot alone.");
        GameEvents.RaiseBossPartHpChanged(null);
        yield return null;
    }
    [UnityTest] public IEnumerator RepeatBreakBurstIsShortAndBoundedAboveOrdinaryHit() {
        int before=Effects("VFX").Length;
        VFXSystem.Instance.ShowPartBreak(new Vector3(55,55,0));
        var effects=Effects("VFX").Where(p=>p.transform.position==new Vector3(55,55,0)).ToArray();
        Assert.AreEqual(2,effects.Length);
        float particles=0;
        foreach(var effect in effects){
            particles+=effect.emission.GetBurst(0).count.constantMax;
            Assert.LessOrEqual(effect.main.startLifetime.constantMax,.65f,"Opaque debris must clear the aim area promptly.");
            Assert.LessOrEqual(effect.main.startSize.constantMax,.17f);
            Assert.IsFalse(effect.main.loop);
        }
        Assert.Greater(particles,7);Assert.LessOrEqual(particles,36);
        yield return new WaitForSeconds(1.65f);
        Assert.AreEqual(before,Effects("VFX").Length);
    }
    [Test] public void PresentationParticleCreationPreservesGameplayRandomState() {
        var before=Random.state;
        VFXSystem.Instance.ShowPartDestroyed(new Vector3(55,55,0));
        VFXSystem.Instance.ShowCoreExposed(new Vector3(55,55,0));
        VFXSystem.Instance.ShowPartBreak(new Vector3(55,55,0));
        Assert.AreEqual(before,Random.state,"Presentation particle creation must preserve the gameplay RNG used by real boss weakspots.");
    }
    Bullet TargetedProjectile(string targetId) {
        boss.GetPart("HEAD").transform.position=new Vector3(50,60,0);
        boss.GetPart("CHEST").transform.position=new Vector3(54,60,0);
        boss.GetPart("CORE").transform.position=new Vector3(60,70,0);
        Physics2D.SyncTransforms();
        var shot=new GameObject("RealProjectedPartBullet");shot.transform.SetParent(root.transform);shot.SetActive(false);
        shot.AddComponent<CircleCollider2D>().isTrigger=true;
        shot.AddComponent<Rigidbody2D>().gravityScale=0;
        var bullet=shot.AddComponent<Bullet>();
        bullet.Initialize(new BulletData {origin=new Vector2(46,60),angle=0,speed=20,damage=10,ownerId="fixture",targetPartId=targetId,maxRange=20},boss);
        shot.SetActive(true);return bullet;
    }
    [UnityTest] public IEnumerator ActualProjectileReachesSelectedChestPastProjectedSiblingPart() {
        int hits=0;System.Action<string> count=id=>{if(id=="fixture")hits++;};GameEvents.OnConfirmedCombatHit+=count;
        var shot=TargetedProjectile("CHEST");
        yield return new WaitForSeconds(.22f);
        Assert.AreEqual(100,boss.GetPart("HEAD").Hp,"A foreground sibling must not steal a valid selected CHEST hit.");
        Assert.AreEqual(100,boss.GetPart("CHEST").Hp,"Damage must wait for physical arrival, not redirect at the foreground collider.");
        Assert.AreEqual(0,hits);Assert.IsTrue(shot.gameObject.activeSelf);
        yield return new WaitForSeconds(.5f);
        GameEvents.OnConfirmedCombatHit-=count;
        Assert.AreEqual(100,boss.GetPart("HEAD").Hp,"A foreground sibling must not steal a valid selected CHEST hit.");
        Assert.AreEqual(90,boss.GetPart("CHEST").Hp,"Damage requires actual arrival at the selected collider, not redirected damage.");
        Assert.AreEqual(990,boss.Hp);Assert.AreEqual(1,hits);Assert.IsFalse(shot.gameObject.activeSelf);
    }
    [UnityTest] public IEnumerator UntargetedOrUnknownProjectileKeepsFirstPhysicalPartBehavior() {
        foreach(var target in new[]{"","UNKNOWN"}){
            var shot=TargetedProjectile(target);
            yield return new WaitForSeconds(.7f);
            Assert.IsFalse(shot.gameObject.activeSelf);
        }
        Assert.AreEqual(77,boss.GetPart("HEAD").Hp);Assert.AreEqual(100,boss.GetPart("CHEST").Hp);Assert.AreEqual(977,boss.Hp);
    }
    [UnityTest] public IEnumerator InactiveTargetDoesNotTurnBulletIntoSiblingPiercingShot() {
        var shot=TargetedProjectile("CORE");
        yield return new WaitForSeconds(.7f);
        Assert.AreEqual(88.5f,boss.GetPart("HEAD").Hp);Assert.AreEqual(100,boss.GetPart("CORE").Hp);
        Assert.AreEqual(988.5f,boss.Hp);Assert.IsFalse(shot.gameObject.activeSelf);
    }
}
