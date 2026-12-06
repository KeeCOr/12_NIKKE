using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class TacticalFormationInfo {
 public static int[] Counts(int[] formation){var counts=new int[3];if(formation!=null)foreach(int id in formation)if(id>=0&&id<CampaignRoster.Ids.Length){int stage=CampaignUI.StageFor(id);if(stage>0&&stage<=3)counts[stage-1]++;}return counts;}
 public static string Describe(int[] formation){var n=Counts(formation);var missing=new List<string>();string[] names={"지원","파쇄","집중"};for(int i=0;i<3;i++)if(n[i]==0)missing.Add(names[i]);return $"지원 {n[0]} → 파쇄 {n[1]} → 집중 {n[2]}  |  "+(missing.Count==0?"3단계 연계 가능":"부족: "+string.Join(" · ",missing)+" · 편성 변경 권장");}
 public static string Badge(int stage)=>stage==1?"I":stage==2?"II":"III";
}

// Native cards use the original scene canvas; relative anchors survive its scaler/aspect ratio.
public static class TacticalHudLayout {
 static readonly string[] names={"ALPHA","BRAVO","CHARLIE","DELTA","ECHO"};
 public static RectTransform Card(int slot)=>slot>=0&&slot<5?GameObject.Find("Col_"+names[slot])?.GetComponent<RectTransform>():null;
 static void At(RectTransform r,Vector2 min,Vector2 max,Vector2 pivot,Vector2 position,Vector2 size){r.anchorMin=min;r.anchorMax=max;r.pivot=pivot;r.anchoredPosition=position;r.sizeDelta=size;}
 public static void DockChain(Button button,int slot){button.image.color=CampaignWidgets.Panel;var card=Card(slot);if(card==null)return;button.transform.SetParent(card,false);At(button.GetComponent<RectTransform>(),Vector2.one,Vector2.one,Vector2.one,new Vector2(-8,-7),new Vector2(58,36));var label=button.GetComponentInChildren<Text>();label.fontSize=21;At(label.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(5,0),new Vector2(-10,0));
  float h=card.rect.height;
  var edge=button.transform.Find("CompactEdge")?.GetComponent<RectTransform>();if(edge!=null)At(edge,new Vector2(0,1),Vector2.one,new Vector2(0,1),Vector2.zero,new Vector2(0,2));
  TextField(card,"NameText",.02f,.30f,20,-76);
  TextField(card,"WeaponText",.32f,.25f,17,-8);
  TextField(card,"AmmoText",.73f,.27f,19,-8);
  foreach(string name in new[]{"HpSlider","ReloadSlider"}){var r=card.Find(name)?.GetComponent<RectTransform>();if(r!=null)At(r,new Vector2(.32f,1),new Vector2(.96f,1),new Vector2(0,1),new Vector2(0,-h*(name=="HpSlider"?.59f:.69f)),new Vector2(0,h*(name=="HpSlider"?.06f:.035f)));}
 }
 public static void CompactCard(int slot){var card=Card(slot);if(card==null)return;TextField(card,"NameText",.02f,.30f,20,-76);TextField(card,"WeaponText",.32f,.25f,17,-8);TextField(card,"AmmoText",.73f,.27f,19,-8);
  float h=card.rect.height;foreach(string name in new[]{"HpSlider","ReloadSlider"}){var r=card.Find(name)?.GetComponent<RectTransform>();if(r!=null)At(r,new Vector2(.32f,1),new Vector2(.96f,1),new Vector2(0,1),new Vector2(0,-h*(name=="HpSlider"?.59f:.69f)),new Vector2(0,h*(name=="HpSlider"?.06f:.035f)));}}
 static void TextField(RectTransform card,string name,float top,float height,int size,float right){var text=card.Find(name)?.GetComponent<Text>();if(text==null)return;At(text.rectTransform,new Vector2(.32f,1),Vector2.one,new Vector2(0,1),new Vector2(0,-card.rect.height*top),new Vector2(right,card.rect.height*height));text.fontSize=size;text.color=name=="NameText"?Color.white:name=="WeaponText"?CampaignWidgets.Muted:CampaignWidgets.Cyan;text.alignment=TextAnchor.MiddleLeft;}
 public static void DockSelection(Button button,int slot){var card=Card(slot);if(card==null)return;button.transform.SetParent(card,false);At(button.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.30f,1),Vector2.zero,Vector2.zero,Vector2.zero);button.targetGraphic.color=Color.clear;button.GetComponentInChildren<Text>().text="";var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.pressedColor=colors.disabledColor=Color.clear;button.colors=colors;}
 public static Image AddCharge(int slot,out Text label){label=null;var card=Card(slot);if(card==null)return null;
  var bg=CampaignWidgets.Box(card,"UltimateCharge_"+slot,0,0,1,1,new Color(.025f,.05f,.07f,.95f));At(bg.rectTransform,Vector2.zero,new Vector2(.30f,0),Vector2.zero,new Vector2(4,4),new Vector2(-8,5));bg.raycastTarget=false;
  var fill=CampaignWidgets.Box(bg.transform,"Fill",0,0,1,1,CampaignWidgets.Gold);At(fill.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Vector2.zero);fill.raycastTarget=false;
  label=CampaignWidgets.Text(card,"UltimatePercent_"+slot,"0%",0,0,1,1,16,CampaignWidgets.Gold);At(label.rectTransform,Vector2.zero,new Vector2(.30f,0),Vector2.zero,new Vector2(2,11),new Vector2(-4,23));label.alignment=TextAnchor.MiddleCenter;return fill;
 }
}
