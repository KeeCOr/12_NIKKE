using System;

public enum AttackMode { Ranged = 0, Blade = 1, Hammer = 2, Spear = 3 }

[Serializable]
public class WeaponConfig {
    public AttackMode attackMode;
    public float meleeReach, meleeWidth = .6f, meleeRadius, meleeWindup, meleeActive, meleeRecovery;
    public string name;
    public int    magazineSize;
    public float  damage;
    public float  fireRate;
    public float  reloadTime;
    public float  bulletSpeed;
    public BulletType bulletType;
    public int    pellets    = 1;
    public float  spread       = 0f;
    public float  splashRadius = 0f;
    public float  maxRange     = 0f;  // world units; 0 = unlimited
}
