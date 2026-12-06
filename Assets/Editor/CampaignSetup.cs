using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CampaignSetup {
    public static void Apply() {
        Directory.CreateDirectory("Assets/Resources/Campaign");
        const string sheet="Assets/Sprites/Character/support_squad.png";
        AssetDatabase.ImportAsset(sheet,ImportAssetOptions.ForceUpdate);
        var importer=(TextureImporter)AssetImporter.GetAtPath(sheet);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.spritePixelsPerUnit=100;importer.maxTextureSize=4096;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(sheet);var pixels=texture.GetPixels32();int cell=texture.width/3;
        var frames=new SpriteMetaData[3];
        for(int i=0;i<3;i++){int left=cell,right=0,bottom=texture.height,top=0;
            for(int y=0;y<texture.height;y++)for(int x=0;x<cell;x++)if(pixels[y*texture.width+i*cell+x].a>48){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            if(left>=right)throw new InvalidOperationException("Empty support sprite");
            frames[i]=new SpriteMetaData{name=CampaignRoster.Ids[i+5],rect=new Rect(i*cell+left,bottom,right-left+1,top-bottom+1),alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)};
        }
#pragma warning disable 0618
        importer.spritesheet=frames;
#pragma warning restore 0618
        importer.isReadable=false;importer.SaveAndReimport();
        var roster=AssetDatabase.LoadAssetAtPath<CampaignRoster>("Assets/Resources/Campaign/Roster.asset");
        if(roster==null){roster=ScriptableObject.CreateInstance<CampaignRoster>();AssetDatabase.CreateAsset(roster,"Assets/Resources/Campaign/Roster.asset");}
        roster.members=new SquadMemberConfigSO[8];roster.sprites=new Sprite[8];
        string[] art={"1","4","5","2","3"};
        for(int i=0;i<5;i++){roster.members[i]=AssetDatabase.LoadAssetAtPath<SquadMemberConfigSO>("Assets/Configs/SquadConfig_"+new[]{"Alpha","Bravo","Charlie","Delta","Echo"}[i]+".asset");roster.sprites[i]=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Character/character ("+art[i]+").png");}
        var support=AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().ToArray();
        for(int i=5;i<8;i++){
            string path="Assets/Resources/Campaign/"+CampaignRoster.Ids[i].ToUpperInvariant()+".asset";var cfg=AssetDatabase.LoadAssetAtPath<SquadMemberConfigSO>(path);
            if(cfg==null){cfg=ScriptableObject.CreateInstance<SquadMemberConfigSO>();AssetDatabase.CreateAsset(cfg,path);}
            var template=roster.members[i==5?1:i==6?2:0];JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(template),cfg);
            cfg.id=CampaignRoster.Ids[i];cfg.label=CampaignRoster.Names[i];cfg.hp=i==6?140:100;cfg.special=SpecialType.None;cfg.specialVal=1;
            cfg.color=i==5?new Color(.2f,.85f,.7f):i==6?new Color(.95f,.65f,.22f):new Color(.85f,.25f,.75f);
            cfg.weapon.name=i==5?"Medic Carbine":i==6?"Guard Shotgun":"Recon Rifle";
            cfg.weapon.damage*=.8f;roster.members[i]=cfg;roster.sprites[i]=support.Single(s=>s.name==cfg.id);EditorUtility.SetDirty(cfg);
        }
        roster.battlefield=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Campaign/bg_command.png");EditorUtility.SetDirty(roster);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera",typeof(Camera));camera.tag="MainCamera";camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().backgroundColor=CampaignWidgets.Ink;
        new GameObject("CampaignRuntime").AddComponent<CampaignRuntime>();new GameObject("CampaignMenu",typeof(RectTransform)).AddComponent<CampaignUI>();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Lobby.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Game.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Result.unity",true)};
        PlayerSettings.bundleVersion="1.8.0";AssetDatabase.SaveAssets();Debug.Log("[CampaignSetup] Original 8-member roster, Lobby and three build scenes ready.");
    }
}
