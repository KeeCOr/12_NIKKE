using System;
public static class WorldSquadRules {
 public static bool SupportsMelee(int i)=>i==2||i==3||i==6||i==8||i==9||i==10||i==11||i==13||i==15;
 public static int DefaultChoice(int i)=>i>=8&&SupportsMelee(i)?1:0;
 public static void Normalize(CampaignProgress p){
  var old=p.weaponChoices;var choices=new int[CampaignRules.MemberCount];for(int i=0;i<choices.Length;i++)choices[i]=SupportsMelee(i)?(old!=null&&i<old.Length?Math.Max(0,Math.Min(1,old[i])):DefaultChoice(i)):0;p.weaponChoices=choices;
  p.worldWins=Math.Max(0,p.worldWins);p.worldClaimed=Math.Max(0,Math.Min(8,p.worldClaimed));p.worldVersion=1;
  if(p.pendingRun!=null){var r=p.pendingRun;var a=new int[CampaignRules.MemberCount];for(int i=0;i<a.Length;i++)a[i]=SupportsMelee(i)?(r.weaponChoices!=null&&i<r.weaponChoices.Length?Math.Max(0,Math.Min(1,r.weaponChoices[i])):DefaultChoice(i)):0;r.weaponChoices=a;}
 }
 public static bool TrySetWeapon(CampaignProgress p,int index,int choice,out string error){
  if(index<0||index>=CampaignRules.MemberCount||!p.owned[index]||choice<0||choice>1||choice==1&&!SupportsMelee(index)||index>=8&&SupportsMelee(index)&&choice!=1){error="장착할 수 없는 무기입니다.";return false;}p.weaponChoices[index]=choice;error=null;return true;
 }
 public static bool TryClaimContact(CampaignProgress p,out string error){
  if(!p.cleared[0]||p.worldClaimed>=8||p.worldWins<=p.worldClaimed){error="A 승리 후 일반 작전 승리가 더 필요합니다.";return false;}
  int i=8+p.worldClaimed;if(!ShardRules.AwardMilestone(p,"world-contact-"+i,i,20)){error="이미 수령한 도시 연락입니다.";return false;}p.worldClaimed++;error=null;return true;
 }
}
