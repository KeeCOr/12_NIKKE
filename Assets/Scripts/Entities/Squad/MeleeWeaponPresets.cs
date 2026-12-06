using UnityEngine;

public static class MeleeWeaponPresets {
 public static bool Supports(string id) => Mode(id)!=AttackMode.Ranged;
 static AttackMode Mode(string id) {
  switch(id) {
   case "charlie": case "city_tokyo": return AttackMode.Blade;
   case "delta": case "city_newyork": case "city_cairo": return AttackMode.Hammer;
   case "golf": case "city_paris": case "city_london": case "city_istanbul": return AttackMode.Spear;
   default:return AttackMode.Ranged;
  }
 }
 public static WeaponConfig Apply(WeaponConfig ranged,string memberId,int choice) {
  if(choice!=1 || !Supports(memberId) || ranged==null)return ranged;
  var w=JsonUtility.FromJson<WeaponConfig>(JsonUtility.ToJson(ranged));
  w.attackMode=Mode(memberId); w.magazineSize=0; w.reloadTime=0;
  switch(w.attackMode) {
   case AttackMode.Blade:w.name="에너지 블레이드";w.meleeReach=1.6f;w.meleeWindup=.18f;w.meleeActive=.10f;w.meleeRecovery=.42f;break;
   case AttackMode.Hammer:w.name="충격 해머";w.meleeReach=1.5f;w.meleeRadius=1f;w.meleeWindup=.40f;w.meleeActive=.12f;w.meleeRecovery=.88f;break;
   default:w.name="방패창";w.meleeReach=2.4f;w.meleeWidth=.6f;w.meleeWindup=.24f;w.meleeActive=.12f;w.meleeRecovery=.64f;break;
  }
  if(memberId=="city_tokyo"){w.meleeWindup=.14f;w.meleeRecovery=.32f;}
  if(memberId=="city_newyork")w.meleeRadius=.8f;
  if(memberId=="city_cairo"){w.meleeRadius=0;w.meleeWindup=.5f;w.meleeRecovery=1.1f;}
  float cycle=w.meleeWindup+w.meleeActive+w.meleeRecovery;
  w.damage=ranged.damage*cycle/Mathf.Max(.1f,ranged.fireRate)*(w.attackMode==AttackMode.Hammer?.8f:1f);
  w.maxRange=w.meleeReach;return w;
 }
}
