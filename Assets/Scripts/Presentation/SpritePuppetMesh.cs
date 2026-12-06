using UnityEngine;

// Fixed texture UVs, soft regional skinning. Owns only the visible mesh, never gameplay geometry.
public sealed class SpritePuppetMesh : System.IDisposable {
    const int Columns=20, Rows=28, Bones=6;
    readonly GameObject root;
    readonly MeshRenderer renderer;
    readonly MeshFilter filter;
    readonly Mesh mesh;
    readonly bool boss, authoredLeft;
    readonly Vector2[] pivots=new Vector2[Bones];
    readonly float[] angles=new float[Bones], sine=new float[Bones], cosine=new float[Bones];
    Vector3[] rest, vertices;
    float[,] weights;
    Sprite sprite;
    Vector2 size;

    public SpritePuppetMesh(Transform parent,bool isBoss,bool leftFacing) {
        boss=isBoss; authoredLeft=leftFacing;
        root=new GameObject("ArticulatedMesh"); root.transform.SetParent(parent,false);
        filter=root.AddComponent<MeshFilter>(); renderer=root.AddComponent<MeshRenderer>();
        mesh=new Mesh {name="Runtime articulated sprite"}; mesh.MarkDynamic(); filter.sharedMesh=mesh;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows=false;
    }
    static float Region(Vector2 p,float x,float y,float rx,float ry) {
        float dx=(p.x-x)/rx, dy=(p.y-y)/ry;
        return Mathf.Exp(-(dx*dx+dy*dy)*2f);
    }
    void Rebuild(Sprite art) {
        sprite=art; mesh.Clear();
        if (sprite==null) { renderer.enabled=false; return; }
        var bounds=sprite.bounds; size=bounds.size;
        int count=(Columns+1)*(Rows+1);
        rest=new Vector3[count]; vertices=new Vector3[count]; weights=new float[count,Bones];
        var uv=new Vector2[count]; var colors=new Color32[count]; var triangles=new int[Columns*Rows*6];
        Rect rect=sprite.textureRect; Vector2 textureSize=new Vector2(sprite.texture.width,sprite.texture.height);
        Vector2[] joints=boss
            ? new[]{new Vector2(.47f,.46f),new Vector2(.42f,.72f),new Vector2(.38f,.56f),new Vector2(.59f,.55f),new Vector2(.43f,.34f),new Vector2(.60f,.30f)}
            : new[]{new Vector2(.46f,.38f),new Vector2(.45f,.72f),new Vector2(.44f,.57f),new Vector2(.43f,.55f),new Vector2(.39f,.34f),new Vector2(.55f,.34f)};
        for(int b=0;b<Bones;b++) {
            var joint=joints[b]; if (!boss && authoredLeft) joint.x=1-joint.x;
            pivots[b]=new Vector2(bounds.min.x+joint.x*size.x,bounds.min.y+joint.y*size.y);
        }
        for(int y=0;y<=Rows;y++) for(int x=0;x<=Columns;x++) {
            int i=y*(Columns+1)+x; Vector2 p=new Vector2(x/(float)Columns,y/(float)Rows);
            rest[i]=new Vector3(bounds.min.x+p.x*size.x,bounds.min.y+p.y*size.y,0);
            uv[i]=new Vector2((rect.x+p.x*rect.width)/textureSize.x,(rect.y+p.y*rect.height)/textureSize.y);
            colors[i]=new Color32(255,255,255,255);
            var q=p; if (!boss && authoredLeft) q.x=1-q.x;
            if (boss) {
                weights[i,0]=Region(q,.46f,.56f,.25f,.34f)*.75f;
                weights[i,1]=Region(q,.40f,.81f,.13f,.17f);
                weights[i,2]=Region(q,.24f,.54f,.22f,.25f);
                weights[i,3]=Region(q,.71f,.58f,.21f,.26f);
                weights[i,4]=Region(q,.33f,.22f,.22f,.28f)*Mathf.Clamp01((.52f-q.y)*5);
                weights[i,5]=Region(q,.65f,.19f,.22f,.28f)*Mathf.Clamp01((.49f-q.y)*5);
            } else {
                weights[i,0]=Region(q,.46f,.55f,.25f,.28f)*Mathf.Clamp01((q.y-.3f)*5);
                weights[i,1]=Region(q,.44f,.83f,.16f,.18f);
                weights[i,2]=Region(q,.71f,.49f,.36f,.23f)*Mathf.Clamp01((q.x-.35f)*4);
                weights[i,3]=Region(q,.48f,.54f,.24f,.17f);
                weights[i,4]=Region(q,.37f,.20f,.15f,.24f)*Mathf.Clamp01((.4f-q.y)*6);
                weights[i,5]=Region(q,.55f,.20f,.15f,.24f)*Mathf.Clamp01((.4f-q.y)*6);
            }
            float total=0; for(int b=0;b<Bones;b++) total+=weights[i,b];
            if(total>1) for(int b=0;b<Bones;b++) weights[i,b]/=total;
        }
        int index=0;
        for(int y=0;y<Rows;y++) for(int x=0;x<Columns;x++) {
            int i=y*(Columns+1)+x;
            triangles[index++]=i; triangles[index++]=i+Columns+1; triangles[index++]=i+1;
            triangles[index++]=i+1; triangles[index++]=i+Columns+1; triangles[index++]=i+Columns+2;
        }
        mesh.vertices=rest; mesh.uv=uv; mesh.colors32=colors; mesh.triangles=triangles; mesh.RecalculateBounds();
    }
    public void CopyAppearance(SpriteRenderer visual,MaterialPropertyBlock properties) {
        if(sprite!=visual.sprite) Rebuild(visual.sprite);
        if(sprite==null) { renderer.enabled=false; return; }
        renderer.sharedMaterials=visual.sharedMaterials;
        renderer.sortingLayerID=visual.sortingLayerID; renderer.sortingOrder=visual.sortingOrder;
        properties.SetTexture("_MainTex",sprite.texture);
        properties.SetColor("_RendererColor",visual.color);
        properties.SetVector("_Flip",new Vector4(visual.flipX?-1:1,visual.flipY?-1:1,1,1));
        renderer.SetPropertyBlock(properties); renderer.enabled=visual.enabled;
    }
    public void Pose(float phase,float gait,bool moving,float recoil,float reload,float hurt,float attack,float windup,float death,float kick) {
        if(sprite==null || rest==null) return;
        float breath=Mathf.Sin(phase*2.7f), stride=moving?Mathf.Sin(gait):0;
        if(boss) {
            angles[0]=breath*.35f-windup*3+attack*4-hurt*2-death*4;
            angles[1]=breath*.5f+windup*2-attack*3+death*8;
            angles[2]=-windup*15+attack*23+stride*2+death*12;
            angles[3]=windup*15-attack*23-stride*2-death*12;
            angles[4]=stride*7; angles[5]=-stride*7;
        } else {
            angles[0]=breath*.35f-recoil*1.5f-hurt*4-death*6;
            angles[1]=breath*.5f+recoil*.8f-hurt*2-death*8;
            angles[2]=recoil*kick-reload*22-death*24;
            angles[3]=recoil*kick*.55f-reload*12-death*15;
            angles[4]=-recoil*.7f; angles[5]=recoil*.7f;
        }
        for(int b=0;b<Bones;b++) {
            float angle=angles[b]*Mathf.Deg2Rad*(authoredLeft && !boss?-1:1);
            sine[b]=Mathf.Sin(angle); cosine[b]=Mathf.Cos(angle);
        }
        for(int i=0;i<rest.Length;i++) {
            Vector2 p=rest[i], delta=Vector2.zero;
            for(int b=0;b<Bones;b++) {
                float weight=weights[i,b]; if(weight<.0001f) continue;
                Vector2 d=p-pivots[b];
                delta+=new Vector2(d.x*cosine[b]-d.y*sine[b]-d.x,d.x*sine[b]+d.y*cosine[b]-d.y)*weight;
            }
            if(boss && moving) delta.y+=size.y*.015f*(weights[i,4]*Mathf.Max(0,stride)+weights[i,5]*Mathf.Max(0,-stride));
            if(!boss) delta.x-=size.x*.012f*recoil*(weights[i,2]+weights[i,3])*(authoredLeft?-1:1);
            vertices[i]=new Vector3(p.x+delta.x,p.y+delta.y,0);
        }
        mesh.vertices=vertices; mesh.RecalculateBounds();
    }
    public void Dispose() {
        filter.sharedMesh=null; renderer.enabled=false;
        if(Application.isPlaying) { Object.Destroy(mesh); Object.Destroy(root); }
        else { Object.DestroyImmediate(mesh); Object.DestroyImmediate(root); }
    }
}
