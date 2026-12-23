using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MetricsFlowTests {
    GameObject owned;
    [UnityTest] public IEnumerator SavedSettlementOnlyEmitsTerminalAfterSuccessfulRetry() {
        AudioListener.volume=0;
        var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-metrics-root");
        Assert.That(index,Is.GreaterThanOrEqualTo(0));
        string root=args[index+1],save=Path.Combine(root,"isolated-save","campaign.json");
        CampaignRuntime.SavePathOverride=save;
        Assert.That(CampaignRuntime.Instance,Is.Null);
        owned=new GameObject("MetricsFixtureCampaign");var runtime=owned.AddComponent<CampaignRuntime>();
        yield return null;
        Assert.That(runtime.Mutate((CampaignProgress p,out string error)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;error=null;return true;}),Is.True);
        var folder=Path.Combine(root,"telemetry","game-12");
        Assert.That(Directory.Exists(folder),Is.True,"Actual campaign hooks create telemetry");
        Func<string[]> readAll=()=> {using(var f=new FileStream(Directory.GetFiles(folder,"*.jsonl").Single(),FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var r=new StreamReader(f))return r.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);};
        int baseline=readAll().Length;
        Func<string[]> read=()=>readAll().Skip(baseline).ToArray();
        Assert.That(runtime.Launch("campaign",0),Is.True);yield return null;Time.timeScale=0;
        string blocked=Path.Combine(root,"blocked-save-target");Directory.CreateDirectory(blocked);
        typeof(CampaignRuntime).GetProperty("SavePath").SetValue(runtime,blocked);
        Assert.That(runtime.Complete(true,0),Is.False,"Failed durable commit must remain pending");
        Assert.That(read().Count(x=>x.Contains("\"event_name\":\"run_ended\"")),Is.Zero);
        Assert.That(read().Count(x=>x.Contains("\"event_name\":\"settlement_committed\"")),Is.Zero);
        typeof(CampaignRuntime).GetProperty("SavePath").SetValue(runtime,save);
        Assert.That(runtime.RetrySettlement(),Is.True);
        Assert.That(runtime.Progress.supplies,Is.EqualTo(150));
        Assert.That(runtime.Complete(true,0),Is.True);Assert.That(runtime.Progress.supplies,Is.EqualTo(150));
        Assert.That(runtime.Mutate((CampaignProgress p,out string error)=>CampaignRules.TryUpgradeMember(p,0,out error)),Is.True);
        Assert.That(runtime.Progress.supplies,Is.EqualTo(100));
        var rows=read();
        Assert.That(rows.Count(x=>x.Contains("\"event_name\":\"run_started\"")),Is.EqualTo(1));
        Assert.That(rows.Count(x=>x.Contains("\"event_name\":\"run_ended\"")),Is.EqualTo(1));
        Assert.That(rows.Count(x=>x.Contains("\"event_name\":\"settlement_committed\"")),Is.EqualTo(1));
        Assert.That(rows.Single(x=>x.Contains("\"event_name\":\"settlement_committed\"")),Does.Contain("\"supplies_awarded\":150"));
        Assert.That(rows.Where(x=>x.Contains("\"event_name\":\"resource_committed\"")&&x.Contains("\"resource_id\":\"supplies\"")).Count(),Is.EqualTo(2));
        Assert.That(CampaignSave.Load(save,out var status).supplies,Is.EqualTo(100));
        Assert.That(rows.All(x=>x.Contains("\"environment\":\"qa\"")&&x.Contains("\"actor_type\":\"automation\"")),Is.True);
    }
    [TearDown] public void Cleanup(){Time.timeScale=1;CampaignRuntime.SavePathOverride=null;if(owned!=null)UnityEngine.Object.DestroyImmediate(owned);}
}
