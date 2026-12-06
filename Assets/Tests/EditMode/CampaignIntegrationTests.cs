using NUnit.Framework;
using UnityEditor;
using System.Linq;

public class CampaignIntegrationTests {
    [Test] public void LobbyIsTheFirstEnabledBuildScene() {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
        Assert.AreEqual("Assets/Scenes/Lobby.unity", scenes[0].path);
        Assert.IsTrue(scenes.Any(s => s.path == "Assets/Scenes/Game.unity"));
        Assert.IsTrue(scenes.Any(s => s.path == "Assets/Scenes/Result.unity"));
    }
    [Test] public void CampaignFlowHasDedicatedRuntimeAndMenu() {
        var assembly = typeof(GameManager).Assembly;
        Assert.IsNotNull(assembly.GetType("CampaignRuntime"));
        Assert.IsNotNull(assembly.GetType("CampaignUI"));
        Assert.IsNotNull(assembly.GetType("CampaignRoster"));
    }
    [Test] public void NewRosterMembersHaveCenteredPivotsToShareSquadGrounding() {
        var roster=UnityEngine.Resources.Load<CampaignRoster>("Campaign/Roster");Assert.IsNotNull(roster);
        Assert.AreEqual(16,roster.members.Length);Assert.AreEqual(16,roster.sprites.Length);
        for(int i=5;i<8;i++)Assert.That(roster.sprites[i].pivot.y/roster.sprites[i].rect.height,Is.EqualTo(.5f).Within(.001f),CampaignRoster.Ids[i]);
    }
    [Test] public void FirstOutcomeSaveFailureRetainsEarnedWinForRetry() {
        string directory=System.IO.Path.Combine("D:/CodexBuilds/tasks","outcome-"+System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);string path=System.IO.Path.Combine(directory,"save.json");
        var before=CampaignRuntime.SavePathOverride;CampaignRuntime.SavePathOverride=path;
        var go=new UnityEngine.GameObject("OutcomeSaveTest");
        try {
            var runtime=go.AddComponent<CampaignRuntime>();
            typeof(CampaignRuntime).GetMethod("Awake",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(runtime,null);
            Assert.IsTrue(runtime.Mutate((CampaignProgress p,out string e)=>CampaignRules.TryBeginRun(p,"campaign",0,CampaignRuntime.Now,out e)));
            typeof(CampaignRuntime).GetProperty("Run").SetValue(runtime,CampaignRules.Clone(runtime.Progress).pendingRun);
            using(var locked=new System.IO.FileStream(path,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.None)) {
                Assert.IsFalse(runtime.Complete(true,0));Assert.IsTrue(runtime.SettlementPending);
                Assert.AreEqual(0,runtime.Progress.supplies);
            }
            runtime.AbandonPending();Assert.AreEqual(150,runtime.Progress.supplies);
            Assert.IsFalse(runtime.RetrySettlement());Assert.AreEqual(150,CampaignSave.Load(path,out _).supplies);
        } finally {
            UnityEngine.Object.DestroyImmediate(go);CampaignRuntime.SavePathOverride=before;
            System.IO.Directory.Delete(directory,true);
        }
    }
}
