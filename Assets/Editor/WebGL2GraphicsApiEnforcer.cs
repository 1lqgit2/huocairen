#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 强制 WebGL / 抖音小游戏使用 WebGL2 (OpenGLES3)：
/// 1) PlayerSettings 的 WebGL 图形 API 只保留 OpenGLES3（去掉会触发 HLSLcc GLES2 报错的 OpenGLES2）；
/// 2) StarkBuilderSetting.isWebGL2 = true（同时改磁盘资源与内存实例，避免面板未保存时被打回 0）。
/// </summary>
[InitializeOnLoad]
public static class WebGL2GraphicsApiEnforcer
{
    private const string LogTag = "[WebGL2]";

    static WebGL2GraphicsApiEnforcer()
    {
        EditorApplication.delayCall += () => ForceWebGL2("InitializeOnLoad");
    }

    [MenuItem("Tools/强制 WebGL2 (OpenGLES3)")]
    public static void ForceWebGL2Menu()
    {
        ForceWebGL2("Menu");
    }

    public static void ForceWebGL2(string reason)
    {
        ForceGraphicsApis(reason);
        ForceStarkBuilderSetting(reason);
        ForceMSAAOff(reason);
    }

    private static void ForceGraphicsApis(string reason)
    {
        try
        {
            bool useDefault = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.WebGL);
            GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL);
            bool ok = !useDefault
                      && apis != null
                      && apis.Length == 1
                      && apis[0] == GraphicsDeviceType.OpenGLES3;
            if (ok) return;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

            GraphicsDeviceType[] now = PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL);
            Debug.Log(string.Format("{0} ({1}) WebGL GraphicsAPIs: default={2} [{3}] -> [{4}]",
                LogTag, reason, useDefault,
                apis == null ? "null" : string.Join(",", apis.Select(a => a.ToString()).ToArray()),
                now == null ? "null" : string.Join(",", now.Select(a => a.ToString()).ToArray())));
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogWarning(string.Format("{0} ({1}) ForceGraphicsApis failed: {2}", LogTag, reason, e));
        }
    }

    private static bool IsStarkBuilderSetting(UnityEngine.Object obj)
    {
        if (obj == null) return false;
        Type t = obj.GetType();
        if (t.Name == "StarkBuilderSetting") return true;
        // 兼容改名/命名空间包裹的情况
        return t.FullName != null && t.FullName.EndsWith("StarkBuilderSetting", StringComparison.Ordinal);
    }

    private static bool SetIsWebGL2(UnityEngine.Object obj, string reason, string source)
    {
        if (obj == null) return false;
        try
        {
            SerializedObject so = new SerializedObject(obj);
            SerializedProperty prop = so.FindProperty("isWebGL2");
            if (prop == null || prop.propertyType != SerializedPropertyType.Boolean) return false;
            if (prop.boolValue) return false;

            prop.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(obj);
            Debug.Log(string.Format("{0} ({1}) {2}.isWebGL2 = true ({3})", LogTag, reason, obj.name, source));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning(string.Format("{0} ({1}) SetIsWebGL2 failed on {2} ({3}): {4}", LogTag, reason, obj != null ? obj.name : "null", source, e.Message));
            return false;
        }
    }

    private static void ForceStarkBuilderSetting(string reason)
    {
        try
        {
            bool changed = false;

            // 1) 场景/资源中已加载的内存实例（TTSDK 面板可能持有旧值）
            UnityEngine.Object[] loaded = Resources.FindObjectsOfTypeAll<ScriptableObject>();
            foreach (UnityEngine.Object obj in loaded)
            {
                if (IsStarkBuilderSetting(obj))
                {
                    changed |= SetIsWebGL2(obj, reason, "memory");
                }
            }

            // 2) 磁盘上的资源（重新打开面板/重启编辑器时生效）
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject StarkBuilderSetting");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                foreach (UnityEngine.Object obj in assets)
                {
                    if (IsStarkBuilderSetting(obj))
                    {
                        changed |= SetIsWebGL2(obj, reason, path);
                    }
                }
            }

            // 3) 兜底：遍历工程中所有 ScriptableObject 资源名含 StarkBuilderSetting 的资产
            string[] allGuids = AssetDatabase.FindAssets("StarkBuilderSetting");
            foreach (string guid in allGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) continue;
                UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (IsStarkBuilderSetting(obj))
                {
                    changed |= SetIsWebGL2(obj, reason, path);
                }
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning(string.Format("{0} ({1}) ForceStarkBuilderSetting failed: {2}", LogTag, reason, e));
        }
    }

    /// <summary>
    /// WebGL2 不支持在 URP RenderTexture 上使用 MSAA（会报 "MSAA requires support for multisampled textures"），
    /// 将运行中的 URP 管线资产的 MSAA 关闭（设为 1 = Disabled）。
    /// </summary>
    private static void ForceMSAAOff(string reason)
    {
        try
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) continue;
                if (asset.msaaSampleCount == 1) continue;
                asset.msaaSampleCount = 1;
                EditorUtility.SetDirty(asset);
                Debug.Log(string.Format("{0} ({1}) {2}.msaaSampleCount -> 1", LogTag, reason, path));
            }
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogWarning(string.Format("{0} ({1}) ForceMSAAOff failed: {2}", LogTag, reason, e));
        }
    }
}

public class WebGL2BuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder
    {
        get { return int.MinValue; }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report != null && report.summary.platform == BuildTarget.WebGL)
        {
            WebGL2GraphicsApiEnforcer.ForceWebGL2("PreprocessBuild");
        }
    }
}
#endif
