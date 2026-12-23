// 유니티 편집기 전용 (프로젝트를 열 때 한 번 저절로 실행)
// 1) 그림자 속 은은한 어둠(SSAO)을 켠다 — 레퍼런스처럼 물건 밑이 살짝 어두워져서 입체감이 산다
// 2) 빌드했을 때 눈 결(디테일 맵)과 빛나는 재질(이미션)이 빠지지 않게 재질 두 개를 만들어 둔다
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowKick.EditorTools
{
    [InitializeOnLoad]
    static class SKLookSetup
    {
        static SKLookSetup()
        {
            // 플레이 중에 스크립트가 바뀌면 게임이 깨지므로, 플레이가 끝난 뒤에 다시 컴파일하게 설정
            if (EditorPrefs.GetInt("ScriptCompilationDuringPlay", 0) == 0) EditorPrefs.SetInt("ScriptCompilationDuringPlay", 1);
            EditorApplication.delayCall += Run;
        }

        [MenuItem("SnowKick/아트 설정 다시 적용")]
        static void Run()
        {
            try { KeepMaterials(); } catch (Exception e) { Debug.LogWarning("[SnowKick] 재질 만들기 실패: " + e.Message); }
            try { EnsureSSAO(); } catch (Exception e) { Debug.LogWarning("[SnowKick] SSAO 켜기 실패 (직접 켜도 돼요): " + e.Message); }
        }

        static void KeepMaterials()
        {
            const string dir = "Assets/SnowKick/Resources/SnowKickKeep";
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) return;
            if (!AssetDatabase.IsValidFolder("Assets/SnowKick/Resources")) AssetDatabase.CreateFolder("Assets/SnowKick", "Resources");
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/SnowKick/Resources", "SnowKickKeep");
            Make(dir + "/glow.mat", sh, "_EMISSION");
            Make(dir + "/detail.mat", sh, "_DETAIL_MULX2");
            var dm = AssetDatabase.LoadAssetAtPath<Material>(dir + "/detail.mat"); if (dm != null && !dm.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A")) { dm.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); EditorUtility.SetDirty(dm); }
            Make(dir + "/grass.mat", sh, null);
        }

        static void Make(string path, Shader sh, string kw)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var m = new Material(sh); if (kw != null) m.EnableKeyword(kw); else m.enableInstancing = true;
            if (kw == "_EMISSION") { m.SetColor("_EmissionColor", Color.white); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            AssetDatabase.CreateAsset(m, path);
        }

        static void EnsureSSAO()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            var assets = new[] { urp, QualitySettings.renderPipeline as UniversalRenderPipelineAsset }.Where(a => a != null).Distinct();
            var ssaoType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion")).FirstOrDefault(t => t != null);
            if (ssaoType == null) return;
            foreach (var a in assets)
            {
                var so = new SerializedObject(a);
                var list = so.FindProperty("m_RendererDataList");
                if (list == null) continue;
                if (a.name.StartsWith("Mobile")) continue; // 휴대폰용 설정에는 넣지 않는다 (휴대폰에서는 SSAO가 많이 무겁다)
                for (int i = 0; i < list.arraySize; i++)
                {
                    var data = list.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererData;
                    if (data == null || data.rendererFeatures.Any(f => f != null && f.GetType() == ssaoType)) continue;
                    var feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
                    feat.name = "ScreenSpaceAmbientOcclusion";
                    AssetDatabase.AddObjectToAsset(feat, data);
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long id);
                    var dso = new SerializedObject(data);
                    var feats = dso.FindProperty("m_RendererFeatures");
                    var map = dso.FindProperty("m_RendererFeatureMap");
                    feats.arraySize++; feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feat;
                    if (map != null) { map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; }
                    dso.ApplyModifiedProperties();
                    var fso = new SerializedObject(feat);
                    var inten = fso.FindProperty("m_Settings.Intensity"); if (inten != null) inten.floatValue = 1.6f;
                    var rad = fso.FindProperty("m_Settings.Radius"); if (rad != null) rad.floatValue = .35f;
                    fso.ApplyModifiedProperties();
                    EditorUtility.SetDirty(data);
                    Debug.Log("[SnowKick] SSAO를 켰어요: " + data.name);
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
