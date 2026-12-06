using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Scoped, repeatable patch for existing scenes. Does not regenerate configs or prefabs.
public static class CombatLayoutPass {
    const string Ui = "Assets/Sprites/UI/Generated/Slices/";
    static readonly Color Ink = new Color(.035f, .055f, .085f, .96f);

    public static void Apply() {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var root = GameObject.Find("Canvas").transform;
        var camera = Camera.main;
        camera.orthographicSize = 5.7f;
        camera.transform.position = new Vector3(7.5f, 3.7f, -10f);
        var background=GameObject.Find("Background").GetComponent<SpriteRenderer>();
        background.transform.position=new Vector3(7.5f,3.7f,5f);
        var size=background.sprite.bounds.size;
        background.transform.localScale=new Vector3(24f/size.x,14f/size.y,1);
        Rect(root.Find("CombatAdvisorPanel"), new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(0,-188), new Vector2(1100,72));
        var advisor = root.Find("CombatAdvisorPanel/AdvisorText").GetComponent<Text>();
        advisor.fontSize=23; advisor.resizeTextForBestFit=false;
        advisor.horizontalOverflow=HorizontalWrapMode.Wrap;
        advisor.verticalOverflow=VerticalWrapMode.Truncate;
        foreach (var text in root.Find("BossHpBarPanel").GetComponentsInChildren<Text>()) text.fontSize = Mathf.Max(text.fontSize,17);
        foreach(var part in root.Find("BossHpBarPanel").GetComponentsInChildren<Slider>()) {
            if(!part.name.StartsWith("PartHpSlider_")) continue;
            var rt=part.GetComponent<RectTransform>();rt.anchoredPosition=new Vector2(rt.anchoredPosition.x,28);
        }
        foreach(var text in root.Find("BossHpBarPanel").GetComponentsInChildren<Text>()) {
            if(text.name.StartsWith("PartHpText_")) text.rectTransform.sizeDelta=new Vector2(0,24);
            if(text.name=="Label") {text.rectTransform.anchorMin=new Vector2(0,.62f);}
        }
        var bossHud = root.Find("BossHpBarPanel").GetComponent<BossHpBarUI>();
        var bossSettings = new SerializedObject(bossHud);
        bossSettings.FindProperty("healthyColor").colorValue = new Color(.12f,.20f,.26f,.97f);
        bossSettings.ApplyModifiedPropertiesWithoutUndo();
        Rect(root.Find("WallHpPanel/WallHpText"), Vector2.one, Vector2.one, new Vector2(1,1), new Vector2(-8,-8), new Vector2(100,26));
        root.Find("WallHpPanel/WallHpText").GetComponent<Text>().fontSize=20;
        root.Find("WallHpPanel/WallLabel").GetComponent<Text>().fontSize=20;
        root.Find("WallHpPanel/WallLabel").GetComponent<RectTransform>().sizeDelta=new Vector2(54,28);

        var squad = root.Find("SquadPanel");
        Rect(squad, Vector2.zero, new Vector2(1,0), Vector2.zero, new Vector2(16,16), new Vector2(-260,180));
        string[] names={"ALPHA","BRAVO","CHARLIE","DELTA","ECHO"};
        for(int i=0;i<names.Length;i++) {
            var col=squad.Find("Col_"+names[i]);
            Rect(col,new Vector2(i/5f,0),new Vector2((i+1)/5f,1),Vector2.zero,new Vector2(6,6),new Vector2(-12,-12));
            var bg=col.Find("ColBg"); if(bg!=null) bg.GetComponent<Image>().color=Ink;
            var portrait=new GameObject("MemberPortrait",typeof(RectTransform),typeof(Image));
            var old=col.Find("MemberPortrait"); if(old!=null) Object.DestroyImmediate(old.gameObject);
            portrait.transform.SetParent(col,false);
            Rect(portrait.transform,new Vector2(0,.08f),new Vector2(.30f,.94f),Vector2.zero,Vector2.zero,Vector2.zero);
            var image=portrait.GetComponent<Image>();
            string[] files={"character (1)","character (4)","character (5)","character (2)","character (3)"};
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Character/"+files[i]+".png");
            image.preserveAspect=true; image.raycastTarget=false;
            foreach(var text in col.GetComponentsInChildren<Text>()) {
                text.fontSize=Mathf.Max(text.fontSize,22);
                var rt=text.rectTransform;
                rt.anchorMin=new Vector2(.30f,rt.anchorMin.y); rt.anchorMax=new Vector2(1,rt.anchorMax.y);
                rt.anchoredPosition=new Vector2(0,rt.anchoredPosition.y); rt.sizeDelta=new Vector2(-6,32);
                float y=text.name=="NameText"?130:text.name=="WeaponText"?100:8;
                rt.anchoredPosition=new Vector2(0,y);
            }
            foreach(string sliderName in new[]{"HpSlider","ReloadSlider"}) {
                var rt=col.Find(sliderName).GetComponent<RectTransform>();
                rt.anchorMin=new Vector2(.32f,0);rt.anchorMax=new Vector2(.96f,0);
                rt.anchoredPosition=new Vector2(0,rt.anchoredPosition.y);rt.sizeDelta=new Vector2(0,sliderName=="HpSlider"?18:12);
                rt.anchoredPosition=new Vector2(0,sliderName=="HpSlider"?74:52);
            }
        }
        Rect(root.Find("ActionPanel"),new Vector2(1,0),new Vector2(1,0),new Vector2(1,0),new Vector2(-16,16),new Vector2(218,180));
        var action=root.Find("ActionPanel");
        action.Find("BombLabel").GetComponent<Text>().fontSize=22;
        action.Find("CooldownText").GetComponent<Text>().fontSize=22;
        action.Find("BombLabel").GetComponent<RectTransform>().sizeDelta=new Vector2(0,32);
        action.Find("CooldownText").GetComponent<RectTransform>().sizeDelta=new Vector2(0,32);
        var icon=action.Find("BombBtn/BombIcon");icon.gameObject.SetActive(false);
        var button=action.Find("BombBtn").GetComponent<Image>();button.color=new Color(.12f,.27f,.35f,1);
        var buttonComponent=button.GetComponent<Button>();var colors=buttonComponent.colors;
        colors.normalColor=Color.white;colors.highlightedColor=new Color(.65f,.9f,1,1);colors.disabledColor=new Color(.3f,.4f,.45f,1);buttonComponent.colors=colors;
        var iconGo=new GameObject("AirstrikeIcon",typeof(RectTransform),typeof(Image));
        var prior=button.transform.Find("AirstrikeIcon");if(prior!=null) Object.DestroyImmediate(prior.gameObject);
        iconGo.transform.SetParent(button.transform,false);
        Rect(iconGo.transform,new Vector2(.25f,.12f),new Vector2(.75f,.88f),Vector2.zero,Vector2.zero,Vector2.zero);
        var actionIcon=iconGo.GetComponent<Image>();actionIcon.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Ui+"icon_airstrike.png");actionIcon.preserveAspect=true;actionIcon.raycastTarget=false;
        Rect(root.Find("HintText"),new Vector2(.15f,0),new Vector2(.85f,0),new Vector2(.5f,0),new Vector2(0,204),new Vector2(0,32));
        var hint=root.Find("HintText").GetComponent<Text>();hint.fontSize=21;hint.color=new Color(.85f,.92f,1,1);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        EditorSceneManager.OpenScene("Assets/Scenes/Result.unity");
        root=GameObject.Find("Canvas").transform;
        var panel=root.Find("CenterPanel");
        Rect(panel,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(960,600));
        Rect(panel.Find("ResultText"),new Vector2(0,1),Vector2.one,new Vector2(.5f,1),new Vector2(0,-30),new Vector2(0,76));
        var reason=TextBlock(panel,"ReasonText",new Vector2(36,260),new Vector2(-72,200),26);
        var next=TextBlock(panel,"NextAdjustmentText",new Vector2(36,166),new Vector2(-72,90),26);
        Rect(panel.Find("RetryBtn"),new Vector2(.12f,0),new Vector2(.88f,0),new Vector2(.5f,0),new Vector2(0,88),new Vector2(0,60));
        Rect(panel.Find("MenuBtn"),new Vector2(.12f,0),new Vector2(.88f,0),new Vector2(.5f,0),new Vector2(0,18),new Vector2(0,56));
        var result=new SerializedObject(root.GetComponent<ResultUI>());
        result.FindProperty("reasonText").objectReferenceValue=reason;
        result.FindProperty("nextAdjustmentText").objectReferenceValue=next;
        result.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[CombatLayoutPass] Existing combat and result scenes updated.");
    }
    static Text TextBlock(Transform parent,string name,Vector2 position,Vector2 size,int fontSize) {
        var child=parent.Find(name);
        if(child==null){var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);child=go.transform;}
        Rect(child,Vector2.zero,new Vector2(1,0),Vector2.zero,position,size);
        var text=child.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;
        return text;
    }
    static void Rect(Transform t,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos,Vector2 size) {
        var rt=t.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.pivot=pivot;rt.anchoredPosition=pos;rt.sizeDelta=size;
    }
}
