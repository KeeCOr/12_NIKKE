using UnityEngine;

// The camera is orthographic; this projects actors on the painted ground plane.
// Ground depth is Y, so crossing sideways at equal depth never changes size.
public static class BattlefieldPerspective {
    public const float FarY = GameConfig.BOSS_START_Y;
    public const float NearY = GameConfig.BOSS_STOP_Y;
    public const float FarScale = .55f;
    public static float Depth01(Vector2 ground) => Mathf.InverseLerp(FarY, NearY, ground.y);
    public static float ScaleAt(Vector2 ground) => Mathf.Lerp(FarScale, 1f, Depth01(ground));
    // Keep within the existing actor layers; projectiles and skill effects stay above.
    public static int OrderAt(Vector2 ground) => Mathf.RoundToInt(Mathf.Lerp(3, 9, Depth01(ground)));
    // Perspective ground motion is proportional to apparent size squared.
    // Dividing by FarScale preserves nominal full-depth traversal time.
    public static float SpeedAt(Vector2 ground) {
        float scale = ScaleAt(ground);
        return scale * scale / FarScale;
    }
}
