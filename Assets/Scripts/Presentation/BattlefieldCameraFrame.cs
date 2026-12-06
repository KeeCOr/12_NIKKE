using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class BattlefieldCameraFrame : MonoBehaviour {
    Camera view;
    SpriteRenderer background;
    void Awake() { view = GetComponent<Camera>(); background = GameObject.Find("Background")?.GetComponent<SpriteRenderer>(); Fit(); }
    void LateUpdate() => Fit();
    public void Fit() {
        if (view == null) view = GetComponent<Camera>();
        view.orthographicSize = Mathf.Max(6.1f, 6.1f * (16f / 9f) / Mathf.Max(.1f,view.aspect));
        if (background == null || background.sprite == null) return;
        var size = background.sprite.bounds.size;
        float scale = Mathf.Max(view.orthographicSize*2f*view.aspect/size.x,view.orthographicSize*2f/size.y)*1.03f;
        background.transform.localScale = new Vector3(scale,scale,1);
    }
}
