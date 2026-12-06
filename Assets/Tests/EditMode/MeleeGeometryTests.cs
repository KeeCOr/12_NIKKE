using NUnit.Framework;
using UnityEngine;
public class MeleeGeometryTests {
 [Test] public void ReachUsesRealColliderEdgeAndRejectsDisabledCollider() {
  var go=new GameObject("contact"); try {
   go.transform.position=new Vector3(2,0,0); var col=go.AddComponent<BoxCollider2D>(); col.size=new Vector2(2,1); Physics2D.SyncTransforms();
   var w=MeleeWeaponPresets.Apply(new WeaponConfig {damage=10,fireRate=.5f},"charlie",1);
   Assert.IsTrue(MeleeAttackController.Contains(w,Vector2.zero,Vector2.right,col));
   col.enabled=false; Assert.IsFalse(MeleeAttackController.Contains(w,Vector2.zero,Vector2.right,col));
  } finally {Object.DestroyImmediate(go);}
 }
 [Test] public void GunChoicePreservesOriginalObjectAndForeignCompatibility() {
  var gun=new WeaponConfig {damage=12,fireRate=.3f}; Assert.AreSame(gun,MeleeWeaponPresets.Apply(gun,"charlie",0));
  Assert.AreEqual(AttackMode.Spear,MeleeWeaponPresets.Apply(gun,"city_london",1).attackMode);
  Assert.AreEqual(12,gun.damage); Assert.AreEqual(AttackMode.Ranged,gun.attackMode);
 }
 [Test] public void SpearRejectsSideTargetAndApproachIsBoundedDiagonal() {
  var go=new GameObject("side"); try {
   go.transform.position=new Vector3(1,1,0); var col=go.AddComponent<CircleCollider2D>(); col.radius=.1f; Physics2D.SyncTransforms();
   var w=MeleeWeaponPresets.Apply(new WeaponConfig {damage=10,fireRate=.5f},"golf",1);
   Assert.IsFalse(MeleeAttackController.Contains(w,Vector2.zero,Vector2.right,col));
   var p=MeleeAttackController.ApproachPosition(Vector3.zero,100);
   Assert.That(p.magnitude,Is.EqualTo(MeleeAttackController.MaximumAdvance).Within(.001)); Assert.Greater(p.x,0); Assert.Greater(p.y,0);
  } finally {Object.DestroyImmediate(go);}
 }
}
