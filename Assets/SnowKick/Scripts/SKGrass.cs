// 눈을 치운 자리에 올라오는 3D 잔디 풀포기
// 땅이 평평해 보이지 않게, 잔디가 드러난 칸에만 작은 풀 덤불을 심는다.
// 카메라 근처 18m 안만 그리고, 눈이 바뀌거나 카메라가 움직였을 때만 다시 계산한다.
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        Mesh tuftMesh;
        Material[] grassMats;
        readonly List<Matrix4x4>[] grassM = { new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly Matrix4x4[] grassBuf = new Matrix4x4[1023];
        Vector2 grassAt = new Vector2(9999, 9999); float grassT; int grassMap = -1;

        static Mesh MakeTuft()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            var r = new System.Random(5);
            for (int b = 0; b < 7; b++)
            {
                float a = (float)r.NextDouble() * 6.283f, d = (float)r.NextDouble() * .06f;
                float h = .1f + (float)r.NextDouble() * .11f, w = .022f + (float)r.NextDouble() * .012f, lean = .03f + (float)r.NextDouble() * .05f;
                var c = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * w;
                var tip = c + new Vector3(Mathf.Cos(a) * lean, h, Mathf.Sin(a) * lean);
                int i0 = v.Count;
                v.Add(c - side); v.Add(c + side); v.Add(tip);
                for (int k = 0; k < 3; k++) n.Add(Vector3.up);
                t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); // 앞뒤 두 면
            }
            var m = new Mesh { name = "풀포기" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        void DrawGrass()
        {
            if (snow == null || MD == null) return;
            if (tuftMesh == null)
            {
                tuftMesh = MakeTuft();
                grassMats = new Material[2];
                for (int i = 0; i < 2; i++)
                {
                    grassMats[i] = KeepMat("grass", null); grassMats[i].enableInstancing = true;
                    grassMats[i].SetFloat("_Smoothness", .05f);
                }
            }
            if (grassMap != MI)
            {
                grassMap = MI; grassAt = new Vector2(9999, 9999);
                var c1 = Color.Lerp(MD.gr1, MD.gr2, .3f) * 1.05f; var c2 = Color.Lerp(MD.gr1, MD.gr2, .8f) * .85f;
                grassMats[0].color = c1; grassMats[0].SetColor("_BaseColor", c1);
                grassMats[1].color = c2; grassMats[1].SetColor("_BaseColor", c2);
            }
            grassT -= Time.deltaTime;
            var here = new Vector2(cam.x, cam.z);
            if ((here - grassAt).sqrMagnitude > 1 || grassT <= 0) { grassAt = here; grassT = .35f; RebuildGrass(); }

            for (int g = 0; g < 2; g++)
            {
                var L = grassM[g];
                for (int s = 0; s < L.Count; s += 1023)
                {
                    int cnt = Mathf.Min(1023, L.Count - s);
                    L.CopyTo(s, grassBuf, 0, cnt);
                    Graphics.DrawMeshInstanced(tuftMesh, 0, grassMats[g], grassBuf, cnt, null, UnityEngine.Rendering.ShadowCastingMode.Off, true);
                }
            }
        }

        void RebuildGrass()
        {
            grassM[0].Clear(); grassM[1].Clear();
            if (cine != null) return;
            const float R = 18;
            // 2 x 2 칸(50cm)마다 한 번 검사
            int ia = Mathf.Max(0, ci(cam.x - R)) & ~1, ib = Mathf.Min(N - 2, ci(cam.x + R));
            int ja = Mathf.Max(0, ciz(cam.z - R)) & ~1, jb = Mathf.Min(N - 2, ciz(cam.z + R));
            var root = worldRoot.localToWorldMatrix;
            for (int j = ja; j <= jb; j += 2)
                for (int i = ia; i <= ib; i += 2)
                {
                    int q = j * N + i;
                    if (outA[q] != 0 || hard[q] > 0) continue;
                    if (D(q) > .2f || D(q + 1) > .2f || D(q + N) > .2f) continue; // 눈이 남은 칸은 건너뜀
                    uint hsh = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(MI * 83492791);
                    hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                    if ((hsh & 255) > 150) continue;
                    float jx = ((hsh >> 8) & 255) / 255f, jz = ((hsh >> 16) & 255) / 255f, rk = ((hsh >> 24) & 255) / 255f;
                    float x = (i + .5f + jx) * B.cell - B.W / 2, z = (j + .5f + jz) * B.cell - B.W / 2 + MD.wz;
                    if ((x - cam.x) * (x - cam.x) + (z - cam.z) * (z - cam.z) > R * R) continue;
                    var p = new Vector3(x, outH(x, z) - .01f, z);
                    var m = root * Matrix4x4.TRS(p, Quaternion.Euler(0, rk * 360, 0), Vector3.one * (.75f + rk * .7f));
                    grassM[(hsh & 1) == 0 ? 0 : 1].Add(m);
                }
        }
    }
}
