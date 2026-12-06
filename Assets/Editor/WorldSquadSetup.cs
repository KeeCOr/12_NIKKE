using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class WorldSquadSetup {
 public static void Apply(){
  var roster=AssetDatabase.LoadAssetAtPath<CampaignRoster>("Assets/Resources/Campaign/Roster.asset");if(roster==null)throw new Exception("Existing roster missing");
  Array.Resize(ref roster.members,16);Array.Resize(ref roster.sprites,16);roster.battleSprites=new Sprite[16];roster.meleeReady=new Sprite[16];roster.meleeActive=new Sprite[16];roster.meleeRecovery=new Sprite[16];
  int[] templates={2,0,6,3,5,3,7,6};
  for(int i=0;i<16;i++){
   string id=CampaignRoster.Ids[i],path="Assets/Sprites/Character/CityCombat/"+id+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
   var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(imp==null)throw new Exception("Missing city sprite "+path);
   bool melee=WorldSquadRules.SupportsMelee(i);int count=melee?4:i>=8?2:1;
   imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=count==1?SpriteImportMode.Single:SpriteImportMode.Multiple;imp.spritePixelsPerUnit=100;imp.maxTextureSize=4096;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.isReadable=true;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=count==2?tex.GetPixels32():null;var frames=new SpriteMetaData[count];
   for(int j=0;j<count;j++){int left=(int)((long)tex.width*j/count),right=(int)((long)tex.width*(j+1)/count);Rect rect=new Rect(left,0,right-left,tex.height);if(count==2){int lo=right,hi=left,bottom=tex.height,top=0;for(int y=0;y<tex.height;y++)for(int x=left;x<right;x++)if(pixels[y*tex.width+x].a>48){lo=Math.Min(lo,x);hi=Math.Max(hi,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}if(lo<hi)rect=new Rect(lo,bottom,hi-lo+1,top-bottom+1);}
    frames[j]=new SpriteMetaData{name=id+"_"+j,rect=rect,alignment=(int)SpriteAlignment.Center,pivot=new Vector2(.5f,.5f)};}
#pragma warning disable 0618
   if(count>1)imp.spritesheet=frames;
   imp.isReadable=false;EditorUtility.SetDirty(imp);
#pragma warning restore 0618
   imp.SaveAndReimport();var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();if(sprites.Length!=count)throw new Exception("Invalid pose count "+id+" expected "+count+" got "+sprites.Length);
   if(i>=8){string cfgPath="Assets/Resources/Campaign/"+id+".asset";var cfg=AssetDatabase.LoadAssetAtPath<SquadMemberConfigSO>(cfgPath);if(cfg==null){cfg=ScriptableObject.CreateInstance<SquadMemberConfigSO>();AssetDatabase.CreateAsset(cfg,cfgPath);}JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(roster.members[templates[i-8]]),cfg);cfg.id=id;cfg.label=CampaignRoster.Names[i];cfg.special=SpecialType.None;cfg.specialVal=1;cfg.hp=i==10||i==11||i==13?130:100;cfg.weapon.name=i==12?"의무 카빈":i==14?"정찰 소총":"전술 기본총";roster.members[i]=cfg;roster.sprites[i]=sprites[0];EditorUtility.SetDirty(cfg);}
   roster.battleSprites[i]=sprites[i>=8?1:0];
   if(melee){roster.meleeReady[i]=sprites[1];roster.meleeActive[i]=sprites[2];roster.meleeRecovery[i]=sprites[3];}
  }
  EditorUtility.SetDirty(roster);PlayerSettings.bundleVersion="1.9.0";AssetDatabase.SaveAssets();Debug.Log("[WorldSquadSetup] 16 city members and real combat poses imported without scene reset.");
 }
}
