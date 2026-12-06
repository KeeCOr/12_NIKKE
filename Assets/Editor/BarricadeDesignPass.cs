using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Native sprite-sheet import: analyze alpha only, keep the original generated raster intact.
public static class BarricadeDesignPass {
    const string Sheet="Assets/Sprites/Object/Generated/industrial_barricades.png";
    public static void Apply() {
        AssetDatabase.ImportAsset(Sheet,ImportAssetOptions.ForceUpdate);
        var importer=AssetImporter.GetAtPath(Sheet) as TextureImporter;
        if(importer==null) throw new System.IO.FileNotFoundException(Sheet);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.isReadable=true; importer.maxTextureSize=4096; importer.spritePixelsPerUnit=100;
        importer.textureCompression=TextureImporterCompression.Uncompressed; importer.alphaIsTransparency=true;
        importer.mipmapEnabled=true; importer.wrapMode=TextureWrapMode.Clamp; importer.SaveAndReimport();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet); var pixels=texture.GetPixels32();
        int cell=texture.width/3; var minY=new int[3]; var maxY=new int[3];
        int commonLeft=cell,commonRight=0;
        for(int state=0;state<3;state++) {
            int left=cell,right=0; minY[state]=texture.height; maxY[state]=0;
            for(int y=0;y<texture.height;y++) for(int x=0;x<cell;x++) {
                if(pixels[y*texture.width+state*cell+x].a<48) continue;
                left=Mathf.Min(left,x); right=Mathf.Max(right,x); minY[state]=Mathf.Min(minY[state],y); maxY[state]=Mathf.Max(maxY[state],y);
            }
            if(left>=right || minY[state]>=maxY[state]) throw new System.InvalidOperationException("Empty barricade cell "+state);
            commonLeft=Mathf.Min(commonLeft,left); commonRight=Mathf.Max(commonRight,right);
        }
        commonLeft=Mathf.Max(0,commonLeft-2); commonRight=Mathf.Min(cell-1,commonRight+2);
        string[] names={"industrial_intact","industrial_damaged","industrial_critical"};
        var frames=new SpriteMetaData[3];
        for(int i=0;i<3;i++) {
            int bottom=Mathf.Max(0,minY[i]-2),top=Mathf.Min(texture.height-1,maxY[i]+2);
            frames[i]=new SpriteMetaData {name=names[i],rect=new Rect(i*cell+commonLeft,bottom,commonRight-commonLeft+1,top-bottom+1),alignment=(int)SpriteAlignment.Custom,pivot=new Vector2(.5f,0)};
        }
#pragma warning disable 0618 // Unity2022.3 native SpriteMetaData importer, no added package.
        importer.spritesheet=frames;
#pragma warning restore 0618
        importer.isReadable=false; importer.SaveAndReimport();
        var assets=AssetDatabase.LoadAllAssetsAtPath(Sheet); var states=new Sprite[3];
        for(int i=0;i<3;i++) {
            states[i]=System.Array.Find(assets,o=>o is Sprite && o.name==names[i]) as Sprite;
            if(states[i]==null) throw new System.InvalidOperationException("Missing imported state "+names[i]);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        for(int i=0;i<3;i++) foreach(string prefix in new[]{"Barricade","RoadBlock"}) {
            var sr=GameObject.Find(prefix+i).GetComponent<SpriteRenderer>();
            float width=sr.sprite.bounds.size.x*sr.transform.localScale.x;
            sr.sprite=states[0]; sr.color=Color.white;
            float scale=width/sr.sprite.bounds.size.x; sr.transform.localScale=new Vector3(scale,scale,1);
        }
        var so=new SerializedObject(Object.FindObjectOfType<TerrainManager>());
        foreach(string field in new[]{"barricadeSprites","roadBlockSprites"}) {
            var array=so.FindProperty(field); array.arraySize=3;
            for(int i=0;i<3;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=states[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
        Debug.Log("[BarricadeDesignPass] Six barricades use coherent industrial damage family; roots/health unchanged.");
    }
}
