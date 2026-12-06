using UnityEngine;

// Ground contact and bounded walking dust; never changes combat timing or physics.
public sealed class ColossalBossPresence : MonoBehaviour {
    BossController boss;
    ParticleSystem dust;
    Texture2D texture;
    Sprite shadowSprite;
    Material dustMaterial;
    SpriteRenderer shadow;
    Vector3 previous;
    float step;
    int foot;
    void Start() {
        boss = GetComponent<BossController>(); previous = transform.position;
        texture = new Texture2D(64,32,TextureFormat.RGBA32,false);
        for (int y=0;y<32;y++) for (int x=0;x<64;x++) {
            float d = new Vector2((x-31.5f)/31.5f,(y-15.5f)/15.5f).magnitude;
            texture.SetPixel(x,y,new Color(0,0,0,Mathf.Pow(Mathf.Clamp01(1-d),1.5f)*.5f));
        }
        texture.Apply();
        shadowSprite = Sprite.Create(texture,new Rect(0,0,64,32),Vector2.one*.5f,64);
        var go = new GameObject("ColossalGroundShadow"); go.transform.SetParent(transform,false);
        go.transform.localPosition = new Vector3(0,-2.05f,.1f); go.transform.localScale = new Vector3(8,1.8f,1);
        shadow = go.AddComponent<SpriteRenderer>(); shadow.sprite = shadowSprite; shadow.sortingOrder = 0;
        go = new GameObject("WalkingDust"); go.transform.SetParent(transform,false);
        dust = go.AddComponent<ParticleSystem>(); dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = dust.main; main.loop = false; main.playOnAwake = false; main.maxParticles = 48;
        main.startLifetime = .85f; main.startSize = .28f; main.startSpeed = .55f; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(.53f,.47f,.37f,.40f);
        var emission = dust.emission; emission.rateOverTime = 0;
        var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .22f;
        var color = dust.colorOverLifetime; color.enabled = true;
        var gradient = new Gradient(); gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[] {new GradientAlphaKey(.6f,0),new GradientAlphaKey(0,1)}); color.color = gradient;
        var renderer = dust.GetComponent<ParticleSystemRenderer>();
        dustMaterial = new Material(Shader.Find("Sprites/Default")); renderer.sharedMaterial = dustMaterial; renderer.sortingOrder = 4;
    }
    void LateUpdate() {
        if (boss == null) return;
        shadow.sortingOrder = Mathf.Min(8, BattlefieldPerspective.OrderAt(boss.GroundContact)) - 1;
        shadow.transform.position = boss.GroundContact + new Vector3(0,0,.1f);
        if (!boss.IsAlive) { shadow.enabled = false; return; }
        bool moving = (transform.position-previous).sqrMagnitude > .0000001f;
        previous = transform.position;
        if (!moving || boss.State == BossController.BossState.Stunned) return;
        step += Time.deltaTime;
        if (step < 1.4f) return;
        step = 0; foot = 1-foot;
        var p = new ParticleSystem.EmitParams {position = boss.GroundContact + new Vector3((foot==0?-1.5f:1.5f)*transform.localScale.x,0,0),applyShapeToPosition = true};
        dust.Emit(p,12);
        Camera.main?.GetComponent<CameraShaker>()?.Shake(.12f, Mathf.Lerp(.012f,.035f,Mathf.InverseLerp(14,5,transform.position.x)));
    }
    void OnDestroy() {
        if (shadowSprite != null) Destroy(shadowSprite);
        if (texture != null) Destroy(texture);
        if (dustMaterial != null) Destroy(dustMaterial);
    }
}
