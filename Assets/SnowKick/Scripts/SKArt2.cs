// 맵 6~10 트리포 아트: 사다리, 고드름 4종류, 수정, 동굴 바위, 폭포, 바위기둥, 말뚝, 판자, 깃발
//  - 모양은 Resources/SnowKickLow/<이름>.bytes, 색 그림은 Resources/SnowKickModels/<이름>_basecolor.jpg
//  - 파일이 없으면 SKMaps2.cs 의 코드로 만든 모양이 그대로 나온다
//  - 고드름은 하얗게 뽑아 두고 색은 여기서 입힌다 (동굴에서는 하늘 → 민트 → 연보라로 천천히 바뀜)
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        static bool Has(string k) => Low(k) != null && ModelMat(k) != null;

        /// 풍경 모델을 원하는 자리·각도·크기로 놓는다 (나중에 BatchFlush가 구역마다 하나로 합침). 모델이 없으면 false
        bool Lay(string k, Matrix4x4 m)
        {
            if (!Has(k)) return false;
            var o = m.MultiplyPoint3x4(Vector3.zero); var key = (k, Mathf.FloorToInt(o.x / BATCH), Mathf.FloorToInt(o.z / BATCH));
            if (!batches.TryGetValue(key, out var L)) batches[key] = L = new List<CombineInstance>();
            L.Add(new CombineInstance { mesh = Low(k).mesh, transform = m }); return true;
        }
        /// 모델의 가로·높이·깊이를 m 단위로 정해서 놓기
        bool LaySize(string k, float x, float y, float z, float yaw, float w, float h, float d)
        {
            if (!Has(k)) return false; var s = Low(k).size;
            return Lay(k, M(T(x, y, z), RY(yaw), Sc(w / s.x, h / s.y, d / s.z)));
        }

        // ───────── 고드름 ─────────
        public static readonly string[] ICEK = { "ice_long", "ice_chubby", "ice_trio", "ice_curtain" };
        static Material iceA, iceB, crysM;
        static readonly Color[] ICOL = { new Color(.50f, .82f, 1f), new Color(.56f, .95f, .84f), new Color(.76f, .68f, 1f) }; // 하늘, 민트, 연보라
        static Material GlowTex(string path, float k)
        {
            var tex = Resources.Load<Texture2D>(path); if (tex == null) return null;
            var m = KeepMat("glow", "_EMISSION"); SetGlow(m, Color.white, k);
            m.mainTexture = tex; m.SetTexture("_BaseMap", tex); m.SetTexture("_EmissionMap", tex); m.SetFloat("_Smoothness", .45f); return m;
        }
        static Material IceMat(bool a)
        {
            if (!iceA) { iceA = GlowTex("SnowKickLow/icicles", .4f); iceB = GlowTex("SnowKickLow/icicles", .4f); }
            return a ? iceA : iceB;
        }
        static bool HasIce() { foreach (var k in ICEK) if (Low(k) == null) return false; return IceMat(true) != null; }
        /// 수정: 원래 색 그대로 은은하게 빛난다
        static void CrystalMat() { if (!crysM) { crysM = GlowTex("SnowKickModels/crystalrock_basecolor", .45f); if (crysM) modelMats["crystalrock"] = crysM; } }

        /// t = 0~3 사이를 도는 색 (0 하늘, 1 민트, 2 연보라)
        static Color IceHue(float t)
        {
            t -= Mathf.Floor(t / 3) * 3; int i = Mathf.FloorToInt(t) % 3; return Color.Lerp(ICOL[i], ICOL[(i + 1) % 3], Sm(.15f, .85f, t - Mathf.Floor(t)));
        }
        static void Tint(Material m, Color c, float glow) { if (!m) return; m.color = c; m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * glow); }
        /// 고드름 색 바꾸기: 동굴에서는 두 무리가 서로 다른 색으로 7초마다 물든다. 다른 맵은 하늘색
        void IceStep()
        {
            if (!iceA || !iceB) return;
            if (MI == 7) { float t = tt / 7; Tint(iceA, IceHue(t), Mix(.3f, .75f, caveK)); Tint(iceB, IceHue(t + 1.5f), Mix(.3f, .75f, caveK)); }
            else { Tint(iceA, ICOL[0], .3f); Tint(iceB, ICOL[0], .3f); }
        }

        readonly List<CombineInstance>[] iceL = { new List<CombineInstance>(), new List<CombineInstance>() };
        /// 고드름 하나: 매달린 자리(윗면)와 길이. kind 0 긴 것, 1 통통, 2 세 개 묶음, 3 커튼
        void HangIce(int kind, bool a, float x, float top, float z, float yaw, float len, float wide = 1)
        {
            var d = Low(ICEK[kind]); float s = len / d.size.y;
            iceL[a ? 0 : 1].Add(new CombineInstance { mesh = d.mesh, transform = M(T(x, top - len, z), RY(yaw), Sc(s * wide, s, s * wide)) });
        }
        void IceFlush(Transform parent)
        {
            for (int i = 0; i < 2; i++) { if (iceL[i].Count > 0) Merge(iceL[i], parent, "고드름", IceMat(i == 0)); iceL[i].Clear(); }
        }
        static GameObject Merge(List<CombineInstance> L, Transform parent, string name, Material mat)
        {
            int n = 0; foreach (var c in L) n += c.mesh.vertexCount;
            var me = new Mesh { name = Baker.TAG + name, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            me.CombineMeshes(L.ToArray(), true, true); me.RecalculateBounds(); me.UploadMeshData(true);
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = mat; return go;
        }

        // ───────── 동굴 ─────────
        /// 새 바위 모델로 동굴 꾸미기. 모델이 하나라도 없으면 false (예전 모양을 쓴다)
        bool CaveArt()
        {
            CrystalMat(); if (!Has("cavewall") || !Has("eave") || !Has("cavedoor") || !Has("crystalrock") || !HasIce()) return false;
            float x0 = Maps.CAVE.x, z0 = Maps.CAVE.y, cr = Maps.CAVE.z;
            bool gate(float x, float z) => z > z0 + cr - 1.6f && Mathf.Abs(x - x0) < 4.4f;
            // 안쪽 벽: 뒤쪽은 높고, 카메라 쪽은 낮게 둬서 캐릭터를 가리지 않는다. 앞면이 동굴 가운데를 본다
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.283f, q = cr + 1.25f + R1() * .4f, x = x0 + Mathf.Sin(a) * q, z = z0 + Mathf.Cos(a) * q, m = CaveSide(z); if (gate(x, z)) continue;
                float h = outH(x0 + Mathf.Sin(a) * (cr + .3f), z0 + Mathf.Cos(a) * (cr + .3f)), hi = Mix(.95f, 3.1f, m) + R1() * .4f, yaw = a + Mathf.PI + (R1() - .5f) * .3f;
                LaySize("cavewall", x, h - .25f, z, yaw, 3.7f + R1() * .5f, hi, Mix(1.5f, 2.2f, m));
                if (m < .5f) continue;
                // 윗단 바위와 눈 덮인 처마, 처마 밑에 매달린 고드름
                LaySize("cavewall", x0 + Mathf.Sin(a + .13f) * (cr + 2.3f), h + 2.3f, z0 + Mathf.Cos(a + .13f) * (cr + 2.3f), yaw, 4.3f, 3.2f, 2.2f);
                if (i % 2 == 0) LaySize("eave", x0 + Mathf.Sin(a) * (cr + 1.7f), h + 4.7f + R1() * .5f, z0 + Mathf.Cos(a) * (cr + 1.7f), a + Mathf.PI, 5.9f, 1.5f, 2.5f);
                float iq = cr + .95f, ix = x0 + Mathf.Sin(a) * iq, iz = z0 + Mathf.Cos(a) * iq, top = h + 5.0f;
                if (i % 2 == 0) HangIce(3, i % 4 == 0, ix, top, iz, a + Mathf.PI, 1.0f + R1() * .4f);
                else HangIce(i % 4 == 1 ? 2 : i % 8 == 3 ? 1 : 0, i % 4 == 1, ix, top + .1f, iz, a + Mathf.PI, i % 4 == 1 ? 1.7f + R1() * .5f : 1.5f + R1() * .5f);
            }
            // 통로 양옆 바위
            foreach (var s in new[] { -1f, 1f }) for (float z = -16.6f; z <= -9.4f; z += 2.4f)
                LaySize("cavewall", x0 + s * (3.35f + R1() * .15f), -.25f, z, -s * Mathf.PI / 2, 3.2f, 1.5f + R1() * .4f, 1.5f);
            // 바위 문
            LaySize("cavedoor", x0, -.15f, -7.9f, 0, DOORW, 5.6f, 2.6f);
            // 벽을 따라 은은하게 빛나는 수정
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * 6.283f + .2f, x = x0 + Mathf.Sin(a) * (cr + .35f), z = z0 + Mathf.Cos(a) * (cr + .35f); if (z > z0 + cr - 2 && Mathf.Abs(x - x0) < 4.4f) continue;
                bool back = CaveSide(z) > .3f; float h = outH(x, z), k = back ? 1.35f + R1() * .6f : .75f + R1() * .2f;
                LaySize("crystalrock", x, h - .15f, z, a + Mathf.PI + (R1() - .5f), k * .85f, k, k * .85f);
                if (i % 2 == 0) { var l = AddLamp(x0 + Mathf.Sin(a) * (cr - .8f), h + 1.4f, z0 + Mathf.Cos(a) * (cr - .8f), 6.5f); if (l) l.color = i % 4 == 0 ? new Color(.35f, .75f, 1) : new Color(.62f, .5f, 1); }
            }
            IceFlush(mapRoot); BatchFlush();
            // 올려다볼 때만 보이는 천장
            caveRoof = Part.Pivot(mapRoot, "동굴 천장", Vector3.zero); var rb = new Baker();
            rb.Put("low", M(T(x0, 10.6f, z0), Sc(cr + 3, 1.6f, cr + 3)), "#2e3a5c");
            for (int i = 0; i < 16; i++) { float a = i / 16f * 6.283f, q = i % 2 == 0 ? cr - .4f : cr * .55f, y = i % 2 == 0 ? 8.2f : 9.4f; Lay("cavewall", M(T(x0 + Mathf.Sin(a) * q, y + 1.6f, z0 + Mathf.Cos(a) * q), RY(a + Mathf.PI), RX(Mathf.PI), Sc(6.2f, 5.6f, 6.5f))); }
            for (int i = 0; i < 64; i++)
            {
                float a = R1() * 6.283f, q = Mathf.Sqrt(R1()) * (cr - .6f); int k = i % 9 == 0 ? 3 : i % 3 == 0 ? 2 : i % 3 == 1 ? 0 : 1;
                HangIce(k, i % 2 == 0, x0 + Mathf.Sin(a) * q, 9.6f - q * q / (cr * cr) * 1.7f, z0 + Mathf.Cos(a) * q, R1() * 6.28f, (k == 3 ? 1.1f : 1.4f) + R1() * 1.7f);
            }
            rb.Make("천장 바위", caveRoof, false); IceFlush(caveRoof); BatchFlush(caveRoof);
            caveRoof.gameObject.SetActive(false); return true;
        }

        // ───────── 폭포 ─────────
        /// 가운데 폭포 모델과 절벽에 박힌 큰 바위들
        bool WaterfallArt(float h0, float zc)
        {
            if (!Has("waterfall")) return false;
            LaySize("waterfall", 0, h0 - .5f, zc - 1.2f, 0, 21f, 18.6f, 11.5f);
            if (Has("cavewall")) for (int i = 0; i < 18; i++)
                {
                    int row = i % 3; float s = i / 3 % 2 == 0 ? 1 : -1, x = s * (12.6f + (i / 6) * 5.4f + row * .9f), y = h0 - 1 + row * 5.1f;
                    LaySize("cavewall", x, y, zc - .9f - row * .5f + .012f * x * x, (R1() - .5f) * .3f - s * .12f, 7.6f + R1() * 1.4f, 5.8f + R1() * .8f, 4.4f);
                    if (Has("eave") && row > 0) LaySize("eave", x, y - .55f, zc + 1.0f - row * .5f + .012f * x * x, (R1() - .5f) * .2f, 7.4f, 1.7f, 2.4f);
                }
            return true;
        }

        // ───────── 바람 깃발 ─────────
        //  깃대는 가만히 서 있고 천만 움직인다. 천은 바람이 부는 쪽으로 돌아가고, 세게 불면 쭉 펴져서 빠르게 물결치고, 잔잔하면 축 처진다
        class Cloth { public Transform t; public int i; }
        readonly List<Cloth> windFlags = new List<Cloth>();
        readonly Mesh[] clothM = new Mesh[3]; Vector3[] clothV, clothN; // 물결 모양 3가지를 깃발들이 나눠 쓴다
        const float POLEX = -.1567f, POLEZ = -.0126f, CLOTHL = .4566f;  // 모델에서 깃대 가운데와 천 길이
        float flagA = Mathf.PI / 2, flagS = .2f, flagT;                 // 깃발이 날리는 방향(라디안)과 세기 0~1

        /// 모든 깃발이 같이 쓰는 바람: 돌풍이 불면 그 방향으로 돌아가고, 멎으면 그쪽을 본 채로 처진다
        void FlagWind(float dt)
        {
            float s = wdOn ? Mathf.Clamp01(.45f + wdV * .5f) : Mathf.Max(.16f + .05f * Mathf.Sin(tt * .7f), wdV * .6f); if (MD.wind <= 0) s = .22f + .08f * Mathf.Sin(tt * .5f); s = Mathf.Max(s, wxStorm * .6f);
            flagS = Mix(flagS, s, 1 - Mathf.Exp(-dt * (s > flagS ? 3.5f : 1.2f))); if (wdOn) flagA = Mathf.LerpAngle(flagA * Mathf.Rad2Deg, wdA * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 3)) * Mathf.Deg2Rad;
            flagT += dt * Mix(2.2f, 13, flagS); // 바람이 셀수록 빨리 펄럭인다
        }
        /// 깃발 i 가 바라볼 각도: 다 같이 바람 쪽이고, 저마다 아주 조금씩만 다르게 흔들린다
        Quaternion FlagYaw(int i) => Quaternion.Euler(0, flagA * Mathf.Rad2Deg - 90 + Mathf.Sin(flagT * .23f + i * 1.7f) * Mix(5, 3, flagS), 0);
        bool WindFlag(Transform pole, int i, float k = 2.5f)
        {
            if (!Has("windflag") || Low("windcloth") == null) return false; var mat = ModelMat("windflag");
            LowPart(pole, "windflag", mat, new Vector3(-POLEX * k, -.08f, -POLEZ * k), k);
            var d = Low("windcloth"); int m = i % 3; if (!clothM[m]) { clothM[m] = LowMake(d, 1); clothM[m].name = "깃발 천 " + m; clothM[m].MarkDynamic(); clothM[m].bounds = new Bounds(new Vector3(0, .6f, 0), Vector3.one * 1.3f); }
            var go = new GameObject("깃발 천"); go.transform.SetParent(pole, false); go.transform.localPosition = new Vector3(0, -.08f, 0); go.transform.localScale = Vector3.one * k; go.AddComponent<MeshFilter>().sharedMesh = clothM[m]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            windFlags.Add(new Cloth { t = go.transform, i = i }); return true;
        }
        void WindFlagStep()
        {
            if (windFlags.Count == 0) return; foreach (var f in windFlags) if (f.t) f.t.localRotation = FlagYaw(f.i);
            var d = Low("windcloth"); int n = d.v.Length; if (clothV == null || clothV.Length != n) { clothV = new Vector3[n]; clothN = new Vector3[n]; }
            float droop = (1 - flagS) * (1 - flagS) * 1.05f, amp = Mix(.018f, .058f, flagS), kw = Mix(9, 15, flagS); // 처지는 정도, 물결 높이, 물결 촘촘함
            for (int m = 0; m < 3; m++)
            {
                if (!clothM[m]) continue; float ph = flagT + m * 2.1f;
                for (int i = 0; i < n; i++)
                {
                    var p = d.v[i]; float u = Mathf.Clamp01((p.x - .05f) / (CLOTHL - .05f)); if (u <= 0) { clothV[i] = p; clothN[i] = d.n[i]; continue; }
                    // 깃대에 묶인 곳은 그대로, 끝으로 갈수록 크게
                    float g = u * (.35f + .65f * u), a = p.x * kw - ph + p.y * 2.5f, w = Mathf.Sin(a) * amp * g + Mathf.Sin(a * .53f + 1) * amp * .5f * g, sl = Mathf.Cos(a) * amp * g * kw;
                    float dr = droop * (.35f + .65f * u) + Mathf.Sin(ph * .8f - u * 2) * .05f * u * (.4f + flagS), c = Mathf.Cos(dr), s = Mathf.Sin(dr), x = p.x - .05f;
                    clothV[i] = new Vector3(.05f + x * c, p.y - x * s, p.z + w); var q = d.n[i]; q = new Vector3(q.x * c + q.y * s - q.z * sl, q.y * c - q.x * s, q.z + q.x * sl); clothN[i] = q.normalized;
                }
                clothM[m].SetVertices(clothV, 0, n, NOCHK); clothM[m].SetNormals(clothN, 0, n, NOCHK);
            }
        }

        // ───────── 말뚝 ─────────
        /// 울타리 말뚝. 모델이 없으면 false
        bool Stake(float x, float h, float z, float tall, int i) => LaySize("post", x, h - .08f, z, i * 2.4f, tall * .36f, tall, tall * .36f);
        const float LADH = 2.95f, RUNG = .119f * LADH; // 사다리 모델 높이와 발판 간격(m)
        const float DOORW = 10.4f;                     // 동굴 문 너비 (가운데 구멍이 길보다 넓게)
    }
}
