using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class MinionObstructionTests {
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    readonly List<Object> cleanup=new List<Object>();
    static void Set(object o,string key,object value)=>o.GetType().GetField(key,Flags).SetValue(o,value);
    static T Get<T>(object o,string key)=>(T)o.GetType().GetField(key,Flags).GetValue(o);
    static void Call(object o,string key,params object[] args)=>o.GetType().GetMethod(key,Flags).Invoke(o,args);
    GameObject Go(string name,Vector2 pos) { var g=new GameObject(name);g.transform.position=pos;cleanup.Add(g);return g; }
    SpriteRenderer Renderer(string name,Vector2 pos)=>Go(name,pos).AddComponent<SpriteRenderer>();
    [TearDown] public void Clean(){for(int i=cleanup.Count-1;i>=0;i--) if(cleanup[i]!=null) Object.DestroyImmediate(cleanup[i]);cleanup.Clear();}

    [TestCase(MinionType.Runner)] [TestCase(MinionType.Berserker)] [TestCase(MinionType.Spitter)]
    public void LivingRoadBlockStopsMinionUntilDestroyed(MinionType type) {
        var road=Renderer("road",Vector2.zero);
        var cover=Renderer("cover",new Vector2(-4,0));
        var wall=Renderer("wall",new Vector2(-6,0));
        var terrain=Go("terrain",Vector2.zero).AddComponent<TerrainManager>();
        Set(terrain,"roadBlockRenderers",new[]{road}); Set(terrain,"barricadeRenderers",new[]{cover});Set(terrain,"wallRenderer",wall);Call(terrain,"Awake");
        var member=Go("squad",new Vector2(-7,0)).AddComponent<SquadMemberController>(); member.enabled=false;
        var config=ScriptableObject.CreateInstance<MinionConfigSO>();cleanup.Add(config);
        config.type=type;config.speed=8;config.attackRange=.4f;config.terrainDamage=1;config.attackInterval=.1f;config.spriteHalfHeight=3;
        var minion=Go("minion",new Vector2(4,3)).AddComponent<MinionController>();
        Set(minion,"config",config);Call(minion,"Start");
        // Production Update delegates this exact step; drive it with a deterministic delta.
        for(int i=0;i<40;i++) Call(minion,"Tick",.1f);
        Assert.That(minion.transform.position.x,Is.GreaterThan(0),"Living road block was crossed");
        Assert.That(Get<float[]>(terrain,"_roadBlockHp")[0],Is.LessThan(300),"Blocked monster must damage the road block");
        Assert.AreEqual(280,Get<float[]>(terrain,"_barricadeHp")[0]);
        Assert.AreEqual(5000,Get<float>(terrain,"_wallHp"),"Road-block hits must not leak to wall");
        terrain.BossSmashBlock(new TerrainBlock{position=road.transform.position},10000);
        for(int i=0;i<30;i++) Call(minion,"Tick",.1f);
        Assert.That(minion.transform.position.x,Is.LessThan(0),"Destroyed road block must permit passage");
        Assert.That(minion.transform.position.x,Is.GreaterThan(-4),"Living cover was crossed");
        terrain.MinionDamage(cover.transform.position,10000);
        for(int i=0;i<30 && minion.transform.position.x>=-4;i++) Call(minion,"Tick",.1f);
        Assert.That(minion.transform.position.x,Is.LessThan(-4),"Destroyed cover must permit passage");
    }

    [Test] public void SweepUsesFirstFootprintNotArrayOrderAndIgnoresDestroyedAndOffPath() {
        var near=Renderer("near",new Vector2(2,0)); var far=Renderer("far",Vector2.zero);
        var off=Renderer("off",new Vector2(4,3));
        var terrain=Go("terrain",Vector2.zero).AddComponent<TerrainManager>();
        Set(terrain,"roadBlockRenderers",new[]{far,off,near}); Call(terrain,"Awake");
        var block=terrain.GetBlockingStructure(new Vector2(5,0),new Vector2(-2,0),out var contact);
        Assert.AreSame(near,block.Value.renderer);Assert.Greater(contact.x,2);
        terrain.BossSmashBlock(block.Value,10000);
        block=terrain.GetBlockingStructure(new Vector2(5,0),new Vector2(-2,0),out contact);
        Assert.AreSame(far,block.Value.renderer);Assert.IsFalse(near.enabled);
        Assert.IsFalse(terrain.GetBlockingStructure(new Vector2(-2,0),new Vector2(-5,0),out contact).HasValue,"Structures behind movement must not block retreat");
        Assert.IsFalse(terrain.GetBlockingStructure(new Vector2(5,5),new Vector2(-2,5),out contact).HasValue);
    }

    [Test] public void CrowdSeparationCannotPushMonsterThroughLivingCover() {
        var cover=Renderer("cover",Vector2.zero);
        var terrain=Go("terrain",Vector2.zero).AddComponent<TerrainManager>();Set(terrain,"barricadeRenderers",new[]{cover});
        var config=ScriptableObject.CreateInstance<MinionConfigSO>();cleanup.Add(config);config.speed=0;config.spriteHalfHeight=0;
        var minion=Go("front",new Vector2(.45f,0)).AddComponent<MinionController>();Set(minion,"config",config);Call(minion,"Start");
        var other=Go("back",new Vector2(.5f,0)).AddComponent<MinionController>();Set(other,"config",config);Call(other,"Start");
        other.gameObject.AddComponent<CircleCollider2D>();Physics2D.SyncTransforms();
        Call(minion,"Tick",1f);
        Assert.GreaterOrEqual(minion.transform.position.x,.4f,"Crowd separation crossed living cover");
    }

    [Test] public void GroundDepthControlsActualMinionSpeedAndSizeInsteadOfHorizontalLane() {
        var config=ScriptableObject.CreateInstance<MinionConfigSO>();cleanup.Add(config);config.speed=1;config.spriteHalfHeight=0;
        var far=Go("far",new Vector2(13,5.5f)).AddComponent<MinionController>();Set(far,"config",config);Call(far,"Start");
        var near=Go("near",new Vector2(5,2.1f)).AddComponent<MinionController>();Set(near,"config",config);Call(near,"Start");
        var lateral=Go("same-depth",new Vector2(9,5.5f)).AddComponent<MinionController>();Set(lateral,"config",config);Call(lateral,"Start");
        foreach(var m in new[]{far,near,lateral}) {Set(m,"_terrain",null);Set(m,"_squad",new SquadMemberController[0]);}
        Vector2 a=far.transform.position,b=near.transform.position;
        Call(far,"Tick",.01f);Call(near,"Tick",.01f);Call(lateral,"Tick",.01f);
        float farTravel=Vector2.Distance(a,far.transform.position),nearTravel=Vector2.Distance(b,near.transform.position);
        Assert.Greater(nearTravel,farTravel*2,"Projected near movement must be faster than far movement");
        Assert.Greater(near.transform.localScale.x,far.transform.localScale.x*1.6f);
        Assert.That(lateral.transform.localScale.x,Is.EqualTo(far.transform.localScale.x).Within(.001),"Same ground depth must have the same size across lanes");
    }

    [Test] public void FastStepCannotTunnelAndPerspectiveKeepsFeetOnGround() {
        var cover=Renderer("cover",Vector2.zero);
        var terrain=Go("terrain",Vector2.zero).AddComponent<TerrainManager>();Set(terrain,"barricadeRenderers",new[]{cover});
        var config=ScriptableObject.CreateInstance<MinionConfigSO>();cleanup.Add(config);config.speed=100;config.spriteHalfHeight=3;
        var minion=Go("minion",new Vector2(5,3)).AddComponent<MinionController>();Set(minion,"config",config);Call(minion,"Start");
        Call(minion,"Tick",1f);
        Assert.That(minion.transform.position.x,Is.GreaterThan(0),"One long frame crossed living cover");
        float offset=Get<float>(minion,"_footOffset");
        Assert.That(minion.transform.position.y-offset,Is.EqualTo(0).Within(.001),"Perspective must preserve ground position");
    }
}
