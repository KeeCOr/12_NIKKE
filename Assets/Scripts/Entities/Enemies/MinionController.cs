using UnityEngine;

public class MinionController : MonoBehaviour {
    [SerializeField] private MinionConfigSO config;
    public MapConfigSO mapConfig;  // set by WaveSystem at spawn time

    public bool IsAlive { get; private set; } = true;

    private const float SEP_RADIUS   = 0.75f;  // 분리 감지 반경 (world units)
    private const float SEP_STRENGTH = 1.2f;   // 분리 강도

    private static readonly Collider2D[] _sepBuf = new Collider2D[16];

    private float   _hp;
    private float   _attackTimer;
    private Vector3 _baseScale;
    private TerrainManager _terrain;
    private SquadMemberController[] _squad;
    private SquadMemberController _spitterTarget;
    private HitFlash  _hitFlash;
    private Color     _bodyColor;
    private int       _preferredBarricadeIndex = -1;
    private float _footOffset;
    private float _renderFootHeight;
    private SpriteRenderer _renderer, _shadow;
    private TerrainBlock? _structureTarget;
    public Vector2 GroundPosition => (Vector2)transform.position - Vector2.up * _footOffset;

    void Start() {
        if (config == null) {
            Debug.LogError($"[MinionController] config not assigned on {gameObject.name}. Disabling.", this);
            enabled = false;
            return;
        }
        _hp        = config.hp;
        _baseScale = transform.localScale;
        // WaveSystem initially places the centre a full half-height above feet.
        _footOffset = config.spriteHalfHeight;
        _terrain   = FindObjectOfType<TerrainManager>();
        _squad     = FindObjectsOfType<SquadMemberController>();
        _hitFlash  = GetComponent<HitFlash>();
        Vector2 lanePos = transform.position;
        lanePos.y -= config.spriteHalfHeight;
        _preferredBarricadeIndex = _preferredBarricadeIndex >= 0
            ? _preferredBarricadeIndex
            : mapConfig != null
            ? mapConfig.GetNearestSpawnLaneIndex(lanePos)
            : -1;
        var sr     = GetComponent<SpriteRenderer>();
        _renderer = sr;
        _shadow = transform.Find("Shadow")?.GetComponent<SpriteRenderer>();
        _bodyColor = sr != null ? sr.color : Color.white;
        _renderFootHeight = sr != null && sr.sprite != null
            ? transform.position.y - sr.bounds.min.y : config.spriteHalfHeight;
        UpdatePerspective();
    }

    void OnEnable()  => GameEvents.OnMemberDied += RefreshSquad;
    void OnDisable() => GameEvents.OnMemberDied -= RefreshSquad;

    private void RefreshSquad(string _) => _squad = FindObjectsOfType<SquadMemberController>();

    void Update() => Tick(Time.deltaTime);

    private void Tick(float dt) {
        if (!IsAlive || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
        UpdatePerspective();
        ApplySeparation(dt);

        float speed = config.speed * BattlefieldPerspective.SpeedAt(GroundPosition);
        float attackRange = config.attackRange * BattlefieldPerspective.ScaleAt(GroundPosition);
        bool hasTarget = ResolveTarget(out Vector2 targetPos);
        if (!hasTarget) {
            Vector2 direction = mapConfig != null ? mapConfig.DiagonalDirection()
                : new Vector2(-1f, -.378f).normalized;
            MoveGround(GroundPosition + direction * speed * dt);
        } else {
            float distance = Vector2.Distance(GroundPosition, targetPos);
            if (distance <= attackRange + .001f) {
                _attackTimer -= dt;
                if (_attackTimer <= 0f) {
                    _attackTimer = config.attackInterval;
                    AttackResolved();
                }
            } else {
                float step = Mathf.Min(speed * dt, distance - attackRange);
                MoveGround(Vector2.MoveTowards(GroundPosition, targetPos, step));
            }
        }
        UpdatePerspective();
    }

    private void UpdatePerspective() {
        float perspective = BattlefieldPerspective.ScaleAt(GroundPosition);
        Vector2 feet = GroundPosition;
        transform.localScale = _baseScale * perspective;
        int order = BattlefieldPerspective.OrderAt(feet);
        if (_renderer != null) _renderer.sortingOrder = order;
        if (_shadow != null) _shadow.sortingOrder = order - 1;
        _footOffset = _renderFootHeight * perspective;
        transform.position = new Vector3(feet.x, feet.y + _footOffset, transform.position.z);
    }

    private void MoveGround(Vector2 destination) {
        if (_terrain != null && _terrain.GetBlockingStructure(GroundPosition, destination, out Vector2 contact).HasValue)
            destination = contact;
        Vector2 movement = destination - GroundPosition;
        transform.position += (Vector3)movement;
    }

    private void ApplySeparation(float dt) {
        float radius = SEP_RADIUS * BattlefieldPerspective.ScaleAt(GroundPosition);
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, _sepBuf);
        Vector2 push = Vector2.zero;
        for (int i = 0; i < count; i++) {
            var col = _sepBuf[i];
            if (col == null || col.gameObject == gameObject) continue;
            var other = col.GetComponent<MinionController>();
            if (other == null || !other.IsAlive) continue;
            Vector2 away = GroundPosition - other.GroundPosition;
            float distance = away.magnitude;
            push += distance < .001f ? UnityEngine.Random.insideUnitCircle.normalized * SEP_STRENGTH
                : away.normalized * SEP_STRENGTH * Mathf.Clamp01(1f - distance / radius);
        }
        if (push != Vector2.zero) MoveGround(GroundPosition + push * (dt * BattlefieldPerspective.SpeedAt(GroundPosition)));
    }

