using System;
using System.IO;
using UnityEngine;

public static class CampaignSave {
    [Serializable] class Envelope { public string magic="SquadVsMonsterCampaign"; public int format=1; public CampaignProgress progress; }
    public static CampaignProgress Load(string path,out string status) {
        bool primary=File.Exists(path),backup=File.Exists(path+".bak");
        if(!primary&&!backup){status="new";return CampaignRules.Create(DateTimeOffset.UtcNow.ToUnixTimeSeconds());}
        if(TryRead(path,out var p,out var normalized)){status=normalized?"normalized":"ok";return p;}
        if(TryRead(path+".bak",out p,out normalized)){status="recovered backup"+(normalized?" (normalized)":"");return p;}
        status="corrupt or unsupported save; original files preserved; explicit recovery required";return null;
    }
    static bool TryRead(string path,out CampaignProgress p,out bool normalized) {
        p=null;normalized=false;
        try {
            if(!File.Exists(path))return false;
            string json=File.ReadAllText(path);
            // JsonUtility initializes missing fields: require explicit envelope markers first.
            if(!json.Contains("\"magic\"")||!json.Contains("\"format\"")||!json.Contains("\"progress\"")||!json.Contains("\"schemaVersion\""))return false;
            var envelope=JsonUtility.FromJson<Envelope>(json);
            if(envelope==null||envelope.magic!="SquadVsMonsterCampaign"||envelope.format!=1||envelope.progress==null||envelope.progress.schemaVersion!=1)return false;
            p=envelope.progress;string before=JsonUtility.ToJson(p);CampaignRules.Normalize(p);normalized=before!=JsonUtility.ToJson(p);return true;
        } catch(Exception) {p=null;return false;}
    }
    public static bool Save(string path,CampaignProgress progress,out string error) {
        string temp=null;
        try {
            if(progress==null||progress.schemaVersion!=1)throw new InvalidDataException("Unsupported campaign schema.");
            string full=Path.GetFullPath(path);string directory=Path.GetDirectoryName(full);
            Directory.CreateDirectory(directory);
            var copy=CampaignRules.Clone(progress);CampaignRules.Normalize(copy);
            string json=JsonUtility.ToJson(new Envelope{progress=copy},true);
            temp=full+".tmp."+Guid.NewGuid().ToString("N");
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                var bytes=System.Text.Encoding.UTF8.GetBytes(json);stream.Write(bytes,0,bytes.Length);stream.Flush(true);
            }
            if(File.Exists(full)) {
                // Do not replace the only healthy backup with a damaged primary during recovery.
                bool healthy=TryRead(full,out _,out _);
                File.Replace(temp,full,healthy?full+".bak":null);
            } else File.Move(temp,full);
            error=null;return true;
        } catch(Exception ex) { error="Save failed: "+ex.Message;return false; }
        finally {if(temp!=null)try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){} }
    }
}