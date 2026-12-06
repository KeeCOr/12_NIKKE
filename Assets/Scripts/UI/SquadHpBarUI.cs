using UnityEngine;
using UnityEngine.UI;

public class SquadHpBarUI : MonoBehaviour {
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider reloadSlider;
    [SerializeField] private SquadMemberController member;
    private UnityEngine.UI.Image card;
    private Outline selection;
    private Text meleeStatus;

    public void Bind(SquadMemberController squadMember) {
        member = squadMember;
        if (member.IsMelee && meleeStatus == null) {
            var go = new GameObject("MeleeStatus", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = new Vector2(0,0); rt.anchorMax = new Vector2(1,0); rt.pivot = new Vector2(.5f,0); rt.sizeDelta = new Vector2(0,22); rt.anchoredPosition = new Vector2(0,3);
            meleeStatus = go.GetComponent<Text>(); meleeStatus.font = CampaignWidgets.Font; meleeStatus.fontSize=14; meleeStatus.alignment=TextAnchor.MiddleCenter; meleeStatus.color=new Color(.75f,.94f,1); meleeStatus.raycastTarget=false;
        }
        card = transform.Find("ColBg")?.GetComponent<UnityEngine.UI.Image>();
        if (card != null) {
            selection = card.GetComponent<Outline>() ?? card.gameObject.AddComponent<Outline>();
            selection.effectColor = CampaignWidgets.Gold; selection.effectDistance = new Vector2(2,2);
        }
    }

    void Update() {
        if (member == null) return;
        if (hpSlider != null) hpSlider.value = member.GetHpRatio();
        if (meleeStatus != null) { meleeStatus.gameObject.SetActive(member.IsMelee); meleeStatus.text = member.IsAlive ? member.Melee.StateLabel : "전투 불능"; }
        if (member.IsMelee && reloadSlider != null) reloadSlider.gameObject.SetActive(false);
        if (card != null) card.color = member.IsSelected ? new Color(.14f,.22f,.25f,.98f) : CampaignWidgets.Panel;
        if (selection != null) selection.enabled = member.IsSelected && member.IsAlive;
    }

    public void ShowReload(float progress) {
        if (reloadSlider != null) { reloadSlider.gameObject.SetActive(true); reloadSlider.value = progress; }
    }

    public void HideReload() {
        if (reloadSlider != null) reloadSlider.gameObject.SetActive(false);
    }

    public void SetDead() {
        if (hpSlider != null) hpSlider.value = 0f;
        var cg = GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 0.4f;
    }
}
