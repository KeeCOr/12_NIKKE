using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ResultUI : MonoBehaviour {
    [SerializeField] private Text   resultText;
    [SerializeField] private Text   reasonText;
    [SerializeField] private Text   nextAdjustmentText;
    [SerializeField] private Button retryBtn;
    [SerializeField] private Button menuBtn;
    [SerializeField] private Image  panelBg;
    [SerializeField] private Image  resultBg;

    void Start() {
        bool hasResult = GameManager.Instance != null;
        bool isWin = GameManager.Instance?.State == GameManager.GameState.Win;
        WaveResultSummary summary = hasResult
            ? GameManager.Instance.LastWaveResultSummary
            : new WaveResultSummary("전투 결과 확인 불가", "전투 기록을 불러오지 못했습니다",
                "다시 출격해 종료 상태를 확인하세요");

        if (resultText != null) {
            resultText.text  = string.IsNullOrEmpty(summary.title) ? (isWin ? "승리!" : "패배") : summary.title;
            resultText.color = !hasResult ? CampaignWidgets.Muted : isWin
                ? CampaignWidgets.Gold   // gold
                : new Color(1.0f, 0.30f, 0.25f);  // red
        }
        if (reasonText != null) {
            reasonText.text = string.IsNullOrEmpty(summary.cueLine)
                ? summary.reason
                : $"{summary.reason}\n{summary.cueLine}";
            reasonText.color = new Color(0.84f, 0.92f, 1.0f, 0.95f);
        }
        if (nextAdjustmentText != null) {
            nextAdjustmentText.text = summary.nextAdjustment;
            nextAdjustmentText.color = !hasResult ? CampaignWidgets.Muted : isWin
                ? new Color(0.95f, 0.86f, 0.40f, 1f)
                : new Color(1.0f, 0.58f, 0.38f, 1f);
        }
        if (panelBg != null)
            panelBg.color = !hasResult || isWin
                ? CampaignWidgets.Panel
                : new Color(.18f,.075f,.08f,.98f);
        if (resultBg != null)
            resultBg.color = isWin
                ? CampaignWidgets.Ink
                : CampaignWidgets.Ink;

        if (retryBtn != null) retryBtn.onClick.AddListener(OnRetryClicked);
        if (menuBtn  != null) menuBtn.onClick.AddListener(OnMenuClicked);
        if (CampaignRuntime.Active) {
            if (retryBtn != null) retryBtn.gameObject.SetActive(false);
            if (menuBtn != null) menuBtn.gameObject.SetActive(false);
            var overlay = new GameObject("CampaignResult", typeof(RectTransform));
            CampaignWidgets.Canvas(overlay, 150);
            // Keep the full campaign result in one coordinate system at every aspect ratio.
            // Native scene text uses a different CanvasScaler and otherwise overlaps rewards.
            if (resultText != null) resultText.enabled=false;
            if (reasonText != null) reasonText.enabled=false;
            if (nextAdjustmentText != null) nextAdjustmentText.enabled=false;
            if (panelBg != null) panelBg.enabled=false;
            CampaignWidgets.PanelBox(overlay.transform,"ResultPanel",250,125,780,475).raycastTarget=false;
            CampaignWidgets.Text(overlay.transform,"ResultTitle",string.IsNullOrEmpty(summary.title)?(isWin?"승리":"패배"):summary.title,274,150,732,55,32,isWin?CampaignWidgets.Gold:new Color(1f,.4f,.35f));
            CampaignWidgets.Text(overlay.transform,"ResultReason",string.IsNullOrEmpty(summary.cueLine)?summary.reason:summary.reason+"\n"+summary.cueLine,274,235,732,85,20,CampaignWidgets.Muted);
            CampaignWidgets.Text(overlay.transform,"ResultNext",summary.nextAdjustment,274,350,732,80,20,CampaignWidgets.Cyan);
            var runtime = CampaignRuntime.Instance;
            var reward = runtime.LastReward;
            string line = runtime.SettlementPending ? "정산 저장 실패 · 아래에서 재시도해 주세요." : reward == null ? "보상 없음" : $"보급품 +{reward.supplies}   부품 +{reward.parts}" + (reward.firstClear ? "   첫 승리!" : "");
            if(reward!=null && !runtime.SettlementPending) {
                line+=$"   모집권 +{reward.tickets}";
                for(int i=0;i<reward.shards.Length;i++)if(reward.shards[i]>0)line+=$"\n{CampaignRoster.Names[i]} 조각 ×{reward.shards[i]}";
            }
            CampaignWidgets.PanelBox(overlay.transform,"RewardPanel",250,465,780,64);
            CampaignWidgets.Text(overlay.transform,"Rewards",line,272,468,740,58,20,CampaignWidgets.Gold);
            CampaignWidgets.Button(overlay.transform,"RetryRun","재도전",250,540,235,60,()=>runtime.Retry(),!runtime.SettlementPending);
            CampaignWidgets.Button(overlay.transform,"ChangeFormation","편성 변경",510,540,235,60,()=>runtime.Home("formation"),!runtime.SettlementPending);
            CampaignWidgets.Button(overlay.transform,"ReturnHome",runtime.SettlementPending?"정산 재시도":"본부",770,540,260,60,()=>{if(runtime.SettlementPending){if(runtime.RetrySettlement())runtime.Home();}else runtime.Home();},true,true);
            CampaignWidgets.Text(overlay.transform,"SaveNotice",runtime.Message,250,620,780,48,16,CampaignWidgets.Muted);
        }
    }

    public void OnRetryClicked() { if (CampaignRuntime.Active) CampaignRuntime.Instance.Retry(); else SceneManager.LoadScene("Game"); }
    public void OnMenuClicked() { if (CampaignRuntime.Active) CampaignRuntime.Instance.Home(); else SceneManager.LoadScene("Game"); }
}
