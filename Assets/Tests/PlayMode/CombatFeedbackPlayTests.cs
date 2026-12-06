using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class CombatFeedbackPlayTests {
    GameObject root;
    CombatFeedback feedback;
    MinionConfigSO minionConfig;
    int hitEvents, bombEvents;
    Vector3 hitPosition;
    Vector2 bombPosition;
    [UnitySetUp] public IEnumerator SetUp() {
        foreach (var observer in Object.FindObjectsOfType<CombatFeedback>()) observer.enabled = false;
        root = new GameObject("CombatFeedbackTest");
        if (VFXSystem.Instance == null) root.AddComponent<VFXSystem>();
        feedback = root.AddComponent<CombatFeedback>();
        GameEvents.OnCombatHit += OnHit; GameEvents.OnBombActivated += OnBomb;
        hitEvents = bombEvents = 0;
        yield return null;
    }
    void OnHit(Vector3 pos) { hitEvents++; hitPosition = pos; }
    void OnBomb(Vector2 pos) { bombEvents++; bombPosition = pos; }
    int Effects() {
        int count = 0;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>()) if (ps.name == "VFX") count++;
        return count;
    }
    [UnityTearDown] public IEnumerator TearDown() {
        GameEvents.OnCombatHit -= OnHit; GameEvents.OnBombActivated -= OnBomb;
        Object.Destroy(root); if (minionConfig != null) Object.Destroy(minionConfig);
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>()) if (ps.name == "VFX") Object.Destroy(ps.gameObject);
        yield return null;
    }
    [UnityTest] public IEnumerator ConfirmedPhysicsHitEmitsOneSparkAndExpires() {
        var target = new GameObject("ActualMinionTarget"); target.transform.SetParent(root.transform);
        target.SetActive(false); target.transform.position = new Vector3(60f,60f,0f);
        target.AddComponent<BoxCollider2D>();
        var minion = target.AddComponent<MinionController>();
        minionConfig = ScriptableObject.CreateInstance<MinionConfigSO>(); minionConfig.hp = 100; minionConfig.speed = 0;
        typeof(MinionController).GetField("config", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(minion,minionConfig);
        target.SetActive(true); yield return null;
        var shot = new GameObject("ActualBullet"); shot.transform.SetParent(root.transform); shot.SetActive(false);
        shot.AddComponent<CircleCollider2D>().isTrigger = true;
        var rb = shot.AddComponent<Rigidbody2D>(); rb.gravityScale = 0;
        var bullet = shot.AddComponent<Bullet>();
        bullet.Initialize(new BulletData {origin = target.transform.position, damage=10f, speed=0f},null);
        int before = Effects(); shot.SetActive(true);
        yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        Assert.AreEqual(1,hitEvents); Assert.AreEqual(target.transform.position,hitPosition);
        Assert.AreEqual(before+1,Effects()); Assert.IsFalse(shot.activeSelf);
        Assert.IsTrue(minion.IsAlive);
        foreach(var ps in Object.FindObjectsOfType<ParticleSystem>()) if(ps.name=="VFX") Assert.Greater(ps.particleCount,0);
        var zeroShot = new GameObject("ZeroDamageBullet"); zeroShot.transform.SetParent(root.transform); zeroShot.SetActive(false);
        zeroShot.AddComponent<CircleCollider2D>().isTrigger=true; zeroShot.AddComponent<Rigidbody2D>().gravityScale=0;
        zeroShot.AddComponent<Bullet>().Initialize(new BulletData { origin=target.transform.position,damage=0f },null);
        zeroShot.SetActive(true); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        Assert.AreEqual(1,hitEvents,"Zero damage must not emit confirmed impact"); Assert.IsTrue(minion.IsAlive);
        yield return new WaitForSeconds(1.65f); Assert.AreEqual(before,Effects());
    }
    [UnityTest] public IEnumerator SuccessfulAirstrikeShowsAtExactTargetAndCooldownRejectsRepeat() {
        var bombing = root.AddComponent<BombingSystem>(); var position = new Vector2(70f,65f);
        int before=Effects(); bombing.Activate(position);
        Assert.AreEqual(1,bombEvents); Assert.AreEqual(position,bombPosition);
        Assert.AreEqual(before+2,Effects()); Assert.IsFalse(bombing.IsReady);
        bombing.Activate(Vector2.zero);
        Assert.AreEqual(1,bombEvents); Assert.AreEqual(before+2,Effects());
        foreach(var ps in Object.FindObjectsOfType<ParticleSystem>()) if(ps.name=="VFX") {
            Assert.AreEqual((Vector3)position,ps.transform.position);
            Assert.IsFalse(ps.main.loop);
        }
        yield return new WaitForSeconds(2.15f); Assert.AreEqual(before,Effects());
    }
    [UnityTest] public IEnumerator ShotgunBurstIsBoundedAndDisabledObserverProducesNoEffects() {
        int before=Effects();
        for(int i=0;i<100;i++) GameEvents.RaiseCombatHit(Vector3.one);
        Assert.AreEqual(before+1,Effects()); Assert.AreEqual(100,hitEvents);
        feedback.enabled=false;
        GameEvents.RaiseBombActivated(Vector2.one); GameEvents.RaiseCombatHit(Vector3.one);
        Assert.AreEqual(before+1,Effects());
        yield return new WaitForSeconds(1.65f); Assert.AreEqual(before,Effects());
        GameEvents.RaiseBombActivated(Vector2.one); yield return null;
        Assert.AreEqual(before,Effects());
    }
}

