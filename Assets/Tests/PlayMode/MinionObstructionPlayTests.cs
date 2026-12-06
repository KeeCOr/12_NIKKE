using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MinionObstructionPlayTests {
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    MinionConfigSO config;
    static T Get<T>(object target,string field)=>(T)target.GetType().GetField(field,Flags).GetValue(target);
    [UnityTearDown] public IEnumerator Clean(){ Time.timeScale=1;SceneManager.LoadScene("Result");yield return null;if(config!=null) Object.Destroy(config); }
    [UnityTest] public IEnumerator RunnerStopsAttacksAndAdvancesAfterDestruction(){yield return Check("runner");}
    [UnityTest] public IEnumerator BerserkerStopsAttacksAndAdvancesAfterDestruction(){yield return Check("berserker");}
    [UnityTest] public IEnumerator SpitterStopsAttacksAndAdvancesAfterDestruction(){yield return Check("spitter");}
    [UnityTest] public IEnumerator BossLargeStepStopsAtLivingCoverAndPassesOnlyAfterDestruction() {
        SceneManager.LoadScene("Game");yield return null;yield return null;
        var waves=Object.FindObjectOfType<WaveSystem>();waves.StopAllCoroutines();waves.enabled=false;
        foreach(var member in Object.FindObjectsOfType<SquadMemberController>())member.enabled=false;
        var terrain=Object.FindObjectOfType<TerrainManager>();
        var cover=GameObject.Find("Barricade0").GetComponent<SpriteRenderer>();
        foreach(var sr in GameObject.Find("Terrain").GetComponentsInChildren<SpriteRenderer>()) {
            if(sr.name.StartsWith("RoadBlock"))terrain.BossSmashBlock(new TerrainBlock{position=sr.transform.position},10000);
            if(sr.name.StartsWith("Barricade") && sr!=cover)terrain.MinionDamage(sr.transform.position,10000);
        }
        cover.transform.position=new Vector3(7,2.8f,0);
        var boss=Object.FindObjectOfType<BossController>();boss.enabled=false;boss.transform.position=new Vector3(9,3.6f,0);
        var move=typeof(BossController).GetMethod("AdvanceAlongDiagonal",Flags);
        typeof(BossController).GetField("_attackTimer",Flags).SetValue(boss,0f);
        var expected=terrain.GetBlockingStructure(boss.transform.position,new Vector2(3.8f,2.1f),out var contact);
        Assert.IsTrue(expected.HasValue);Assert.AreSame(cover,expected.Value.renderer);
        move.Invoke(boss,new object[]{20f});
        Assert.Greater(boss.transform.position.x,7,"Boss crossed living squad cover in one large step");
        Assert.Less(Get<float[]>(terrain,"_barricadeHp")[0],280,"Boss should damage intercepted cover");
        terrain.MinionDamage(cover.transform.position,10000);
        move.Invoke(boss,new object[]{20f});
        Assert.Less(boss.transform.position.x,7,"Boss should advance after cover destruction");
    }

    IEnumerator Check(string type) {
        SceneManager.LoadScene("Game");yield return null;yield return null;
        var waves=Object.FindObjectOfType<WaveSystem>();waves.StopAllCoroutines();waves.enabled=false;
        Object.FindObjectOfType<BossController>().enabled=false;
        foreach(var member in Object.FindObjectsOfType<SquadMemberController>()){member.enabled=false;member.transform.position=new Vector3(-7,0,0);}
        foreach(var bullet in Object.FindObjectsOfType<Bullet>())Object.Destroy(bullet.gameObject);
        foreach(var enemy in Object.FindObjectsOfType<MinionController>())Object.Destroy(enemy.gameObject);
        var terrain=Object.FindObjectOfType<TerrainManager>();
        var road=GameObject.Find("RoadBlock0").GetComponent<SpriteRenderer>();
        var cover=GameObject.Find("Barricade0").GetComponent<SpriteRenderer>();
        foreach(var sr in GameObject.Find("Terrain").GetComponentsInChildren<SpriteRenderer>()) {
            if(sr.name.StartsWith("RoadBlock") && sr!=road)terrain.BossSmashBlock(new TerrainBlock{position=sr.transform.position},10000);
            if(sr.name.StartsWith("Barricade") && sr!=cover)terrain.MinionDamage(sr.transform.position,10000);
        }
        road.transform.position=Vector3.zero;cover.transform.position=new Vector3(-4,0,0);GameObject.Find("Wall").transform.position=new Vector3(-6,0,0);
        config=Object.Instantiate(Get<MinionConfigSO>(waves,type+"Config"));
        config.speed=8;config.terrainDamage=1;config.attackRange=.4f;config.attackInterval=.1f;
        var prefab=Get<GameObject>(waves,type+"Prefab");
        var go=Object.Instantiate(prefab,new Vector3(4,config.spriteHalfHeight,0),Quaternion.identity);
        var minion=go.GetComponent<MinionController>();typeof(MinionController).GetField("config",Flags).SetValue(minion,config);minion.SetPreferredBarricadeIndex(0);
        Time.timeScale=4;
        yield return new WaitForSeconds(3);
        Assert.IsTrue(minion.IsAlive);Assert.Greater(minion.transform.position.x,0,"Living road block crossed in real Update");
        Assert.That(go.GetComponent<SpriteRenderer>().bounds.min.y,Is.EqualTo(0).Within(.02f),"Rendered feet must match ground path, independent of legacy spawn half-height");
        Assert.Less(Get<float[]>(terrain,"_roadBlockHp")[0],300,"Monster must attack blocking road structure");
        Assert.AreEqual(280,Get<float[]>(terrain,"_barricadeHp")[0]);
        terrain.BossSmashBlock(new TerrainBlock{position=road.transform.position},10000);
        yield return new WaitForSeconds(2);
        Assert.Less(minion.transform.position.x,0);Assert.Greater(minion.transform.position.x,-4);
        terrain.MinionDamage(cover.transform.position,10000);
        yield return new WaitForSeconds(2);
        Assert.Less(minion.transform.position.x,-4,"Destroyed cover should allow real Update movement");
    }
}
