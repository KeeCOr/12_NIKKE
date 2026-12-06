using NUnit.Framework;
using UnityEngine;
using System.Reflection;
public class MeleeCombatTests {
 GameObject root,enemy; SquadMemberConfigSO config; SquadMemberController member; MeleeAttackController melee; int hits,bullets;
 [SetUp] public void Setup() {
  hits=bullets=0;GameEvents.ClearAllListeners(); root=new GameObject("MeleeTest"); root.SetActive(false);
  config=ScriptableObject.CreateInstance<SquadMemberConfigSO>(); config.id="charlie";config.hp=100;
  config.weapon=MeleeWeaponPresets.Apply(new WeaponConfig {damage=10,fireRate=.5f},"charlie",1);
  member=root.AddComponent<SquadMemberController>();member.Initialize(config,null);melee=member.Melee;
  GameEvents.OnConfirmedCombatHit+=OnHit;GameEvents.OnFireBullet+=OnBullet;
 }
 void OnHit(string id){hits++;} void OnBullet(BulletData data){bullets++;}
 [TearDown]public void Cleanup(){GameEvents.ClearAllListeners();Object.DestroyImmediate(root);Object.DestroyImmediate(enemy);Object.DestroyImmediate(config);}
 void Enemy(Vector2 position){
  enemy=new GameObject("RealTarget");enemy.transform.position=position;enemy.AddComponent<BoxCollider2D>();
  var m=enemy.AddComponent<MinionController>();m.enabled=false;
  typeof(MinionController).GetField("_hp",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(m,10000f);Physics2D.SyncTransforms();
 }
 [Test]public void TimedContactEmitsOneHitAndNoBulletThenReturnsHome(){
  Enemy(new Vector2(1,.378f));for(int i=0;i<30&&melee.State!=MeleeAttackState.Windup;i++){melee.Tick(.01f,false);Physics2D.SyncTransforms();}Assert.AreEqual(MeleeAttackState.Windup,melee.State);Assert.AreEqual(0,hits);
  for(int i=0;i<65;i++)melee.Tick(.01f,false);
  Assert.AreEqual(1,hits);Assert.AreEqual(0,bullets);
  for(int i=0;i<8;i++)melee.Tick(.01f,true);
  Assert.AreEqual(Vector3.zero,root.transform.position);Assert.AreEqual(1,hits);
 }
 [Test]public void WindupCoverCancellationCannotDealLateDamage(){
  Enemy(new Vector2(1,.378f));for(int i=0;i<30&&melee.State!=MeleeAttackState.Windup;i++){melee.Tick(.01f,false);Physics2D.SyncTransforms();}Assert.AreEqual(MeleeAttackState.Windup,melee.State);
  for(int i=0;i<100;i++)melee.Tick(.01f,true);
  Assert.AreEqual(0,hits);Assert.AreEqual(0,bullets);Assert.AreEqual(Vector3.zero,root.transform.position);
 }
 [Test]public void FarColliderCannotBeHitOrCauseUnboundedApproach(){
  Enemy(new Vector2(30,12));for(int i=0;i<200;i++)melee.Tick(.01f,false);
  Assert.AreEqual(0,hits);Assert.AreEqual(Vector3.zero,root.transform.position);
 }
 [Test]public void ApproachMovesActualRootAndCancellationReturnsExactBaseline(){
  Enemy(new Vector2(3.8f,1.44f));for(int i=0;i<20;i++)melee.Tick(.01f,false);
  Assert.Greater(root.transform.position.x,0);Assert.Greater(root.transform.position.y,0);Assert.LessOrEqual(root.transform.position.magnitude,2.5f);
  for(int i=0;i<100;i++)melee.Tick(.01f,true);
  Assert.AreEqual(Vector3.zero,root.transform.position);Assert.AreEqual(0,hits);
 }
 [Test]public void DistantEnemyIsApproachedStruckOnceAndReturnsWithoutCoverCommand(){
  Enemy(new Vector2(9,3));float furthest=0;bool returned=false;
  for(int i=0;i<700;i++){melee.Tick(.01f,false);Physics2D.SyncTransforms();furthest=Mathf.Max(furthest,root.transform.position.magnitude);if(hits>0&&melee.State==MeleeAttackState.Waiting){returned=true;break;}}
  Assert.Greater(furthest,5,"Melee should visibly advance to a distant enemy");Assert.AreEqual(1,hits);Assert.IsTrue(returned);Assert.AreEqual(Vector3.zero,root.transform.position);Assert.AreEqual(0,bullets);
 }
 [Test]public void MeleeShrinksWithGroundDepthAndRestoresExactHomeScale(){
  var original=new Vector3(1.2f,1.4f,1);root.transform.localScale=original;melee.Initialize(member);
  Enemy(new Vector2(9,3));
  for(int i=0;i<120 && root.transform.position.y<2.25f;i++){melee.Tick(.01f,false);Physics2D.SyncTransforms();}
  Assert.Greater(root.transform.position.y,2.1f);Assert.Less(root.transform.localScale.x,original.x*.99f,"Outbound melee size must shrink with ground depth");
  for(int i=0;i<500;i++)melee.Tick(.01f,true);
  Assert.AreEqual(Vector3.zero,root.transform.position);Assert.AreEqual(original,root.transform.localScale);
 }

 [Test]public void NearbyEnemyStillHasAnOutboundStepBeforeWindup(){
  Enemy(new Vector2(1,.378f));melee.Tick(.01f,false);Assert.AreEqual(MeleeAttackState.Approaching,melee.State);Assert.Greater(root.transform.position.x,0);Assert.AreEqual(0,hits);
 }

}
