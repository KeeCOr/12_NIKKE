using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scene art pass only; preserves live terrain/spawn positions and existing combat bindings.
public static class MapViewPass {
    const string Props="Assets/Sprites/Object/Generated/Slices/";
    public static void Apply() {
        Configure("Assets/Resources/UI/Campaign/bg_command.png",new Vector2(.5f,.5f),4096);
        foreach(string file in new[]{"barricade_tech_01.png","barricade_concrete_01.png","barricade_broken_01.png","tech_pylon_blue.png"}) Configure(Props+file,new Vector2(.5f,0),512);
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var background=GameObject.Find("Background").GetComponent<SpriteRenderer>();
        background.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Campaign/bg_command.png");
        background.color=Color.white;
        var size=background.sprite.bounds.size;
        float scale=Mathf.Max(24.5f/size.x,13.7f/size.y);
        background.transform.localScale=new Vector3(scale,scale,1);
        var terrain=GameObject.Find("Terrain");
        Sprite tech=Art("barricade_tech_01.png"), concrete=Art("barricade_concrete_01.png"), broken=Art("barricade_broken_01.png"), pylon=Art("tech_pylon_blue.png");
        for(int i=0;i<3;i++) {
            var barrier=GameObject.Find("Barricade"+i).GetComponent<SpriteRenderer>();
            barrier.sprite=tech; barrier.color=Color.white; FitWidth(barrier,2.05f-i*.23f);
            var block=GameObject.Find("RoadBlock"+i).GetComponent<SpriteRenderer>();
            block.sprite=concrete; block.color=Color.white; FitWidth(block,1.60f-i*.25f);
        }
        var wall=GameObject.Find("Wall").GetComponent<SpriteRenderer>(); wall.sprite=pylon; wall.color=Color.white; FitWidth(wall,.45f);
        var so=new SerializedObject(Object.FindObjectOfType<TerrainManager>());
        Set(so,"barricadeSprites",tech,tech,broken); Set(so,"roadBlockSprites",concrete,concrete,broken); Set(so,"wallSprites",pylon,pylon,pylon);
        so.ApplyModifiedPropertiesWithoutUndo();
        if(terrain.GetComponent<TerrainContactShadows>()==null) terrain.AddComponent<TerrainContactShadows>();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
        Debug.Log("[MapViewPass] Diagonal map art and grounded terrain applied; logical positions preserved.");
    }
    static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Props+name);
    static void Configure(string path,Vector2 pivot,int maxSize) {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null) throw new System.IO.FileNotFoundException(path);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=100; importer.maxTextureSize=maxSize;
        importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=true;
        importer.alphaIsTransparency=true; importer.wrapMode=TextureWrapMode.Clamp;
        var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteAlignment=(int)SpriteAlignment.Custom; settings.spritePivot=pivot; settings.spriteMeshType=SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
    }
    static void FitWidth(SpriteRenderer sr,float width) { float scale=width/sr.sprite.bounds.size.x; sr.transform.localScale=new Vector3(scale,scale,1); }
    static void Set(SerializedObject so,string name,params Sprite[] sprites) {
        var field=so.FindProperty(name); field.arraySize=sprites.Length;
        for(int i=0;i<sprites.Length;i++) field.GetArrayElementAtIndex(i).objectReferenceValue=sprites[i];
    }
}
