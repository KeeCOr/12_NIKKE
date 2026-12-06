using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PerspectiveMotionPlayTests {
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    MinionConfigSO config;
    static T Get<T>(object o,string key)=>(T)o.GetType().GetField(key,Flags).GetValue(o);
    static void Set(object o,string key,object value)=>o.GetType().GetField(key,Flags).SetValue(o,value);
    [UnityTearDown] public IEnumerator Clean(){Time.timeScale=1;SceneManager.LoadScene("Result");yield return null;if(config!=null)Object.Destroy(config);}
    [UnityTest] public IEnumerator ActualUpdateUsesDepthForEnemySpeedSizeAndBossMovement() {
        SceneManager.LoadScene("Game");yield return null;yield return null;
        var waves=Object.FindObjectOfType<WaveSystem>();waves.StopAllCoroutines();waves.enabled=false;
        foreach(var member in Object.FindObjectsOfType<SquadMemberController>())member.enabled=false;
        foreach(var bullet in Object.FindObjectsOfType<Bullet>())Object.Destroy(bullet.gameObject);
        foreach(var enemy in Object.FindObjectsOfType<MinionController>())Object.Destroy(enemy.gameObject);
        var boss=Object.FindObjectOfType<BossController>();boss.enabled=false;
        config=Object.Instantiate(Get<MinionConfigSO>(waves,"runnerConfig"));config.speed=1;
        var prefab=Get<GameObject>(waves,"runnerPrefab");
        var positions=new[]{new Vector2(12,5.5f),new Vector2(9.5f,3.8f),new Vector2(7,2.1f)};
        var actors=new MinionController[3];
        for(int i=0;i<3;i++) {
            var go=Object.Instantiate(prefab,(Vector3)(positions[i]+Vector2.up*config.spriteHalfHeight),Quaternion.identity);
            actors[i]=go.GetComponent<MinionController>();Set(actors[i],"config",config);
        }
        yield return null;
        var start=new Vector2[3];var size=new float[3];
        for(int i=0;i<3;i++){Set(actors[i],"_terrain",null);Set(actors[i],"_squad",new SquadMemberController[0]);start[i]=actors[i].GroundPosition;size[i]=actors[i].transform.localScale.x;}
        float began=Time.time;yield return new WaitForSeconds(.25f);float elapsed=Time.time-began;
        var speed=new float[3];
        for(int i=0;i<3;i++) {
            actors[i].enabled=false;speed[i]=Vector2.Distance(start[i],actors[i].GroundPosition)/elapsed;
            Assert.That(actors[i].GetComponent<SpriteRenderer>().bounds.min.y,Is.EqualTo(actors[i].GroundPosition.y).Within(.01f));
        }
        Assert.Greater(speed[1],speed[0]*1.6f);Assert.Greater(speed[2],speed[1]*1.35f);
        Assert.Less(actors[0].GetComponent<SpriteRenderer>().sortingOrder,actors[1].GetComponent<SpriteRenderer>().sortingOrder);
        Assert.Less(actors[1].GetComponent<SpriteRenderer>().sortingOrder,actors[2].GetComponent<SpriteRenderer>().sortingOrder);
        Assert.Greater(size[1],size[0]*1.3f);Assert.Greater(size[2],size[1]*1.2f);
        var move=typeof(BossController).GetMethod("AdvanceAlongDiagonal",Flags);Set(boss,"_terrain",null);
        boss.transform.position=new Vector3(14,5.5f,0);move.Invoke(boss,new object[]{.1f});float far=14-boss.transform.position.x;
        boss.transform.position=new Vector3(5,2.1f,0);move.Invoke(boss,new object[]{.1f});float near=5-boss.transform.position.x;
        Assert.Greater(near,far*3,"Boss projected velocity must follow the same ground perspective");
        boss.transform.position=new Vector3(10,4,0);typeof(BossController).GetMethod("UpdatePerspectiveScale",Flags).Invoke(boss,null);
        var body=Get<SpriteRenderer>(boss,"bodyRenderer");
        Assert.Less(actors[0].GetComponent<SpriteRenderer>().sortingOrder,body.sortingOrder,"Far minions must remain behind visible boss feet");
        Assert.Less(GameObject.Find("RoadBlock2").GetComponent<SpriteRenderer>().sortingOrder,body.sortingOrder,"Distant barriers must not float over the giant torso");
        Capture("perspective-far-mid-near");
    }
    static void Capture(string name) {
        var dir=System.Environment.GetEnvironmentVariable("SVM_CAPTURE_DIR");if(string.IsNullOrEmpty(dir))return;
        typeof(MapGroundingPlayTests).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name});
    }
}
