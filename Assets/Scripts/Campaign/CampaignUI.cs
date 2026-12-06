using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public static class CampaignWidgets {
    public static readonly Color Ink=new Color(.035f,.055f,.07f,1), Panel=new Color(.075f,.105f,.125f,.97f), Muted=new Color(.64f,.70f,.72f), Cyan=new Color(.61f,.80f,.83f), Gold=new Color(.98f,.75f,.26f);
    static Font font;
    public static Font Font { get { if(font==null) font=UnityEngine.Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Arial"},20); return font; } }
    public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) {
        var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    public static Image Box(Transform parent,string name,float x,float y,float w,float h,Color color) {
        var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();image.color=color;return image;
    }
    public static Text Text(Transform parent,string name,string value,float x,float y,float w,float h,int size=20,Color? color=null) {
        var t=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();t.font=Font;t.fontSize=size;t.color=color??Color.white;t.text=value;
        t.alignment=TextAnchor.MiddleLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;return t;
    }
    public static Button Button(Transform parent,string name,string label,float x,float y,float w,float h,Action action,bool enabled=true,bool accent=false) {
        bool navigation=name.StartsWith("Nav_",StringComparison.Ordinal);
        bool portrait=name.StartsWith("PersonalSlot_",StringComparison.Ordinal);
        bool choice=name.StartsWith("Assign_",StringComparison.Ordinal)||name.StartsWith("Roster",StringComparison.Ordinal)
            ||name.StartsWith("Member_",StringComparison.Ordinal)||name.StartsWith("ShardMember_",StringComparison.Ordinal)||name.StartsWith("SelectSlot_",StringComparison.Ordinal);
        bool danger=name=="ConfirmFresh";
        var bg=Box(parent,name,x,y,w,h,navigation||choice?Panel:danger?new Color(.56f,.16f,.13f):accent?Gold:new Color(.83f,.86f,.86f));
        if(!portrait){
            var edge=Box(bg.transform,"CompactEdge",0,0,w,accent&&!navigation?3:1,accent&&!navigation?Gold:new Color(.34f,.43f,.46f));edge.raycastTarget=false;
            if(navigation&&accent)Box(bg.transform,"SelectedNavigation",0,h-4,w,4,Gold).raycastTarget=false;
            if(choice&&accent)Box(bg.transform,"SelectedChoice",0,0,3,h,Gold).raycastTarget=false;
        }
        var b=bg.gameObject.AddComponent<Button>();b.targetGraphic=bg;b.interactable=enabled;
        var colors=b.colors;colors.highlightedColor=new Color(1.12f,1.12f,1.12f);colors.pressedColor=new Color(.65f,.73f,.77f);colors.selectedColor=colors.highlightedColor;colors.disabledColor=new Color(.55f,.58f,.60f,.8f);colors.fadeDuration=.12f;b.colors=colors;
        float labelInset=w<64?4:12;
        var text=Text(bg.transform,"Label",label,labelInset,0,w-2*labelInset,h,18,navigation||choice||danger?Color.white:Ink);text.alignment=TextAnchor.MiddleCenter;
        if(accent)text.fontStyle=FontStyle.Bold;
        b.onClick.AddListener(()=>action());return b;
    }
    public static Image PanelBox(Transform parent,string name,float x,float y,float w,float h,bool selected=false){
        var image=Box(parent,name,x,y,w,h,selected?new Color(.14f,.20f,.23f,.98f):Panel);
        Box(image.transform,"PanelEdge",0,0,w,selected?3:1,selected?Gold:new Color(.23f,.31f,.34f)).raycastTarget=false;return image;
    }
    public static Canvas Canvas(GameObject go,int order) {
        var c=go.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;
        var scaler=go.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=0;
        go.AddComponent<GraphicRaycaster>();return c;
    }
    public static void EnsureEvents() {
        if(UnityEngine.Object.FindObjectOfType<EventSystem>()!=null)return;
        var go=new GameObject("EventSystem",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }
}

public class CampaignUI : MonoBehaviour {
    CampaignRuntime runtime; RectTransform content; string page; int member,selectedSlot,rosterPage; bool confirmReset,artView;
    public bool ArtView => artView;
    Button artButton;
    public string CurrentPage => page;
    Text messageText;
    Text idleAmountText, dispatchStatusText, dispatchButtonText; Button dispatchButton;
    void Start() {
        runtime=CampaignRuntime.Instance;
        if(runtime==null)runtime=new GameObject("CampaignRuntime").AddComponent<CampaignRuntime>();
        CampaignWidgets.EnsureEvents(); CampaignWidgets.Canvas(gameObject,100);
        page=runtime.LandingPanel;runtime.Changed+=Refresh;Refresh();
    }
    void OnDestroy(){if(runtime!=null)runtime.Changed-=Refresh;}
    void Update(){
        if(messageText!=null)messageText.text=runtime.Message;
        if(artButton!=null)artButton.interactable=artView||FindObjectOfType<TutorialOverlay>()?.HasDialogue!=true;
        if(artView&&Input.GetKeyDown(KeyCode.Escape))SetArtView(false);
        if(page!="base" || runtime.Progress==null || dispatchButton==null)return;
        var p=runtime.Progress;long now=CampaignRuntime.Now;bool pending=p.dispatch!=null&&!p.dispatch.claimed;
        if(idleAmountText!=null)idleAmountText.text=$"보급 수령 · {CampaignRules.IdleAmount(p,now)}";
        if(dispatchStatusText!=null)dispatchStatusText.text=pending?(now>=p.dispatch.endsAt?"임무 완료 · 수령 가능":$"남은 시간 {Math.Max(0,(p.dispatch.endsAt-now+59)/60)}분"):$"선택 분대 1·2번: {CampaignRoster.Names[p.formation[0]]}, {CampaignRoster.Names[p.formation[1]]}";
        dispatchButton.interactable=p.cleared[2]&&(!pending||now>=p.dispatch.endsAt);
        if(dispatchButtonText!=null)dispatchButtonText.text=pending?"파견 보상 수령":"현재 1·2번 대원 파견";
    }
    public void Navigate(string panel){artView=false;page=panel;Refresh();TutorialDirector.Instance?.RefreshForPage();}
    void SetArtView(bool value){if(value&&FindObjectOfType<TutorialOverlay>()?.HasDialogue==true)return;artView=value;Refresh();TutorialDirector.Instance?.RefreshForPage();}
    void Clear(){artButton=null;foreach(Transform child in transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
    void Refresh() {
        if(runtime==null)return;Clear();
        CampaignWidgets.Box(transform,"Backdrop",0,0,1280,900,CampaignWidgets.Ink).raycastTarget=false;
        var scene=CampaignWidgets.Box(transform,"CommandBackdrop",0,0,1280,900,new Color(1,1,1,page=="home"?.20f:.075f));scene.sprite=Resources.Load<Sprite>("UI/Campaign/bg_command");scene.raycastTarget=false;
        var shade=CampaignWidgets.Box(transform,"CommandShade",0,0,1280,900,new Color(.025f,.045f,.06f,.50f));shade.raycastTarget=false;
        if(page=="home"&&artView&&runtime.Progress!=null&&!runtime.NeedsRecovery){
            content=CampaignWidgets.Rect(transform,"Content",32,98,1216,525);HomePortrait();
            artButton=CampaignWidgets.Button(transform,"ShowInterface","UI 표시",1104,610,144,36,()=>SetArtView(false));return;
        }
        CampaignWidgets.Text(transform,"Brand","SV/M",32,15,84,32,22,CampaignWidgets.Gold).fontStyle=FontStyle.Bold;
        CampaignWidgets.Text(transform,"BrandCaption","도시 방위군",33,50,88,18,11,CampaignWidgets.Muted);
        string[] ids={"home","operations","formation","growth","recruit","base","codex","repeat","contacts"};
        string[] labels={"본부","작전","분대","성장","모집 · 승급","기지","도감","반복 작전","도시 연락"};
        string[] titles={"작전 본부","출격 작전","분대 편성","대원 · 무기 성장","조각 모집 · 승급","기지 · 파견","대원 도감","반복 작전","도시 연락"};
        var dock=CampaignWidgets.Rect(transform,"NavigationDock",0,0,1280,52);dock.anchorMin=dock.anchorMax=Vector2.zero;dock.pivot=Vector2.zero;dock.anchoredPosition=Vector2.zero;
        CampaignWidgets.Box(dock,"DockSurface",0,0,1280,52,CampaignWidgets.Panel).raycastTarget=false;
        float navX=31;
        for(int i=0;i<ids.Length;i++){string id=ids[i];float width=i<6?142:106;CampaignWidgets.Button(dock,"Nav_"+id,labels[i],navX,6,width,40,()=>Navigate(id),true,page==id);navX+=width+6;}
        string title=titles[Math.Max(0,Array.IndexOf(ids,page))];
        CampaignWidgets.Text(transform,"PageTitle",title,136,16,650,44,27);
        if(runtime.Progress!=null){var wallet=CampaignWidgets.Rect(transform,"Wallet",850,15,395,36);WalletItem(wallet,"보급품","icon_supply",runtime.Progress.supplies,0);WalletItem(wallet,"부품","icon_resource",runtime.Progress.parts,202);}
        CampaignWidgets.Box(transform,"Rule",32,80,1216,1,new Color(.24f,.32f,.35f)).raycastTarget=false;
        content=CampaignWidgets.Rect(transform,"Content",page=="home"?32:136,98,page=="home"?1216:1008,525);
        messageText=CampaignWidgets.Text(transform,"Message",runtime.Message,850,57,395,18,12,CampaignWidgets.Muted);messageText.alignment=TextAnchor.MiddleRight;
        if(runtime.NeedsRecovery){Recovery();return;}
        if(runtime.Progress.pendingRun!=null){Pending();return;}
        switch(page){case"operations":Operations();break;case"formation":Formation();break;case"growth":Growth();break;case"recruit":Recruitment();break;case"codex":Codex();break;case"base":Base();break;case"repeat":Repeat();break;case"contacts":Contacts();break;default:Home();break;}
    }
    void Label(string value,float x,float y,float w,float h,int size=20,Color? color=null){CampaignWidgets.Text(content,"Info",value,x,y,w,h,size,color);}
    void Btn(string id,string label,float x,float y,float w,float h,Action action,bool enabled=true,bool accent=false,int fontSize=18){var b=CampaignWidgets.Button(content,id,label,x,y,w,h,action,enabled,accent);b.GetComponentInChildren<Text>().fontSize=fontSize;}
    void Portrait(int index,float x,float y,float w,float h,float alpha=1) {
        if(runtime.Roster==null || index<0 || index>=runtime.Roster.sprites.Length)return;
        var image=CampaignWidgets.Box(content,"Portrait_"+index,x,y,w,h,new Color(1,1,1,alpha));image.sprite=runtime.Roster.sprites[index];image.preserveAspect=true;image.raycastTarget=false;
    }
    void WalletItem(Transform parent,string label,string asset,int amount,float x){var icon=CampaignWidgets.Box(parent,label+" 아이콘",x,4,28,28,Color.white);icon.sprite=Resources.Load<Sprite>("UI/Campaign/"+asset);icon.preserveAspect=true;icon.raycastTarget=false;var value=CampaignWidgets.Text(parent,label+" "+amount,amount.ToString("N0"),x+36,0,152,36,17,CampaignWidgets.Gold);value.alignment=TextAnchor.MiddleLeft;}
    void HomePortrait()=>Portrait(runtime.Progress.formation[0],600,-10,600,560);
    void Home() {
        HomePortrait();
        int next=Array.FindIndex(runtime.Progress.cleared,v=>!v);if(next<0)next=2;int stage=next;
        Label("다음 작전",0,150,360,26,14,CampaignWidgets.Muted);
        Label(CampaignRoster.Stages[stage],0,182,370,38,25);
        var n=TacticalFormationInfo.Counts(runtime.Progress.formation);
        Label($"지원 {n[0]} · 파쇄 {n[1]} · 집중 {n[2]}",0,228,360,28,15,CampaignWidgets.Cyan);
        Btn("StartOperation","작전 준비  →",0,270,220,46,()=>{runtime.SelectedStage=stage;runtime.SelectedMode="campaign";Navigate("formation");},true,true);
        Btn("HomeGrowth","성장",232,270,112,46,()=>{member=runtime.Progress.formation[0];rosterPage=member/8;Navigate("growth");});
        Label((runtime.Progress.cleared[stage]?"반복 승리 보상 · "+new[]{40,55,70}[stage]:"첫 승리 보상 · "+new[]{150,200,250}[stage])+" 보급품",0,327,370,28,15,CampaignWidgets.Gold);
        Label(CampaignRoster.Names[runtime.Progress.formation[0]],975,20,230,30,24);
        Label(CampaignRoster.Roles[runtime.Progress.formation[0]],975,54,230,24,15,CampaignWidgets.Cyan);
        artButton=CampaignWidgets.Button(transform,"ViewCharacter","캐릭터 보기",1104,610,144,36,()=>SetArtView(true));
    }
    void Operations() {
        string[] threats={"현재 전투 기준 · 거대 보스와 진입 병력","미니언 출현 +25% · 군집 제압 권장","보스 내구도 +30% · 코어 공략 권장"};
        for(int i=0;i<3;i++){int stage=i;bool open=CampaignRules.IsStageUnlocked(runtime.Progress,i);
            CampaignWidgets.PanelBox(content,"Operation_"+i,0,i*165,1008,147);
            Label(CampaignRoster.Stages[i],22,i*165+14,600,40,27);
            Label(threats[i],22,i*165+58,690,34,19,CampaignWidgets.Muted);
            Label(runtime.Progress.cleared[i]?"반복 보상 "+new[]{40,55,70}[i]:"첫 승리 "+new[]{150,200,250}[i]+" 보급품",22,i*165+99,600,29,17,CampaignWidgets.Gold);
            Btn("Prepare_"+i,open?"편성하고 출격":"이전 작전 승리 필요",742,i*165+44,240,57,()=>{runtime.SelectedStage=stage;runtime.SelectedMode="campaign";Navigate("formation");},open,true);
        }
    }
    void Formation() {
        TutorialDirector.NotifyFormationVisited();
        var p=runtime.Progress;
        bool training=runtime.SelectedMode=="training";
        var formation=training?runtime.TrainingFormation:p.formation;
        var weapons=training?runtime.TrainingWeaponChoices:p.weaponChoices;
        Label(runtime.SelectedMode=="campaign"?CampaignRoster.Stages[runtime.SelectedStage]:ModeName(runtime.SelectedMode),0,0,720,40,25);
        Label(TacticalFormationInfo.Describe(formation),0,45,1000,40,17,CampaignWidgets.Cyan);
        for(int slot=0;slot<5;slot++){int s=slot,id=formation[slot];float x=slot*202;
            CampaignWidgets.PanelBox(content,"Slot_"+slot,x,94,190,282,selectedSlot==slot);
            Portrait(id,x+10,134,170,120);
            CampaignWidgets.Box(content,"RolePlate_"+slot,x+8,258,174,22,CampaignWidgets.Panel).raycastTarget=false;
            Label(CampaignRoster.Roles[id],x+13,258,164,22,14,CampaignWidgets.Cyan);
            Btn("SelectSlot_"+slot,$"{slot+1}  {CampaignRoster.Names[id]}",x+8,100,174,30,()=>{selectedSlot=s;Refresh();});
            Btn("Loadout_"+slot,weapons[id]==1?"근접 장착":p.loadouts[id]==0?"표준 설정":"정밀 설정",x+8,318,130,30,()=>runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TrySetLoadout(q,id,1-q.loadouts[id],out e)),p.owned[id]&&weapons[id]==0);
            Btn("Move_"+slot,"←",x+143,318,39,30,()=>{var f=(int[])formation.Clone();int prev=(s+4)%5;int temp=f[s];f[s]=f[prev];f[prev]=temp;if(training){runtime.TrainingFormation=f;Refresh();}else runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TrySetFormation(q,f,out e));});
            if(WorldSquadRules.SupportsMelee(id))Btn("Weapon_"+slot,id>=8?"근접 전용":weapons[id]==1?"총기 선택":"근접 선택",x+8,284,174,30,()=>{if(training){weapons[id]=1-weapons[id];Refresh();}else runtime.Mutate((CampaignProgress q,out string e)=>WorldSquadRules.TrySetWeapon(q,id,1-q.weaponChoices[id],out e));},(p.owned[id]||training)&&id<8);
            Label($"Lv.{(training?5:p.levels[id])} · ★{(training?1:p.stars[id])} / 연계 {StageFor(id)}",x+10,350,178,24,14,CampaignWidgets.Cyan);
        }
        for(int i=0;i<CampaignRules.MemberCount;i++){int id=i;bool owned=p.owned[i]||training;Btn("Assign_"+i,CampaignRoster.Names[i]+(owned?"":"\n잠김"),(i%8)*126,388+(i/8)*44,119,38,()=>{var f=(int[])formation.Clone();int old=Array.IndexOf(f,id);if(old>=0){int temp=f[selectedSlot];f[selectedSlot]=id;f[old]=temp;}else f[selectedSlot]=id;if(training){runtime.TrainingFormation=f;Refresh();}else runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TrySetFormation(q,f,out e));},owned,false,15);}
        Label("카드 선택 후 대원 교체 · ← 순서 · 근접은 전진/타격/복귀\n정밀: 피해 +15% / 연사 -15% · 엄폐 중 공격 중지",0,478,720,44,15,CampaignWidgets.Muted);
        Btn("Launch","출격  →",758,475,250,47,()=>runtime.Launch(runtime.SelectedMode,runtime.SelectedStage,true),true,true);
    }
    public static int StageFor(int index)=>BattleTactics.StageForId(CampaignRoster.Ids[index]);
    void RosterTabs(float x,float y){Btn("RosterDomestic","국내 8",x,y,134,34,()=>{rosterPage=0;member=0;Refresh();},true,rosterPage==0);Btn("RosterOverseas","해외 8",x+144,y,134,34,()=>{rosterPage=1;member=8;Refresh();},true,rosterPage==1);}
    void MemberPicker(){RosterTabs(680,0);for(int n=0;n<8;n++){int i=n+rosterPage*8,id=i;Btn("Member_"+i,CampaignRoster.Names[i],(n%4)*158,(n/4)*48,150,40,()=>{member=id;Refresh();},runtime.Progress.owned[i],member==i);}}
    void Growth() {
        MemberPicker();var p=runtime.Progress;bool own=p.owned[member];
        CampaignWidgets.PanelBox(content,"GrowthPortraitPanel",0,103,285,402,true).raycastTarget=false;
        Portrait(member,0,110,280,390);
        CampaignWidgets.PanelBox(content,"GrowthDetailsPanel",300,103,708,402).raycastTarget=false;
        Label(CampaignRoster.Names[member]+" · "+CampaignRoster.Roles[member],315,114,680,48,29);
        int l=p.levels[member],wl=p.weaponLevels[member];
        int star=p.stars[member],rank=ShardRules.AbilityRank(star,p.legacyAbilityRankFloor[member]);
        Label($"대원 Lv.{l} / 10 · ★{star} · 능력 {rank}단계\n레벨 피해·HP +{(l-1)*5}% / 승급 +{Math.Max(0,star-1)*4}%",315,176,650,80,22,CampaignWidgets.Muted);
        Btn("UpgradeMember",l<10?$"대원 성장 · {50*l} 보급품":"대원 최고 레벨",315,270,325,52,()=>runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryUpgradeMember(q,member,out e)),own&&l<10,true);
        Label($"무기 Lv.{wl} / 10 · 피해 +{(wl-1)*4}%\n다음 강화 피해 +{Math.Min(wl,9)*4}%",315,345,650,70,22,CampaignWidgets.Muted);
        Btn("UpgradeWeapon",wl<10?$"무기 강화 · {40*wl} 보급 / {5*wl} 부품":"무기 최고 레벨",315,440,440,52,()=>runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryUpgradeWeapon(q,member,out e)),own&&wl<10);
    }
    void Recruitment() {
        TutorialDirector.NotifyShardInventoryVisited();
        var p=runtime.Progress;
        Label("도시의 조각을 모아 합류·승급",0,0,600,34,23);RosterTabs(570,0);
        Label($"모집권 {p.tickets}장",860,0,148,34,20,CampaignWidgets.Gold);
        Label("16도시 각 6.25% · 조각 5개 70% / 10개 25% / 20개 5% · 별도 보장 없음\n도시별 결합 확률: 5개 4.375% / 10개 1.5625% / 20개 0.3125%",0,42,1008,48,15,CampaignWidgets.Muted);
        for(int n=0;n<8;n++){int i=rosterPage*8+n,id=i;float x=(n%4)*252,y=102+(n/4)*140;
            Btn("ShardMember_"+i,"",x,y,238,130,()=>{member=id;Refresh();},true,member==i);
            Portrait(i,x+8,y+8,68,110,p.owned[i]?1:.45f);
            Label(CampaignRoster.Names[i],x+86,y+12,143,30,22);
            Label($"조각 {p.shards[i]}개",x+86,y+49,143,30,19,CampaignWidgets.Cyan);
            Label(p.owned[i]?$"★{p.stars[i]} / 5":"미합류 · 20개 필요",x+86,y+85,143,30,16,CampaignWidgets.Muted);
            int goal=p.owned[i]?Math.Max(1,ShardRules.PromotionCost(p.stars[i])):20;
            var track=CampaignWidgets.Box(content,"ShardTrack_"+i,x+86,y+120,143,3,new Color(.20f,.27f,.30f));track.raycastTarget=false;
            CampaignWidgets.Box(track.transform,"Fill",0,0,143*(p.stars[i]>=5?1:Mathf.Clamp01((float)p.shards[i]/goal)),3,CampaignWidgets.Gold).raycastTarget=false;
        }
        bool owned=p.owned[member];int star=p.stars[member];int cost=owned?ShardRules.PromotionCost(star):20;
        int currentRank=owned?ShardRules.AbilityRank(star,p.legacyAbilityRankFloor[member]):0;
        int nextRank=ShardRules.AbilityRank(owned?Math.Min(5,star+1):1,p.legacyAbilityRankFloor[member]);
        Label(owned?(star>=5?$"{CampaignRoster.Names[member]} · 최고 승급 · 남은 조각은 보존됩니다.":$"{CampaignRoster.Names[member]} ★{star} → ★{star+1} · 조각 {p.shards[member]}/{cost} · 소비 후 {Math.Max(0,p.shards[member]-cost)}개"):$"{CampaignRoster.Names[member]} 합류 · 조각 {p.shards[member]}/20 · 합류 후 ★1",0,383,1008,33,22,CampaignWidgets.Gold);
        var receipt=p.pendingDraw??p.lastDraw;
        Label(receipt==null?"첫 시작 모집권 3장 · 작전 승리마다 모집권 1장":$"{(p.pendingDraw!=null?"저장된 결과 · 정산 대기":"최근 획득")}  {CampaignRoster.Names[receipt.memberIndex]} 조각 ×{receipt.count}",0,423,650,31,18,CampaignWidgets.Cyan);
        Btn("RecruitOnce",runtime.HasPendingRecruitment?"모집 결과 정산 재시도":"조각 1회 모집 · 모집권 1장",0,468,260,52,()=>runtime.RecruitFragments(),p.tickets>0||runtime.HasPendingRecruitment,true);
        Btn("PromoteMember",owned?(star>=5?"최고 승급":$"승급 · 조각 {cost}개"):$"합류 · 조각 20개",278,468,300,52,()=>runtime.Mutate((CampaignProgress q,out string e)=>q.owned[member]?ShardRules.TryPromote(q,member,out e):ShardRules.TryUnlock(q,member,out e)),cost>0&&p.shards[member]>=cost&&!runtime.HasPendingRecruitment);
        Label(owned&&star<5?$"피해·HP +{(star-1)*4}% → +{star*4}%\n능력 단계 {currentRank} → {nextRank}":owned?"최고 단계 · 조각 자동 소비 없음":"합류·승급은 직접 버튼으로 진행합니다.",610,420,398,50,16,CampaignWidgets.Muted);
        Label("확정20: A 서울 / B 광주 / C 부산\n방어90 울산 / 부위3 제주 · 해외는 연락",610,479,398,42,14,CampaignWidgets.Muted);
    }
    void Codex() {
        RosterTabs(0,0);for(int n=0;n<8;n++){int i=rosterPage*8+n,id=i;float x=(n%4)*252,y=42+(n/4)*238;bool own=runtime.Progress.owned[i];
            CampaignWidgets.PanelBox(content,"Codex_"+i,x,y,238,230);Portrait(i,x+5,y+4,95,150,own?1:.35f);
            Label(CampaignRoster.Names[i],x+106,y+14,130,30,19,own?Color.white:CampaignWidgets.Muted);
            Label(CampaignRoster.Roles[i]+"\n연계 "+StageFor(i),x+106,y+49,126,50,16,CampaignWidgets.Cyan);
            int skillMember=i;Btn("ViewSkills_"+i,"스킬 정보",x+106,y+100,126,28,()=>{GameObject panel=null;panel=CombatAbilityHUD.SkillDetails(transform,skillMember,()=>{panel.SetActive(false);Destroy(panel);});});
            Label(CampaignRoster.Records[i],x+12,y+161,215,40,13,CampaignWidgets.Muted);
            Label(CampaignRoster.Unlocks[i],x+12,y+204,215,26,13,CampaignWidgets.Gold);
            Label(own?$"★{runtime.Progress.stars[i]} · 조각{runtime.Progress.shards[i]}":$"조각 {runtime.Progress.shards[i]}/20",x+106,y+128,125,32,15,CampaignWidgets.Gold);
        }
    }
    void Contacts(){var p=runtime.Progress;Label("도시 연락 작전",0,0,1008,45,29);Label("일반 작전 승리를 쌓아 해외 대원 조각20개씩 확정 수령\nA 승리부터 집계 · 합류는 조각 모집·승급에서 직접 진행",0,65,1008,70,21,CampaignWidgets.Muted);for(int n=0;n<8;n++){int i=n+8;float y=160+(n/4)*130,x=(n%4)*252;CampaignWidgets.PanelBox(content,"Contact_"+i,x,y,238,115);Label(CampaignRoster.Names[i],x+14,y+10,210,34,24);Label(n<p.worldClaimed?"수령 완료":$"일반 승리 {Math.Min(p.worldWins,n+1)}/{n+1} · 조각20",x+14,y+55,210,43,17,CampaignWidgets.Cyan);}Btn("ClaimContact",p.worldClaimed>=8?"모든 도시와 연결됨":"다음 도시 조각20 수령",0,440,430,58,()=>runtime.Mutate((CampaignProgress q,out string e)=>WorldSquadRules.TryClaimContact(q,out e)),p.cleared[0]&&p.worldClaimed<8&&p.worldWins>p.worldClaimed,true);}
    void Base() {
        var p=runtime.Progress;long now=CampaignRuntime.Now;
        Label("보급소",0,0,330,46,29);Label("작전 A 승리 후 가동\n시간당 20 · 최대 8시간 축적",0,49,330,51,17,CampaignWidgets.Muted);
        var idle=CampaignWidgets.Button(content,"ClaimIdle",$"보급 수령 · {CampaignRules.IdleAmount(p,now)}",0,105,300,50,()=>runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryClaimIdle(q,CampaignRuntime.Now,out var amount,out e)),p.cleared[0],true);idleAmountText=idle.GetComponentInChildren<Text>();
        Label("훈련실",360,0,620,46,29);Label("모든 대원을 Lv.5로 시험 · 보상 없음",360,52,630,38,19,CampaignWidgets.Muted);
        Btn("Training",p.cleared[1]?"모의전 준비":"작전 B 승리 후 개방",360,105,300,50,()=>{runtime.SelectedMode="training";runtime.SelectedStage=0;Navigate("formation");},p.cleared[1]);
        Label("연구실",0,203,600,46,29);int level=p.researchLevel;
        Label($"전술 연구 {level}/3 · 분대 피해 +{level*3}%\n작전 C 승리 후 연구 · 다음 비용 {100*(level+1)} 보급 / {20*(level+1)} 부품",0,255,1008,65,19,CampaignWidgets.Muted);
        Btn("Research","전술 연구",0,333,300,50,()=>runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryResearch(q,out e)),p.cleared[2]&&level<3);
        Label("파견 · 30분 / 보급품 50",0,411,630,40,26);
        bool pending=p.dispatch!=null&&!p.dispatch.claimed;
        string status=pending?(now>=p.dispatch.endsAt?"임무 완료 · 수령 가능":$"남은 시간 {Math.Max(0,(p.dispatch.endsAt-now+59)/60)}분"):$"선택 분대 1·2번: {CampaignRoster.Names[p.formation[0]]}, {CampaignRoster.Names[p.formation[1]]}";
        dispatchStatusText=CampaignWidgets.Text(content,"DispatchStatus",status,0,463,710,40,18,CampaignWidgets.Muted);
        dispatchButton=CampaignWidgets.Button(content,"Dispatch",pending?"파견 보상 수령":"현재 1·2번 대원 파견",724,445,284,62,()=>{if(runtime.Progress.dispatch!=null&&!runtime.Progress.dispatch.claimed)runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryClaimDispatch(q,CampaignRuntime.Now,out var amount,out e));else runtime.Mutate((CampaignProgress q,out string e)=>CampaignRules.TryStartDispatch(q,new[]{q.formation[0],q.formation[1]},CampaignRuntime.Now,out e));},p.cleared[2]&&(!pending||now>=p.dispatch.endsAt),true);dispatchButtonText=dispatchButton.GetComponentInChildren<Text>();
    }
    void Repeat() {
        string[] modes={"defense","parts","training"};string[] descriptions={"90초 동안 방어선 생존 · A 승리 후 해금\n보급 30 + 일일 보너스 30 (3회)","90초 동안 부위 파괴 · B 승리 후 해금\n부위당 부품 2 (최대20) + 일일 보너스 5 (3회)","대원 레벨 5 / 무기 레벨 1 · 전원 시험\n보상과 영구 기록에 영향 없음"};
        for(int i=0;i<3;i++){string mode=modes[i];CampaignWidgets.Box(content,"Repeat_"+mode,0,i*170,1008,153,CampaignWidgets.Panel);Label(ModeName(mode),22,i*170+10,600,40,27);Label(descriptions[i],22,i*170+53,685,85,19,CampaignWidgets.Muted);Btn("Prepare_"+mode,"분대 준비",756,i*170+46,225,57,()=>{runtime.SelectedMode=mode;runtime.SelectedStage=0;Navigate("formation");},CampaignRules.IsModeUnlocked(runtime.Progress,mode),true);}
    }
    public static string ModeName(string mode)=>mode=="defense"?"방어 작전":mode=="parts"?"부위 공략전":mode=="training"?"모의전":"일반 작전";
    void Recovery(){Label("저장 파일을 불러오지 못했습니다.\n기존 파일은 보존됩니다.",0,50,1000,110,28);Btn("RetryLoad","다시 실행해 불러오기",0,210,350,55,()=>runtime.Notice("파일 복구 후 게임을 다시 실행해 주세요."));Btn("ConfirmFresh",confirmReset?"확인 · 새 진행 시작":"새 진행 시작…",0,300,350,55,()=>{if(!confirmReset){confirmReset=true;runtime.Notice("한 번 더 누르면 손상 파일을 보존하고 새 진행을 시작합니다.");Refresh();}else runtime.StartFreshAfterConfirmation();},true,true);}
    void Pending(){
        bool finished=runtime.SettlementPending;
        if(page=="home"){
            HomePortrait();
            Label(finished?"저장하지 못한 전투 결과가 있습니다.":"중단된 전투 기록이 있습니다.",0,150,390,80,25);
            Label(finished?"보상 정산을 재시도하면 본부로 돌아갑니다.":"중단된 전투는 무보상으로 정리하고 다시 출격할 수 있습니다.",0,238,390,75,18,CampaignWidgets.Muted);
            Btn("RecoverPending",finished?"결과 정산 재시도":"중단된 전투 정리",0,336,360,46,()=>runtime.AbandonPending(),true,true);
            artButton=CampaignWidgets.Button(transform,"ViewCharacter","캐릭터 보기",1104,610,144,36,()=>SetArtView(true));return;
        }
        Label(finished?"저장하지 못한 전투 결과가 있습니다.":"중단된 전투 기록이 있습니다.",0,70,1000,80,30);Label(finished?"보상 정산을 재시도하면 본부로 돌아갑니다.":"중단된 전투는 무보상으로 정리하고 다시 출격할 수 있습니다.",0,165,1000,60,21);Btn("RecoverPending",finished?"결과 정산 재시도":"중단된 전투 정리",0,280,390,62,()=>runtime.AbandonPending(),true,true);
    }

}
