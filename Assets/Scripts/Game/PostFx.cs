using System;
using UnityEngine;

/// <summary>
/// Bloom + vignette untuk URP, dipasang lewat reflection supaya tetap compile tanpa paket URP.
/// Jika project bukan URP / API berbeda, semuanya dilewati diam-diam (tidak ada error).
/// </summary>
public static class PostFx
{
    private static GameObject volumeGo;

    public static void Apply()
    {
        try
        {
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            var camDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (camDataType == null) return;
            var camData = cam.GetComponent(camDataType);
            if (camData == null) camData = cam.gameObject.AddComponent(camDataType);
            var rp = camDataType.GetProperty("renderPostProcessing");
            if (rp != null) rp.SetValue(camData, true);

            if (volumeGo == null) CreateVolume();
        }
        catch (Exception) { /* abaikan */ }
    }

    private static void CreateVolume()
    {
        var volType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
        var profType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
        var bloomType = Type.GetType("UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
        var vigType = Type.GetType("UnityEngine.Rendering.Universal.Vignette, Unity.RenderPipelines.Universal.Runtime");
        if (volType == null || profType == null || bloomType == null) return;

        volumeGo = new GameObject("PostFx");
        UnityEngine.Object.DontDestroyOnLoad(volumeGo);
        var vol = volumeGo.AddComponent(volType);
        volType.GetProperty("isGlobal").SetValue(vol, true);

        var profile = ScriptableObject.CreateInstance(profType);
        var add = profType.GetMethod("Add", new[] { typeof(Type), typeof(bool) });

        var bloom = add.Invoke(profile, new object[] { bloomType, true });
        SetParam(bloom, "intensity", 0.8f);
        SetParam(bloom, "threshold", 0.95f);
        SetParam(bloom, "scatter", 0.65f);

        if (vigType != null)
        {
            var vig = add.Invoke(profile, new object[] { vigType, true });
            SetParam(vig, "intensity", 0.28f);
            SetParam(vig, "smoothness", 0.45f);
        }
        volType.GetProperty("sharedProfile").SetValue(vol, profile);
    }

    private static void SetParam(object component, string field, float value)
    {
        var f = component.GetType().GetField(field);
        if (f == null) return;
        var param = f.GetValue(component);
        param.GetType().GetProperty("overrideState").SetValue(param, true);
        param.GetType().GetProperty("value").SetValue(param, value);
    }
}
