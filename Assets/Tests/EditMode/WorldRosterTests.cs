using NUnit.Framework;
public class WorldRosterTests {
 [Test] public void WorldRosterHasSixteenStableDistinctIdsAndExpandedSave(){
  Assert.AreEqual(16,CampaignRules.MemberCount);Assert.AreEqual("alpha",CampaignRoster.Ids[0]);Assert.AreEqual("hotel",CampaignRoster.Ids[7]);Assert.AreEqual("city_tokyo",CampaignRoster.Ids[8]);
  var p=CampaignRules.Create(1);Assert.AreEqual(16,p.levels.Length);Assert.AreEqual(16,p.shards.Length);Assert.AreEqual(16,p.owned.Length);Assert.IsFalse(p.owned[15]);
 }
 [Test] public void EightMemberSaveExpandsWithoutChangingOldValuesOrPendingReceipt(){
  var p=CampaignRules.Create(1);p.levels=new[]{6,2,3,4,5,1,1,1};p.weaponLevels=new[]{2,3,4,5,6,1,1,1};p.shards=new[]{15,20,30,40,50,60,70,80};p.stars=new[]{5,4,3,2,1,0,0,0};p.legacyAbilityRankFloor=new[]{3,2,1,1,1,1,1,1};p.owned=new[]{true,true,true,true,true,false,false,false};
  p.pendingDraw=new ShardDraw{id="v181",memberIndex=7,count=10};p.tickets=2;CampaignRules.Normalize(p);
  Assert.AreEqual(6,p.levels[0]);Assert.AreEqual(5,p.stars[0]);Assert.AreEqual(15,p.shards[0]);Assert.AreEqual(3,p.legacyAbilityRankFloor[0]);Assert.AreEqual(2,p.tickets);Assert.AreEqual("v181",p.pendingDraw.id);Assert.IsFalse(p.owned[8]);Assert.AreEqual(1,p.weaponChoices[8]);
  Assert.IsTrue(ShardRules.TryResolveDraw(p,out var receipt,out _));Assert.AreEqual(90,p.shards[7]);Assert.AreEqual(7,receipt.memberIndex);
 }
 [Test] public void ContactRewardsAreManualTargetedAndCannotRepeat(){
  var p=CampaignRules.Create(1);p.cleared[0]=true;p.worldWins=2;Assert.IsTrue(WorldSquadRules.TryClaimContact(p,out _));Assert.AreEqual(20,p.shards[8]);Assert.IsFalse(p.owned[8]);Assert.IsTrue(WorldSquadRules.TryClaimContact(p,out _));Assert.AreEqual(20,p.shards[9]);Assert.IsFalse(WorldSquadRules.TryClaimContact(p,out _));Assert.AreEqual(20,p.shards[8]);
  Assert.IsTrue(ShardRules.TryUnlock(p,8,out _));Assert.IsTrue(CampaignRules.TrySetFormation(p,new[]{8,1,2,3,4},out _));Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,2,out _));Assert.AreEqual(1,p.pendingRun.weaponChoices[8]);p.weaponChoices[2]=1;Assert.AreEqual(0,p.pendingRun.weaponChoices[2]);
 }
}

