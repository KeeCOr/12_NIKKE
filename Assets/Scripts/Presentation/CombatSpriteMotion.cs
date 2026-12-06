using UnityEngine;
using UnityEngine.SceneManagement;

// Procedural sprite motion only: physics, aiming bounds and gameplay transforms stay untouched.
[DefaultExecutionOrder(1000)]
public sealed class CombatSpriteMotion : MonoBehaviour {
    SpriteRenderer source;
    SpriteRenderer visual;
    MaterialPropertyBlock properties;
    SpritePuppetMesh puppet;
    bool previousRenderingOff;
    SquadMemberController squad;
    BossController boss;
    MinionController minion;
    float phase, recoil, hurt, attack, death, gait, reloadElapsed;
    float previousHp;
    Vector3 previousPosition;
    bool initialized;
    public SpriteRenderer Visual => visual;
    Vector3 MotionPosition => minion != null ? (Vector3)minion.GroundPosition : transform.position;

    public void Bind(SpriteRenderer renderer) {
        if (initialized || renderer == null) return;
        source = renderer;
        squad = GetComponent<SquadMemberController>();
        boss = GetComponent<BossController>();
        minion = GetComponent<MinionController>();
        previousHp = squad != null ? squad.Hp : boss != null ? boss.Hp : 0f;
        previousPosition = MotionPosition;
        phase = (GetInstanceID() & 255) * 0.17f;
        initialized = true;
        CreateVisual();
    }

    void CreateVisual() {
        if (source == null || visual != null) return;
        previousRenderingOff = source.forceRenderingOff;
        var child = new GameObject("AnimatedSprite");
        child.transform.SetParent(source.transform, false);
        visual = child.AddComponent<SpriteRenderer>();
        properties = new MaterialPropertyBlock();
        source.forceRenderingOff = true; // Unlike enabled=false, preserves original renderer bounds.
        CopyAppearance();
        if ((squad != null || boss != null) && source.sprite != null && !source.sprite.packed
            && source.drawMode == SpriteDrawMode.Simple && source.maskInteraction == SpriteMaskInteraction.None) {
            puppet=new SpritePuppetMesh(visual.transform,boss!=null,squad!=null && source.flipX);
            visual.forceRenderingOff=true;
            puppet.CopyAppearance(visual,properties);
        }
    }

    void OnEnable() {
        GameEvents.OnFireBullet += Fired;
        GameEvents.OnBossAttack += BossAttacked;
        if (initialized) CreateVisual();
    }
    void OnDisable() {
        GameEvents.OnFireBullet -= Fired;
        GameEvents.OnBossAttack -= BossAttacked;
        ReleaseVisual();
        recoil = hurt = attack = death = 0f;
    }
    void OnDestroy() { ReleaseVisual(); }
    void ReleaseVisual() {
        if(puppet!=null) { puppet.Dispose(); puppet=null; }
        if (source != null && initialized) source.forceRenderingOff = previousRenderingOff;
        if (visual == null) return;
        visual.enabled = false;
        if (Application.isPlaying) Destroy(visual.gameObject);
        else DestroyImmediate(visual.gameObject);
        visual = null;
    }
    void Fired(BulletData shot) {
        if (squad != null && squad.config != null && shot.ownerId == squad.Id) recoil = 1f;
    }
    void BossAttacked() { if (boss != null) attack = 1f; }

    void CopyAppearance() {
        visual.sprite = source.sprite;
        visual.color = source.color;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.sharedMaterials = source.sharedMaterials;
        visual.maskInteraction = source.maskInteraction;
        visual.drawMode = source.drawMode;
        visual.size = source.size;
        visual.tileMode = source.tileMode;
        visual.adaptiveModeThreshold = source.adaptiveModeThreshold;
        visual.spriteSortPoint = source.spriteSortPoint;
        source.GetPropertyBlock(properties);
        visual.SetPropertyBlock(properties);
        visual.enabled = source.enabled && source.gameObject.activeInHierarchy && !previousRenderingOff;
        if(puppet!=null) puppet.CopyAppearance(visual,properties);
    }

