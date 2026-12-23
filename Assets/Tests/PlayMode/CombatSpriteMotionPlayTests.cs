using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CombatSpriteMotionPlayTests {
    GameObject actor;
    SquadMemberConfigSO config;
    Texture2D texture;
    Sprite sprite;
    SquadMemberController member;
    SpriteRenderer source;
    CombatSpriteMotion motion;
    [UnitySetUp] public IEnumerator SetUp() {
        actor = new GameObject("MotionTestActor");
        source = actor.AddComponent<SpriteRenderer>();
        texture = new Texture2D(4, 4);
        sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
        source.sprite = sprite;
        config = ScriptableObject.CreateInstance<SquadMemberConfigSO>();
        config.id = "animation-test"; config.hp = 100;
        config.weapon = new WeaponConfig { magazineSize = 2, reloadTime = 0.25f };
        member = actor.AddComponent<SquadMemberController>();
        member.Initialize(config, source);
        actor.AddComponent<BoxCollider2D>();
        motion = actor.AddComponent<CombatSpriteMotion>(); motion.Bind(source);
        yield return null;
    }
    [UnityTearDown] public IEnumerator TearDown() {
        Object.Destroy(actor); Object.Destroy(config); Object.Destroy(sprite); Object.Destroy(texture);
        yield return null;
    }
    [UnityTest] public IEnumerator IdleAndShotMoveOnlyVisualAndPreserveAimBounds() {
        var position = actor.transform.position; var scale = actor.transform.localScale;
        var bounds = source.bounds; var colliderBounds = actor.GetComponent<BoxCollider2D>().bounds;
        var idle = motion.Visual.transform.localPosition;
        yield return new WaitForSeconds(0.12f);
        Assert.AreNotEqual(idle, motion.Visual.transform.localPosition);
        GameEvents.RaiseFireBullet(new BulletData { ownerId = config.id });
        yield return null;
        Assert.Less(motion.Visual.transform.localPosition.x, -0.03f);
        Assert.AreEqual(position, actor.transform.position); Assert.AreEqual(scale, actor.transform.localScale);
        Assert.AreEqual(Quaternion.identity, actor.transform.rotation);
        Assert.AreEqual(bounds, source.bounds); Assert.AreEqual(colliderBounds, actor.GetComponent<BoxCollider2D>().bounds);
        yield return new WaitForSeconds(0.20f);
        Assert.AreEqual(0f, motion.Visual.transform.localPosition.x, 0.001f);
    }
    [UnityTest] public IEnumerator AppearanceAndDisableAreRestoredWithoutChangingSourceEnabled() {
        source.color = Color.magenta; source.flipX = true; source.flipY = true; source.sortingOrder = 23;
        yield return null;
        Assert.AreEqual(source.color, motion.Visual.color); Assert.IsTrue(motion.Visual.flipX);
        Assert.IsTrue(motion.Visual.flipY); Assert.AreEqual(23, motion.Visual.sortingOrder);
        Assert.IsTrue(source.enabled); Assert.IsTrue(source.forceRenderingOff);
        source.enabled = false; yield return null; Assert.IsFalse(motion.Visual.enabled);
        source.enabled = true;
        motion.enabled = false; yield return null;
        Assert.IsFalse(source.forceRenderingOff); Assert.IsTrue(source.enabled);
        Assert.AreEqual(0, actor.transform.childCount);
        motion.enabled = true; yield return null; Assert.NotNull(motion.Visual);
        actor.SetActive(false); yield return null; Assert.IsFalse(source.forceRenderingOff);
        actor.SetActive(true); yield return null; Assert.NotNull(motion.Visual);
    }
    [UnityTest] public IEnumerator ActualReloadDamageAndDeathDriveMotion() {
        // Emptying the real magazine starts the real reload timer on Update.
        typeof(SquadMemberController).GetField("<CurrentAmmo>k__BackingField",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(member, 0);
        yield return null; Assert.IsTrue(member.IsReloading);
        yield return new WaitForSeconds(0.10f);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, motion.Visual.transform.localRotation), 0.1f);
        yield return new WaitForSeconds(0.25f);
        Assert.IsFalse(member.IsReloading); Assert.AreEqual(2, member.CurrentAmmo);
        member.TakeDamage(10f); yield return null;
        Assert.Greater(motion.Visual.transform.localPosition.x, 0.01f);
        member.TakeDamage(200f); yield return new WaitForSeconds(0.45f);
        Assert.IsFalse(member.IsAlive); Assert.Less(motion.Visual.transform.localScale.y, 0.9f);
        Assert.AreEqual(source.color, motion.Visual.color);
    }
}

public class CombatSpriteMotionSceneTests {
    [UnityTest] public IEnumerator GameSceneBootstrapAttachesSquadBossAndNewMinions() {
        SceneManager.LoadScene("Game");
        yield return new WaitForSeconds(0.6f);
        var members = Object.FindObjectsOfType<SquadMemberController>();
        Assert.AreEqual(5, members.Length);
        foreach (var member in members) {
            var motion = member.GetComponent<CombatSpriteMotion>();
            Assert.NotNull(motion); Assert.NotNull(motion.Visual); Assert.NotNull(motion.Visual.sprite);
        }
        var boss = Object.FindObjectOfType<BossController>();
        Assert.NotNull(boss.GetComponent<CombatSpriteMotion>());
        GameEvents.RaiseBossAttack(); yield return null;
        Assert.Greater(Quaternion.Angle(Quaternion.identity, boss.GetComponent<CombatSpriteMotion>().Visual.transform.localRotation), 1f);
        // Keep the first runner alive while measuring its own movement, without changing its controller/config.
        foreach (var member in members) member.enabled = false;
        foreach (var bullet in Object.FindObjectsOfType<Bullet>()) Object.Destroy(bullet.gameObject);
        // Observe the real WaveSystem first spawn and real MinionController movement.
        yield return new WaitForSeconds(1.4f);
        var minion = Object.FindObjectOfType<MinionController>();
        Assert.NotNull(minion);
        var minionMotion = minion.GetComponent<CombatSpriteMotion>();
        Assert.NotNull(minionMotion); Assert.NotNull(minionMotion.Visual.sprite);
        // Spawn locations can be within a structure's attack range; measure travel
        // from clear ground without changing movement, targeting or damage rules.
        minion.transform.position = new Vector3(15f, 4f, minion.transform.position.z);
        yield return null;
        var rootPosition = minion.transform.position;
        var localVisual = minionMotion.Visual.transform.localPosition;
        yield return new WaitForSeconds(0.12f);
        Assert.AreNotEqual(rootPosition, minion.transform.position, "Real minion must still advance");
        Assert.AreNotEqual(localVisual, minionMotion.Visual.transform.localPosition, "Sprite must animate independently");
        SceneManager.LoadScene("Result"); yield return null;
    }
}


