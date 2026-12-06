using NUnit.Framework;
public class TacticalFormationInfoTests {
 [Test]public void CompleteSquadReportsThreeStageCoverage(){var f=new[]{0,1,2,3,4};CollectionAssert.AreEqual(new[]{1,2,2},TacticalFormationInfo.Counts(f));StringAssert.Contains("3단계 연계 가능",TacticalFormationInfo.Describe(f));}
 [Test]public void MissingStageIsAdviceRatherThanAFormationMutation(){var f=new[]{0,5,6,10,12};var before=(int[])f.Clone();var text=TacticalFormationInfo.Describe(f);StringAssert.Contains("파쇄",text);StringAssert.Contains("집중",text);StringAssert.Contains("부족",text);CollectionAssert.AreEqual(before,f);}
 [Test]public void InvalidOrEmptyEntriesAreIgnored(){CollectionAssert.AreEqual(new[]{0,0,0},TacticalFormationInfo.Counts(null));CollectionAssert.AreEqual(new[]{1,0,0},TacticalFormationInfo.Counts(new[]{-1,16,0}));}
}