    void LateUpdate() {
        if (!initialized || source == null || visual == null) return;
        CopyAppearance();
        float dt = Time.deltaTime;
        float cover=squad!=null&&BattleTactics.Instance!=null&&BattleTactics.Instance.CoverHeld?1f:0f;
        phase += dt;
        float hp = squad != null ? squad.Hp : boss != null ? boss.Hp : previousHp;
        if (hp < previousHp) hurt = 1f;
        previousHp = hp;
        bool alive = squad != null ? squad.IsAlive : boss != null ? boss.IsAlive : minion == null || minion.IsAlive;
        death = Mathf.MoveTowards(death, alive ? 0f : 1f, dt * 2.5f);
        var travelled=MotionPosition-previousPosition;
        bool moving = travelled.sqrMagnitude > 0.000001f;
        gait+=travelled.magnitude/ BattlefieldPerspective.ScaleAt(MotionPosition)*(boss!=null?3.8f:7f);
        previousPosition = MotionPosition;
        float breath = Mathf.Sin(phase * 2.7f);
        float stride = moving ? Mathf.Sin(gait) : 0f;
        float reload = squad != null && squad.IsReloading ? Mathf.Sin(phase * 9f) : 0f;
        reloadElapsed=squad!=null && squad.IsReloading ? reloadElapsed+dt : 0;
        float reloadPose=squad!=null && squad.IsReloading
            ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(reloadElapsed/Mathf.Max(.01f,squad.config.weapon.reloadTime))) : 0;
        float kick=squad!=null && squad.config.weapon.bulletType==BulletType.Rocket ? 8f
            : squad!=null && squad.config.weapon.bulletType==BulletType.Shotgun ? 6f
            : squad!=null && squad.config.special==SpecialType.BurstAccuracy ? 2f : 4f;
        var cast=squad!=null?CombatAbilities.Instance?.CastFor(squad.SlotIndex):null;
        var skillPose=cast!=null?SkillSequence.Pose(cast.Index,cast.Ultimate,cast.Age):new SkillBodyPose{Scale=Vector2.one};
        puppet?.Pose(phase,gait,moving,Mathf.Max(recoil,skillPose.Kick),Mathf.Max(Mathf.Max(reloadPose,cover*.65f),skillPose.Charge*.8f),hurt,attack,boss!=null?boss.AttackWindup01:0,death,kick);
        Vector3 offset = new Vector3(-recoil * 0.055f + hurt * 0.025f - attack * 0.10f,
            breath * 0.009f + Mathf.Abs(stride) * 0.025f - death * 0.08f - (source.sprite!=null?source.sprite.bounds.extents.y*.12f*cover:0), 0f);
        visual.transform.localPosition = offset+(Vector3)skillPose.Offset*(source.sprite!=null?source.sprite.bounds.size.y:1);
        visual.transform.localRotation = Quaternion.Euler(0f, 0f,
            -recoil * 3f + reload * 3.5f + stride * 1.3f + attack * 5f - death * (squad!=null?48f:16f)+skillPose.Angle);
        visual.transform.localScale = new Vector3((1f + breath * 0.005f + attack * 0.025f)*skillPose.Scale.x,
            (1f + breath * 0.009f - attack * 0.035f - death * 0.12f - cover*.12f)*skillPose.Scale.y, 1f);
        float recovery=squad!=null && squad.config.weapon.bulletType==BulletType.Rocket ? 5.5f
            : squad!=null && squad.config.weapon.bulletType==BulletType.Shotgun ? 7.5f : 11f;
        recoil = Mathf.MoveTowards(recoil, 0f, dt * recovery);
        hurt = Mathf.MoveTowards(hurt, 0f, dt * 7f);
        attack = Mathf.MoveTowards(attack, 0f, dt * 4f);
    }
}

// Scene-owned discovery supports existing scenes and minions spawned after scene load.
public sealed class CombatSpriteMotionBootstrap : MonoBehaviour {
    float nextScan;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
    }
    static void SceneLoaded(Scene scene, LoadSceneMode mode) {
        if (FindObjectOfType<CombatSpriteMotionBootstrap>() != null) return;
        var go = new GameObject("CombatSpriteMotionBootstrap");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<CombatSpriteMotionBootstrap>();
        go.AddComponent<CombatFeedback>();
    }
    void Update() {
        if (Time.time < nextScan) return;
        nextScan = Time.time + 0.25f;
        foreach (var member in FindObjectsOfType<SquadMemberController>()) Attach(member);
        foreach (var boss in FindObjectsOfType<BossController>()) Attach(boss);
        foreach (var minion in FindObjectsOfType<MinionController>()) Attach(minion);
    }
    public static void Attach(Component entity) {
        var melee=entity.GetComponent<SquadMemberController>();if(melee!=null&&melee.IsMelee)return;
        if (entity.GetComponent<CombatSpriteMotion>() != null) return;
        SpriteRenderer body = entity.GetComponent<SpriteRenderer>();
        if (body == null) {
            foreach (var renderer in entity.GetComponentsInChildren<SpriteRenderer>()) {
                if (renderer.GetComponent<BossPartController>() != null) continue;
                body = renderer;
                if (renderer.name == "BossBody") break;
            }
        }
        if (body == null) return;
        entity.gameObject.AddComponent<CombatSpriteMotion>().Bind(body);
    }
}
