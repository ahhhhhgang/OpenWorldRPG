using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;
using WeChatWASM;

public static class WeChatBuild
{
    public static void Export()
    {
        WorldVisualSetup.Prepare();
        var target = (BuildTarget)Enum.Parse(typeof(BuildTarget), "WeixinMiniGame");
        var subtargetType = typeof(MiniGameBuildSubtarget);
        Debug.Log("MINIGAME SUBTARGETS: " + string.Join(", ", Enum.GetNames(subtargetType)));
        var name = Enum.GetNames(subtargetType).First(n => n.IndexOf("weixin",StringComparison.OrdinalIgnoreCase)>=0 || n.IndexOf("wechat",StringComparison.OrdinalIgnoreCase)>=0);
        var subtarget = Enum.Parse(subtargetType, name);
        var create = typeof(BuildProfile).GetMethod("CreateInstance",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(BuildTarget),subtargetType},null);
        const string path = "Assets/Settings/WeChatPreview.asset";
        var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
        if(profile == null) profile = (BuildProfile)create.Invoke(null,new[]{(object)target,subtarget});
        var settings = profile.miniGameSettings as WeixinMiniGameSettings;
        if(settings == null) throw new Exception("WeChat SDK settings unavailable: "+profile.miniGameSettings?.GetType());
        settings.ProjectConf = settings.ProjectConf ?? new WXProjectConf();
        settings.SDKOptions = settings.SDKOptions ?? new SDKOptions();
        settings.CompileOptions = settings.CompileOptions ?? new CompileOptions();
        settings.CompressTexture = settings.CompressTexture ?? new CompressTexture();
        settings.FontOptions = settings.FontOptions ?? new FontOptions();
        settings.ProjectConf.projectName = "OpenWorldRPG";
        if(string.IsNullOrEmpty(settings.ProjectConf.Appid)) settings.ProjectConf.Appid = "touristappid";
        settings.ProjectConf.assetLoadType = 1;
        settings.ProjectConf.compressDataPackage = true;
        settings.ProjectConf.Orientation = (WXScreenOritation)0;
        settings.ProjectConf.CDN = "";
        if(!settings.PlayerPrefsKeys.Contains("world-save-v1")) settings.PlayerPrefsKeys.Add("world-save-v1");
        profile.buildPath = "Builds/WeChat";
        profile.platformSettings.development = false;
        Directory.CreateDirectory("Assets/Settings");
        AssetDatabase.Refresh();
        
        if(!AssetDatabase.Contains(profile)) AssetDatabase.CreateAsset(profile,path);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        var result = BuildPipeline.BuildMiniGame(profile);
        Debug.Log("WECHAT BUILD RESULT: "+result);
        if(result != BuildMiniGameError.Succeeded) throw new Exception("WeChat build failed: "+result);
    }
}