    private bool ResolveTarget(out Vector2 pos) {
        _structureTarget = null;
        bool found = ResolveDestination(out pos);
        if (!found || _terrain == null) return found;
        _structureTarget = _terrain.GetBlockingStructure(GroundPosition, pos, out Vector2 contact);
        if (_structureTarget.HasValue) pos = contact;
        return true;
    }

    private bool ResolveDestination(out Vector2 pos) {
        if (config.type == MinionType.Spitter) {
            float nearest = float.MaxValue;
            _spitterTarget = null;
            foreach (var m in _squad) {
                if (m == null || !m.IsAlive) continue;
                float d = Vector2.Distance(transform.position, m.transform.position);
                if (d < nearest) { nearest = d; _spitterTarget = m; }
            }
            if (_spitterTarget != null) { pos = _spitterTarget.transform.position; return true; }
        }
        var barricade = _terrain?.GetAliveBarricadeByIndex(_preferredBarricadeIndex, transform.position);
        if (barricade.HasValue) { pos = barricade.Value; return true; }
        var wall = _terrain?.GetWallTarget();
        if (wall.HasValue) { pos = wall.Value; return true; }
        // All terrain destroyed — head directly for any alive squad member
        foreach (var m in _squad) {
            if (m != null && m.IsAlive) { pos = m.transform.position; return true; }
        }
        pos = default;
        return false;
    }

    private void AttackResolved() {
        if (_structureTarget.HasValue) {
            _terrain?.MinionDamage(_structureTarget.Value.position, config.terrainDamage);
        } else if (config.type == MinionType.Spitter) {
            if (_spitterTarget != null && _spitterTarget.IsAlive)
                _spitterTarget.TakeDamage(config.damage);
        } else {
            if (ResolveDestination(out Vector2 targetPos)) {
                var wall = _terrain?.GetWallTarget();
                if (wall.HasValue && Vector2.Distance(targetPos, wall.Value) < .01f)
                    _terrain.BossDamageWall(config.terrainDamage);
                else {
                    foreach (var member in _squad)
                        if (member != null && member.IsAlive && Vector2.Distance(targetPos, member.transform.position) < .01f) {
                            member.TakeDamage(config.damage);
                            break;
                        }
                }
            }
        }
    }

    public void TakeDamage(float amount) {
        if (!IsAlive) return;
        DamageNumberSystem.Instance?.Show(amount, false,
            transform.position + Vector3.up * 0.5f);
        _hitFlash?.Flash();
        _hp -= amount;
        if (_hp <= 0f) Die();
    }

    public void SetPreferredBarricadeIndex(int index) {
        _preferredBarricadeIndex = Mathf.Clamp(index, 0, 2);
    }

    private void Die() {
        IsAlive = false;
        VFXSystem.Instance?.ShowMinionDeath(transform.position, _bodyColor);
        Destroy(gameObject);
    }
}
