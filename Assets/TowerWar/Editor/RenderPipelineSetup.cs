using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_2022_3
using UnityEngine.Rendering.Universal;
#endif

namespace TowerWar.EditorTools
{
    /// <summary>URP sablonuyla acilmamis (bos) projede URP 2D Renderer'i olusturup etkinlestirir.</summary>
    internal static class RenderPipelineSetup
    {
        private const string Folder = "Assets/TowerWar/Settings";

        internal static void Ensure()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
#if UNITY_2022_3
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/TowerWar", "Settings");

            Renderer2DData renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(renderer, Folder + "/Renderer2D.asset");
            ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
            EditorUtility.SetDirty(renderer);

            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, Folder + "/UniversalRP.asset");
            AssetDatabase.SaveAssets();
            GraphicsSettings.defaultRenderPipeline = pipeline;
#else
            Debug.LogWarning("Tower War: projede URP etkin degil. 'Universal 2D' sablonuyla acilmis bir proje onerilir.");
#endif
        }
    }
}
