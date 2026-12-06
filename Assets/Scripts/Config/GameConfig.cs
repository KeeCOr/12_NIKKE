using UnityEngine;

public static class GameConfig {
    // Squad positioned at lower-left
    public static readonly float[] SQUAD_SLOT_X = { 0.20f, 1.65f, 3.10f, 4.55f, 6.00f };
    // Foreground fan: right-hand members stand closer to the bottom edge.
    public static readonly float[] SQUAD_SLOT_Y = { 2.15f, 1.95f, 1.75f, 1.55f, 1.35f };
    public const float SQUAD_Y       = 0.70f;   // kept for backwards-compat; prefer SQUAD_SLOT_Y

    // Default maximum range for weapons that have maxRange=0 (previously "unlimited")
    public const float DEFAULT_MAX_RANGE = 16f;

    // Boss moves diagonally from upper-right (START) toward lower-left (STOP)
    public const float BOSS_START_X  = 14.0f;
    public const float BOSS_START_Y  = 5.50f;
    public const float BOSS_STOP_X   = 5.0f;
    public const float BOSS_STOP_Y   = 2.10f;
    public const float BOSS_Y        = 5.50f;   // initial Y (= BOSS_START_Y)

    public const float DEFENSE_LINE  = 1.3f;

    // Wall sits along the diagonal path (X=7.0 → Y≈2.85)
    public const float WALL_X        = 7.0f;
    public const float WALL_Y        = 2.85f;

    // Minions spawn upper-right
    public const float SPAWN_X_MIN   = 12.5f;
    public const float SPAWN_X_MAX   = 13.5f;
    public const float SPAWN_Y_MIN   = 4.50f;
    public const float SPAWN_Y_MAX   = 5.50f;
}
