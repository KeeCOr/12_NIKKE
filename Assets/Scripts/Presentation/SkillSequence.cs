using System.Collections.Generic;
using UnityEngine;

public sealed class SkillCastCue {
 public SquadMemberController Owner;
 public int Index;public bool Ultimate,Impacted,Cancelled;
 public float Age,Power;public PersonalSkill Skill;
 public BossPartController Part;public MinionController[] Minions;
 public readonly List<Vector3> Targets=new List<Vector3>();
 public float Windup=>SkillSequence.Windup(Ultimate);
 public float Duration=>SkillSequence.Duration(Ultimate);
}
public struct SkillBodyPose {public Vector2 Offset,Scale;public float Angle,Charge,Kick;}
public sealed class CitySkillLook {
 public readonly string Motif;public readonly Color Color;public readonly float Lean;
 public CitySkillLook(string motif,string hex,float lean){Motif=motif;ColorUtility.TryParseHtmlString(hex,out var color);Color=color;Lean=lean;}
}
public static class SkillSequence {
 public static readonly CitySkillLook[] Looks={
  new CitySkillLook("한강 저격선","#7CCFFF",4),new CitySkillLook("항만 파도","#26CBCD",7),
  new CitySkillLook("태양 화염참","#FF6242",15),new CitySkillLook("개항 항로","#B99BFF",10),
  new CitySkillLook("원자 궤도","#63F2D3",3),new CitySkillLook("빛고을 광휘","#FFD67C",-5),
  new CitySkillLook("강철 육각벽","#60B5FF",-10),new CitySkillLook("해풍 나선","#A1EDB6",5),
  new CitySkillLook("네온 교차참","#FF79C6",19),new CitySkillLook("빛의 첨탑","#B4C5FF",11),
  new CitySkillLook("시계 방벽","#99BFFF",-9),new CitySkillLook("스카이라인","#FFB454",13),
  new CitySkillLook("정원 꽃잎","#8EE9AD",-4),new CitySkillLook("태양 피라미드","#EFC56A",14),
  new CitySkillLook("카니발 리본","#76D8EA",8),new CitySkillLook("해협 연결교","#B4ACFF",9)
 };
 public static float Windup(bool ultimate)=>ultimate?.42f:.18f;
 public static float Duration(bool ultimate)=>ultimate?1.22f:.56f;
 public static SkillBodyPose Pose(int index,bool ultimate,float age){
  var pose=new SkillBodyPose{Scale=Vector2.one};if(index<0||index>=16||age<0||age>=Duration(ultimate))return pose;
  float w=Windup(ultimate),strength=ultimate?1.5f:1;
  float charge=age<w?Mathf.SmoothStep(0,1,age/w):0;
  // Short impact hold followed by a smooth recovery, rather than a continuous wobble.
  float hit=age>=w?1-Mathf.SmoothStep(0,1,Mathf.Max(0,age-w-(ultimate?.1f:.035f))/(Duration(ultimate)-w-(ultimate?.1f:.035f))):0;
  pose.Charge=charge;pose.Kick=hit;
  pose.Angle=Looks[index].Lean*(charge*.45f-hit)*strength;
  pose.Offset=new Vector2((hit*.045f-charge*.018f)*strength,hit*.015f*strength);
  pose.Scale=new Vector2(1+hit*.025f*strength,1-charge*.025f+hit*.015f);
  return pose;
 }
}
