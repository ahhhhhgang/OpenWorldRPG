using UnityEditor;
using UnityEngine;

public static class WorldVisualSetup
{
    public static void Prepare()
    {
        const string fontPath = "Assets/Resources/NotoSansSC.ttf";
        var fontImporter=AssetImporter.GetAtPath(fontPath) as TrueTypeFontImporter;
        if(fontImporter==null) throw new System.Exception("Chinese font asset missing.");
        if(!fontImporter.includeFontData || fontImporter.fontTextureCase!=FontTextureCase.Dynamic)
        {
            fontImporter.includeFontData=true;
            fontImporter.fontTextureCase=FontTextureCase.Dynamic;
            fontImporter.SaveAndReimport();
        }
        const string assetPath = "Assets/Resources/WorldVisualAssets.asset";
        const string materialPath = "Assets/Resources/WorldColor.mat";
        var shader = Shader.Find("OpenWorld/WorldColor");
        if(shader == null) throw new System.Exception("World color shader was not imported.");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat,materialPath);
        }
        else mat.shader=shader;
        var assets=AssetDatabase.LoadAssetAtPath<WorldVisualAssets>(assetPath);
        if(assets==null)
        {
            assets=ScriptableObject.CreateInstance<WorldVisualAssets>();
            AssetDatabase.CreateAsset(assets,assetPath);
        }
        assets.cube=GetPrimitiveMesh(PrimitiveType.Cube);
        assets.sphere=GetPrimitiveMesh(PrimitiveType.Sphere);
        assets.cylinder=GetPrimitiveMesh(PrimitiveType.Cylinder);
        assets.capsule=GetPrimitiveMesh(PrimitiveType.Capsule);
        assets.material=mat;
        EditorUtility.SetDirty(assets);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
    }

    static Mesh GetPrimitiveMesh(PrimitiveType type)
    {
        var obj=GameObject.CreatePrimitive(type);
        var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(obj);
        if(mesh == null) throw new System.Exception("Missing primitive mesh: "+type);
        return mesh;
    }
}

