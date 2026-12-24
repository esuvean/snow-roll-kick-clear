// 아트 연출: 빛 번짐(블룸), 색감, 비네트, 눈 질감(반짝이는 결), 날씨별 분위기, 밤의 따뜻한 불빛
// 레퍼런스(이글루 디오라마)처럼 차가운 하늘색 그림자 + 따뜻한 주황 불빛 대비를 목표로 한다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowKick
{
    public partial class SKGame
    {
        Volume lookVol;
        Bloom vBloom; ColorAdjustments vCol; Vignette vVig; WhiteBalance vWB;
        float wxCloud, wxSnow, wxStorm; // 날씨가 바뀔 때 부드럽게 넘어가게
        Material glowMat, flameMat, flameMat2;
        readonly List<Transform> lampGlow = new List<Transform>();
        ParticleSystem sparkle;

        /// 편집기에서 만들어 둔 재질(SnowKickKeep 폴더)이 있으면 그걸 쓴다.
        /// 빌드할 때 필요한 셰이더 기능(디테일 맵, 빛 내기)이 빠지지 않게 하려는 것
        static Material KeepMat(string k, string keyword)
        {
            var m = Resources.Load<Material>("SnowKickKeep/" + k);
            var r = m != null ? new Material(m) : new Material(Mats.Base);
            if (keyword != null) r.EnableKeyword(keyword);
            return r;
        }

        void SetupLook()
        {
            // 포스트 프로세싱
            var go = new GameObject("빛 연출 (포스트 프로세싱)");
            lookVol = go.AddComponent<Volume>(); lookVol.isGlobal = true; lookVol.priority = 50;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); lookVol.sharedProfile = p;
            vBloom = p.Add<Bloom>(true);
            vBloom.threshold.value = .92f; vBloom.intensity.value = .55f; vBloom.scatter.value = .72f; vBloom.tint.value = new Color(1, .95f, .9f);
            var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
            vCol = p.Add<ColorAdjustments>(true);
            vCol.postExposure.value = .12f; vCol.contrast.value = 6; vCol.saturation.value = 8;
            vVig = p.Add<Vignette>(true); vVig.intensity.value = .2f; vVig.smoothness.value = .45f; vVig.color.value = new Color(.1f, .14f, .3f);
            vWB = p.Add<WhiteBalance>(true);

            var cd = camU.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null && !Mob) urp.shadowDistance = 55;

            // 빛나는 재질: 가로등 유리, 모닥불 불꽃
            glowMat = KeepMat("glow", "_EMISSION"); SetGlow(glowMat, new Color(1, .78f, .45f), 0);
            flameMat = KeepMat("glow", "_EMISSION"); SetGlow(flameMat, new Color(1, .76f, .25f), 2.6f);
            flameMat2 = KeepMat("glow", "_EMISSION"); SetGlow(flameMat2, new Color(1, .42f, .1f), 2.2f);

            // 맑은 날 공기 중에 반짝이는 눈가루 (다이아몬드 더스트)
            sparkle = MakePs("반짝이는 눈가루", new Color(1, 1, 1), 0, "oct", 300);
            var sm = sparkle.main; sm.loop = true; sm.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f); sm.startSize = new ParticleSystem.MinMaxCurve(.015f, .035f);
            var sh = sparkle.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26, 4, 26);
            var vel = sparkle.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-.15f, .25f); vel.y = new ParticleSystem.MinMaxCurve(-.25f, -.05f); vel.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);
            var em = sparkle.emission; em.enabled = true; em.rateOverTime = 0;
            var pr = sparkle.GetComponent<ParticleSystemRenderer>();
            var spm = KeepMat("glow", "_EMISSION"); SetGlow(spm, new Color(.85f, .95f, 1), 3f); pr.sharedMaterial = spm;
            sparkle.Play();

            // 내리는 눈: 팔랑팔랑 흔들리게, 크기 다양하게
            if (snowfall)
            {
                var m2 = snowfall.main; m2.startSize = new ParticleSystem.MinMaxCurve(.03f, .1f); m2.startLifetime = 5.5f;
                var nz = snowfall.noise; nz.enabled = true; nz.strength = .6f; nz.frequency = .35f; nz.scrollSpeed = .3f;
                var spr = snowfall.GetComponent<ParticleSystemRenderer>();
                var snm = KeepMat("glow", "_EMISSION"); SetGlow(snm, new Color(.9f, .95f, 1), .5f); spr.sharedMaterial = snm;
            }
        }

        static void SetGlow(Material m, Color c, float k)
        {
            m.color = c; m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * k);
            m.SetFloat("_Smoothness", 0);
        }

        /// 가로등에 빛나는 유리알을 붙인다 (밤에 켜짐)
        void AddLampGlow(Transform parent, Vector3 pos, float r)
        {
            if (glowMat == null) return;
            var t = Part.Add(parent, "sph", Color.white, pos, Vector3.one * r);
            t.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            lampGlow.Add(t);
        }

        static Mesh dropMesh;
        /// 물방울(불꽃) 모양: 아래는 통통, 위는 뾰족
        static Mesh DropMesh()
        {
            if (dropMesh != null) return dropMesh;
            const int A = 18, Bn = 14; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= Bn; j++)
            {
                float y = (float)j / Bn, r = Mathf.Sin(Mathf.PI * Mathf.Pow(y, .72f)) * Mathf.Pow(1 - y, .35f) * .55f;
                for (int i = 0; i <= A; i++) { float a = (float)i / A * 6.2832f; v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); n.Add(new Vector3(Mathf.Cos(a), .3f, Mathf.Sin(a)).normalized); }
            }
            for (int j = 0; j < Bn; j++) for (int i = 0; i < A; i++)
                {
                    int a = j * (A + 1) + i, b = a + 1, c = a + A + 1, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d);
                }
            var m = new Mesh { name = "불꽃" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return dropMesh = m;
        }

        /// 모닥불 불꽃: 모동숲처럼 통통한 물방울 불꽃 여러 겹 (빨강 겉불 → 주황 → 노란 속불)
        Material flameMat3;
        void GlowFlames()
        {
            if (flameMat == null) return;
            if (flameMat3 == null) { flameMat3 = KeepMat("glow", "_EMISSION"); SetGlow(flameMat3, new Color(1, .3f, .12f), 2f); }
            for (int i = 0; i < flames.Count; i++)
                if (flames[i])
                {
                    flames[i].GetComponent<MeshFilter>().sharedMesh = DropMesh();
                    var r = flames[i].GetComponent<MeshRenderer>();
                    r.sharedMaterial = i == 0 ? flameMat3 : i == 1 ? flameMat2 : i == 2 ? flameMat : i % 2 == 1 ? flameMat2 : flameMat3; r.shadowCastingMode = ShadowCastingMode.Off;
                }
            return;
            for (int i = 0; i < flames.Count; i++)
                if (flames[i])
                {
                    var r = flames[i].GetComponent<MeshRenderer>();
                    r.sharedMaterial = i == 0 ? flameMat : flameMat2; r.shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        // ───────── 눈 질감 ─────────
        static Texture2D snowDetA, snowDetN;

        /// 눈 표면용 작은 결 텍스처 두 장을 코드로 만든다.
        /// 색(회색 0.5 = 원래 색 그대로) 위에 아주 작은 반짝이 점, 노멀(울퉁불퉁한 결)
        static void MakeSnowDetail()
        {
            if (snowDetA != null) return;
            const int S = 256;
            var h = new float[S * S];
            var rnd = new System.Random(17);
            // 타일처럼 이어지는 부드러운 노이즈 몇 겹 + 아주 고운 알갱이
            float[] W = { .5f, .28f, .14f, .08f }; int[] F = { 4, 8, 16, 48 };
            var grids = new float[W.Length][];
            for (int o = 0; o < W.Length; o++) { int f = F[o]; grids[o] = new float[f * f]; for (int i = 0; i < f * f; i++) grids[o][i] = (float)rnd.NextDouble(); }
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float v = 0;
                    for (int o = 0; o < W.Length; o++)
                    {
                        int f = F[o]; float fx = (float)x / S * f, fy = (float)y / S * f; int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
                        float u = fx - ix, w = fy - iy; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
                        float a = grids[o][(iy % f) * f + ix % f], b = grids[o][(iy % f) * f + (ix + 1) % f], c = grids[o][((iy + 1) % f) * f + ix % f], d = grids[o][((iy + 1) % f) * f + (ix + 1) % f];
                        v += W[o] * Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), w);
                    }
                    h[y * S + x] = v;
                }
            var ca = new Color32[S * S]; var cn = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    float dx = h[y * S + (x + 1) % S] - h[y * S + (x + S - 1) % S], dy = h[((y + 1) % S) * S + x] - h[((y + S - 1) % S) * S + x];
                    var n = new Vector3(-dx * 6, -dy * 6, 1).normalized;
                    cn[i] = new Color32((byte)((n.x * .5f + .5f) * 255), (byte)((n.y * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), 255);
                    float g = .5f + (h[i] - .5f) * .06f;
                    if (rnd.NextDouble() < .006) g = .64f; // 반짝이 점
                    byte gb = (byte)(Mathf.Clamp01(g) * 255); ca[i] = new Color32(gb, gb, gb, 255);
                }
            snowDetA = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            snowDetA.SetPixels32(ca); snowDetA.Apply(true);
            snowDetN = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            snowDetN.SetPixels32(cn); snowDetN.Apply(true);
        }

        /// 땅 재질에 눈 결을 입힌다 (1.6m마다 반복)
        Material SnowGroundMat()
        {
            MakeSnowDetail();
            var m = KeepMat("detail", "_DETAIL_MULX2");
            m.color = Color.white; m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_DetailAlbedoMap", snowDetA); m.SetTexture("_DetailNormalMap", snowDetN);
            m.SetFloat("_DetailAlbedoMapScale", .6f); m.SetFloat("_DetailNormalMapScale", .45f);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(56, 56));
            // 반들반들한 정도를 그림의 알파에서 읽는다: 얼음은 반짝, 눈은 은은, 잔디는 매트
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"); m.SetFloat("_SmoothnessTextureChannel", 1);
            m.SetFloat("_Smoothness", .85f);
            return m;
        }

        static Mesh snowBallMesh;
        /// 눈 결을 입힐 수 있게 UV가 있는 둥근 공
        static Mesh SnowBallMesh()
        {
            if (snowBallMesh != null) return snowBallMesh;
            const int A = 36, Bn = 22;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= Bn; j++) for (int i = 0; i <= A; i++)
                {
                    float th = (float)i / A * 2 * Mathf.PI, ph = (float)j / Bn * Mathf.PI;
                    v.Add(new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th))); uv.Add(new Vector2((float)i / A, 1 - (float)j / Bn));
                }
            for (int j = 0; j < Bn; j++) for (int i = 0; i < A; i++)
                {
                    int a = j * (A + 1) + i, b = a + 1, c = a + A + 1, d = c + 1;
                    foreach (var tri in new[] { new[] { a, b, d }, new[] { a, d, c } })
                    {
                        var n = Vector3.Cross(v[tri[1]] - v[tri[0]], v[tri[2]] - v[tri[0]]);
                        var mid = (v[tri[0]] + v[tri[1]] + v[tri[2]]);
                        if (Vector3.Dot(n, mid) < 0) { t.Add(tri[0]); t.Add(tri[2]); t.Add(tri[1]); } else { t.Add(tri[0]); t.Add(tri[1]); t.Add(tri[2]); }
                    }
                }
            var m = new Mesh { name = "눈덩이" }; m.SetVertices(v); m.SetNormals(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            return snowBallMesh = m;
        }

        Material snowBallMat;
        /// 눈덩이 재질: 땅과 같은 눈 결을 더 촘촘하게 (뭉친 눈 느낌)
        Material SnowBallMat()
        {
            if (snowBallMat != null) return snowBallMat;
            MakeSnowDetail();
            var m = KeepMat("detail", "_DETAIL_MULX2");
            var c = new Color(.95f, .97f, 1f); m.color = c; m.SetColor("_BaseColor", c);
            m.SetTexture("_DetailAlbedoMap", snowDetA); m.SetTexture("_DetailNormalMap", snowDetN);
            m.SetFloat("_DetailAlbedoMapScale", 1); m.SetFloat("_DetailNormalMapScale", 1.1f);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(3, 2));
            m.SetFloat("_Smoothness", .3f);
            return snowBallMat = m;
        }

        // ───────── 매 프레임: 시간·날씨에 따라 분위기 바꾸기 ─────────
        void LookStep(float dt, float nt, float du)
        {
            if (lookVol == null) return;
            float k = 1 - Mathf.Exp(-dt * .8f);
            wxCloud = Mix(wxCloud, S.wx == 1 ? 1 : S.wx >= 2 ? .7f : 0, k);
            wxSnow = Mix(wxSnow, S.wx == 2 ? 1 : 0, k);
            wxStorm = Mix(wxStorm, S.wx == 3 ? 1 : 0, k);
            float gray = Mathf.Max(wxCloud, wxStorm);

            // 그림자는 하늘색으로: 주변광을 살짝 푸르게
            var sky = RenderSettings.ambientSkyColor; RenderSettings.ambientSkyColor = new Color(sky.r * .86f, sky.g * .84f, sky.b * 1.0f); // 그늘은 오브젝트처럼 연보라빛 sun.intensity *= 1.18f; // 해를 세게, 주변광은 줄여서 눈 굴곡이 보이게
            var eq = RenderSettings.ambientEquatorColor; RenderSettings.ambientEquatorColor = new Color(eq.r * .82f, eq.g * .88f, eq.b * 1.0f);
            // 눈에 반사된 빛 (바닥 쪽 주변광을 밝게)
            var gr = RenderSettings.ambientGroundColor; RenderSettings.ambientGroundColor = Color.Lerp(gr, new Color(.78f, .84f, .96f) * (1 - nt * .8f), .6f); // 눈에 반사된 밝은 빛 → 눈덩이 아랫면이 시커멓지 않게

            sun.shadowStrength = Mix(.78f, .55f, gray);
            vWB.temperature.value = Mix(Mix(0, 14, du), -12, nt) * (1 - gray * .5f);
            vWB.tint.value = Mix(0, 6, du);
            vBloom.intensity.value = Mix(.45f, 1.1f, nt) + wxSnow * .15f;
            vBloom.threshold.value = Mix(.95f, .75f, nt);
            vVig.intensity.value = .18f + wxStorm * .17f + nt * .08f;
            vCol.postExposure.value = .38f - gray * .08f - nt * .1f; // 흰 눈이 회색으로 죽지 않게
            vCol.saturation.value = 20 - gray * 8;
            vCol.contrast.value = 10 - wxStorm * 8;

            // 눈보라 땐 시야가 좁아진다
            float endK = Mix(1, .45f, wxStorm) * Mix(1, .8f, wxSnow);
            RenderSettings.fogEndDistance = RenderSettings.fogStartDistance + (RenderSettings.fogEndDistance - RenderSettings.fogStartDistance) * endK;
            RenderSettings.fogStartDistance *= Mix(1, .5f, wxStorm);

            // 가로등 유리알
            if (glowMat != null) glowMat.SetColor("_EmissionColor", new Color(1, .78f, .45f) * (nt * 4.5f));

            // 반짝이는 눈가루는 맑은 날 낮에만
            if (sparkle)
            {
                sparkle.transform.position = camU.transform.position + camU.transform.forward * 10;
                var em = sparkle.emission; em.rateOverTime = cine != null ? 0 : 70 * (1 - gray) * (1 - nt);
            }
            // 눈보라: 눈이 옆으로 날린다
            if (snowfall)
            {
                var vel = snowfall.velocityOverLifetime;
                float sx = Mathf.Sin(flagA); vel.x = new ParticleSystem.MinMaxCurve(Mix(-.3f, 3.5f * sx, wxStorm), Mix(.6f, 6.5f * sx, wxStorm));
            }
        }
    }
}
