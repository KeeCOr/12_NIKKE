using System.Collections.Generic;
using UnityEngine;

// Visual-only ground contact. Tracks the real renderer's health/visibility and bottom pivot.
public sealed class TerrainContactShadows : MonoBehaviour {
    sealed class Entry { public SpriteRenderer source, shadow; }
    readonly List<Entry> entries=new List<Entry>();
    Texture2D texture;
    Sprite sprite;
    void Start() {
        var sources=GetComponentsInChildren<SpriteRenderer>();
        texture=new Texture2D(64,32,TextureFormat.RGBA32,false);
        for(int y=0;y<32;y++) for(int x=0;x<64;x++) {
            float d=new Vector2((x-31.5f)/31.5f,(y-15.5f)/15.5f).magnitude;
            texture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),1.2f)));
        }
        texture.Apply(); sprite=Sprite.Create(texture,new Rect(0,0,64,32),Vector2.one*.5f,64);
        foreach(var source in sources) {
            var go=new GameObject("ContactShadow_"+source.name); go.transform.SetParent(transform,false);
            var shadow=go.AddComponent<SpriteRenderer>(); shadow.sprite=sprite;
            entries.Add(new Entry {source=source,shadow=shadow});
        }
        LateUpdate();
    }
    void LateUpdate() {
        foreach(var e in entries) {
            if(e.source!=null)e.source.sortingOrder=BattlefieldPerspective.OrderAt(e.source.transform.position);
            e.shadow.enabled=e.source!=null && e.source.enabled && e.source.gameObject.activeInHierarchy && !e.source.forceRenderingOff;
            if(!e.shadow.enabled) continue;
            var bounds=e.source.bounds;
            e.shadow.transform.position=new Vector3(bounds.center.x,bounds.min.y+.025f,e.source.transform.position.z+.03f);
            var scale=transform.lossyScale;
            float width=bounds.size.x*.95f, height=Mathf.Max(.06f,width*.12f);
            e.shadow.transform.localScale=new Vector3(width/Mathf.Max(.001f,Mathf.Abs(scale.x)),height*2/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
            e.shadow.sortingLayerID=e.source.sortingLayerID; e.shadow.sortingOrder=e.source.sortingOrder-1;
            e.shadow.color=new Color(.015f,.025f,.035f,.50f*e.source.color.a);
        }
    }
    void OnDisable() { foreach(var e in entries) if(e.shadow!=null) e.shadow.enabled=false; }
    void OnDestroy() {
        foreach(var e in entries) if(e.shadow!=null) DestroyOwned(e.shadow.gameObject);
        if(sprite!=null) DestroyOwned(sprite); if(texture!=null) DestroyOwned(texture);
    }
    static void DestroyOwned(Object obj) { if(Application.isPlaying) Destroy(obj); else DestroyImmediate(obj); }
}
