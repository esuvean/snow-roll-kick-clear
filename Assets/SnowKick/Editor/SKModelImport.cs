// 유니티 편집기 전용: SnowKick 폴더의 모델과 그림을 가져올 때 설정을 저절로 맞춘다.
// - hero 로 시작하는 FBX는 모션까지 같이 가져온다. 모션을 빼면 기본 자세가 비틀려서 캐릭터가 꼬인다 (게임 동작은 SKHeroModel.cs가 코드로 만듦)
// - 그림은 2048 → 512 (캐릭터와 폭포·동굴 같은 큰 배경은 1024, UI 그림은 원래 크기). 휴대폰 메모리를 16분의 1로 줄인다
using UnityEditor;
using UnityEngine;

namespace SnowKick.EditorTools
{
    class SKModelImport : AssetPostprocessor
    {
        // 숫자를 올리면 유니티가 모델과 그림을 새 설정으로 다시 가져온다
        public override uint GetVersion() => 5;
        static readonly string[] BIG = { "waterfall_basecolor", "cavedoor_basecolor", "cavewall_basecolor", "pillar_basecolor", "bearden_basecolor", "icicles" };

        string P => assetPath.Replace('\\', '/');
        bool IsHero()
        {
            if (!P.Contains("/SnowKickModels/")) return false;
            var f = System.IO.Path.GetFileNameWithoutExtension(P);
            return f == "hero" || f.StartsWith("hero_");
        }

        void OnPreprocessModel()
        {
            if (!P.Contains("/SnowKickModels/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = false; mi.importLights = false; mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            if (IsHero())
            {
                mi.isReadable = true; mi.meshCompression = ModelImporterMeshCompression.Off;
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            }
            else mi.importAnimation = false;
        }

        void OnPreprocessTexture()
        {
            bool model = P.Contains("/SnowKickModels/") || P.Contains("/SnowKickLow/"), ui = P.Contains("/SnowKickUI/");
            if (!model && !ui) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = ui ? 2048 : IsHero() || System.Array.IndexOf(BIG, System.IO.Path.GetFileNameWithoutExtension(P)) >= 0 ? 1024 : 512; if (ui) ti.alphaIsTransparency = true;
            ti.textureCompression = ui ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
            ti.isReadable = false; ti.mipmapEnabled = !ui;
            if (ui) ti.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
