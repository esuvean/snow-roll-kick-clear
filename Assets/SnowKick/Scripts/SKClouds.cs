// 맵 11 별빛 산 정상 아래로 흘러가는 구름 바다
//  - 3D 모델 대신 폭신한 동그라미 그림을 겹쳐서 만들고, 셰이더(Resources/SnowKickKeep/SKCloud)가 움직인다
//  - 셰이더를 못 쓰는 기기에서는 예전처럼 멈춰 있는 덩어리 구름이 나온다 (SummitScenery)
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        public const float CLOUDW = 150; // 구름이 흘러가는 너비
        public struct Puf { public Vector3 c, q; public float r, seed, sp, lit, al; }
        public readonly List<Puf> puffs = new List<Puf>();
        public Color cloudTop, cloudLow;
        Material cloudMat;

        bool BuildClouds()
        {
            cloudMat = null; puffs.Clear();
            var sh = Resources.Load<Shader>("SnowKickKeep/SKCloud"); if (sh == null || !sh.isSupported) return false;
            var L = new List<Puf>();
            // 발밑의 구름 바다
            int n = Mob ? 32 : 54; for (int i = 0; i < n; i++) OneCloud(L, new Vector3(((i * .618f) % 1 - .5f) * CLOUDW, -7.6f + R1() * 1.2f, Mathf.Lerp(-74, 34, (i + R1()) / n)), 4.2f + R1() * 3.2f, .55f + R1() * .35f, 1);
            // 멀리서 조금 더 빨리 지나가는 높은 구름
            n = Mob ? 5 : 8; for (int i = 0; i < n; i++) OneCloud(L, new Vector3(((i * .618f + .3f) % 1 - .5f) * CLOUDW, 3 + R1() * 9, -40 - R1() * 24), 2.4f + R1() * 1.8f, 1.1f + R1() * .5f, .85f);
            L.Sort((a, b) => (a.c.z + a.q.z).CompareTo(b.c.z + b.q.z)); // 카메라는 늘 남쪽에 있으니 북쪽(먼 쪽)부터 그린다
            puffs.AddRange(L);

            int m = L.Count; var v = new List<Vector3>(m * 4); List<Vector4> u0 = new List<Vector4>(m * 4), u1 = new List<Vector4>(m * 4), u2 = new List<Vector4>(m * 4); var t = new int[m * 6];
            for (int i = 0; i < m; i++)
            {
                var p = L[i];
                for (int k = 0; k < 4; k++) { v.Add(p.c); u0.Add(new Vector4(p.q.x, p.q.y, p.q.z, p.r)); u1.Add(new Vector4(k == 1 || k == 2 ? 1 : -1, k > 1 ? 1 : -1, p.seed, p.sp)); u2.Add(new Vector4(p.lit, p.al, 0, 0)); }
                int o = i * 4, q = i * 6; t[q] = o; t[q + 1] = o + 2; t[q + 2] = o + 1; t[q + 3] = o; t[q + 4] = o + 3; t[q + 5] = o + 2;
            }
            var me = new Mesh { name = Baker.TAG + "구름 바다" }; me.SetVertices(v); me.SetUVs(0, u0); me.SetUVs(1, u1); me.SetUVs(2, u2); me.triangles = t;
            me.bounds = new Bounds(new Vector3(0, 0, -20), new Vector3(CLOUDW + 20, 50, 140)); // 셰이더가 움직이니 넉넉하게
            var tex = PuffTex(); cloudMat = new Material(sh); cloudMat.SetTexture("_MainTex", tex); cloudMat.SetVector("_Hole", new Vector4(0, -3, 21, 0)); cloudMat.SetFloat("_Span", CLOUDW); mapRes.Add(tex); mapRes.Add(cloudMat);
            var go = new GameObject("구름 바다"); go.transform.SetParent(mapRoot, false); go.AddComponent<MeshFilter>().sharedMesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = cloudMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            CloudColor(); return true;
        }

        /// 뭉게구름 하나: 가운데 큰 덩어리, 양옆으로 갈수록 작은 덩어리, 앞쪽 아래에 낮은 덩어리
        void OneCloud(List<Puf> L, Vector3 c, float k, float sp, float al)
        {
            float seed = R1() * 6.28f, w = R1() < .5f ? -1 : 1;
            void Add(float x, float y, float z, float r, float lit) => L.Add(new Puf { c = c, q = new Vector3(x * w * k, y * k, z * k), r = r * k, seed = seed + x * 3 + z, sp = sp, lit = lit, al = al });
            Add(.12f, .42f, -.30f, 1.02f, 1); Add(-.88f, .12f, -.12f, .80f, 1); Add(.98f, .06f, -.10f, .74f, 1);
            Add(-1.62f, -.12f, .05f, .52f, .96f); Add(1.66f, -.14f, .06f, .48f, .96f); Add(.30f, -.12f, .30f, .78f, .98f);
            if (!Mob) { Add(-.50f, -.16f, .34f, .66f, .97f); Add(-.35f, .62f, -.34f, .62f, 1); }
        }

        /// 폭신한 동그라미 그림: 위는 밝고 아래는 그늘지고, 가장자리는 몽글몽글하게 흐려진다
        Texture2D PuffTex()
        {
            const int S = 128; var px = new Color32[S * S];
            for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
                {
                    float x = (i + .5f) / S * 2 - 1, y = (j + .5f) / S * 2 - 1, d = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), bump = Mathf.Abs(Mathf.Sin(a * 3.5f + .6f)) * .07f + Mathf.Abs(Mathf.Sin(a * 6 + 2)) * .035f, e = d / (.86f + bump);
                    float al = Sm(1, .60f, e) * Sm(-1.05f, .2f, y + .1f), h = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Min(1, e * e))), lit = Mathf.Clamp01(.63f + y * .50f + (h - .6f) * .22f + (vn(i * .06f, j * .06f) - .5f) * .12f);
                    byte g = (byte)(lit * 255); px[j * S + i] = new Color32(g, g, g, (byte)(al * 255));
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels32(px); t.Apply(true); return t;
        }

        /// 낮에는 하얗게, 노을에는 햇빛 색으로, 밤에는 푸르스름하게
        void CloudColor()
        {
            var s = Color.Lerp(Color.Lerp(Color.white, sun.color, .55f), new Color(.62f, .70f, 1), nightK); float k = Mix(1.08f, .62f, nightK) * (1 - .12f * Mathf.Max(wxCloud, wxStorm));
            cloudTop = new Color(s.r * k, s.g * k, s.b * k); cloudLow = Color.Lerp(cloudTop, RenderSettings.fogColor, .55f); cloudLow.a = 1;
            if (cloudMat) { cloudMat.SetColor("_Top", cloudTop); cloudMat.SetColor("_Low", cloudLow); }
        }
    }
}
