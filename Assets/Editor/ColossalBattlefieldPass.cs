using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Applies only the approved combat composition, preserving existing bindings and other scenes.
public static class ColossalBattlefieldPass {
    static readonly Color Ink = new Color(.025f, .055f, .085f, .97f);
    public static void Apply() {
        foreach (string path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/Character"})) {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(path)) as TextureImporter;
            if (importer == null) continue;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = true;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var camera = Camera.main;
        camera.orthographicSize = 6.1f;
        camera.transform.position = new Vector3(7.5f, 4.6f, -10);
        if (camera.GetComponent<BattlefieldCameraFrame>() == null) camera.gameObject.AddComponent<BattlefieldCameraFrame>();
        var background = GameObject.Find("Background").GetComponent<SpriteRenderer>();
        background.transform.position = new Vector3(7.5f, 4.6f, 5);
        var bounds = background.sprite.bounds.size;
        background.transform.localScale = new Vector3(24.5f / bounds.x, 13.7f / bounds.y, 1);
        background.color = new Color(.73f, .80f, .88f);
        var ground = GameObject.Find("Ground");
        if (ground != null) ground.GetComponent<SpriteRenderer>().enabled = false;
        // Preserve terrain positions/health, but remove tall artificial walls masking the squad.
        var barrier = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Object/Generated/Slices/barricade_concrete_01.png");
        var pylon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Object/Generated/Slices/tech_pylon_blue.png");
        foreach (var sr in GameObject.Find("Terrain").GetComponentsInChildren<SpriteRenderer>()) {
            if (sr.name.StartsWith("Barricade")) Fit(sr, 1.55f, .75f);
            if (sr.name.StartsWith("RoadBlock")) { sr.sprite = barrier; sr.color = Color.white; Fit(sr, 1.55f, .72f); }
            if (sr.name == "Wall") { sr.sprite = pylon; sr.color = Color.white; Fit(sr, .55f, 2.4f); }
        }
        var terrainSettings = new SerializedObject(Object.FindObjectOfType<TerrainManager>());
        foreach (string field in new[] {"roadBlockSprites","wallSprites"}) {
            var array = terrainSettings.FindProperty(field);
            for (int i=0;i<array.arraySize;i++) array.GetArrayElementAtIndex(i).objectReferenceValue = field == "wallSprites" ? pylon : barrier;
        }
        terrainSettings.ApplyModifiedPropertiesWithoutUndo();
        var boss = Object.FindObjectOfType<BossController>();
        var config = AssetDatabase.LoadAssetAtPath<BossConfigSO>("Assets/Configs/BossConfig.asset");
        foreach (var part in config.parts) {
            switch (part.id) {
                case "HEAD": part.offset = new Vector2(-1.42f,2.24f); part.size = new Vector2(.95f,1.0f); break;
                case "CHEST": part.offset = new Vector2(-.94f,.77f); part.size = new Vector2(2.1f,1.6f); break;
                case "CORE": part.offset = new Vector2(-.94f,.77f); break;
                case "ARM_L": part.offset = new Vector2(-3.54f,.35f); break;
                case "ARM_R": part.offset = new Vector2(2.55f,1.06f); break;
                case "LEG_L": part.offset = new Vector2(-2.83f,-.94f); break;
                case "LEG_R": part.offset = new Vector2(2.48f,-.94f); break;
            }
        }
        EditorUtility.SetDirty(config);
        var body = boss.transform.Find("BossBody").GetComponent<SpriteRenderer>();
        float bodyScale = 11.8f / body.sprite.bounds.size.x;
        body.transform.localScale = new Vector3(bodyScale,bodyScale,1);
        if (boss.GetComponent<ColossalBossPresence>() == null) boss.gameObject.AddComponent<ColossalBossPresence>();
        var root = GameObject.Find("Canvas").transform;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        // Thin top bar; all seven live part HP bindings are retained in the left tactical strip.
        var hp = root.Find("BossHpBarPanel");
        Rect(hp, new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, 0), new Vector2(0, 64));
        Rect(hp.Find("BossLabel"), new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(240, 0), new Vector2(100, 0));
        Rect(hp.Find("BossHpSlider"), new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(.5f, .5f), new Vector2(150, 0), new Vector2(-420, 24));
        Rect(hp.Find("BossHpText"), new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(.5f, .5f), new Vector2(150, 0), new Vector2(-420, 28));
        hp.Find("BossHpText").GetComponent<Text>().fontSize = 20;
        hp.Find("BossLabel").GetComponent<Text>().fontSize = 23;
        hp.Find("Separator").gameObject.SetActive(false);
        string[] parts = { "HEAD", "ARM_L", "ARM_R", "LEG_L", "LEG_R", "CHEST", "CORE" };
        var partStrip = root.Find("PartStatusStrip");
        if (partStrip == null) { var go = new GameObject("PartStatusStrip", typeof(RectTransform)); go.transform.SetParent(root, false); partStrip = go.transform; }
        Rect(partStrip, new Vector2(0, 1), new Vector2(.5f, 1), new Vector2(0, 1), new Vector2(16, -118), new Vector2(-32, 52));
        for (int i = 0; i < parts.Length; i++) {
            var tile = hp.Find("PartIcon_" + parts[i]) ?? partStrip.Find("PartIcon_" + parts[i]);
            tile.SetParent(partStrip, false);
            Rect(tile, new Vector2(i / 7f, 0), new Vector2((i+1) / 7f, 1), Vector2.zero, new Vector2(2, 0), new Vector2(-4, 0));
            Rect(tile.Find("Label"), new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(0, 22));
            tile.Find("Label").GetComponent<Text>().fontSize = 17;
            Rect(tile.Find("PartHpSlider_" + parts[i]), Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(5, 18), new Vector2(-10, 5));
            Rect(tile.Find("PartHpText_" + parts[i]), Vector2.zero, new Vector2(1, 0), Vector2.zero, Vector2.zero, new Vector2(0, 18));
            tile.Find("PartHpText_" + parts[i]).GetComponent<Text>().fontSize = 15;
        }
        Rect(root.Find("WavePanel"), new Vector2(0,1), new Vector2(0,1), new Vector2(0,1), new Vector2(16,-8), new Vector2(200,48));
        Rect(root.Find("WallHpPanel"), new Vector2(0,1), new Vector2(0,1), new Vector2(0,1), new Vector2(16,-68), new Vector2(280,40));
        Rect(root.Find("CombatAdvisorPanel"), new Vector2(0,1), new Vector2(.4f,1), new Vector2(0,1), new Vector2(16,-180), new Vector2(-32,72));
        var advisor = root.Find("CombatAdvisorPanel/AdvisorText").GetComponent<Text>();
        advisor.fontSize = 21;
        advisor.resizeTextForBestFit = false;
        var so = new SerializedObject(root.Find("CombatAdvisorPanel").GetComponent<CombatAdvisorUI>());
        so.FindProperty("compactInCombat").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        var squad = root.Find("SquadPanel");
        Rect(squad, Vector2.zero, new Vector2(1,0), Vector2.zero, new Vector2(0,0), new Vector2(-280,136));
        string[] names = { "ALPHA", "BRAVO", "CHARLIE", "DELTA", "ECHO" };
        for (int i = 0; i < 5; i++) {
            var col = squad.Find("Col_" + names[i]);
            Rect(col, new Vector2(i/5f,0), new Vector2((i+1)/5f,1), Vector2.zero, new Vector2(6,6), new Vector2(-12,-12));
            col.Find("ColBg").GetComponent<Image>().color = Ink;
            Rect(col.Find("MemberPortrait"), new Vector2(0,.05f), new Vector2(.30f,.95f), Vector2.zero, Vector2.zero, Vector2.zero);
            col.Find("MemberPortrait").GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/Generated/Portraits/portrait_" + names[i].ToLowerInvariant() + ".png");
            Label(col.Find("NameText"), 93, 23);
            Label(col.Find("WeaponText"), 68, 17);
            Label(col.Find("AmmoText"), 4, 19);
            Bar(col.Find("HpSlider"), 49, 12);
            Bar(col.Find("ReloadSlider"), 32, 6);
        }
        var action = root.Find("ActionPanel");
        Rect(action, new Vector2(1,0), new Vector2(1,0), new Vector2(1,0), Vector2.zero, new Vector2(274,136));
        Rect(action.Find("BombBtn"), new Vector2(0,0), new Vector2(0,1), new Vector2(0,.5f), new Vector2(12,0), new Vector2(100,-24));
        Rect(action.Find("BombLabel"), new Vector2(0,1), new Vector2(1,1), new Vector2(.5f,1), new Vector2(54,-22), new Vector2(-120,34));
        action.Find("BombLabel").GetComponent<Text>().text = "AIRSTRIKE";
        action.Find("BombLabel").GetComponent<Text>().fontSize = 22;
        Rect(action.Find("CooldownText"), Vector2.zero, new Vector2(1,0), new Vector2(.5f,0), new Vector2(54,28), new Vector2(-120,34));
        action.Find("CooldownText").GetComponent<Text>().fontSize = 23;
        root.Find("HintText").gameObject.SetActive(false);
        foreach (var img in root.GetComponentsInChildren<Image>(true)) if (img.GetComponent<Button>() == null) img.raycastTarget = false;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[ColossalBattlefieldPass] Approved combat layout applied.");
    }
    static void Label(Transform t, float y, int font) {
        Rect(t, new Vector2(.32f,0), new Vector2(1,0), Vector2.zero, new Vector2(0,y), new Vector2(-6,26));
        var text = t.GetComponent<Text>(); text.fontSize = font; text.resizeTextForBestFit = false;
    }
    static void Bar(Transform t, float y, float height) => Rect(t, new Vector2(.32f,0), new Vector2(.96f,0), Vector2.zero, new Vector2(0,y), new Vector2(0,height));
    static void Fit(SpriteRenderer sr, float width, float height) {
        var size = sr.sprite.bounds.size;
        sr.transform.localScale = new Vector3(width / size.x, height / size.y, 1);
    }
    static void Rect(Transform t, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size) {
        var rt = t.GetComponent<RectTransform>(); rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }
}
