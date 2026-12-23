// 유니티 편집기 전용: 토스(앱인토스) 같은 휴대폰 웹 빌드 설정을 한 번에 맞춘다.
// 위쪽 메뉴 SnowKick > 토스 웹 빌드 설정 맞추기 를 한 번 누르면 된다.
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SnowKick.EditorTools
{
    static class SKWebBuild
    {
        [MenuItem("SnowKick/토스 웹 빌드 설정 맞추기")]
        static void Apply()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli; // 다운로드 용량 줄이기
            PlayerSettings.WebGL.dataCaching = true;                                // 두 번째부터 빨리 켜지게
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;                                  // 안 쓰는 엔진 기능 빼기
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; // 휴대폰용 그림 압축. 이게 없으면 그림이 압축 풀린 채 올라가 메모리가 터진다
            // 안개는 게임이 코드로 켜기 때문에, 빌드할 때 빠지지 않게 남겨 둔다
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var fs = gs.FindProperty("m_FogStripping"); if (fs != null) fs.intValue = 1;
            var fk = gs.FindProperty("m_FogKeepLinear"); if (fk != null) fk.boolValue = true;
            gs.ApplyModifiedPropertiesWithoutUndo();
            // 이제 안 쓰는 예전 글꼴은 빌드에 들어가지 않게 Unused 폴더로 옮긴다 (지우지는 않음)
            foreach (var f in new[] { "NanumSquareRoundB.ttf", "NanumSquareRoundEB.ttf" })
            {
                string from = "Assets/SnowKick/Resources/SnowKickFonts/" + f; if (AssetDatabase.LoadAssetAtPath<Font>(from) == null) continue;
                if (!AssetDatabase.IsValidFolder("Assets/SnowKick/Unused")) AssetDatabase.CreateFolder("Assets/SnowKick", "Unused");
                AssetDatabase.MoveAsset(from, "Assets/SnowKick/Unused/" + f);
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("SnowKick", "웹 빌드 설정을 맞췄어요!\n\n이제 File > Build Profiles 에서 Web을 고르고 Switch Platform을 누른 다음 Build를 누르면 돼요.", "좋아요");
        }
    }
}
