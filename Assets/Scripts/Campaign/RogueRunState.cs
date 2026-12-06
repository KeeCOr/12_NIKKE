using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class RogueCard {
 public readonly string Name,Description;
 public RogueCard(string name,string description){Name=name;Description=description;}
}
public sealed class RogueRunState {
 public static readonly RogueCard[] Cards={
  new RogueCard("탄도 증폭","사격 일반 공격 피해 +18%"),new RogueCard("돌격 교범","근접 일반 공격 피해 +22%"),
  new RogueCard("과충전 회로","액티브·필살기 직접 피해 / 회복 / 강화량 +20%"),new RogueCard("순환 장치","액티브 재사용 대기시간 회복 속도 +25%"),
  new RogueCard("구조 보강","아군이 받는 피해 -12% (중첩 곱연산)"),new RogueCard("공명 축전기","필살기 시간·명중 충전 속도 +25%"),
  new RogueCard("응급 구호품","즉시 생존 아군 체력 25% 회복"),new RogueCard("전술 가속","모든 대원 일반 공격 속도 +12%")
 };
 readonly int[] stacks=new int[8]; readonly System.Random random;
 readonly List<int> offer=new List<int>();
 public IReadOnlyList<int> Offer=>offer.AsReadOnly();
 public int Picks{get;private set;}
 public int Available{get;private set;}=1;
 public RogueRunState(int seed){random=new System.Random(seed);}
 public int Stack(int id)=>id>=0&&id<stacks.Length?stacks[id]:0;
 public void Advance(float elapsed){if(float.IsNaN(elapsed)||float.IsInfinity(elapsed))return;Available=elapsed>=70?4:elapsed>=45?3:elapsed>=20?2:1;}
 public bool Prepare(){if(offer.Count>0)return true;if(Picks>=Available)return false;var candidates=new List<int>();for(int i=0;i<stacks.Length;i++)if(stacks[i]<2)candidates.Add(i);while(offer.Count<3&&candidates.Count>0){int n=random.Next(candidates.Count);offer.Add(candidates[n]);candidates.RemoveAt(n);}return offer.Count==3;}
 public bool Select(int id){if(!offer.Contains(id)||Picks>=Available||Stack(id)>=2)return false;stacks[id]++;Picks++;offer.Clear();return true;}
 public float Damage(bool melee)=>1+(melee?.22f*Stack(1):.18f*Stack(0));
 public float SkillPower=>1+.2f*Stack(2);
 public float CooldownRate=>1+.25f*Stack(3);
 public float Incoming=>Mathf.Pow(.88f,Stack(4));
 public float ChargeRate=>1+.25f*Stack(5);
 public float AttackRate=>1+.12f*Stack(7);
 public string Summary {get{var parts=new List<string>();for(int i=0;i<stacks.Length;i++)if(stacks[i]>0)parts.Add(Cards[i].Name+" ×"+stacks[i]);return parts.Count==0?"아직 선택한 강화 없음":string.Join(" · ",parts);}}
}
