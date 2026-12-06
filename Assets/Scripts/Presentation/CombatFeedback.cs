using UnityEngine;

// Complements existing muzzle/boss/rocket/death particles with confirmed minion hits and airstrike feedback.
public sealed class CombatFeedback : MonoBehaviour {
    float nextHitTime;
    BossController boss;
    bool coreKnown, coreWasActive;
    void OnEnable() {
        nextHitTime = 0f;
        boss = null; coreKnown = false; coreWasActive = false;
        GameEvents.OnCombatHit += Hit;
        GameEvents.OnBombActivated += Bomb;
        GameEvents.OnBossPartDestroyed += PartDestroyed;
        GameEvents.OnBossPartHpChanged += PartHp;
    }
    void OnDisable() {
        GameEvents.OnCombatHit -= Hit;
        GameEvents.OnBombActivated -= Bomb;
        GameEvents.OnBossPartDestroyed -= PartDestroyed;
        GameEvents.OnBossPartHpChanged -= PartHp;
        boss = null; coreKnown = false; coreWasActive = false;
    }
    void Hit(Vector3 position) {
        // One packet per 25 ms even during multi-pellet volleys; existing VFX expires within 1.52 sec.
        if (VFXSystem.Instance == null || Time.time < nextHitTime) return;
        nextHitTime = Time.time + 0.025f;
        VFXSystem.Instance.ShowHit(position, new Color(1f, 0.85f, 0.35f));
    }
    // Resolved lazily from events only (no per-frame lookup). A new boss reference resets the CORE baseline.
    BossController Boss() {
        if (boss == null) {
            boss = FindObjectOfType<BossController>();
            coreKnown = false; coreWasActive = false;
        }
        return boss;
    }
    void PartDestroyed(string partId) {
        if (string.IsNullOrEmpty(partId)) return;
        var b = Boss();
        if (b == null) return;
        var part = b.GetPart(partId);
        if (part == null || !part.IsDestroyed) return;
        VFXSystem.Instance?.ShowPartDestroyed(part.transform.position);
    }
    void PartHp(BossPartHudState[] states) {
        if (states == null) return;
        var b = Boss();
        if (b == null) return;
        bool found = false, active = false, destroyed = false;
        for (int i = 0; i < states.Length; i++) {
            if (states[i].partId != "CORE") continue;
            found = true; active = states[i].isActive; destroyed = states[i].isDestroyed;
            break;
        }
        if (!found) return;
        bool known = coreKnown, was = coreWasActive;
        coreKnown = true; coreWasActive = active;
        // Only an observed inactive -> active transition of a live CORE cues; first snapshot just sets baseline.
        if (!known || was || !active || destroyed) return;
        var core = b.GetPart("CORE");
        if (core == null || core.IsDestroyed) return;
        VFXSystem.Instance?.ShowCoreExposed(core.transform.position);
    }
    void Bomb(Vector2 position) {
        VFXSystem.Instance?.ShowExplosion(position);
    }
}
