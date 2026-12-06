using UnityEngine;
using UnityEngine.UI;

// Scene-local layout only. Existing live HUD bindings and combat pause ownership stay intact.
public sealed class BattleHudCompactLayout : MonoBehaviour {
    CanvasGroup parts, adviser;
    Button toggle;
    Text airstrikeLabel, urgent;
    BombingSystem bombing;
    CombatAdvisorUI adviceSource;
    public bool Expanded { get; private set; }
    public static void Ensure() {
        if (FindObjectOfType<BattleHudCompactLayout>() != null) return;
        var go=new GameObject("CompactBattleHud");
        CampaignWidgets.Canvas(go,145);CampaignWidgets.EnsureEvents();
        go.AddComponent<BattleHudCompactLayout>().Initialize();
    }
    static void Rect(Transform t,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos,Vector2 size) {
        if(t==null)return;var r=t.GetComponent<RectTransform>();
        r.anchorMin=min;r.anchorMax=max;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;
    }
    static void Top(Transform t,float x,float y,float w,float h,float u) => Rect(t,new Vector2(0,1),new Vector2(0,1),new Vector2(0,1),new Vector2(x*u,-y*u),new Vector2(w*u,h*u));
    static void Fill(Transform t,float inset=0) => Rect(t,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(inset,inset),new Vector2(-2*inset,-2*inset));
    static CanvasGroup Group(Transform t){if(t==null)return null;var group=t.GetComponent<CanvasGroup>();if(group==null)group=t.gameObject.AddComponent<CanvasGroup>();return group;}
    void Initialize() {
        Canvas.ForceUpdateCanvases();
        var root=GameObject.Find("Canvas")?.GetComponent<RectTransform>();if(root==null)return;
        float u=Mathf.Max(1,root.rect.width/1280f);
        var hp=root.Find("BossHpBarPanel");
        Rect(hp,new Vector2(0,1),Vector2.one,new Vector2(0,1),Vector2.zero,new Vector2(0,36*u));
        Top(hp?.Find("BossHpSlider"),270,24,850,5,u);Top(hp?.Find("BossHpText"),270,2,850,20,u);
        var label=hp?.Find("BossLabel")?.GetComponent<Text>();if(label!=null)label.enabled=false;
        var hpText=hp?.Find("BossHpText")?.GetComponent<Text>();if(hpText!=null)hpText.fontSize=Mathf.RoundToInt(14*u);
        Top(root.Find("WavePanel"),12,3,100,27,u);Top(root.Find("WallHpPanel"),120,3,135,27,u);
        foreach(string name in new[]{"WavePanel","WallHpPanel"}) {
            var panel=root.Find(name);if(panel==null)continue;
            foreach(var text in panel.GetComponentsInChildren<Text>()){Fill(text.transform,2*u);text.fontSize=Mathf.RoundToInt(13*u);text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;}
            foreach(var slider in panel.GetComponentsInChildren<Slider>()) {Top(slider.transform,0,25,130,2,u);}
        }
        Top(root.Find("WallHpPanel/WallLabel"),2,1,48,23,u);Top(root.Find("WallHpPanel/WallHpText"),56,1,75,23,u);
        Top(root.Find("PartStatusStrip"),12,42,640,40,u);parts=Group(root.Find("PartStatusStrip"));
        Top(root.Find("CombatAdvisorPanel"),12,86,640,52,u);adviser=Group(root.Find("CombatAdvisorPanel"));
        var advice=root.Find("CombatAdvisorPanel/AdvisorText")?.GetComponent<Text>();if(advice!=null){Fill(advice.transform,4*u);advice.fontSize=Mathf.RoundToInt(13*u);}
        Rect(root.Find("SquadPanel"),Vector2.zero,new Vector2(.72f,0),Vector2.zero,Vector2.zero,new Vector2(0,72*u));
        var action=root.Find("ActionPanel");Rect(action,new Vector2(.72f,0),new Vector2(1,0),Vector2.zero,Vector2.zero,new Vector2(0,38*u));
        Fill(action?.Find("BombBtn"),4*u);
        Top(action?.Find("BombLabel"),12,4,170,28,u);Top(action?.Find("CooldownText"),190,4,145,28,u);
        foreach(string name in new[]{"BombLabel","CooldownText"}) {var text=action?.Find(name)?.GetComponent<Text>();if(text!=null){text.fontSize=Mathf.RoundToInt(15*u);text.raycastTarget=false;}}
        var icon=action?.Find("AirstrikeIcon");if(icon!=null)icon.gameObject.SetActive(false);
        var bomb=action?.Find("BombBtn");
        if(bomb!=null){
            foreach(var image in bomb.GetComponentsInChildren<Image>())if(image.gameObject.name=="AirstrikeIcon")image.enabled=false;
            airstrikeLabel=CampaignWidgets.Text(bomb,"CompactAirstrikeLabel","공습",0,0,1,1,Mathf.RoundToInt(14*u));Fill(airstrikeLabel.transform,2*u);airstrikeLabel.alignment=TextAnchor.MiddleCenter;
        }
        foreach(string name in new[]{"BombLabel","CooldownText"}){var text=action?.Find(name)?.GetComponent<Text>();if(text!=null)text.enabled=false;}
        bombing=FindObjectOfType<BombingSystem>();adviceSource=FindObjectOfType<CombatAdvisorUI>();
        urgent=CampaignWidgets.Text(transform,"UrgentBattleNotice","",270,36,850,20,14,new Color(1,.68f,.3f));
        var hint=root.Find("HintText");if(hint!=null)hint.gameObject.SetActive(false);
        foreach(var image in root.GetComponentsInChildren<Image>())if(image.GetComponent<Button>()==null && image.GetComponentInParent<Button>()==null)image.raycastTarget=false;
        Canvas.ForceUpdateCanvases();for(int i=0;i<5;i++)TacticalHudLayout.CompactCard(i);
        toggle=CampaignWidgets.Button(transform,"BattleInfoToggle","전투 정보",1150,5,118,28,()=>SetExpanded(!Expanded));
        toggle.GetComponentInChildren<Text>().fontSize=14;
        SetExpanded(false);
    }
    public void SetExpanded(bool expanded) {
        Expanded=expanded;
        foreach(var group in new[]{parts,adviser})if(group!=null){group.alpha=expanded?1:0;group.blocksRaycasts=false;group.interactable=false;}
        if(toggle!=null)toggle.GetComponentInChildren<Text>().text=expanded?"정보 접기":"전투 정보";
    }
    void Update(){
        if(Expanded&&Input.GetKeyDown(KeyCode.Escape))SetExpanded(false);
        if(airstrikeLabel!=null&&bombing!=null)airstrikeLabel.text=bombing.IsReady?"공습 · 준비 완료":$"공습 · {Mathf.CeilToInt(bombing.RemainingTime)}초";
        if(urgent!=null)urgent.text=adviceSource!=null?adviceSource.UrgentMessage:"";
    }
}
