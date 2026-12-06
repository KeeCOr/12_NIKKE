using System;
using UnityEngine;

public enum PersonalEffect { Strike, Sweep, Heal, Guard, Rally, Expose }
public sealed class PersonalSkill {
 public readonly string Name, Description;
 public readonly PersonalEffect Effect;
 public readonly float Power, Duration, Cooldown;
 public PersonalSkill(string name,string description,PersonalEffect effect,float power,float duration=0,float cooldown=18){Name=name;Description=description;Effect=effect;Power=power;Duration=duration;Cooldown=cooldown;}
}
public static class CombatAbilityRules {
 // Strike/sweep power is seconds of the user's grown weapon DPS; melee uses its whole attack cycle.
 public static readonly PersonalSkill[] Active = {
  new PersonalSkill("한강 조준","조준 부위에 공격력 3초분 피해",PersonalEffect.Strike,3,0,16),
  new PersonalSkill("항만 탄막","군집 전체에 공격력 1.5초분 피해",PersonalEffect.Sweep,1.5f,0,18),
  new PersonalSkill("달구벌 열기","자신 피해 +35% · 6초",PersonalEffect.Rally,.35f,6,16),
  new PersonalSkill("개항 충격","군집 전체에 공격력 2초분 피해",PersonalEffect.Sweep,2,0,20),
  new PersonalSkill("연구도시 해석","조준 부위 받는 피해 +25% · 6초",PersonalEffect.Expose,.25f,6,18),
  new PersonalSkill("빛고을 구호","생존 아군 전체 최대 체력 12% 회복",PersonalEffect.Heal,.12f,0,20),
  new PersonalSkill("철의 방호","전체 아군 받는 피해 -25% · 6초",PersonalEffect.Guard,.25f,6,20),
  new PersonalSkill("해풍 관측","조준 부위 받는 피해 +20% · 8초",PersonalEffect.Expose,.2f,8,18),
  new PersonalSkill("전광 발도","자신 피해 +40% · 5초",PersonalEffect.Rally,.4f,5,14),
  new PersonalSkill("센강 관통","조준 부위에 공격력 3.5초분 피해",PersonalEffect.Strike,3.5f,0,20),
  new PersonalSkill("안개 방벽","전체 아군 받는 피해 -30% · 5초",PersonalEffect.Guard,.3f,5,18),
  new PersonalSkill("블록 브레이커","군집 전체에 공격력 2.2초분 피해",PersonalEffect.Sweep,2.2f,0,22),
  new PersonalSkill("가든 응급망","생존 아군 전체 최대 체력 15% 회복",PersonalEffect.Heal,.15f,0,22),
  new PersonalSkill("사막 균열","조준 부위 받는 피해 +30% · 5초",PersonalEffect.Expose,.3f,5,20),
  new PersonalSkill("능선 교차사격","자신 피해 +30% · 8초",PersonalEffect.Rally,.3f,8,20),
  new PersonalSkill("해협 신호","자신 피해 +25% · 8초",PersonalEffect.Rally,.25f,8,16)
 };
 public static readonly PersonalSkill[] Ultimate = {
  new PersonalSkill("서울 · 새벽의 일격","조준 부위에 공격력 12초분 피해",PersonalEffect.Strike,12),
  new PersonalSkill("부산 · 만조 포격","군집 전체에 공격력 6초분 피해",PersonalEffect.Sweep,6),
  new PersonalSkill("대구 · 태양의 칼날","자신 피해 +100% · 10초",PersonalEffect.Rally,1,10),
  new PersonalSkill("인천 · 대륙의 충격","군집 전체에 공격력 8초분 피해",PersonalEffect.Sweep,8),
  new PersonalSkill("대전 · 임계점 해석","조준 부위 받는 피해 +60% · 10초",PersonalEffect.Expose,.6f,10),
  new PersonalSkill("광주 · 꺼지지 않는 빛","생존 아군 전체 최대 체력 45% 회복",PersonalEffect.Heal,.45f),
  new PersonalSkill("울산 · 강철의 성채","전체 아군 받는 피해 -60% · 10초",PersonalEffect.Guard,.6f,10),
  new PersonalSkill("제주 · 폭풍의 눈","조준 부위에 공격력 8초분 피해",PersonalEffect.Strike,8),
  new PersonalSkill("도쿄 · 네온 일섬","조준 부위에 공격력 10초분 피해",PersonalEffect.Strike,10),
  new PersonalSkill("파리 · 빛의 첨탑","자신 피해 +90% · 12초",PersonalEffect.Rally,.9f,12),
  new PersonalSkill("런던 · 불침의 수호","전체 아군 받는 피해 -55% · 12초",PersonalEffect.Guard,.55f,12),
  new PersonalSkill("뉴욕 · 스카이라인 붕쇄","군집 전체에 공격력 9초분 피해",PersonalEffect.Sweep,9),
  new PersonalSkill("싱가포르 · 생명의 정원","생존 아군 전체 최대 체력 55% 회복",PersonalEffect.Heal,.55f),
  new PersonalSkill("카이로 · 왕조의 단죄","조준 부위에 공격력 14초분 피해",PersonalEffect.Strike,14),
  new PersonalSkill("리우 · 카니발 일제사격","군집 전체에 공격력 7초분 피해",PersonalEffect.Sweep,7),
  new PersonalSkill("이스탄불 · 대륙의 연결","자신 피해 +80% · 14초",PersonalEffect.Rally,.8f,14)
 };
 public static PersonalSkill Get(int index,bool ultimate) => index>=0&&index<Active.Length?(ultimate?Ultimate[index]:Active[index]):null;
 public static float WeaponDps(WeaponConfig weapon) => weapon.damage / Mathf.Max(.1f,weapon.attackMode==AttackMode.Ranged?weapon.fireRate:weapon.meleeWindup+weapon.meleeActive+weapon.meleeRecovery);
}
public sealed class PersonalSkillState {
 public float Cooldown {get;private set;}
 public float Charge {get;private set;}
 float hitCredit;
 public void Tick(float dt,float cooldownRate=1,float chargeRate=1){if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;Cooldown=Mathf.Max(0,Cooldown-dt*Mathf.Clamp(cooldownRate,1,3));Charge=Mathf.Min(100,Charge+dt*2*Mathf.Clamp(chargeRate,1,3));hitCredit=Mathf.Min(4,hitCredit+dt*4);}
 public void Hit(float chargeRate=1){if(hitCredit<1)return;hitCredit-=1;Charge=Mathf.Min(100,Charge+Mathf.Clamp(chargeRate,1,3));}
 public bool Use(bool ultimate,float cooldown){if(ultimate){if(Charge<100)return false;Charge=0;return true;}if(Cooldown>0)return false;Cooldown=Mathf.Clamp(cooldown,1,60);return true;}
}
