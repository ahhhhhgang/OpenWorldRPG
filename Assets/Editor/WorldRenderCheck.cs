using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldRenderCheck
{
    public static void Capture()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var game=new GameObject("Render check").AddComponent<WorldGame>();
        typeof(WorldGame).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,null);
        var props=Object.FindObjectsOfType<MeshFilter>();
        foreach(var name in new[]{"木材","矿石","Crafting workbench","Ranger tent","Cascade","Lake fringe"}){
            bool volumetric=System.Array.Exists(props,f=>f.name==name && f.sharedMesh!=null &&
                f.sharedMesh.vertexCount>48 && f.sharedMesh.bounds.size.y>.5f && f.sharedMesh.bounds.size.z>.45f);
            if(!volumetric)throw new System.Exception("Missing 3D scenery: "+name);
        }
        Debug.Log("SCENERY DEPTH CHECK PASSED");
        var cam=Camera.main;
        cam.aspect=720f/1280f;
        var target=new RenderTexture(720,1280,24);
        cam.targetTexture=target;
        cam.Render();
        RenderTexture.active=target;
        var image=new Texture2D(720,1280,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,720,1280),0,0);
        image.Apply();
        File.WriteAllBytes("world-render-check.png",image.EncodeToPNG());
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var player=(Transform)typeof(WorldGame).GetField("player",flags).GetValue(game);
        var anchor=cam.WorldToViewportPoint(player.position);
        Directory.CreateDirectory("Builds");
        foreach(float ratio in new[]{.1f,10f})
        {
            typeof(WorldGame).GetMethod("ZoomBy",flags).Invoke(game,new object[]{ratio});
            typeof(WorldGame).GetMethod("UpdateCamera",flags).Invoke(game,null);
            float size=ratio<1?21f:5.25f;
            if(!Mathf.Approximately(cam.orthographicSize,size) ||
               Vector3.Distance(anchor,cam.WorldToViewportPoint(player.position))>.001f)
                throw new System.Exception("Zoom limit or player anchor changed.");
            cam.Render();
            RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,720,1280),0,0);
            image.Apply();
            File.WriteAllBytes(ratio<1?"Builds/zoom-out.png":"Builds/zoom-in.png",image.EncodeToPNG());
        }
        // Compare the live meshes and materials in a fixed grid, away from the map.
        var kind=typeof(WorldGame).GetNestedType("EnemyKind",BindingFlags.NonPublic);
        var build=typeof(WorldGame).GetMethod("BuildMonster",flags);
        var gallery=new GameObject("Monster render check");
        var origin=new Vector3(700,0,700);
        cam.transform.position=origin-cam.transform.forward*40;
        cam.aspect=1.5f;
        cam.orthographicSize=6.2f;
        cam.backgroundColor=new Color(.86f,.92f,.73f);
        var board=new RenderTexture(1350,900,24);
        var creatures=new Texture2D(1350,900,TextureFormat.RGB24,false);
        cam.targetTexture=board;
        int slot=0;
        foreach(var species in System.Enum.GetValues(kind))
        {
            var actor=(GameObject)build.Invoke(game,new[]{species});
            actor.transform.SetParent(gallery.transform);
            if(slot>=12 && slot<=14) actor.transform.localScale*=.74f;
            actor.transform.rotation=Quaternion.Euler(0,16,0);
            var bounds=actor.GetComponent<MeshFilter>().sharedMesh.bounds;
            actor.transform.position=origin+cam.transform.right*((slot%6-2.5f)*3.05f)+
                cam.transform.up*(3.99f-slot/6*4f)-actor.transform.TransformVector(bounds.center);
            slot++;
        }
        cam.Render();
        RenderTexture.active=board;
        creatures.ReadPixels(new Rect(0,0,1350,900),0,0);
        creatures.Apply();
        File.WriteAllBytes("Builds/creatures.png",creatures.EncodeToPNG());
        RenderTexture.active=null;
        cam.targetTexture=null;
        Object.DestroyImmediate(board);
        Object.DestroyImmediate(creatures);
        Object.DestroyImmediate(gallery);
        cam.transform.rotation=Quaternion.Euler(90,0,0);
        cam.transform.position=new Vector3(0,300,0);
        cam.farClipPlane=500;
        cam.aspect=1;
        int nearby=Object.FindObjectsOfType<MeshRenderer>().Length;
        typeof(WorldGame).GetMethod("ShowNearbyScenery",flags).Invoke(game,new object[]{Vector3.zero,20});
        int total=Object.FindObjectsOfType<MeshRenderer>().Length;
        Debug.Log("SCENERY CHECK: "+nearby+" active at camp / "+total+" overall");
        if(nearby>=total/2)throw new System.Exception("Remote scenery still active");
        cam.orthographicSize=281;
        var overview=new RenderTexture(1200,1200,24);
        var atlas=new Texture2D(1200,1200,TextureFormat.RGB24,false);
        cam.targetTexture=overview;
        cam.Render();
        RenderTexture.active=overview;
        atlas.ReadPixels(new Rect(0,0,1200,1200),0,0);
        atlas.Apply();
        File.WriteAllBytes("Builds/continent.png",atlas.EncodeToPNG());
        RenderTexture.active=null;
        cam.targetTexture=null;
        Object.DestroyImmediate(overview);
        Object.DestroyImmediate(atlas);
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(image);
        Debug.Log("WORLD RENDER CHECK: "+Object.FindObjectsOfType<MeshRenderer>().Length+" rendered objects");
    }
}
