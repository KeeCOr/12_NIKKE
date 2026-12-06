#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LocalGameMetrics
{
    public static class UnityMetrics
    {
        private static readonly Dictionary<string,GameMetrics> Instances=new Dictionary<string,GameMetrics>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { DisposeAll(); Application.quitting-=DisposeAll; Application.quitting+=DisposeAll; }
        private static void DisposeAll() { foreach(var value in Instances.Values)value.Dispose();Instances.Clear(); }
        public static GameMetrics Create(string gameId, string buildId, Dictionary<string,Dictionary<string,string>> schemas)
        {
            GameMetrics existing;if(Instances.TryGetValue(gameId,out existing))return existing;
            var options=new GameMetricsOptions {GameId=gameId,BuildId=buildId,RootDirectory=Application.persistentDataPath,EventSchemas=schemas};
            if(Application.isBatchMode) { options.Environment="qa";options.ActorType="automation"; }
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i+1<args.Length;i++) {
                if(args[i]=="-metrics-env") options.Environment=args[i+1];
                if(args[i]=="-metrics-actor") options.ActorType=args[i+1];
            }
            // Test output override is accepted only when explicitly labelled QA automation.
            if(options.Environment=="qa" && options.ActorType=="automation")
                for(int i=0;i+1<args.Length;i++) if(args[i]=="-metrics-root") options.RootDirectory=args[i+1];
            var metrics=GameMetrics.Create(options);Instances[gameId]=metrics;return metrics;
        }
    }
}
#endif
