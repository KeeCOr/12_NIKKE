using NUnit.Framework;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;
public class ForeignSkillTests {
 readonly List<Object> cleanup=new List<Object>(); BattleTactics tactics; CampaignRuntime runtime; BattleTacticsState state;
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 [SetUp]public void Setup(){
  var runtimeGo=new GameObject("foreign runtime");cleanup.Add(runtimeGo);runtime=runtimeGo.AddComponent<CampaignRuntime>();
  typeof(CampaignRuntime).GetProperty("Instance").SetValue(null,runtime);
  typeof(CampaignRuntime).GetProperty("Progress").SetValue(runtime,new CampaignProgress());
  var go=new GameObject("foreign tactics");cleanup.Add(go);tactics=go.AddComponent<BattleTactics>();
  typeof(BattleTactics).GetProperty("Instance").SetValue(null,tactics);
  state=(BattleTacticsState)typeof(BattleTactics).GetField("state",Flags).GetValue(tactics);
 }
 [TearDown]public void Cleanup(){for(int i=cleanup.Count-1;i>=0;i--)Object.DestroyImmediate(cleanup[i]);cleanup.Clear();GameEvents.ClearAllListeners();}
 SquadMemberController Member(string id,int slot){var go=new GameObject(id);cleanup.Add(go);var cfg=ScriptableObject.CreateInstance<SquadMemberConfigSO>();cleanup.Add(cfg);cfg.id=id;cfg.hp=100;cfg.weapon=new WeaponConfig{magazineSize=10};var m=go.AddComponent<SquadMemberController>();m.Initialize(cfg,null);m.SlotIndex=slot;tactics.RegisterMember(m);return m;}
 void ChargeTo(int stage){state.Reset();for(int i=0;i<7;i++)state.RecordPartBreak();if(stage>1)state.Activate(1,true);if(stage>2)state.Activate(2,true);}
 [TestCase("alpha",1)][TestCase("bravo",2)][TestCase("charlie",3)][TestCase("delta",3)][TestCase("echo",2)][TestCase("foxtrot",1)][TestCase("golf",1)][TestCase("hotel",2)]
 [TestCase("city_tokyo",3)][TestCase("city_paris",2)][TestCase("city_london",1)][TestCase("city_newyork",3)][TestCase("city_singapore",1)][TestCase("city_cairo",2)][TestCase("city_rio",2)][TestCase("city_istanbul",1)]
 public void AllForeignMembersHaveExplicitChainStage(string id,int stage){Assert.AreEqual(stage,BattleTactics.StageForId(id));}
 [Test]public void ParisPartBonusBelongsToSelfAndExpiresAtEightSeconds(){Member("city_paris",0);ChargeTo(2);Assert.IsTrue(tactics.ActivateStage(0));Assert.That(tactics.DamageMultiplier("city_paris","HEAD")/tactics.DamageMultiplier("city_paris"),Is.EqualTo(1.25f).Within(.001));Assert.AreEqual(tactics.DamageMultiplier("alpha"),tactics.DamageMultiplier("alpha","HEAD"));Assert.AreEqual(tactics.DamageMultiplier("city_paris"),tactics.DamageMultiplier("city_paris",null));tactics.TickEffects(8);Assert.AreEqual(tactics.DamageMultiplier("city_paris"),tactics.DamageMultiplier("city_paris","HEAD"));}
 [Test]public void SingaporeHealsLowestLivingWoundedEachSecondAndStopsAfterSixTicks(){var source=Member("city_singapore",0);var wounded=Member("alpha",1);var dead=Member("bravo",2);wounded.TakeDamage(80);dead.TakeDamage(200);ChargeTo(1);Assert.IsTrue(tactics.ActivateStage(0));tactics.TickEffects(.99f);Assert.AreEqual(20,wounded.Hp);tactics.TickEffects(.01f);Assert.That(wounded.Hp,Is.EqualTo(25).Within(.001));tactics.TickEffects(5);Assert.That(wounded.Hp,Is.EqualTo(50).Within(.001));tactics.TickEffects(10);Assert.That(wounded.Hp,Is.EqualTo(50).Within(.001));Assert.IsFalse(dead.IsAlive);Assert.AreEqual(0,dead.Hp);Assert.AreEqual(100,source.Hp);}
 [Test]public void IstanbulSpeedExpiresAndDisableClearsEffect(){Member("city_istanbul",0);ChargeTo(1);Assert.IsTrue(tactics.ActivateStage(0));Assert.That(tactics.AttackSpeedMultiplier,Is.EqualTo(1.1f).Within(.001));tactics.TickEffects(6);Assert.AreEqual(1,tactics.AttackSpeedMultiplier);ChargeTo(1);tactics.ActivateStage(0);typeof(BattleTactics).GetMethod("OnDisable",Flags).Invoke(tactics,null);Assert.AreEqual(1,tactics.AttackSpeedMultiplier);}
 [Test]public void LondonRepairsOnlyCorrespondingLivingCoverAndCannotRevive(){var go=new GameObject("cover");cleanup.Add(go);var terrain=go.AddComponent<TerrainManager>();var a=new GameObject("lane0").AddComponent<SpriteRenderer>();cleanup.Add(a.gameObject);var b=new GameObject("lane1").AddComponent<SpriteRenderer>();cleanup.Add(b.gameObject);b.transform.position=Vector3.right*5;typeof(TerrainManager).GetField("barricadeRenderers",Flags).SetValue(terrain,new[]{a,b});terrain.HasLivingCoverForSlot(0);terrain.MinionDamage(a.transform.position,140);terrain.MinionDamage(b.transform.position,140);Assert.IsTrue(terrain.RepairLivingCoverForSlot(3,.15f));var hp=(float[])typeof(TerrainManager).GetField("_barricadeHp",Flags).GetValue(terrain);Assert.That(hp[0],Is.EqualTo(182).Within(.001));Assert.AreEqual(140,hp[1]);terrain.MinionDamage(a.transform.position,10000);Assert.IsFalse(terrain.RepairLivingCoverForSlot(0,.25f));Assert.AreEqual(0,hp[0]);Assert.IsFalse(a.enabled);}
 [Test]public void RioMarksOneNearestLivingTargetAndExpires(){var owner=Member("city_rio",0);var near=new GameObject("near");cleanup.Add(near);near.transform.position=Vector3.right;var a=near.AddComponent<MinionController>();a.enabled=false;var far=new GameObject("far");cleanup.Add(far);far.transform.position=Vector3.right*10;var b=far.AddComponent<MinionController>();b.enabled=false;ChargeTo(2);Assert.IsTrue(tactics.ActivateStage(0));Assert.That(tactics.MinionDamageMultiplier(a),Is.EqualTo(1.2f).Within(.001));Assert.AreEqual(1,tactics.MinionDamageMultiplier(b));tactics.TickEffects(8);Assert.AreEqual(1,tactics.MinionDamageMultiplier(a));}
 [TestCase(1,1.25f,1.1f,.05f)][TestCase(3,1.3f,1.15f,.06f)][TestCase(6,1.35f,1.2f,.07f)]
 public void ForeignEffectsSnapshotAllThreeAbilityRanks(int level,float partBonus,float speed,float healFraction){
  var run=new CampaignRun{mode="campaign",levels=new int[16]};for(int i=0;i<16;i++)run.levels[i]=level;
  typeof(CampaignRuntime).GetProperty("Run").SetValue(runtime,run);
  Member("city_cairo",0);Member("city_istanbul",1);Member("city_singapore",2);var wounded=Member("alpha",3);wounded.TakeDamage(90);
  ChargeTo(2);Assert.IsTrue(tactics.ActivateStage(0));
  Assert.That(tactics.DamageMultiplier("city_cairo","CHEST")/tactics.DamageMultiplier("city_cairo"),Is.EqualTo(partBonus).Within(.001));
  ChargeTo(1);Assert.IsTrue(tactics.ActivateStage(1));Assert.That(tactics.AttackSpeedMultiplier,Is.EqualTo(speed).Within(.001));
  ChargeTo(1);Assert.IsTrue(tactics.ActivateStage(2));for(int i=0;i<16;i++)run.levels[i]=1;
  tactics.TickEffects(1);Assert.That(wounded.Hp,Is.EqualTo(10+100*healFraction).Within(.001));
  Assert.That(tactics.DamageMultiplier("city_cairo","CHEST")/tactics.DamageMultiplier("city_cairo"),Is.EqualTo(partBonus).Within(.001));
 }
 [Test]public void RioWithoutLivingTargetHasNoBonusAndEndClearsAllEffects(){
  Member("city_rio",0);Member("city_istanbul",1);ChargeTo(2);Assert.IsTrue(tactics.ActivateStage(0));Assert.AreEqual(1,tactics.MinionDamageMultiplier(null));
  ChargeTo(1);Assert.IsTrue(tactics.ActivateStage(1));Assert.Greater(tactics.AttackSpeedMultiplier,1);
  typeof(BattleTactics).GetMethod("HandleEnded",Flags).Invoke(tactics,new object[]{true});
  Assert.IsFalse(tactics.IsActive);Assert.AreEqual(1,tactics.AttackSpeedMultiplier);Assert.AreEqual(1,tactics.DamageMultiplier("city_cairo","HEAD"));Assert.IsFalse(tactics.ActivateStage(1));
 }

}
