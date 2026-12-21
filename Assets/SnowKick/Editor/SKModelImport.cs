// 유니티 편집기 전용: SnowKickModels 폴더의 hero 로 시작하는 FBX를 '레거시 애니메이션'으로 가져오게 설정한다.
// 이렇게 해야 게임 코드에서 Animation 컴포넌트로 모션을 바로 틀 수 있다 (애니메이터 컨트롤러가 필요 없음).
using UnityEditor;

namespace SnowKick.EditorTools
{
    class SKModelImport : AssetPostprocessor
    {
        bool IsHero()
        {
            var p = assetPath.Replace('\\', '/');
            if (!p.Contains("/SnowKickModels/")) return false;
            var f = System.IO.Path.GetFileNameWithoutExtension(p);
            return f == "hero" || f.StartsWith("hero_");
        }

        void OnPreprocessModel()
        {
            if (!IsHero()) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
