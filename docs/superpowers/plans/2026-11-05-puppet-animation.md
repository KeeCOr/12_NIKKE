# Boss and squad animation implementation

Goal: readable local limb/weapon motion in 01 전투, preserving approved art and combat rules. User directly requested boss/character animations in the project chat.

Approach: preserve the existing sprite-motion bootstrap and public Visual renderer. Use a subdivided textured mesh with fixed UVs for boss/squad artwork, deforming regions around authored shoulder/hip/head pivots. Keep existing minion motion. Read the real boss attack timer for anticipation, then existing attack event for impact/recovery; do not move damage timing. No new package, replacement artwork, or video framework.

References inspected: existing CombatSpriteMotion (incumbent behavior); Unity2022.3 built-in UnitySprites.cginc (premultiplied alpha, color/flip behavior); Unity2022.3 Mesh/MaterialPropertyBlock documentation via Context7. Adopt fixed UV deformation and original sprite shader; avoid whole-image-only wobble and changes to original physics bounds.

- [x] Add failing runtime tests for subdivided mesh, local recoil/reload, original bounds/collider preservation, and anticipation before damage.
- [x] Implement SpritePuppetMesh, integrate appearance/lifecycle and weapon-specific poses into CombatSpriteMotion; add boss timer readout.
- [x] Run full EditMode/PlayMode, inspect actual GPU-rendered motion, independent source review; fix any reported issues.
- [x] Update existing MD/HTML documents and resource inventory, package to the single existing final path and verify initialization. Direct input feel/balance remain separate.


Verification: EditMode70/70, PlayMode18/18; 48 GPU-rendered frames inspected and encoded at12fps. Reviewer reports no actionable issues. 2D soft mesh deformation, not new art frames or a full skeletal rig. Self-check4/5: functional evidence and review passed; subjective feel, long-session performance and occluded limb quality need play/art evaluation.
