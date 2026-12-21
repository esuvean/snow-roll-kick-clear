// 연출: 상점 줄전구(밤에 반짝반짝), 광장 트리 꼬마전구, 모닥불 불티, 추운 날 입김
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        class Twinkle { public MeshRenderer r; public Color c; public float ph, sp; }
        readonly List<Twinkle> twinkles = new List<Twinkle>();
        MaterialPropertyBlock twMpb;
        Transform shopLights;
        readonly Queue<Transform> steps = new Queue<Transform>(); readonly List<float> stepT = new List<float>();
        float lastPh, breathT, emberT, smokeT; int stepSide;
        ParticleSystem embers;

        static readonly string[] BULB = { "#ffd23f", "#ff7a6b", "#7ad7ff", "#9be58a", "#ff8fae" };

        /// 상점 처마 줄전구 (광장 꾸미기와 상관없이 늘 걸려 있음)
        void BuildShopLights()
        {
            if (shopLights) Destroy(shopLights.gameObject);
            twinkles.Clear();
            shopLights = new GameObject("상점 줄전구").transform; shopLights.SetParent(mapRoot, false);
            float sx = B.SHOP.x, sz = B.SHOP.y;
            for (int i = 0; i < 11; i++)
            {
                float u = i / 10f, x = Mix(sx - 1.6f, sx + 1.6f, u), y = 2.15f - Mathf.Sin(u * Mathf.PI) * .28f;
                var t = Part.Add(shopLights, "low", BULB[i % BULB.Length], new Vector3(x, y, sz + 1.12f), new Vector3(.075f, .095f, .075f));
                AddTwinkle(t, Pal.H(BULB[i % BULB.Length]));
            }
            // 광장 트리 꼬마전구 (트리 장식 '트리 꼬마전구'를 모으면)
            if (PlOn("tlit") || PlOn("aurora"))
            {
                float dx0 = B.DECO.x, dz0 = B.DECO.y, h = outH(dx0, dz0), K = B.DECOK;
                for (int i = 0; i < 30; i++)
                {
                    float q = i / 30f, a = q * 6.283f * 4.2f, y = (.7f + q * 2.6f) * K, r = (1.25f - q * 1.05f) * K;
                    var c = PlOn("aurora") && i % 2 == 0 ? new[] { "#7fe0c4", "#b48af0", "#6ad1ff" }[i % 3] : BULB[i % BULB.Length];
                    var t = Part.Add(shopLights, "tiny", c, new Vector3(dx0 + Mathf.Cos(a) * r, h + y, dz0 + Mathf.Sin(a) * r), Vector3.one * .065f);
                    AddTwinkle(t, Pal.H(c));
                }
            }
        }

        void AddTwinkle(Transform t, Color c)
        {
            var r = t.GetComponent<MeshRenderer>();
            r.sharedMaterial = glowMat != null ? glowMat : r.sharedMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            twinkles.Add(new Twinkle { r = r, c = c, ph = Rnd * 6.28f, sp = 1.5f + Rnd * 2.5f });
        }

        void FxStep(float dt)
        {
            float t = Time.time;
            // 반짝이는 전구: 밤에 밝게, 낮에도 살짝
            if (twMpb == null) twMpb = new MaterialPropertyBlock();
            float on = Mix(.6f, 3.2f, nightK);
            foreach (var w in twinkles)
            {
                if (!w.r) continue;
                float k = on * (.55f + .45f * Mathf.Sin(t * w.sp + w.ph));
                twMpb.SetColor("_EmissionColor", w.c * k); twMpb.SetColor("_BaseColor", w.c); w.r.SetPropertyBlock(twMpb);
            }

            // 모닥불 불티: 작은 빛 알갱이가 톡톡 튀어 오른다
            emberT -= dt;
            if (emberT <= 0 && embers) { emberT = .09f; var ep = new ParticleSystem.EmitParams { position = J2U(B.FIRE.x + (Rnd - .5f) * .3f, .7f, B.FIRE.y + (Rnd - .5f) * .3f), velocity = new Vector3((Rnd - .5f) * .5f, 1.4f + Rnd, (Rnd - .5f) * .5f), startSize = .03f + Rnd * .03f, startLifetime = .9f + Rnd * .6f }; embers.Emit(ep, 1); }

            // 추운 밤이나 눈 오는 날엔 하얀 입김
            breathT -= dt;
            if (breathT <= 0 && started && (nightK > .4f || S.wx >= 2))
            {
                breathT = 1.6f + Rnd;
                float fx = P.x + Mathf.Sin(P.a) * .3f, fz = P.z + Mathf.Cos(P.a) * .3f;
                Puff(fx, P.y + 1.05f, fz, 3, PSnow, .25f, .4f, .035f, .9f);
            }
        }

        void SetupFx2()
        {
            embers = MakePs("불티", new Color(1, .7f, .3f), -.05f, "tiny", 200);
            var r = embers.GetComponent<ParticleSystemRenderer>();
            var m = KeepMat("glow", "_EMISSION"); SetGlow(m, new Color(1, .65f, .25f), 3.5f); r.sharedMaterial = m;
            var nz = embers.noise; nz.enabled = true; nz.strength = .4f; nz.frequency = 1.2f;
        }
    }
}
