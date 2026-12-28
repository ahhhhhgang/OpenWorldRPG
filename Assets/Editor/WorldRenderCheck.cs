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
        RenderTexture.active=null;
        cam.targetTexture=null;
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(image);
        Debug.Log("WORLD RENDER CHECK: "+Object.FindObjectsOfType<MeshRenderer>().Length+" rendered objects");
    }
}
