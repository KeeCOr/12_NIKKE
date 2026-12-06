using UnityEngine;

public class SquadRuntimeSpawner : MonoBehaviour {
    [SerializeField] private SquadMemberConfigSO[] squadConfigs;
    [SerializeField] private Sprite[] characterSprites;
    [SerializeField] private Sprite fallbackSprite;

    private readonly string[] _names = { "Alpha", "Bravo", "Charlie", "Delta", "Echo" };
    private readonly bool[] _flipCharacterX = { false, false, true, false, false };
    private readonly Color[] _fallbackColors = {
        new Color(0.20f, 0.50f, 0.90f),
        new Color(0.90f, 0.50f, 0.15f),
        new Color(0.20f, 0.75f, 0.30f),
        new Color(0.75f, 0.20f, 0.85f),
        new Color(0.10f, 0.85f, 0.85f),
    };

    private SquadMemberController[] _members;
    private AimController[] _aimControllers;
    private readonly System.Collections.Generic.List<SquadMemberConfigSO> _runConfigs = new System.Collections.Generic.List<SquadMemberConfigSO>();
    private string[] _slotLabels;

    void Awake() {
        SpawnSquad();
        BindInputManager();
        BindSquadBars();
    }
    void Start() { if (_slotLabels != null) FindObjectOfType<UIManager>()?.BindRuntime(squadConfigs); }

    private void SpawnSquad() {
        if (CampaignRuntime.Active && CampaignRuntime.Instance.Run != null && CampaignRuntime.Instance.Roster != null) {
            var runtime = CampaignRuntime.Instance;
            var selected = new SquadMemberConfigSO[5]; var art = new Sprite[5]; _slotLabels = new string[5];
            for (int slot = 0; slot < 5; slot++) {
                int index = runtime.Run.formation[slot];
                selected[slot] = runtime.Roster.BuildConfig(index, runtime.Run, CampaignRuntime.Mode == "training");
                selected[slot].weapon.damage *= 1 + .03f * (CampaignRuntime.Mode == "training" ? 0 : runtime.Run.researchLevel);
                art[slot] = runtime.Roster.battleSprites!=null&&index<runtime.Roster.battleSprites.Length&&runtime.Roster.battleSprites[index]!=null?runtime.Roster.battleSprites[index]:runtime.Roster.sprites[index]; _slotLabels[slot] = selected[slot].label;
                _runConfigs.Add(selected[slot]);
            }
            squadConfigs = selected; characterSprites = art;
        }
        int count = Mathf.Min(5, squadConfigs != null ? squadConfigs.Length : 0);
        _members = new SquadMemberController[count];
        _aimControllers = new AimController[count];

        for (int i = 0; i < count; i++) {
            if (squadConfigs[i] == null) continue;

            var go = new GameObject(i < _names.Length ? _names[i] : squadConfigs[i].label);
            go.transform.position = new Vector3(GameConfig.SQUAD_SLOT_X[i], GameConfig.SQUAD_SLOT_Y[i], 0f);
            go.transform.localScale = new Vector3(1.04f, 1.40f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            var sprite = characterSprites != null && i < characterSprites.Length ? characterSprites[i] : null;
            sr.sprite = sprite != null ? sprite : fallbackSprite;
            sr.color = sprite != null ? Color.white : _fallbackColors[i];
            sr.sortingOrder = BattlefieldPerspective.OrderAt(go.transform.position) + 1;
            sr.flipX = _slotLabels != null ? (CampaignRuntime.Instance.Roster.battleSprites==null||CampaignRuntime.Instance.Roster.battleSprites.Length==0)&&squadConfigs[i].id == "charlie" : i < _flipCharacterX.Length && _flipCharacterX[i];
            if (sprite != null) FitSprite(go, sprite, 1.70f, 2.5f);

            var smc = go.AddComponent<SquadMemberController>();
            smc.SlotIndex = i;
            var aim = go.AddComponent<AimController>();
            smc.Initialize(squadConfigs[i], sr);
            if(_slotLabels!=null)go.AddComponent<CityCombatPose>();

            _members[i] = smc;
            _aimControllers[i] = aim;
        }
    }

    private void BindInputManager() {
        var input = FindObjectOfType<InputManager>();
        if (input != null) {
            input.BindSquad(_members, _aimControllers);
        }
    }

    private void BindSquadBars() {
        if (squadConfigs == null) return;
        for (int i = 0; i < squadConfigs.Length && i < _members.Length; i++) {
            if (squadConfigs[i] == null || _members[i] == null) continue;
            var barRoot = GameObject.Find($"Col_{(_slotLabels != null ? _names[i] : squadConfigs[i].label).ToUpperInvariant()}");
            var bar = barRoot != null ? barRoot.GetComponent<SquadHpBarUI>() : null;
            if (bar != null) {
                bar.Bind(_members[i]);
                if(_members[i].IsMelee){var ammo=barRoot.GetComponentInChildren<AmmoDisplayUI>();ammo?.Refresh(0,0);}
                if (_slotLabels != null) {
                    var nameText = barRoot.transform.Find("NameText")?.GetComponent<UnityEngine.UI.Text>();
                    if (nameText != null) { nameText.font=CampaignWidgets.Font; nameText.text = _slotLabels[i]; }
                    var weaponText = barRoot.transform.Find("WeaponText")?.GetComponent<UnityEngine.UI.Text>();
                    if (weaponText != null) {weaponText.font=CampaignWidgets.Font; weaponText.text = squadConfigs[i].weapon.name;}
                    var portrait = barRoot.transform.Find("MemberPortrait")?.GetComponent<UnityEngine.UI.Image>();
                    if (portrait != null) portrait.sprite = characterSprites[i];
                }
                var button = barRoot.GetComponent<UnityEngine.UI.Button>() ?? barRoot.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = barRoot.transform.Find("ColBg").GetComponent<UnityEngine.UI.Image>();
                button.targetGraphic.raycastTarget = true;
                var member = _members[i];
                button.onClick.AddListener(() => InputManager.Instance?.SelectMember(member));
            }
        }
    }

    void OnDestroy() { foreach (var cfg in _runConfigs) if (cfg != null) Destroy(cfg); }

    private static void FitSprite(GameObject go, Sprite sprite, float targetW, float targetH) {
        if (sprite == null) return;
        var size = sprite.bounds.size;
        if (size.x <= 0f || size.y <= 0f) return;
        float scale = Mathf.Min(targetW / size.x, targetH / size.y);
        go.transform.localScale = new Vector3(scale, scale, 1f);
    }
}
