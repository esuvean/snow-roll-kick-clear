// 휴대폰 품질 조절
// 휴대폰(앱, 토스 같은 웹뷰)에서는 처음부터 가벼운 설정으로 시작하고, 그래도 느리면 한 단계씩 더 가볍게 바꾼다.
// PC 화면은 그대로 둔다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowKick
{
    public partial class SKGame
    {
        /// 진짜 휴대폰인지 (PC에서 세로 화면으로 볼 때는 false)
        public static bool Mob => Application.isMobilePlatform;
        static int StuckMax => Mob ? 60 : 110; // 눈덩이에 보이는 물건 수 (코인과 개수 계산은 그대로)

        int perfLv; float perfT = -4, perfSum; int perfN; // 켜고 처음 몇 초는 재지 않는다

        void SetupPerf()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            Application.targetFrameRate = 60; // 웹은 브라우저가 맞춰 주므로 건드리지 않는다
#endif
            if (!Mob) return;
            var cd = camU.GetUniversalAdditionalCameraData(); cd.antialiasing = AntialiasingMode.None;
            vBloom.highQualityFiltering.value = false; vBloom.downscale.value = BloomDownscaleMode.Quarter; vBloom.maxIterations.value = 4;
            sun.shadows = LightShadows.Hard;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) { urp.shadowDistance = 38; urp.maxAdditionalLightsCount = 2; }
        }

        void PerfStep()
        {
            if (!Mob || Application.isEditor || !started) return;
            float d = Time.unscaledDeltaTime; if (d > .5f) return; // 화면을 껐다 켠 순간은 빼기
            perfT += d; if (perfT < 0) return;
            perfSum += d; perfN++;
            if (perfSum < 3) return;
            float fps = perfN / perfSum; perfSum = 0; perfN = 0;
            if (fps > 33 || perfLv >= 3) return;
            perfLv++; perfT = -1.5f;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (urp == null) return;
            if (perfLv == 1) { urp.renderScale = .68f; urp.shadowDistance = 30; }
            else if (perfLv == 2) { urp.renderScale = .58f; vBloom.active = false; }
            else sun.shadows = LightShadows.None;
        }

        void OnApplicationFocus(bool on) { if (!on) Save(); } // 웹뷰를 닫거나 다른 앱으로 갈 때도 저장
    }
}
