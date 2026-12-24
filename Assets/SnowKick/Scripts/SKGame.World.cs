// 맵 만들기: 땅과 눈, 나무와 울타리, 모닥불 광장, 상점, 붙일 물건, 마을 꾸미기
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        Transform mapRoot, villageRoot;
        readonly List<Light> lamps = new List<Light>();
        readonly List<Transform> flames = new List<Transform>();
        Baker bk = new Baker();
        const string SN = "#eef3ff";

        // ── 시드가 있는 랜덤 (맵마다 같은 배치가 나오게) ──
        long seed = 7;
        float R1() { if (seed <= 0) seed = 12345; seed = (seed * 16807) % 2147483647; return (float)seed / 2147483647f; }

        void put(string g, Matrix4x4 m, string c) => bk.Put(g, m, c);
        void put(string g, Matrix4x4 m, Color c) => bk.Put(g, m, c);

        public void BuildWorld()
        {
            DestroyBaked(mapRoot); FreeMapRes();
            foreach (var o in objCache.Values) if (o.Item1) Destroy(o.Item1);
            foreach (var o in lowObj.Values) if (o) Destroy(o);
            lowObj.Clear();
            mapRoot = new GameObject("Map").transform; mapRoot.SetParent(worldRoot, false);
            lamps.Clear(); lampGlow.Clear(); flames.Clear(); OB.Clear(); objCache.Clear();
            BuildGround();
            BuildScenery();
            BuildCamp();
            BuildObjects();
            if (!heroRoot) BuildHero();
            if (!eggRoot) BuildSnowman();
            BuildEvents();
        }

        // ───────── 땅과 눈 ─────────
        // 눈밭(64m)을 8 x 8 조각으로 나눠서, 눈이 바뀐 조각만 다시 만든다.
        // 예전에는 한 칸만 치워도 눈밭 전체 그림(4MB)과 점 9만 개를 1초에 15번씩 새로 올려서 느려졌다.
        const int CH = 8, CC = N / CH, GN = N + 1; // 조각 수, 조각 하나의 칸 수, 한 줄의 점 수
        public const float SNOWH = .42f; // 쌓인 눈 두께 (m)
        static int TS = 4;               // 한 칸에 그림 픽셀 수 (휴대폰은 3)
        static int TR => N * TS;
        class Chunk
        {
            public int x, y, i0 = N, j0 = N, i1 = -1, j1 = -1; // i0~j1 = 바뀐 칸 범위
            public Mesh mesh; public Texture2D tex; public Material mat; public Color32[] px; public Vector3[] v, n;
            public void Clear() { i0 = j0 = N; i1 = j1 = -1; }
            public void All() { i0 = j0 = 0; i1 = j1 = N - 1; }
        }
        readonly Chunk[] chunks = new Chunk[CH * CH];
        readonly float[] gBase = new float[GN * GN], gDrift = new float[GN * GN], gY = new float[GN * GN];
        readonly float[] soft = new float[N * N], softOut = new float[N * N], softHard = new float[N * N];
        float[] tNoise; Color32[] grassC, snowC, outC, iceC; float meshT; Mesh farMesh; Texture2D farTex; Material farMat;

        // 색 얼룩용 가벼운 노이즈 (vn과 같은 모양, 사인 대신 정수 계산이라 빠르다)
        static float hq(int i, int j) { uint h = (uint)(i * 374761393 + j * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 65535) / 65535f; }
        static float vq(float x, float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(z); float u = x - i, v = z - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            return Mix(Mix(hq(i, j), hq(i + 1, j), u), Mix(hq(i, j + 1), hq(i + 1, j + 1), u), v);
        }
        static float DriftAt(float x, float z)
        {
            float pl = vn(x * .8f + 1.3f, z * .8f); pl = pl * pl * (3 - 2 * pl); // 몽글몽글한 눈 베개
            return (vn(x * .3f + 3, z * .3f) - .5f) * .22f + (pl - .5f) * .2f + (vn(x * 1.9f, z * 1.9f + 7) - .5f) * .06f;
        }

        void FreeGround()
        {
            for (int c = 0; c < chunks.Length; c++) { var k = chunks[c]; if (k == null) continue; Destroy(k.mesh); Destroy(k.tex); Destroy(k.mat); chunks[c] = null; }
            if (farMesh) Destroy(farMesh); if (farTex) Destroy(farTex); if (farMat) Destroy(farMat);
        }

        void BuildGround()
        {
            FreeGround(); TS = Mob ? 3 : 4;
            float wz = MD.wz; int tr = TR; bool ice = MD.iceR > 0;
            for (int j = 0; j < GN; j++) for (int i = 0; i < GN; i++) { float x = -32 + i * B.cell, z = -32 + j * B.cell + wz; int o = j * GN + i; gBase[o] = MeshH(x, z); gDrift[o] = DriftAt(x, z); }
            // 텍셀마다 색 미리 만들기
            if (grassC == null || grassC.Length != tr * tr) { grassC = new Color32[tr * tr]; snowC = new Color32[tr * tr]; outC = new Color32[tr * tr]; tNoise = new float[tr * tr]; iceC = null; }
            if (ice && iceC == null) iceC = new Color32[tr * tr];
            Color d1 = new Color(.36f, .24f, .14f), d2 = new Color(.46f, .33f, .2f), s1 = new Color(.95f, .97f, 1), s2 = new Color(.99f, .995f, 1);
            bool rocky = MD.cliff || MD.drop.y > 0 || MI == 7; Color rk1 = new Color(.30f, .33f, .42f), rk2 = new Color(.42f, .46f, .56f); var gSl = rocky ? new float[GN * GN] : null; // 낭떠러지는 풀이나 눈 대신 바위 색
            if (rocky) for (int j = 0; j < GN; j++) for (int i = 0; i < GN; i++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(N, i + 1), c = Mathf.Max(0, j - 1), d = Mathf.Min(N, j + 1); gSl[j * GN + i] = Hyp((gBase[j * GN + b] - gBase[j * GN + a]) / ((b - a) * B.cell), (gBase[d * GN + i] - gBase[c * GN + i]) / ((d - c) * B.cell)); }
            for (int t = 0; t < tr * tr; t++)
            {
                float x = ((t % tr) + .5f) / tr * B.W - B.W / 2, z = ((t / tr) + .5f) / tr * B.W - B.W / 2 + wz;
                float kn = vq(x * 3.1f, z * 3.1f) * .6f + vq(x * 9, z * 9) * .4f, gn = vq(x * 1.7f, z * 1.7f), g2 = vq(x * 14, z * 14);
                tNoise[t] = vq(x * 1.6f + 11, z * 1.6f) * .75f + vq(x * 3.4f, z * 3.4f + 5) * .25f;
                var gr = Color.Lerp(MD.gr1, MD.gr2, gn * .7f + g2 * .3f);
                float cd = Hyp(x - .3f, z + .6f) + (kn - .5f) * 1.4f;
                if (cd < 4.5f) gr = Color.Lerp(Color.Lerp(d1, d2, g2), gr, Sm(3.1f, 4.5f, cd));
                gr = new Color(gr.r * 1.22f + .05f, gr.g * 1.38f + .08f, gr.b * 1.05f + .03f) * (.95f + .08f * g2); // 또렷한 아기자기 풀색
                float lk = LakeK(x, z); if (lk > 0) { float ib = vq(x * .4f + 2, z * .4f), st = vq(x * 2.6f + z * .7f, z * .5f); gr = Color.Lerp(gr, Color.Lerp(Color.Lerp(new Color(.42f, .72f, .88f), new Color(.62f, .86f, .95f), ib), Color.white, Sm(.72f, .95f, st) * .35f), lk); } // 호수: 맑은 얼음
                float rs = 0, dp = 0;
                if (rocky)
                {
                    float fx = ((t % tr) + .5f) / TS, fz = ((t / tr) + .5f) / TS; int gi = (int)fx, gj = (int)fz, o = gj * GN + gi; fx -= gi; fz -= gj;
                    float sl = Mix(Mix(gSl[o], gSl[o + 1], fx), Mix(gSl[o + GN], gSl[o + GN + 1], fx), fz), eg = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z - wz));
                    rs = Sm(.6f, 1.15f, sl) * (1 - Sm(25, 31, eg)); dp = Sm(-1, -14, gBase[o]);
                    if (rs > 0) gr = Color.Lerp(gr, Color.Lerp(rk1, rk2, kn), rs);
                }
                { var c = G2c(gr); c.a = (byte)(20 + 170 * lk); grassC[t] = c; }
                var sc = Color.Lerp(s1, s2, kn); // 진짜 눈처럼 거의 고른 흰색, 명암은 빛이 만든다
                { var c = G2c(sc); c.a = 70; snowC[t] = c; }
                { var oc = new Color(sc.r * .9f, sc.g * .93f, sc.b * .98f); if (rocky) { oc = Color.Lerp(oc, Color.Lerp(rk1, rk2, kn), rs * .85f); oc = Color.Lerp(oc, new Color(.36f, .46f, .66f), dp * .55f); } var c = G2c(oc); c.a = 60; outC[t] = c; }
                if (ice)
                {
                    // 얼음 오브젝트처럼: 맑은 파스텔 하늘색 + 넓고 부드러운 광택 띠 + 작은 반짝임 (금은 그리지 않음)
                    float ib = vq(x * .45f + 2, z * .45f);
                    var ic = Color.Lerp(new Color(.55f, .86f, .98f), new Color(.74f, .94f, 1), ib);
                    float band = Mathf.Sin((x + z) * 1.1f + ib * 3) * .5f + .5f; band = band * band * band * band;
                    ic = Color.Lerp(ic, new Color(.93f, .99f, 1), band * .55f);
                    float gl = vq(x * 9, z * 9); if (gl > .86f) ic = Color.Lerp(ic, Color.white, (gl - .86f) * 5);
                    var icc = G2c(ic); icc.a = 190; iceC[t] = icc; // 알파 = 반들반들한 정도
                }
            }
            var root = Part.Pivot(mapRoot, "땅과 눈", Vector3.zero);
            // 조각 만들기: 점 33 x 33, 그림은 가장자리가 이어지게 한 칸씩 더 넓게
            const int V = CC + 1; int px = (CC + 2) * TS;
            var tri = new int[CC * CC * 6]; int kk = 0;
            for (int j = 0; j < CC; j++) for (int i = 0; i < CC; i++) { int o = j * V + i; tri[kk++] = o; tri[kk++] = o + V; tri[kk++] = o + 1; tri[kk++] = o + 1; tri[kk++] = o + V; tri[kk++] = o + V + 1; }
            var uv = new Vector2[V * V]; var tg = new Vector4[V * V];
            for (int j = 0; j < V; j++) for (int i = 0; i < V; i++) { uv[j * V + i] = new Vector2((i + 1f) / (CC + 2), (j + 1f) / (CC + 2)); tg[j * V + i] = new Vector4(1, 0, 0, 1); }
            const float DT = 56f / N; // 눈 결: 눈밭 전체에 56번 반복
            var baseMat = SnowGroundMat();
            for (int cy = 0; cy < CH; cy++) for (int cxi = 0; cxi < CH; cxi++)
                {
                    var c = new Chunk { x = cxi, y = cy, v = new Vector3[V * V], n = new Vector3[V * V], px = new Color32[px * px] }; chunks[cy * CH + cxi] = c;
                    float lo = 1e9f, hi = -1e9f;
                    for (int j = 0; j < V; j++) for (int i = 0; i < V; i++)
                        {
                            int gi = cxi * CC + i, gj = cy * CC + j; float h = gBase[gj * GN + gi]; lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                            c.v[j * V + i] = new Vector3(-32 + gi * B.cell, h, -32 + gj * B.cell + wz); c.n[j * V + i] = Vector3.up;
                        }
                    c.mesh = new Mesh { name = "눈 조각" }; c.mesh.MarkDynamic(); c.mesh.vertices = c.v; c.mesh.normals = c.n; c.mesh.uv = uv; c.mesh.tangents = tg; c.mesh.triangles = tri;
                    float w = CC * B.cell; c.mesh.bounds = new Bounds(new Vector3(-32 + (cxi + .5f) * w, (lo + hi) / 2 + .3f, -32 + (cy + .5f) * w + wz), new Vector3(w, hi - lo + 1.4f, w));
                    c.tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = Mob ? 1 : 4 };
                    c.mat = new Material(baseMat); c.mat.mainTexture = c.tex; c.mat.SetTexture("_BaseMap", c.tex);
                    c.mat.SetTextureScale("_DetailAlbedoMap", new Vector2((CC + 2) * DT, (CC + 2) * DT)); c.mat.SetTextureOffset("_DetailAlbedoMap", new Vector2((cxi * CC - 1) * DT, (cy * CC - 1) * DT));
                    var go = new GameObject("눈 조각"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = c.mesh; go.AddComponent<MeshRenderer>().sharedMaterial = c.mat;
                }
            BuildFarGround(root, baseMat);
            maskDirty = hardDirty = true; meshT = 0; // 실제 눈 모양은 저장된 눈을 읽은 뒤 첫 화면에서 한 번에 만든다
        }

        /// 눈밭 바깥(갈 수 없는 먼 땅): 한 번만 만들고 바뀌지 않는다. 눈밭과 만나는 곳은 살짝 아래로 겹쳐서 틈이 안 보이게 한다
        void BuildFarGround(Transform root, Material m)
        {
            float wz = MD.wz; const int H = 81; var v = new Vector3[H * H]; var uv = new Vector2[H * H]; var tg = new Vector4[H * H]; var T3 = new List<int>();
            for (int j = 0; j < H; j++) for (int i = 0; i < H; i++)
                {
                    float x = -80 + i * 2, z = -80 + j * 2, e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); int o = j * H + i;
                    v[o] = new Vector3(x, MeshH(x, z + wz) + SNOWH + DriftAt(x, z + wz) - (e <= 30 ? .5f : e <= 32 ? .12f : 0), z + wz); uv[o] = new Vector2((x + 32) / 64, (z + 32) / 64); tg[o] = new Vector4(1, 0, 0, 1);
                    if (i < H - 1 && j < H - 1 && !(x >= -30 && x + 2 <= 30 && z >= -30 && z + 2 <= 30)) { T3.Add(o); T3.Add(o + H); T3.Add(o + 1); T3.Add(o + 1); T3.Add(o + H); T3.Add(o + H + 1); }
                }
            farMesh = new Mesh { name = "먼 땅" }; farMesh.vertices = v; farMesh.uv = uv; farMesh.tangents = tg; farMesh.triangles = T3.ToArray(); farMesh.RecalculateNormals(); farMesh.RecalculateBounds();
            farTex = new Texture2D(2, 2, TextureFormat.RGBA32, false); farTex.SetPixels32(new[] { outC[0], outC[0], outC[0], outC[0] }); farTex.Apply(false);
            farMat = m; farMat.mainTexture = farTex; farMat.SetTexture("_BaseMap", farTex);
            var go = new GameObject("먼 땅"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = farMesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = farMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Color32 G2c(Color c) => new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(c.r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.g)), Mathf.LinearToGammaSpace(Mathf.Clamp01(c.b)), 1);

        /// 이 칸이 바뀌었다고 표시 (모양과 색이 5칸 떨어진 곳까지 조금씩 달라지므로 옆 조각도 함께)
        public void MarkCell(int q)
        {
            int i = q % N, j = q / N, a0 = Mathf.Max(0, (i - 5) / CC), a1 = Mathf.Min(CH - 1, (i + 5) / CC), b0 = Mathf.Max(0, (j - 5) / CC), b1 = Mathf.Min(CH - 1, (j + 5) / CC);
            for (int b = b0; b <= b1; b++) for (int a = a0; a <= a1; a++)
                {
                    var c = chunks[b * CH + a]; if (c == null) continue;
                    if (i < c.i0) c.i0 = i; if (i > c.i1) c.i1 = i; if (j < c.j0) c.j0 = j; if (j > c.j1) c.j1 = j;
                }
        }

        static readonly float[] BW = { 1, 4, 6, 4, 1 };
        float D(int q) => outA[q] != 0 ? 1 : disp[q] / 255f;
        static float Bil(float[] a, float fx, float fz, float edge)
        {
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz); float u = fx - i, v = fz - j;
            if (i >= 0 && j >= 0 && i < N - 1 && j < N - 1) { int o = j * N + i; float p = a[o], r = a[o + N]; p += (a[o + 1] - p) * u; r += (a[o + N + 1] - r) * u; return p + (r - p) * v; }
            float Q(int x, int z) => x < 0 || z < 0 || x >= N || z >= N ? edge : a[z * N + x];
            return Mix(Mix(Q(i, j), Q(i + 1, j), u), Mix(Q(i, j + 1), Q(i + 1, j + 1), u), v);
        }

        // 눈 경계를 부드럽게: 칸을 살짝 흐리게 한 뒤, 그림은 더 촘촘하게, 땅은 흐린 값으로 높이를 준다
        void UpdateSnowMesh(float dt)
        {
            meshT -= dt; if (meshT > 0 || chunks[0] == null) return;
            bool full = maskDirty || hardDirty, any = full;
            if (full) foreach (var c in chunks) c.All(); else foreach (var c in chunks) if (c.i1 >= 0) { any = true; break; }
            if (!any) return;
            meshT = 1 / 15f; maskDirty = hardDirty = false;
            // 1) 칸 흐리게 (5 x 5 가우시안 → 네모 계단 대신 둥근 눈 가장자리)
            if (full) SoftRange(0, 0, N - 1, N - 1, true);
            else foreach (var c in chunks) if (c.i1 >= 0) SoftRange(c.i0 - 2, c.j0 - 2, c.i1 + 2, c.j1 + 2, false);
            // 2) 높이
            foreach (var c in chunks) if (c.i1 >= 0) HeightRange(c);
            // 3) 바뀐 조각만 점, 빛 방향, 그림을 새로 올린다
            foreach (var c in chunks) if (c.i1 >= 0) { ChunkMesh(c); ChunkTex(c); c.Clear(); }
        }
        void SoftRange(int i0, int j0, int i1, int j1, bool full)
        {
            i0 = Mathf.Max(0, i0); j0 = Mathf.Max(0, j0); i1 = Mathf.Min(N - 1, i1); j1 = Mathf.Min(N - 1, j1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    float s = 0, so = 0, sh = 0;
                    for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++)
                        {
                            int ii = i + a, jj = j + b; float w = BW[a + 2] * BW[b + 2]; bool o = ii < 0 || jj < 0 || ii >= N || jj >= N;
                            s += o ? w : w * D(jj * N + ii);
                            if (full) { int q2 = Mathf.Clamp(jj, 0, N - 1) * N + Mathf.Clamp(ii, 0, N - 1); if (outA[q2] != 0) so += w; if (hard[q2] > 0) sh += w; }
                        }
                    int q = j * N + i; soft[q] = s / 256f; if (full) { softOut[q] = so / 256f; softHard[q] = sh / 256f; }
                }
        }
        void HeightRange(Chunk c)
        {
            int i0 = Mathf.Max(c.x * CC, c.i0 - 3), i1 = Mathf.Min((c.x + 1) * CC, c.i1 + 4), j0 = Mathf.Max(c.y * CC, c.j0 - 3), j1 = Mathf.Min((c.y + 1) * CC, c.j1 + 4);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    int o = j * GN + i; bool edge = i < 1 || j < 1 || i >= N || j >= N;
                    float f = edge ? 1 : Sm(.22f, .78f, Bil(soft, i - .5f, j - .5f, 1)); f = 1 - (1 - f) * (1 - f); // 가장자리가 둥글게 부풀도록
                    float ice = edge ? 0 : Sm(.3f, .7f, Bil(softHard, i - .5f, j - .5f, 0));
                    gY[o] = gBase[o] + f * (SNOWH + gDrift[o]) * (1 - ice * .7f); // 얼음은 납작, 둘레 눈은 소복
                }
        }
        void ChunkMesh(Chunk c)
        {
            const int V = CC + 1; int ox = c.x * CC, oy = c.y * CC;
            int i0 = Mathf.Max(0, c.i0 - 4 - ox), i1 = Mathf.Min(CC, c.i1 + 5 - ox), j0 = Mathf.Max(0, c.j0 - 4 - oy), j1 = Mathf.Min(CC, c.j1 + 5 - oy);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    int gi = ox + i, gj = oy + j, a = Mathf.Max(0, gi - 1), b = Mathf.Min(N, gi + 1), e = Mathf.Max(0, gj - 1), d = Mathf.Min(N, gj + 1);
                    c.v[j * V + i].y = gY[gj * GN + gi];
                    float dx = (gY[gj * GN + b] - gY[gj * GN + a]) / ((b - a) * B.cell), dz = (gY[d * GN + gi] - gY[e * GN + gi]) / ((d - e) * B.cell);
                    c.n[j * V + i] = new Vector3(-dx, 1, -dz).normalized;
                }
            const UnityEngine.Rendering.MeshUpdateFlags F = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
            c.mesh.SetVertices(c.v, 0, c.v.Length, F); c.mesh.SetNormals(c.n, 0, c.n.Length, F);
        }
        void ChunkTex(Chunk c)
        {
            int tr = TR, W = (CC + 2) * TS, ox = (c.x * CC - 1) * TS, oy = (c.y * CC - 1) * TS;
            int x0 = Mathf.Max(0, (c.i0 - 3) * TS - ox), x1 = Mathf.Min(W - 1, (c.i1 + 4) * TS - ox), y0 = Mathf.Max(0, (c.j0 - 3) * TS - oy), y1 = Mathf.Min(W - 1, (c.j1 + 4) * TS - oy);
            if (c.i0 == 0) x0 = 0; if (c.i1 == N - 1) x1 = W - 1; if (c.j0 == 0) y0 = 0; if (c.j1 == N - 1) y1 = W - 1;
            if (x1 < x0 || y1 < y0) return;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    int tx = Mathf.Clamp(ox + x, 0, tr - 1), ty = Mathf.Clamp(oy + y, 0, tr - 1);
                    c.px[y * W + x] = Texel(ty * tr + tx, (tx + .5f) / TS - .5f, (ty + .5f) / TS - .5f);
                }
            c.tex.SetPixels32(c.px); c.tex.Apply(false);
        }
        static readonly Color32 C_FROST = new Color32(255, 255, 255, 90), C_ICELINE = new Color32(96, 176, 236, 200);
        Color32 Texel(int t, float fxp, float fzp)
        {
            float tn = tNoise[t] - .5f, ko = Sm(.42f, .58f, Bil(softOut, fxp, fzp, 1) + tn * .08f);
            if (ko >= 1) return outC[t];
            float fn = Bil(soft, fxp, fzp, 1) + tn * .07f, k = Sm(.47f, .53f, fn);
            var g = grassC[t];
            // 눈 바로 옆 잔디는 살짝 어둡게 (눈 더미가 만든 그늘 → 두께감)
            float sh = Sm(.2f, .46f, fn) * (1 - k) * .22f;
            if (sh > 0) g = new Color32((byte)(g.r * (1 - sh)), (byte)(g.g * (1 - sh)), (byte)(g.b * (1 - sh * .6f)), g.a);
            if (k <= 0) return ko <= 0 ? g : Color32.Lerp(g, outC[t], ko);
            var sc = snowC[t];
            if (iceC != null)
            {
                float fh2 = Bil(softHard, fxp, fzp, 0) + tn * .06f;
                if (fh2 > .3f)
                {
                    sc = Color32.Lerp(sc, iceC[t], Sm(.47f, .53f, fh2));
                    // 얼음 테두리: 바깥은 하얀 서리 턱, 안쪽은 진한 하늘색 선 → 눈과 얼음이 또렷하게 나뉨
                    if (fh2 < .72f)
                    {
                        float wr = 1 - Mathf.Abs(fh2 - .42f) / .1f, br = 1 - Mathf.Abs(fh2 - .58f) / .07f;
                        if (wr > 0) sc = Color32.Lerp(sc, C_FROST, wr * .8f);
                        if (br > 0) sc = Color32.Lerp(sc, C_ICELINE, br * .75f);
                    }
                }
            }
            float lip = Sm(.53f, .6f, fn) * (1 - Sm(.6f, .75f, fn)); // 가장자리 바로 안쪽: 두툼한 눈 턱이 빛을 받아 밝음
            if (lip > 0) sc = Color32.Lerp(sc, new Color32(255, 255, 255, sc.a), lip * .5f);
            var o = k >= 1 ? sc : Color32.Lerp(g, sc, k);
            return ko <= 0 ? o : Color32.Lerp(o, outC[t], ko);
        }

        // ───────── 풍경 ─────────
        string[][] GT = {
            new[]{"#3d9067","#49a073","#35845f","#58ad7c"}, new[]{"#317a5c","#3e8a67","#2d6e58","#4b9a6d"}, new[]{"#3d9067","#49a073","#58ad7c","#68b985"},
            new[]{"#367068","#3f7f76","#306561","#4b8c82"}, new[]{"#3b6d86","#477e97","#34617a","#5590a5"}};
        string Gt() => GT[Mathf.Clamp(MD.vb, 0, 4)][Mathf.Clamp(Mathf.FloorToInt(R1() * 4), 0, 3)];

        void Tree(float x, float z, float k, bool far, float h0 = float.NaN)
        {
            float h = float.IsNaN(h0) ? outH(x, z) : h0; string S1 = far ? "low" : "mid"; float a = R1() * 6;
            put("tap", M(T(x, h - .1f, z), Sc(.24f * k, .85f * k, .24f * k)), "#8d5b3b");
            if (!far) for (int r = 0; r < 3; r++) { float q = a + r * 2.09f; put("low", M(T(x + Mathf.Cos(q) * .2f * k, h + .04f, z + Mathf.Sin(q) * .2f * k), RY(-q), Sc(.17f * k, .09f * k, .1f * k)), "#7c4e33"); }
            for (int t = 0; t < 4; t++)
            {
                float w = (1.26f - t * .28f) * k, y = h + (.84f + t * .55f) * k, ox = (R1() - .5f) * .06f * k;
                put(S1, M(T(x + ox, y, z), RY(a + t), Sc(w, .5f * k, w)), Gt());
                put(S1, M(T(x + ox, y + .2f * k, z - .02f), RY(a + t * 2), Sc(w * .86f, .33f * k, w * .86f)), SN);
                if (!far) { int n = 6 - t; for (int j = 0; j < n; j++) { float q = a + t * .7f + j * 6.283f / n; put("tiny", M(T(x + ox + Mathf.Cos(q) * w * .8f, y + .1f * k, z + Mathf.Sin(q) * w * .8f), Sc(.15f * k * (1 - t * .12f), .12f * k, .15f * k * (1 - t * .12f))), SN); } }
            }
            put(S1, M(T(x, h + 2.95f * k, z), Sc(.24f * k, .3f * k, .24f * k)), SN);
            if (!far) put("tiny", M(T(x, h + 3.24f * k, z), Sc(.1f * k)), SN);
        }
        void Bloom(float x, float z, float k, string[] cs, bool far, float h0 = float.NaN)
        {
            cs = cs ?? new[] { "#ffd9e8", "#ffeef6", "#e6e4ff" };
            float h = float.IsNaN(h0) ? outH(x, z) : h0; string S1 = far ? "low" : "mid"; const string wd = "#8d7a86";
            put("tap", M(T(x, h - .1f, z), Sc(.17f * k, 1.25f * k, .17f * k)), wd);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + R1() * .5f, l = (.9f + R1() * .4f) * k; var q = M(T(x, h + (.85f + i * .1f) * k, z), RY(a), RZ(-.75f));
                put("tap", M(q, Sc(.06f * k, l, .06f * k)), wd);
                float ex = x + Mathf.Cos(a) * Mathf.Sin(.75f) * l, ez = z - Mathf.Sin(a) * Mathf.Sin(.75f) * l, ey = h + (.85f + i * .1f) * k + Mathf.Cos(.75f) * l;
                for (int j = 0; j < (far ? 2 : 3); j++) put(S1, M(T(ex + (R1() - .5f) * .5f * k, ey + (R1() - .2f) * .4f * k, ez + (R1() - .5f) * .5f * k), Sc((.3f + R1() * .2f) * k)), cs[(i + j) % 3]);
            }
            put(S1, M(T(x, h + 2 * k, z), Sc(.6f * k, .48f * k, .6f * k)), cs[1]);
        }
        void Birch(float x, float z, float k, bool far, float h0 = float.NaN)
        {
            float h = float.IsNaN(h0) ? outH(x, z) : h0;
            put("tap", M(T(x, h - .1f, z), Sc(.13f * k, 3.3f * k, .11f * k)), "#f4f1ea");
            for (int i = 0; i < 8; i++) put("box", M(T(x, h + (.25f + i * .4f) * k, z), RY(i * 1.9f), T(.11f * k, 0, 0), Sc(.035f * k, .05f * k, .1f * k)), "#2c2630");
            for (int i = 0; i < 5; i++) { var q = M(T(x, h + (1.5f + i * .33f) * k, z), RY(i * 1.3f + R1()), RZ(-.8f)); put("tap", M(q, Sc(.035f * k, .85f * k, .035f * k)), "#e8e2d6"); }
            put(far ? "low" : "mid", M(T(x, h + 3.2f * k, z), Sc(.45f * k, .28f * k, .45f * k)), SN);
        }
        void Bush(float x, float z, float k, float h0 = float.NaN)
        {
            float h = float.IsNaN(h0) ? outH(x, z) : h0; var gt = GT[Mathf.Clamp(MD.vb, 0, 4)];
            for (int q = 0; q < 5; q++) { float a = q * 1.26f + R1() * .4f, r = (q == 4 ? 0 : .36f) * k, y = q == 4 ? .34f : .2f; put("mid", M(T(x + Mathf.Cos(a) * r, h + y * k, z + Mathf.Sin(a) * r), Sc(.44f * k, .38f * k, .44f * k)), gt[q % 4]); put("mid", M(T(x + Mathf.Cos(a) * r, h + (y + .17f) * k, z + Mathf.Sin(a) * r), Sc(.36f * k, .24f * k, .36f * k)), SN); }
            for (int q = 0; q < 9; q++) { float a = q * .7f + R1() * .3f, r = (.48f + R1() * .18f) * k, y = (.16f + R1() * .22f) * k; put("low", M(T(x + Mathf.Cos(a) * r, h + y, z + Mathf.Sin(a) * r), Sc(.075f * k)), "#e8413c"); }
        }
        /// 가로등이 마을 꾸미기·상점·트리·모닥불과 겹치면 근처 빈자리로 옮긴다 (아직 안 산 꾸미기 자리도 비워 둔다)
        bool PostFree(float x, float z)
        {
            bool near(Vector2 p, float r) => Hyp(x - p.x, z - p.y) < r + .7f;
            foreach (var kv in VPOS) if (near(kv.Value, VR.TryGetValue(kv.Key, out var r) ? r : .9f)) return false;
            if (near(B.SHOP, 2.4f) || near(B.DECO, 1.7f) || near(Vector2.zero, 1.6f) || near(new Vector2(-.9f, -5), 1.8f) || near(new Vector2(-4.3f, 1.4f), .8f)) return false;
            foreach (var q in new[] { new Vector2(-1.6f, 3.2f), new Vector2(-.1f, 3.3f), new Vector2(-2.4f, -1.4f), new Vector2(2.0f, -.6f) }) if (near(q, .4f)) return false;
            return true;
        }
        void Post(float x, float z)
        {
            if (!PostFree(x, z))
            {
                // 같은 높이(테두리에서 같은 거리)의 빈자리를 둘레에서 찾는다
                float s0 = sd(x, z); bool ok = false;
                for (int ring = 1; ring <= 8 && !ok; ring++)
                    for (int k = 0; k < 16 && !ok; k++)
                    {
                        float a = k * Mathf.PI / 8, nx = x + Mathf.Cos(a) * ring * .5f, nz = z + Mathf.Sin(a) * ring * .5f;
                        if (Mathf.Abs(sd(nx, nz) - s0) < .45f && PostFree(nx, nz)) { x = nx; z = nz; ok = true; }
                    }
                if (!ok) return; // 빈자리가 없으면 이 가로등은 빼기
            }
            float h = outH(x, z);
            put("cyl", M(T(x, h, z), Sc(.06f, 1.75f, .06f)), "#5f5566");
            // 등불 유리: 밤이 되면 따뜻하게 빛나는 통
            if (glowMat != null)
            {
                var gl = Part.Add(mapRoot, "cyl", Color.white, new Vector3(x, h + 1.7f, z), new Vector3(.17f, .34f, .17f));
                gl.GetComponent<MeshRenderer>().sharedMaterial = glowMat; gl.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lampGlow.Add(gl);
            }
            else put("cyl", M(T(x, h + 1.7f, z), Sc(.16f, .34f, .16f)), "#ffe9b8");
            put("cone", M(T(x, h + 2.02f, z), Sc(.26f, .2f, .26f)), "#5f5566"); put("mid", M(T(x, h + 2.14f, z), Sc(.2f, .09f, .2f)), SN);
            AddLamp(x, h + 1.87f, z, 4.5f);
        }
        Light AddLamp(float x, float y, float z, float range)
        {
            if (lamps.Count >= 24) return null;
            var g = new GameObject("등불 빛"); g.transform.SetParent(mapRoot, false); g.transform.localPosition = new Vector3(x, y, z);
            var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1, .7f, .35f); l.range = range; l.intensity = 0; l.shadows = LightShadows.None;
            lamps.Add(l); return l;
        }
        /// 등불 빛은 밤에, 화면 근처 것만 켠다 (낮에는 계산에서 아예 뺀다)
        void SetLampsNight(float nt)
        {
            foreach (var l in lamps)
            {
                if (!l) continue; var p = l.transform.localPosition;
                bool on = nt > .02f && (cine != null || Hyp(p.x - cam.x, p.z - cam.z) < 24);
                if (l.enabled != on) l.enabled = on; if (on) l.intensity = nt * 3f;
            }
        }
        void Cabin(float x, float z, float a, string c1, string c2, float k = 1)
        {
            if (PlaceModel("cabin", x, outH(x, z) - .1f, z, 3.8f * k, false, a)) { AddLamp(x, outH(x, z) + 1.2f, z, 5.5f); return; }
            float h = outH(x, z) - .15f;
            Matrix4x4 q(float X, float Y, float Z, params Matrix4x4[] m) { var r = M(T(x, h, z), RY(a), Sc(k), T(X, Y, Z)); foreach (var mm in m) r = r * mm; return r; }
            put("box", q(0, .95f, 0, Sc(3.4f, 2.2f, 2.8f)), c1);
            for (int i = 0; i < 5; i++) put("box", q(0, .25f + i * .4f, 1.42f, Sc(3.42f, .05f, .04f)), c2);
            foreach (var s in new[] { -1f, 1f })
            {
                put("box", q(0, 2.55f, s * .82f, RX(s * .72f), Sc(4, .16f, 2.3f)), c2); put("box", q(0, 2.7f, s * .8f, RX(s * .72f), Sc(4.1f, .26f, 2.2f)), SN);
                put("box", q(1.05f * s, 1.1f, 1.44f, Sc(.75f, .75f, .06f)), "#ffd98a"); put("box", q(1.05f * s, 1.1f, 1.48f, Sc(.06f, .78f, .05f)), c2);
            }
            for (int i = 0; i < 8; i++) put("mid", q(-1.85f + i * .53f, 3.42f, 0, Sc(.38f, .2f, .4f)), SN);
            put("box", q(0, .75f, 1.45f, Sc(.7f, 1.5f, .08f)), c2); put("box", q(1.1f, 3.5f, -.5f, Sc(.5f, 1.3f, .5f)), "#a5897e"); put("mid", q(1.1f, 4.18f, -.5f, Sc(.36f, .16f, .36f)), SN);
        }
        void Pond(float x, float z, float r)
        {
            float h = outH(x, z); put("cyl", M(T(x, h + .26f, z), Sc(r, .06f, r * .7f)), "#a9d9f2");
            for (int i = 0; i < 16; i++) { float a = i / 16f * 6.283f; put("mid", M(T(x + Mathf.Cos(a) * r * 1.02f, h + .26f, z + Mathf.Sin(a) * r * .72f), Sc(.5f + R1() * .3f, .24f, .42f)), SN); }
        }
        void Rock(float x, float z, float k, float h0 = float.NaN)
        {
            float h = float.IsNaN(h0) ? outH(x, z) : h0; string[] C = { "#9aa5bd", "#8c97b0", "#a8b3c9" }; string c = C[Mathf.FloorToInt(R1() * 3) % 3]; float a = R1() * 6;
            put("mid", M(T(x, h + .22f * k, z), RY(a), Sc(k, .66f * k, .85f * k)), c);
            put("mid", M(T(x + Mathf.Cos(a) * .75f * k, h + .12f * k, z - Mathf.Sin(a) * .75f * k), RY(a), Sc(.42f * k, .3f * k, .38f * k)), C[(Mathf.FloorToInt(a) + 1) % 3]);
            put("low", M(T(x - Mathf.Cos(a) * .7f * k, h + .06f * k, z + Mathf.Sin(a) * .6f * k), Sc(.22f * k, .15f * k, .2f * k)), c);
            put("mid", M(T(x - .05f * k, h + .7f * k, z), RY(a), Sc(k * .66f, .24f * k, .54f * k)), SN);
        }
        void Ice(float x, float z, float k, float h0 = float.NaN)
        {
            float h = float.IsNaN(h0) ? outH(x, z) : h0; string[] C = { "#9fd6f2", "#b7c8f7", "#8fe0dd" };
            for (int i = 0; i < 4; i++) put("cone", M(T(x + (R1() - .5f) * k * .7f, h - .05f, z + (R1() - .5f) * k * .5f), RZ((R1() - .5f) * .8f), RX((R1() - .5f) * .6f), Sc(.2f * k, (.7f + R1() * .9f) * k, .2f * k)), C[i % 3]);
        }

        /// 테두리를 따라가는 점들. f = 다른 모양으로 따라가기, 시작점과 방향을 주면 안쪽 구멍도 따라간다
        List<Vector2> Contour(float off, float st, Func<float, float, float> f = null, float sx = 0, float sz = float.NaN, int dir = -1)
        {
            if (f == null) f = MI == 19 ? Maps.TownRim : sd; // 마을은 집을 빼고 바깥 테두리만 따라간다
            Vector3 g(float x, float z) { const float e = .02f; float s = f(x, z); return new Vector3((f(x + e, z) - s) / e, (f(x, z + e) - s) / e, s); }
            float X = sx, Z = float.IsNaN(sz) ? MD.wz + 36 : sz; int guard = 0;
            while (f(X, Z) > off && guard++ < 4000) Z += .05f * dir;
            float x0 = X, z0 = Z; var p = new List<Vector2>();
            for (int i = 0; i < 900; i++)
            {
                p.Add(new Vector2(X, Z)); var q = g(X, Z); float l = Mathf.Max(1e-4f, Hyp(q.x, q.y));
                X -= q.y / l * st; Z += q.x / l * st;
                for (int k = 0; k < 3; k++) { var w = g(X, Z); X -= w.x * (w.z - off); Z -= w.y * (w.z - off); }
                if (i > 3 && Hyp(X - x0, Z - z0) < st * .75f) break;
            }
            return p;
        }
        void Ring(int n, float off, Action<float, float, int> f) { var c = Contour(off, 1); if (c.Count == 0) return; for (int i = 0; i < n; i++) { var v = c[Mathf.FloorToInt((float)i / n * c.Count)]; f(v.x, v.y, i); } }
        void Rail(Vector2 v, Vector2 w, float y, float a, float b, string c, float k = 1)
        {
            var A = new Vector3(v.x, outH(v.x, v.y) + y, v.y); var C = new Vector3(w.x, outH(w.x, w.y) + y, w.y);
            float dx = C.x - A.x, dy = C.y - A.y, dz = C.z - A.z, L = Hyp(dx, dz);
            put("box", M(T((A.x + C.x) / 2, (A.y + C.y) / 2, (A.z + C.z) / 2), RY(Mathf.Atan2(dx, dz)), RX(-Mathf.Atan2(dy, L)), Sc(a, b, Hyp(L, dy) * k)), c);
        }

        void BuildScenery()
        {
            int VM = MD.vb; bk.Clear(); seed = 7 + MI * 131; float wz = MD.wz;
            batching = true;
            int nT = new[] { 140, 170, 110, 110, 100 }[VM];
            for (int i = 0, n = 0; n < nT && i < 4000; i++)
            {
                float x = (R1() - .5f) * 118, z = wz - 4 + (R1() - .5f) * 112, s = sd(x, z);
                if (NoScenery(x, z) || s < 2.8f || sd(x, z - 3) < .8f && s < 7 || sd(x, z - 7) < -1) continue;
                n++; float k = .85f + R1() * .75f;
                bool bl = VM == 1 ? n % 3 == 0 : VM == 2 ? n % 5 == 0 : false;
                if (MI == 16 && n % 5 != 0) { if (!PlaceModel("birch", x, outH(x, z) - .05f, z, 4.3f * k, true, R1() * 6.28f)) Birch(x, z, k * 1.25f, s > 5); continue; } // 자작나무 숲
                if (PlaceModel(bl ? "bloom" : "pine", x, outH(x, z) - .05f, z, (bl ? 3.6f : 3.3f) * k, true, R1() * 6.28f)) continue;
                if (bl) Bloom(x, z, k * 1.15f, VM == 2 ? new[] { "#ffe3c9", "#fff3e4", "#ffd2d8" } : null, s > 5);
                else Tree(x, z, k, s > 5);
            }
            int nR = new[] { 46, 50, 60, 150, 150 }[VM];
            for (int i = 0; i < nR; i++)
            {
                float x = (R1() - .5f) * 84, z = wz + (R1() - .5f) * 84, s = sd(x, z);
                if (s < 1.6f || s > 18 || NoScenery(x, z)) continue;
                float k = .4f + R1() * (VM > 2 ? 1.3f : .7f);
                if (VM == 4 && i % 3 == 0) { if (!PlaceModel("ice", x, outH(x, z) - .05f, z, 1.4f * (k + .4f), true, R1() * 6.28f)) Ice(x, z, k + .4f); }
                else if (i % 2 == 1 || VM > 2) { if (!PlaceModel("rock", x, outH(x, z), z, 2 * k, false, R1() * 6.28f)) Rock(x, z, k); }
                else { if (!PlaceModel("bush", x, outH(x, z), z, 1.6f * (k + .35f), false, R1() * 6.28f)) Bush(x, z, k + .35f); }
            }
            MoreRocks();
            batching = false; BatchFlush();
            // 테두리: 맵 1~3은 울타리, 맵 4~5는 말뚝과 밧줄
            var ps = MD.drop.y > 0 ? new List<Vector2>() : Contour(.4f, VM > 2 ? 1.6f : 2); // 낭떠러지 맵의 밧줄은 MoreScenery에서
            for (int i = 0; i < ps.Count; i++)
            {
                var v = ps[i]; var w = ps[(i + 1) % ps.Count]; float h = outH(v.x, v.y);
                if ((w - v).magnitude > 4 || MI == 14 && Maps.DenD(v.x, v.y) < 2.7f || MI == 18 && (Mathf.Abs(v.y - Maps.RAIL) < 1.9f || (v.y - Maps.RAIL) * (w.y - Maps.RAIL) < 0) || MI == 7 && InCave(v.x * .97f + Maps.CAVE.x * .03f, v.y * .97f + Maps.CAVE.y * .03f)) continue; // 동굴 안은 바위벽이라 울타리가 없다
                if (VM < 3)
                {
                    put("cyl", M(T(v.x, h, v.y), Sc(.085f, .72f, .085f)), "#a87c55"); put("low", M(T(v.x, h + .74f, v.y), Sc(.13f, .08f, .13f)), SN);
                    Rail(v, w, .34f, .05f, .075f, "#bb8d62"); Rail(v, w, .58f, .05f, .075f, "#bb8d62"); Rail(v, w, .63f, .07f, .04f, SN, .8f);
                }
                else if (i % 2 == 0)
                {
                    if (!Stake(v.x, h, v.y, 1.05f, i)) { put("cyl", M(T(v.x, h, v.y), Sc(.06f, .95f, .06f)), VM == 4 ? "#8fa6c4" : "#8b6a4c"); put("low", M(T(v.x, h + .97f, v.y), Sc(.1f, .07f, .1f)), VM == 4 ? "#9fe8ff" : SN); }
                    var w2 = ps[(i + 2) % ps.Count]; if ((w2 - v).magnitude < 6) Rail(v, w2, .68f, .035f, .035f, "#c9a878");
                }
                else if (VM == 4 && i % 3 == 1) Ice(v.x, v.y, .45f); else Rock(v.x, v.y, .42f + R1() * .25f);
            }
            if (MI == 0) { Cabin(-10, -25, .12f, "#b98258", "#7d4c2b"); Cabin(12, -26, -.2f, "#c9785e", "#8a4636", .9f); Pond(25, -8, 4); Ring(14, 1, (x, z, i) => { if (i % 2 == 1) Post(x, z); }); }
            if (MI == 1) { Cabin(-17, -26, .2f, "#8fa58a", "#5b4632"); Ring(16, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); }); }
            if (MI == 2)
            {
                Cabin(-16, -27, .2f, "#e2a78a", "#8a5a44"); Cabin(-4, -28, 0, "#9db4cf", "#5a6b86"); Cabin(9, -28, -.1f, "#e8c47e", "#8a6434"); Cabin(21, -25, -.35f, "#c98a9c", "#7a4a5c");
                Pond(-27, 6, 4.5f); Ring(14, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); });
                float wx = 27, wz2 = -13, hh = outH(wx, wz2); put("tap", M(T(wx, hh - .2f, wz2), Sc(1.5f, 5, 1.5f)), "#f4ead8"); put("cone", M(T(wx, hh + 4.7f, wz2), Sc(1.4f, 1.5f, 1.4f)), "#c9584a"); put("mid", M(T(wx, hh + 5.5f, wz2), Sc(.9f, .5f, .9f)), SN);
                put("box", M(T(wx, hh + 1, wz2 + 1.4f), Sc(.8f, 1.6f, .1f)), "#8a5a44");
                for (int i = 0; i < 4; i++) put("box", M(T(wx, hh + 4.3f, wz2 + 1.45f), RZ(i * Mathf.PI / 2 + .4f), T(0, 1.6f, 0), Sc(.55f, 2.6f, .06f)), "#fff8ea");
            }
            if (MI == 3)
            {
                Ring(26, 1.4f, (x, z, i) => { if (i % 3 == 0) Post(x, z); });
                Cabin(32, 12, -.8f, "#8f96a8", "#4d566b", .9f);
                float x0 = -30, z0 = -16, h0 = outH(x0, z0);
                for (int i = 0; i < 9; i++) { put("tap", M(T(x0 - 3 + i * .75f, h0 - .3f, z0 + Mathf.Sin(i) * .4f), Sc(.6f, 4.2f + Mathf.Sin(i * 2) * 1.2f, .5f)), new[] { "#bfe3f7", "#a5d4f0", "#d4efff" }[i % 3]); put("mid", M(T(x0 - 3 + i * .75f, h0 + 3.9f + Mathf.Sin(i * 2) * 1.2f, z0), Sc(.75f, .4f, .7f)), SN); }
                foreach (var p in new[] { new Vector2(-8, 10), new Vector2(8, 9.5f), new Vector2(2, -11), new Vector2(-14, -10) })
                {
                    float hh = outH(p.x, p.y);
                    for (int i = 0; i < 5; i++) { put("low", M(T(p.x + (i - 2) * 1.2f, hh + .8f, p.y + (R1() - .5f)), RY(i), Sc(1.1f, 1.3f + R1() * .6f, .9f)), new[] { "#8a94ab", "#79839b" }[i % 2]); put("mid", M(T(p.x + (i - 2) * 1.2f, hh + 1.9f, p.y), Sc(.95f, .35f, .75f)), SN); }
                }
            }
            if (MI == 4)
            {
                Ring(34, 1.3f, (x, z, i) => { if (i % 4 == 0) Post(x, z); else if (i % 4 == 2) Ice(x, z, 1.5f); });
                foreach (var p in new[] { new Vector2(-24, -12), new Vector2(25, -24), new Vector2(-22, -36), new Vector2(22, -42) }) { Ice(p.x, p.y, 3.4f); Ice(p.x + 1.4f, p.y + .8f, 2.2f); }
                foreach (var q in new[] { -14.5f, -24f, -33.5f }) foreach (var e in new[] { -1f, 1f }) { float x = 0; int guard = 0; while (sd(x, q) < -1 && guard++ < 200) x += e * .2f; Post(x, q); }
            }
            MoreScenery(); BatchFlush();
            bk.Make("풍경", mapRoot);
        }

        // ───────── 모닥불 광장과 상점 ─────────
        void BuildCamp()
        {
            bk.Clear();
            float fx0 = B.FIRE.x, fz0 = B.FIRE.y;
            bool fb = PlaceModel("firebase", fx0, 0, fz0, 1.45f, false); // 불꽃 없는 받침 (불은 코드로)
            if (!fb && !PlaceModel("campfire", fx0, 0, fz0, 1.5f, false))
            for (int i = 0; i < 11; i++) { float a = i / 11f * 2 * Mathf.PI; put("low", M(T(fx0 + Mathf.Cos(a) * .62f, .08f, fz0 + Mathf.Sin(a) * .62f), RY(a), Sc(.17f, .14f, .15f)), i % 2 == 1 ? "#8b8f9c" : "#a3a4ad"); }
            if (!fb && LoadModel("campfire") == null) for (int i = 0; i < 5; i++) { float a = i / 5f * 2 * Mathf.PI; put("cyl", M(T(fx0 + Mathf.Cos(a) * .4f, .06f, fz0 + Mathf.Sin(a) * .4f), RY(-a), RZ(.95f), Sc(.07f, .62f, .07f)), "#74492c"); }
            foreach (var p in new[] { new Vector3(-2.7f, .5f, .1f), new Vector3(-.9f, -2.1f, 1.45f) })
            {
                put("cyl", M(T(p.x, .2f, p.y - .6f), RY(p.z), RX(Mathf.PI / 2), Sc(.2f, 1.3f, .2f)), "#8b5e3c");
                put("low", M(T(p.x + Mathf.Sin(p.z) * .6f, .37f, p.y - .6f + Mathf.Cos(p.z) * .6f), RY(p.z), Sc(.16f, .07f, .5f)), SN);
            }
            { long sv = seed; if (!PlaceModel("decotree", B.DECO.x, outH(B.DECO.x, B.DECO.y), B.DECO.y, 3.4f * B.DECOK, true)) Tree(B.DECO.x, B.DECO.y, B.DECOK, false); seed = sv; }
            // 상점
            float sx = B.SHOP.x, sz = B.SHOP.y;
            Matrix4x4 at(float x, float y, float z, params Matrix4x4[] m) { var r = T(sx + x, y, sz + z); foreach (var mm in m) r = r * mm; return r; }
            if (!PlaceModel("shop", sx, 0, sz - .1f, 3.4f, false))
            {
            const string wd = "#a96f42", dk = "#7d4c2b", lt = "#d59c62";
            put("box", at(0, .06f, 0, Sc(3.3f, .12f, 2)), dk); put("box", at(0, 1.05f, -.85f, Sc(3, 2, .12f)), wd);
            foreach (var s in new[] { -1f, 1f }) { put("box", at(1.45f * s, 1.05f, -.35f, Sc(.12f, 2, 1)), wd); put("box", at(1.48f * s, 1.05f, .72f, Sc(.14f, 2, .14f)), dk); }
            put("box", at(0, .45f, .6f, Sc(3, .75f, .4f)), lt);
            for (int i = 0; i < 7; i++) put("box", at(-1.2f + i * .4f, .45f, .81f, Sc(.03f, .7f, .02f)), wd);
            put("box", at(0, .86f, .64f, Sc(3.2f, .08f, .62f)), dk); put("box", at(0, 1.42f, -.65f, Sc(2.8f, .06f, .34f)), dk);
            for (int i = 0; i < 8; i++) { float x = -1.4f + i * .4f; put("box", at(x, 1.78f, 1.02f, RX(.5f), Sc(.4f, .05f, .85f)), i % 2 == 1 ? "#fff4df" : "#5f97d4"); put("sph", at(x, 1.58f, 1.38f, Sc(.2f, .1f, .05f)), i % 2 == 1 ? "#fff4df" : "#5f97d4"); }
            foreach (var s in new[] { -1f, 1f }) put("box", at(0, 2.42f, -.1f + s * .58f, RX(s * .55f), Sc(3.5f, .12f, 1.45f)), dk);
            foreach (var s in new[] { -1f, 1f }) put("box", at(0, 2.53f, -.1f + s * .57f, RX(s * .55f), Sc(3.6f, .17f, 1.4f)), SN);
            for (int i = 0; i < 9; i++) put("low", at(-1.65f + i * .41f, 2.84f, -.1f, Sc(.32f, .15f, .3f)), SN);
            for (int i = 0; i < 10; i++) put("low", at(-1.7f + i * .378f, 2.22f, 1.06f, Sc(.23f, .12f + .04f * (i % 3), .13f)), SN);
            string[][] gd = { new[] { "sph", "#e0656c" }, new[] { "box", "#5b8fd6" }, new[] { "sph", "#57ab4c" }, new[] { "cyl", "#d4674b" }, new[] { "sph", "#f7f1e4" }, new[] { "cyl", "#4b9bd0" }, new[] { "sph", "#f2b93d" }, new[] { "sph", "#8f3f5c" } };
            for (int i = 0; i < 8; i++)
            {
                float x = -1.2f + i * .34f; string g = gd[i][0];
                put(g, at(x, g == "sph" ? 1 : g == "box" ? .99f : .9f, .66f, Sc(g == "box" ? .2f : .1f, g == "cyl" ? .2f : g == "box" ? .18f : .1f, g == "box" ? .2f : .1f)), gd[i][1]);
                put(gd[7 - i][0], at(x, 1.55f, -.62f, Sc(.1f, .13f, .1f)), gd[7 - i][1]);
            }
            foreach (var s in new[] { -1f, 1f }) { put("cyl", at(1.62f * s, 1.5f, .95f, Sc(.1f, .22f, .1f)), "#ffd27a"); put("cone", at(1.62f * s, 1.71f, .95f, Sc(.15f, .12f, .15f)), dk); }
            put("tap", at(2.05f, 0, .5f, Sc(.3f, .6f, .3f)), wd); put("low", at(2.05f, .62f, .5f, Sc(.28f, .1f, .28f)), SN); put("box", at(-2.02f, .24f, .45f, RY(.3f), Sc(.5f, .48f, .5f)), lt);
            }
            bk.Make("모닥불 광장과 상점", mapRoot);
            AddLamp(sx, 1.6f, sz + 1.4f, 3);
            // 불꽃 (움직임)
            var fr = Part.Pivot(mapRoot, "불꽃", new Vector3(fx0, .24f, fz0));
            for (int i = 0; i < 5; i++) flames.Add(Part.Add(fr, "cone", i == 0 ? "#ffc13b" : "#ff7a1f", Vector3.zero, Vector3.one));
            GlowFlames();
            BuildShopLights();
        }

        void DrawFire(float t)
        {
            // 0 = 큰 겉불, 1 = 중간 불, 2 = 노란 속불, 3·4 = 옆에서 날름거리는 작은 불
            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i]; if (!f) continue;
                float ph = t * (i < 3 ? 7.5f : 9.5f) + i * 1.7f;
                float squash = 1 + Mathf.Sin(ph) * .09f + Mathf.Sin(ph * 2.3f) * .04f; // 통통 튀듯 늘었다 줄었다
                float k = (i == 0 ? .62f : i == 1 ? .48f : i == 2 ? .3f : .24f) * (B.campfireK);
                float h = (i == 0 ? 1.05f : i == 1 ? .85f : i == 2 ? .58f : .5f) * B.campfireK;
                float side = i < 3 ? 0 : (i == 3 ? -1 : 1);
                f.localPosition = new Vector3(side * .2f * B.campfireK + Mathf.Sin(ph * .7f) * .015f, i == 2 ? .02f : 0, (i < 3 ? -.06f + i * .08f : .04f)); // 속불일수록 카메라 쪽 앞으로 → 겹이 보임
                f.localRotation = Quaternion.Euler(Mathf.Sin(ph * .8f) * 4, 0, Mathf.Sin(ph * .6f + i) * (i < 3 ? 5 : 14) - side * 16);
                f.localScale = new Vector3(k / squash, h * squash, k / squash);
            }
            if (SparkOn()) { if (Rnd < Time.deltaTime * 13) { float fa = Rnd * 6.283f; Spark(Rnd < .4f ? STAR : DOT, J2U(B.FIRE.x + Mathf.Cos(fa) * .22f, outH(B.FIRE.x, B.FIRE.y) + .5f + Rnd * .3f, B.FIRE.y + Mathf.Sin(fa) * .22f), new Vector3((Rnd - .5f) * .7f, 1.1f + Rnd * 1.1f, (Rnd - .5f) * .5f), .045f + Rnd * .06f, 1 + Rnd * .9f, Rnd < .5f ? FIREC : STARC[0], -.25f, 7 + Rnd * 8); } }
            else if (Rnd < .4f) Puff(B.FIRE.x + (Rnd - .5f) * .3f, .5f, B.FIRE.y + (Rnd - .5f) * .3f, 1, PFire, .2f, 1.8f, .03f, .8f);
        }

        // ───────── 붙일 물건 ─────────
        readonly Dictionary<string, (Mesh, Material[])> objCache = new Dictionary<string, (Mesh, Material[])>();
        public GameObject MakeObjVisual(string t, Transform parent)
        {
            if (!objCache.TryGetValue(t, out var c))
            {
                var keep = bk; bk = new Baker(); long sv = seed; seed = 99 + (t.Length * 131 + t[0] * 7) % 1000;
                BakeObj(t);
                var me = bk.Build(out var mats); c = (me, mats); objCache[t] = c;
                bk = keep; seed = sv;
            }
            var mgo = ObjModel(t, parent, c.Item1);
            if (mgo != null) return mgo;
            var go = new GameObject(TY.D.ContainsKey(t) ? TY.D[t].n : t);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = c.Item1;
            go.AddComponent<MeshRenderer>().sharedMaterials = c.Item2;
            return go;
        }
        void Spot(float cx0, float cy, float cz0, float a, float b, float c, float dx, float dy, float dz, float r, string col)
        {
            var d = new Vector3(dx, dy, dz).normalized; var n = new Vector3(d.x / a, d.y / b, d.z / c).normalized;
            put("low", M(T(cx0 + a * d.x, cy + b * d.y, cz0 + c * d.z), UpTo(n), Sc(r, r * .28f, r)), col);
        }
        void Shroom(float k, string c)
        {
            put("rnd", M(T(0, .05f * k, 0), Sc(.11f * k, .08f * k, .11f * k)), "#fff1dc"); put("tap", Sc(.09f * k, .32f * k, .09f * k), "#fff1dc");
            put("cyl", M(T(0, .28f * k, 0), Sc(.235f * k, .03f * k, .235f * k)), "#f0d2b0"); put("dome", M(T(0, .29f * k, 0), Sc(.26f * k, .22f * k, .26f * k)), c);
            foreach (var s in new[] { new Vector4(0, 1, 0, .06f), new Vector4(.8f, .55f, 0, .05f), new Vector4(-.5f, .6f, .6f, .045f), new Vector4(-.4f, .55f, -.7f, .05f), new Vector4(.3f, .5f, .85f, .04f), new Vector4(.45f, .6f, -.7f, .04f), new Vector4(-.9f, .4f, 0, .04f) })
                Spot(0, .29f * k, 0, .26f * k, .22f * k, .26f * k, s.x, s.y, s.z, s.w * k, "#fffaf0");
        }
        public void MiniMan(Matrix4x4 m, float k, string col, bool zz = false)
        {
            m = m * Sc(k);
            put("sph", M(m, T(0, .45f, 0), Sc(.5f)), "#f4f7ff"); put("sph", M(m, T(0, 1.12f, 0), Sc(.34f)), "#f4f7ff"); put("cyl", M(m, T(0, .84f, 0), Sc(.33f, .1f, .33f)), col);
            foreach (var s in new[] { -1f, 1f }) put("low", M(m, T(.12f * s, 1.18f, .3f), Sc(.045f, zz ? .012f : .055f, .03f)), "#2c2630");
            put("cone", M(m, T(0, 1.1f, .3f), RX(Mathf.PI / 2), Sc(.05f, .24f, .05f)), "#f08a2c");
            put("sph", M(m, T(0, 1.42f, -.03f), Sc(.27f, .17f, .27f)), col); put("low", M(m, T(0, 1.6f, -.03f), Sc(.09f)), "#fff4df");
        }
        void StarD(Matrix4x4 m)
        {
            for (int i = 0; i < 5; i++) put("cone", M(m, RZ(i * 1.2566f), Sc(.36f, 1, .2f)), "#ffd84a");
            put("sph", M(m, Sc(.42f, .42f, .25f)), "#ffe58a");
        }
        void BakeObj(string t)
        {
            int VM = MD.vb;
            switch (t)
            {
                case "coin":
                    put("cyl2", M(T(0, -.01f, 0), Sc(.2f, .075f, .2f)), "#e3910f"); put("cyl2", M(T(0, -.015f, 0), Sc(.165f, .095f, .165f)), "#ffd23f");
                    for (int i = 0; i < 5; i++) put("cone", M(T(0, .082f, 0), RY(i * 1.2566f), RX(Mathf.PI / 2), Sc(.045f, .1f, .012f)), "#f2a516");
                    put("box", M(T(-.08f, .07f, .07f), RY(.8f), Sc(.025f, .01f, .09f)), "#fffbe8"); break;
                case "cone":
                    put("rnd", M(T(0, .18f, 0), Sc(.1f, .16f, .1f)), "#6a3d22");
                    { string[] C = { "#a8683a", "#c07e46", "#93572f" }; for (int i = 0; i < 6; i++) { float tt2 = i / 5f, y = .05f + tt2 * .26f, r = .04f + Mathf.Sin(.3f + tt2 * 2.5f) * .095f; int n = i > 4 ? 5 : 7; for (int j = 0; j < n; j++) { float a = j / (float)n * 6.283f + i * .45f; put("low", M(T(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), RY(-a), RZ(-.35f), Sc(.06f, .032f, .05f)), C[(i + j) % 3]); } } }
                    put("rnd", M(T(0, .33f, 0), Sc(.075f, .04f, .075f)), "#f6f9ff"); put("cyl", M(T(0, .33f, 0), RZ(.3f), Sc(.013f, .07f, .013f)), "#5a3a22"); break;
                case "acorn":
                    put("rnd", M(T(0, .15f, 0), Sc(.125f, .15f, .125f)), "#d88b3a"); put("cone", M(T(0, .03f, 0), RX(Mathf.PI), Sc(.03f, .04f, .03f)), "#7a4a22");
                    put("rnd", M(T(0, .245f, 0), Sc(.148f, .085f, .148f)), "#7c4c24");
                    for (int i = 0; i < 14; i++) { float a = i * 2.4f; Spot(0, .245f, 0, .148f, .085f, .148f, Mathf.Cos(a), i < 8 ? .15f : .75f, Mathf.Sin(a), .035f, "#94602f"); }
                    put("cyl", M(T(0, .31f, 0), RZ(-.4f), Sc(.022f, .085f, .022f)), "#5a361b"); break;
                case "mush": Shroom(1.15f, "#e0483e"); break;
                case "mush2": Shroom(2.5f, "#e0483e"); put("mid", M(T(0, 1.24f, 0), Sc(.38f, .1f, .38f)), SN); break;
                case "orn":
                    { string c = new[] { "#e0483e", "#4b9bd0", "#57ab4c", "#f2b93d", "#a77fe0" }[VM]; put("rnd", M(T(0, .19f, 0), Sc(.18f)), c); put("cyl2", M(T(0, .18f, 0), Sc(.185f, .035f, .185f)), "#fff4df"); put("cyl2", M(T(0, .24f, 0), Sc(.17f, .018f, .17f)), "#fff4df"); put("tiny", M(T(-.07f, .27f, .12f), Sc(.04f, .05f, .03f)), "#ffffff"); put("cyl", M(T(0, .34f, 0), Sc(.05f, .06f, .05f)), "#f0c24a"); }
                    break;
                case "glv":
                    put("rnd", M(T(0, .13f, .05f), Sc(.15f, .1f, .2f)), "#e86a72"); put("rnd", M(T(.15f, .12f, -.02f), RY(.6f), Sc(.065f, .065f, .11f)), "#e86a72");
                    for (int i = 0; i < 3; i++) put("box", M(T(0, .2f, .12f - i * .08f), Sc(.2f, .012f, .03f)), "#fff4df");
                    put("rnd", M(T(0, .13f, -.17f), Sc(.17f, .13f, .07f)), "#fffaf2"); break;
                case "candy":
                    for (int i = 0; i < 8; i++) put("cyl2", M(T(0, i * .068f, 0), RY(i * .4f), Sc(.048f, .07f, .048f)), i % 2 == 1 ? "#fffaf4" : "#e8413c");
                    for (int i = 0; i < 9; i++) { float a = i / 8f * Mathf.PI; put("mid", M(T(.11f - Mathf.Cos(a) * .11f, .56f + Mathf.Sin(a) * .11f, 0), Sc(.055f)), i % 2 == 1 ? "#e8413c" : "#fffaf4"); }
                    foreach (var e in new[] { -1f, 1f }) put("rnd", M(T(.05f * e, .42f, .03f), RZ(-.9f * e), Sc(.06f, .035f, .03f)), "#57ab4c"); break;
                case "star":
                    for (int i = 0; i < 5; i++) put("rnd", M(T(0, .3f, 0), RZ(i * 1.2566f), T(0, .13f, 0), Sc(.075f, .14f, .065f)), "#ffd84a");
                    put("rnd", M(T(0, .3f, 0), Sc(.13f, .13f, .085f)), "#ffe27a");
                    foreach (var e in new[] { -1f, 1f }) { put("tiny", M(T(.045f * e, .32f, .08f), Sc(.018f, .026f, .01f)), "#4a3020"); put("tiny", M(T(.085f * e, .285f, .074f), Sc(.024f, .014f, .01f)), "#ff9a86"); }
                    break;
                case "duck":
                    put("rnd", M(T(0, .17f, 0), Sc(.21f, .16f, .27f)), "#ffd23f"); put("rnd", M(T(0, .42f, .12f), Sc(.15f)), "#ffd23f"); put("rnd", M(T(0, .28f, -.24f), RX(.7f), Sc(.07f, .05f, .11f)), "#ffd23f");
                    foreach (var e in new[] { -1f, 1f }) { put("rnd", M(T(.19f * e, .2f, -.01f), RZ(.3f * e), Sc(.05f, .1f, .16f)), "#ffc31a"); put("rnd", M(T(.06f * e, .46f, .25f), Sc(.024f, .032f, .016f)), "#2c2630"); }
                    put("rnd", M(T(0, .39f, .27f), Sc(.085f, .032f, .09f)), "#f5862a"); break;
                case "shovel":
                    { var q = M(T(0, .2f, 0), RX(-.5f)); put("cyl", M(q, Sc(.035f, .95f, .035f)), "#b57f49"); put("box", M(q, T(0, .97f, 0), Sc(.24f, .06f, .06f)), "#8a5c35"); put("box", M(q, T(0, -.06f, 0), Sc(.42f, .42f, .05f)), "#4b9bd0"); }
                    break;
                case "gift":
                    { string c = new[] { "#57ab4c", "#a77fe0", "#e0656c", "#4b9bd0", "#6a7fe0" }[VM]; put("box", M(T(0, .25f, 0), Sc(.5f)), c); put("box", M(T(0, .51f, 0), Sc(.54f, .05f, .54f)), c); put("box", M(T(0, .26f, 0), Sc(.52f, .52f, .11f)), "#ffd23f"); put("box", M(T(0, .26f, 0), Sc(.11f, .52f, .52f)), "#ffd23f"); foreach (var e in new[] { -1f, 1f }) put("rnd", M(T(.11f * e, .6f, 0), RZ(-.55f * e), Sc(.13f, .075f, .06f)), "#ffd23f"); put("rnd", M(T(0, .57f, 0), Sc(.055f)), "#f2b93d"); }
                    break;
                case "mini": MiniMan(Matrix4x4.identity, .72f, new[] { "#e0483e", "#57ab4c", "#f2b93d", "#5b8fd6", "#b07fe0" }[VM]); break;
                case "bench":
                    for (int i = 0; i < 3; i++) put("box", M(T(0, .42f, -.16f + i * .17f), Sc(1.4f, .06f, .14f)), "#b57f49");
                    for (int i = 0; i < 2; i++) put("box", M(T(0, .62f + i * .2f, -.27f), RX(-.12f), Sc(1.4f, .14f, .05f)), "#c98f58");
                    foreach (var e in new[] { -1f, 1f }) { put("box", M(T(.58f * e, .2f, 0), Sc(.07f, .42f, .4f)), "#59616c"); put("box", M(T(.58f * e, .62f, -.3f), Sc(.07f, .5f, .05f)), "#59616c"); }
                    put("mid", M(T(0, .48f, 0), Sc(.6f, .08f, .2f)), SN); break;
                case "tree": Tree(0, 0, 1, false, 0); break;
                case "bloom": Bloom(0, 0, 1, VM == 2 ? new[] { "#ffe3c9", "#fff3e4", "#ffd2d8" } : VM == 4 ? new[] { "#d6e4ff", "#ecebff", "#c9f0ff" } : null, false, 0); break;
                case "birch": Birch(0, 0, 1, false, 0); break;
                case "bush": Bush(0, 0, 1, 0); break;
                case "rock": Rock(0, 0, 1, 0); break;
                case "ice": Ice(0, 0, 1, 0); break;
                case "drift": { float k = .75f, a = R1() * 6; put("mid", M(T(0, .06f, 0), RY(a), Sc(1.1f * k, .34f * k, .62f * k)), SN); put("mid", M(T(Mathf.Cos(a) * .6f * k, .04f, -Mathf.Sin(a) * .6f * k), RY(a), Sc(.7f * k, .24f * k, .5f * k)), SN); } break;
                case "stump":
                    put("cyl2", Sc(.38f, .5f, .38f), "#8b5a3a");
                    for (int i = 0; i < 8; i++) { float a = i * .785f; put("box", M(T(Mathf.Cos(a) * .375f, .25f, Mathf.Sin(a) * .375f), RY(-a), Sc(.03f, .45f, .1f)), "#744a2e"); }
                    put("cyl2", M(T(0, .5f, 0), Sc(.35f, .012f, .35f)), "#e9c58f"); put("cyl2", M(T(0, .505f, 0), Sc(.24f, .012f, .24f)), "#d4a86e"); put("mid", M(T(.08f, .56f, -.05f), Sc(.26f, .1f, .24f)), SN);
                    put("tap", M(T(.33f, .18f, .18f), Sc(.035f, .1f, .035f)), "#fff1dc"); put("dome", M(T(.33f, .27f, .18f), Sc(.08f, .065f, .08f)), "#e8473f"); break;
                case "sled":
                    { Matrix4x4 q(float X, float Y, float Z, params Matrix4x4[] m) { var r = T(X, Y + .2f, Z); foreach (var mm in m) r = r * mm; return r; }
                        foreach (var e in new[] { -1f, 1f }) { put("box", q(0, .06f, .28f * e, Sc(1.5f, .06f, .06f)), "#8a4636"); put("box", q(.8f, .16f, .28f * e, RZ(.8f), Sc(.34f, .06f, .06f)), "#8a4636"); }
                        for (int i = 0; i < 3; i++) put("box", q(0, .25f, (i - 1) * .24f, Sc(1.3f, .06f, .2f)), "#e0584e"); }
                    break;
                case "sign":
                    put("cyl", Sc(.06f, 1.15f, .06f), "#8b5e3c"); put("box", M(T(0, 1, .05f), Sc(1, .36f, .07f)), "#c99a63");
                    put("cone", M(T(0, 1, .05f), T(.5f, 0, 0), RZ(-Mathf.PI / 2), Sc(.25f, .26f, .04f)), "#c99a63"); put("mid", M(T(0, 1.22f, .05f), Sc(.5f, .07f, .12f)), SN); break;
                default: put("sph", Sc(.2f), "#ffffff"); break;
            }
        }

        Ob AddOb(string t, float x, float z, float k = 1)
        {
            var q = TY.D[t]; var o = new Ob { i = OB.Count, t = t, x = x, z = z, ox = x, oz = z, k = k, a = R1() * 6.283f, r = q.r * k, need = q.need * k };
            OB.Add(o); o.tr = MakeObjVisual(t, mapRoot).transform; PlaceOb(o); return o;
        }
        void PlaceOb(Ob o)
        {
            if (o.s != 0) { if (o.tr) { Destroy(o.tr.gameObject); o.tr = null; } return; }
            if (!o.tr) return;
            o.tr.SetParent(mapRoot, false); o.sn = -1;
            o.tr.localPosition = new Vector3(o.x, outH(o.x, o.z), o.z); o.tr.localRotation = Quaternion.Euler(0, o.a * Mathf.Rad2Deg, 0); o.tr.localScale = Vector3.one * o.k;
        }
        bool Free(float x, float z, float r)
        {
            if (sd(x, z) >= -r || Hyp(x, z) <= B.CAMP + r + 1) return false;
            if (MD.avoid != null && MD.avoid(x, z)) return false;
            if (MD.drop.y > 0 || MI == 7) { if (Narrow(x, z) || sd(x, z) > -r - .25f) return false; }
            if (MD.cliff)
            {
                if (Steep(x, z) || Steep(x + r, z) || Steep(x - r, z) || Steep(x, z + r) || Steep(x, z - r)) return false;
                foreach (var l in MD.lad) if (Hyp(x - l.x, z - l.y) < 2.6f) return false;
            }
            return true;
        }

        void BuildObjects()
        {
            seed = 99 + MI * 57; float wz = MD.wz;
            var trees = new List<Vector2>();
            if (MI == 1) for (int i = 0; i < 900 && trees.Count < 34; i++)
                {
                    float x = (R1() - .5f) * 44, z = (R1() - .5f) * 38;
                    if (!Free(x, z, 1.6f)) continue; bool bad = false; foreach (var t in trees) if ((t - new Vector2(x, z)).magnitude < 3.1f) { bad = true; break; }
                    if (bad) continue; float k = .72f + R1() * .36f; trees.Add(new Vector2(x, z)); AddOb(trees.Count % 3 != 2 ? "tree" : "bloom", x, z, k);
                }
            if (MI == 2) foreach (var p in new[] { new Vector3(-10, -13, .8f), new Vector3(-8.2f, -14.6f, .6f), new Vector3(13, 12, .8f), new Vector3(14.8f, 13, .65f), new Vector3(-14.5f, 5.4f, .6f), new Vector3(9.4f, -12.8f, .6f), new Vector3(-3, -16, .7f), new Vector3(3, 16, .7f), new Vector3(17, 3, .6f), new Vector3(-18, -3, .7f) })
                    AddOb(p.z > .64f ? "bloom" : "bush", p.x, p.y, p.z > .64f ? p.z * 1.2f : p.z * 1.3f);
            if (MI == 3) for (int i = 0, n = 0; i < 600 && n < 22; i++) { float x = (R1() - .5f) * 54, z = (R1() - .5f) * 54, s = sd(x, z); if (s > -.6f || s < -2.4f || Hyp(x, z) < 9) continue; n++; AddOb("rock", x, z, .45f + R1() * .4f); }
            if (MI == 4)
            {
                for (int i = 0, n = 0; i < 500 && n < 16; i++) { float x = (R1() - .5f) * 22, z = -8 - R1() * 32; if (sd(x, z) > -3.2f || Hyp(x, z) < 9) continue; n++; if (n % 3 > 0) AddOb("ice", x, z, .7f + R1() * .5f); else AddOb("tree", x, z, .7f + R1() * .2f); }
                for (int i = 0, n = 0; i < 600 && n < 20; i++) { float x = (R1() - .5f) * 30, z = wz + (R1() - .5f) * 62, s = sd(x, z); if (s > -.6f || s < -2.8f || Hyp(x, z) < 8 || Hyp(x - Maps.TOP.x, z - Maps.TOP.y) < 4) continue; n++; if (n % 2 == 1) AddOb("ice", x, z, .7f + R1() * .4f); else AddOb("rock", x, z, .5f + R1() * .3f); }
            }
            foreach (var kv in MD.list)
            {
                string t = kv.Key; var q = TY.D[t]; int n = Mathf.RoundToInt(kv.Value.x); float k0 = kv.Value.y;
                for (int i = 0, m = 0; i < 1500 && m < n; i++)
                {
                    float x = (R1() - .5f) * 58, z = wz + (R1() - .5f) * 60, k = k0 * (q.need > 1.4f ? .85f + R1() * .35f : .92f + R1() * .2f), r = q.r * k;
                    if (!Free(x, z, Mathf.Max(.6f, r + .2f))) continue;
                    if (q.need > 1 && Hyp(x, z) < B.CAMP + (q.need > 1.6f ? 4.5f : 3)) continue;
                    if (MI == 0 && Hyp(x - B.EGG.x, z - B.EGG.y) < 3) continue;
                    bool bad = false; foreach (var o in OB) if (Hyp(x - o.x, z - o.z) < r + o.r + .55f) { bad = true; break; }
                    if (bad) continue;
                    AddOb(t, x, z, k); m++;
                }
            }
        }

        // ───────── 마을 꾸미기: 모은 장식이 광장 트리와 마을에 놓인다 ─────────
        static readonly Dictionary<string, Vector2> VPOS = new Dictionary<string, Vector2> {
            ["bench"] = new Vector2(2.3f, 1.9f), ["wood"] = new Vector2(3.5f, 1.8f), ["man"] = new Vector2(1.4f, 3.9f), ["gift"] = new Vector2(-3.3f, 2.7f), ["h1"] = new Vector2(-3.0f, -3.4f),
            ["h2"] = new Vector2(4.1f, .2f), ["h3"] = new Vector2(-4.3f, .2f), ["mail"] = new Vector2(-1.6f, -3.9f), ["sign"] = new Vector2(-.6f, 4.8f), ["sled"] = new Vector2(3.3f, 3.5f),
            ["birdh"] = new Vector2(-1.9f, 3.9f), ["fountain"] = new Vector2(1.0f, 2.5f), ["family"] = new Vector2(2.6f, -.5f) };
        static readonly Dictionary<string, float> VR = new Dictionary<string, float> { ["h1"] = 1.05f, ["h2"] = 1.05f, ["h3"] = 1.05f, ["bench"] = .8f, ["fountain"] = .75f, ["family"] = .6f };
        string onlyK; int onlyIx = -1; // 새로 얻은 장식 하나만 놓을 때 쓴다
        bool PlOn(string id) { if (onlyIx >= 0 && id != onlyK) return false; var d = Dex.All.Find(e => e.t == "v" && e.k == id); if (d == null) return false; int ix = Dex.Index(d.r, d.i); return S.dex[ix] > 0 && !S.hid[ix]; }
        public int DexN { get { int n = 0; foreach (var v in S.dex) if (v > 0) n++; return n; } }
        public string VillageLevel
        {
            get
            {
                int n = 0; foreach (var d in Dex.All) if (d.t == "v" && S.dex[Dex.Index(d.r, d.i)] > 0) n++;
                string[] L = { "빈 광장", "작은 쉼터", "반짝이는 캠프", "작은 마을", "눈꽃 마을", "눈꽃 마을 축제" };
                return L[n >= 30 ? 5 : n >= 20 ? 4 : n >= 10 ? 3 : n >= 4 ? 2 : n >= 1 ? 1 : 0];
            }
        }
        static List<Vector3> dspot;
        static List<Vector3> DSpot
        {
            get
            {
                if (dspot != null) return dspot;
                var L = new List<Vector3>(); float k = B.DECOK; int[] ns = { 8, 7, 5, 4 };
                for (int t = 0; t < 4; t++) { float w = (1.26f - t * .28f) * k * .93f, y = (.8f + t * .55f) * k; for (int j = 0; j < ns[t]; j++) { float a = j * 6.283f / ns[t] + t * .55f + .3f; L.Add(new Vector3(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w)); } }
                dspot = new List<Vector3>(); for (int i = 0; i < L.Count; i++) dspot.Add(L[(i * 7) % L.Count]);
                return dspot;
            }
        }

        struct VModT { public string k; public Vector2 p; public float s, a; public bool h; }
        readonly List<VModT> vMods = new List<VModT>();
        /// 마을 장식을 트리포 모델로 놓는다 (모델이 없으면 false → 코드 모양으로 그림)
        bool VMod(string k, Vector2 p, float size, bool byH, float yaw)
        {
            if (LoadModel(k) == null) return false;
            vMods.Add(new VModT { k = k, p = p, s = size, h = byH, a = yaw });
            if (size > .8f) villageBlock.Add(new Vector3(p.x, p.y, size * .42f)); // 걸어서 뚫고 지나가지 않게
            return true;
        }

        /// 새 장식 하나를 얻었을 때: 광장을 통째로 다시 만들지 않고 그것만 놓는다 (다시 만들면 화면이 멈칫한다)
        void AddVillage(int ix, string k)
        {
            if (!villageRoot || k == "crown" && PlOn("topper") || k == "alamp" && PlOn("lamp")) { RefreshVillage(); return; } // 더 좋은 것으로 바뀌는 장식만 다시 만든다
            if (k == "topper" && PlOn("crown") || k == "lamp" && PlOn("alamp")) return;
            onlyIx = ix; onlyK = k; try { RefreshVillage(); } finally { onlyIx = -1; onlyK = null; }
            if (mapRoot && (k == "aurora" || k == "tlit")) BuildShopLights();
        }
        public void RefreshVillage()
        {
            if (worldRoot == null) return; bool one = onlyIx >= 0;
            if (!one) DestroyBaked(villageRoot);
            var keep = bk; bk = new Baker(); long sv = seed; seed = 5;
            if (!one) villageBlock.Clear();
            float dx0 = B.DECO.x, dz0 = B.DECO.y, h = outH(dx0, dz0), K = B.DECOK;
            // 트리 장식
            int oi = 0;
            foreach (var d in Dex.All)
            {
                if (d.t != "o") continue;
                int ix = Dex.Index(d.r, d.i); var p = DSpot[oi % DSpot.Count]; oi++;
                if (S.dex[ix] == 0 || S.hid[ix] || one && ix != onlyIx) continue;
                var m = M(T(dx0 + p.x, h + p.y, dz0 + p.z), RY(Mathf.Atan2(p.x, p.z)));
                Orn(m, d.k, d.c);
            }
            void spiral(int n, float turns, float ph, Action<float, float, float, int> f) { for (int i = 0; i < n; i++) { float u = (float)i / n, a = u * 6.283f * turns + ph, w = (1.3f - u * 1.02f) * K, y = h + (.72f + u * 1.9f) * K; f(dx0 + Mathf.Cos(a) * w, y, dz0 + Mathf.Sin(a) * w, i); } }
            if (PlOn("ribbon")) spiral(70, 2.4f, 1.2f, (X, Y, Z, i) => put("sph", M(T(X, Y, Z), Sc(.1f, .05f, .1f)), "#e0483e"));
            if (PlOn("garland")) spiral(80, 3, 3.4f, (X, Y, Z, i) => put("sph", M(T(X, Y, Z), Sc(.045f)), "#f2b93d"));
            if (PlOn("aurora")) spiral(34, 3.6f, .6f, (X, Y, Z, i) => put("tiny", M(T(X, Y, Z), Sc(.07f)), new[] { "#7fe0c4", "#b48af0", "#6ad1ff", "#ff8fae", "#ffd23f" }[i % 5]));
            if (PlOn("tglit")) spiral(36, 5.3f, 2, (X, Y, Z, i) => put("tiny", M(T(X, Y + .05f, Z), Sc(.05f)), "#ffffff"));
            if (PlOn("tlit")) spiral(28, 3.2f, 0, (X, Y, Z, i) => put("tiny", M(T(X, Y, Z), Sc(.06f)), new[] { "#ffd23f", "#6ad1ff", "#ff8fae", "#8be37a" }[i % 4]));
            float top = h + (.84f + 3 * .55f) * K + .72f;
            if (PlOn("crown")) StarD(M(T(dx0, top + .05f, dz0), Sc(.34f))); else if (PlOn("topper")) StarD(M(T(dx0, top, dz0), Sc(.26f)));
            // 마을 장식
            Matrix4x4 A(float x, float z, params Matrix4x4[] m) { var r = T(x, outH(x, z), z); foreach (var mm in m) r = r * mm; return r; }
            float toFire(Vector2 p) => Mathf.Atan2(B.FIRE.x - p.x, B.FIRE.y - p.y);
            void block(string id) { if (VPOS.TryGetValue(id, out var p)) villageBlock.Add(new Vector3(p.x, p.y, VR.TryGetValue(id, out var r) ? r : .5f)); }
            if (PlOn("h1") && !VMod("v_h1", VPOS["h1"], 2.6f, false, toFire(VPOS["h1"]))) { var p = VPOS["h1"]; Cottage(p.x, p.y, toFire(p), "#e9d6c0", "#c76b5a", "#8a5a44"); block("h1"); }
            if (PlOn("h2") && !VMod("v_h2", VPOS["h2"], 2.6f, false, toFire(VPOS["h2"]))) { var p = VPOS["h2"]; Cottage(p.x, p.y, toFire(p), "#dfe8f5", "#5f87c4", "#4a5f86"); block("h2"); }
            if (PlOn("h3") && !VMod("v_h3", VPOS["h3"], 2.6f, false, toFire(VPOS["h3"]))) { var p = VPOS["h3"]; Cottage(p.x, p.y, toFire(p), "#f2ead8", "#58b7a0", "#3f6f66"); block("h3"); }
            if (PlOn("bench") && !VMod("bench", VPOS["bench"], 1.5f, false, toFire(VPOS["bench"]))) { var p = VPOS["bench"]; var m = A(p.x, p.y, RY(toFire(p))); put("box", M(m, T(0, .42f, 0), Sc(1.4f, .08f, .42f)), "#a96f42"); put("box", M(m, T(0, .78f, -.2f), Sc(1.4f, .34f, .07f)), "#a96f42"); foreach (var s in new[] { -1f, 1f }) foreach (var f in new[] { -1f, 1f }) put("cyl", M(m, T(.6f * s, .2f, .15f * f), Sc(.05f, .42f, .05f)), "#7d4c2b"); put("low", M(m, T(-.2f, .48f, 0), Sc(.5f, .05f, .17f)), "#f4f7ff"); block("bench"); }
            if (PlOn("wood") && !VMod("v_wood", VPOS["wood"], 1.1f, false, .9f)) { var p = VPOS["wood"]; var w2 = A(p.x, p.y, RY(.9f)); for (int i = 0; i < 6; i++) { int r = i < 3 ? 0 : i < 5 ? 1 : 2; float o = (i < 3 ? i - 1 : i < 5 ? i - 3.5f : 0) * .2f; put("cyl", M(w2, T(o, .1f + r * .17f, 0), RX(Mathf.PI / 2), Sc(.09f, .5f, .09f)), i % 2 == 1 ? "#8b5e3c" : "#a06c45"); } put("low", M(w2, T(0, .5f, 0), Sc(.3f, .05f, .28f)), "#f4f7ff"); block("wood"); }
            if (PlOn("man") && !VMod("mini", VPOS["man"], 1.0f, true, -.3f)) { var p = VPOS["man"]; var m = A(p.x, p.y, RY(-.3f)); put("sph", M(m, T(0, .36f, 0), Sc(.4f)), "#f4f7ff"); put("sph", M(m, T(0, .86f, 0), Sc(.28f)), "#f4f7ff"); put("sph", M(m, T(0, 1.22f, 0), Sc(.2f)), "#f4f7ff"); put("cyl", M(m, T(0, 1.03f, 0), Sc(.24f, .06f, .24f)), "#7fd6c4"); foreach (var s in new[] { -1f, 1f }) put("sph", M(m, T(.07f * s, 1.27f, .17f), Sc(.025f)), "#2c2630"); put("cone", M(m, T(0, 1.2f, .2f), RX(Mathf.PI / 2), Sc(.04f, .18f, .04f)), "#f08a2c"); put("cyl", M(m, T(0, 1.38f, 0), Sc(.16f, .03f, .16f)), "#34415f"); put("cyl", M(m, T(0, 1.5f, 0), Sc(.1f, .15f, .1f)), "#34415f"); block("man"); }
            if (PlOn("gift")) { var p = VPOS["gift"]; var G = new[] { new Vector3(.95f, .55f, .34f), new Vector3(-.9f, .75f, .3f), new Vector3(.25f, 1.15f, .26f), new Vector3(1.1f, -.35f, .28f), new Vector3(-.4f, 1.05f, .2f) }; string[][] C = { new[] { "#e0483e", "#ffd23f" }, new[] { "#6ad1ff", "#eef3ff" }, new[] { "#8be37a", "#e0483e" }, new[] { "#b48af0", "#ffd23f" }, new[] { "#ffd23f", "#e0483e" } }; for (int i = 0; i < 5; i++) { float kk = G[i].z; var m = A(p.x + G[i].x, p.y + G[i].y, RY(i * .7f), T(0, kk / 2, 0)); put("box", M(m, Sc(kk)), C[i][0]); put("box", M(m, Sc(kk * 1.02f, kk * 1.02f, kk * .2f)), C[i][1]); put("box", M(m, Sc(kk * .2f, kk * 1.02f, kk * 1.02f)), C[i][1]); } }
            if (PlOn("mail") && !VMod("v_mail", VPOS["mail"], 1.1f, true, .5f)) { var p = VPOS["mail"]; var m = A(p.x, p.y, RY(.5f)); put("cyl", M(m, T(0, .4f, 0), Sc(.06f, .8f, .06f)), "#5a4a44"); put("box", M(m, T(0, 1, 0), Sc(.36f, .36f, .5f)), "#e0483e"); put("cyl", M(m, T(0, 1.18f, -.25f), RX(Mathf.PI / 2), Sc(.18f, .5f, .18f)), "#e0483e"); put("low", M(m, T(0, 1.35f, 0), Sc(.2f, .06f, .27f)), "#f4f7ff"); block("mail"); }
            if (PlOn("sign") && !VMod("sign", VPOS["sign"], 1.6f, true, .1f)) { var p = VPOS["sign"]; var g = A(p.x, p.y, RY(.1f)); foreach (var s in new[] { -1f, 1f }) put("cyl", M(g, T(.55f * s, 0, 0), Sc(.05f, 1.15f, .05f)), "#7d4c2b"); put("box", M(g, T(0, .95f, 0), Sc(1.35f, .42f, .07f)), "#a96f42"); put("box", M(g, T(0, .95f, .04f), Sc(1.2f, .3f, .02f)), "#c99a63"); put("low", M(g, T(0, 1.2f, 0), Sc(.7f, .06f, .08f)), "#f4f7ff"); block("sign"); }
            if (PlOn("sled") && !VMod("sled", VPOS["sled"], 1.3f, false, -.6f)) { var p = VPOS["sled"]; var m = A(p.x, p.y, RY(-.6f)); foreach (var s in new[] { -1f, 1f }) put("box", M(m, T(.28f * s, .05f, 0), Sc(.05f, .05f, 1.1f)), "#8a5a34"); put("box", M(m, T(0, .27f, -.05f), Sc(.66f, .06f, .9f)), "#e0483e"); put("box", M(m, T(0, .45f, -.5f), Sc(.66f, .3f, .05f)), "#e0483e"); }
            if (PlOn("birdh") && !VMod("v_birdh", VPOS["birdh"], 1.5f, true, .5f)) { var p = VPOS["birdh"]; var m = A(p.x, p.y, RY(.5f)); put("cyl", M(m, Sc(.05f, 1.2f, .05f)), "#7d4c2b"); put("box", M(m, T(0, 1.35f, 0), Sc(.34f, .32f, .3f)), "#e9d6c0"); foreach (var s in new[] { -1f, 1f }) { put("box", M(m, T(.11f * s, 1.58f, 0), RZ(-s * .75f), Sc(.3f, .04f, .38f)), "#c76b5a"); put("box", M(m, T(.09f * s, 1.62f, 0), RZ(-s * .75f), Sc(.22f, .03f, .4f)), "#f4f7ff"); } put("sph", M(m, T(0, 1.38f, .16f), Sc(.06f, .06f, .02f)), "#3a2a22"); put("sph", M(m, T(.06f, 1.29f, .26f), Sc(.06f, .05f, .07f)), "#e0483e"); block("birdh"); }
            if (PlOn("fountain") && !VMod("v_fountain", VPOS["fountain"], 1.7f, false, 0)) { var p = VPOS["fountain"]; var m = A(p.x, p.y); put("cyl", M(m, Sc(.72f, .25f, .72f)), "#b7c3d6"); put("cyl", M(m, T(0, .25f, 0), Sc(.62f, .03f, .62f)), "#cfe9ff"); put("cyl", M(m, T(0, .25f, 0), Sc(.12f, .6f, .12f)), "#c9d3e0"); put("cyl", M(m, T(0, .82f, 0), Sc(.34f, .08f, .34f)), "#b7c3d6"); put("sph", M(m, T(0, 1.08f, 0), Sc(.12f, .16f, .12f)), "#dff3ff"); block("fountain"); }
            if (PlOn("family") && !VMod("v_family", VPOS["family"], 1.4f, true, toFire(VPOS["family"]))) { var p = VPOS["family"]; float a = toFire(p); void sm(Matrix4x4 m, float k, string sc) { put("sph", M(m, T(0, .36f * k, 0), Sc(.4f * k)), "#f4f7ff"); put("sph", M(m, T(0, .86f * k, 0), Sc(.28f * k)), "#f4f7ff"); put("cyl", M(m, T(0, 1.04f * k, 0), Sc(.24f * k, .06f * k, .24f * k)), sc); foreach (var s in new[] { -1f, 1f }) put("sph", M(m, T(.07f * s * k, .92f * k, .25f * k), Sc(.025f * k)), "#2c2630"); put("cone", M(m, T(0, .86f * k, .27f * k), RX(Mathf.PI / 2), Sc(.035f * k, .15f * k, .035f * k)), "#f08a2c"); } sm(A(p.x - .3f, p.y, RY(a)), 1.2f, "#e0483e"); sm(A(p.x + .35f, p.y + .15f, RY(a)), .8f, "#ffd23f"); block("family"); }
            if (PlOn("lamp") || PlOn("alamp")) for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * 6.283f + .2f, x = Mathf.Cos(a) * 4.7f, z = Mathf.Sin(a) * 4.7f;
                    if (Hyp(x - B.SHOP.x, z - B.SHOP.y) < 2.4f || Hyp(x - B.DECO.x, z - B.DECO.y) < 1.6f || Mathf.Abs(x + .9f) < 1.8f && z < -3.5f) continue;
                    var m = A(x, z); put("cyl", M(m, Sc(.045f, 1.1f, .045f)), "#34415f"); put("box", M(m, T(0, 1.2f, 0), Sc(.2f, .26f, .2f)), PlOn("alamp") ? new[] { "#7fe0c4", "#b48af0", "#6ad1ff", "#ff8fae" }[i % 4] : "#ffe9b0"); put("cone", M(m, T(0, 1.33f, 0), Sc(.16f, .12f, .16f)), "#34415f");
                }
            if (PlOn("bulb")) foreach (var p in new[] { new Vector2(-4.3f, -2.6f), new Vector2(-4.6f, 2.4f), new Vector2(4.6f, 2.2f), new Vector2(4.7f, -2.2f) })
                {
                    float hh = outH(p.x, p.y); put("cyl", M(T(p.x, hh, p.y), Sc(.055f, 2.4f, .055f)), "#8b5e3c");
                    for (int i = 0; i < 4; i++) put("low", M(T(p.x, hh + 2.1f - i * .4f, p.y), Sc(.085f, .11f, .085f)), new[] { "#ffd23f", "#ff7a6b", "#7ad7ff", "#9be58a" }[i]);
                }
            if (PlOn("fence")) for (int i = 0; i < 7; i++) { float a0 = 1.95f + i * .13f, R = 5.15f, x0 = Mathf.Cos(a0) * R, z0 = Mathf.Sin(a0) * R; put("cyl", A(x0, z0, Sc(.05f, .7f, .05f)), "#a96f42"); put("low", A(x0, z0, T(0, .72f, 0), Sc(.07f, .04f, .07f)), "#f4f7ff"); }
            if (PlOn("snowlan")) foreach (var p in new[] { new Vector2(-1.6f, 3.2f), new Vector2(-.1f, 3.3f), new Vector2(-2.4f, -1.4f), new Vector2(2.0f, -.6f) }) { if (VMod("v_snowlan", p, .55f, true, toFire(p))) continue; var m = A(p.x, p.y); put("sph", M(m, Sc(.24f, .2f, .24f)), "#f4f7ff"); put("box", M(m, T(0, .08f, .2f), Sc(.1f, .08f, .06f)), "#ffd98a"); }
            if (PlOn("wreath")) { var m = A(B.SHOP.x, B.SHOP.y, T(0, 1.6f, -.78f)); for (int i = 0; i < 10; i++) { float a = i * .628f; put("sph", M(m, T(Mathf.Cos(a) * .2f, Mathf.Sin(a) * .2f, 0), Sc(.07f)), i % 2 == 1 ? "#3f8f6c" : "#4ba07a"); } }
            if (PlOn("flags")) { for (int i = 1; i < 10; i++) { float u = i / 10f; put("cone", M(T(Mix(B.SHOP.x - 1.55f, B.SHOP.x + 1.55f, u), 2.05f - Mathf.Sin(u * Mathf.PI) * .25f - .13f, B.SHOP.y + 1.05f), RZ(Mathf.PI), Sc(.1f, .18f, .015f)), new[] { "#e0483e", "#7fd6c4", "#ffd23f", "#4b8fe0", "#ff8fae" }[i % 5]); } }
            if (PlOn("arch") && !VMod("v_arch", new Vector2(-.9f, -5), 3.2f, false, 0)) { float z0 = -5, X0 = -.9f; foreach (var s in new[] { -1f, 1f }) put("cyl", A(X0 + 1.35f * s, z0, Sc(.09f, 1.6f, .09f)), "#eef3ff"); for (int i = 0; i < 13; i++) { float a = Mathf.PI * i / 12, x = X0 + Mathf.Cos(a) * 1.35f, y = 1.6f + Mathf.Sin(a) * .9f; put("sph", M(T(x, outH(x, z0) + y, z0), Sc(.13f)), i % 2 == 1 ? "#7fd6c4" : "#eef3ff"); } StarD(M(T(X0, outH(X0, z0) + 2.62f, z0), Sc(.16f))); }
            if (PlOn("fly")) for (int i = 0; i < 14; i++) { float a = i * .449f, r = 2.6f + Mathf.Sin(i * 1.3f) * 1.2f, y = 2.2f + i % 3 * .4f; put("tiny", M(T(Mathf.Cos(a) * r - .4f, y, Mathf.Sin(a) * r + .4f), Sc(.09f, .09f, .02f)), "#dff3ff"); }
            if (PlOn("pots")) foreach (var px in new[] { -1.2f, -.4f }) { if (px > -1 && VMod("v_pots", new Vector2(-4.1f, 1.4f), .9f, false, 0)) continue; if (px < -1 && LoadModel("v_pots") != null) continue; var m = A(px - 3.3f, 1.4f); put("cyl", M(m, Sc(.14f, .26f, .14f)), "#d0784a"); for (int i = 0; i < 4; i++) { float a = i * 1.57f; put("sph", M(m, T(Mathf.Cos(a) * .07f, .36f, Mathf.Sin(a) * .07f), Sc(.08f)), "#3f8f6c"); put("sph", M(m, T(Mathf.Cos(a + .6f) * .08f, .43f, Mathf.Sin(a + .6f) * .08f), Sc(.045f)), px > -1 ? "#ff8fae" : "#e0483e"); } }
            var made = bk.Make("마을 꾸미기", one ? villageRoot : worldRoot).transform; if (!one) villageRoot = made;
            // 트리포 모델로 바꾼 장식들
            foreach (var v in vMods)
            {
                var pf = LoadModel(v.k); if (pf == null) continue;
                var t = FitModel(pf, villageRoot, v.s, v.h);
                t.localPosition = new Vector3(v.p.x, outH(v.p.x, v.p.y), v.p.y); t.localRotation = Quaternion.Euler(0, v.a * Mathf.Rad2Deg, 0);
            }
            vMods.Clear();
            if (mapRoot && !one) BuildShopLights();
            bk = keep; seed = sv;
        }
        void Orn(Matrix4x4 m, string k, Color c)
        {
            void cp() => put("cyl", M(m, T(0, .16f, 0), Sc(.04f, .05f, .04f)), "#d9a62a");
            switch (k)
            {
                case "ball": put("sph", M(m, Sc(.15f)), c); put("sph", M(m, T(-.05f, .06f, .1f), Sc(.035f)), "#ffffff"); cp(); break;
                case "stripe": put("sph", M(m, Sc(.15f)), c); put("sph", M(m, Sc(.156f, .035f, .156f)), "#ffffff"); cp(); break;
                case "glitter": put("sph", M(m, Sc(.16f)), c); put("tiny", M(m, T(.08f, .05f, .11f), Sc(.03f)), "#ffffff"); cp(); break;
                case "crystal": put("sph", M(m, Sc(.2f)), c); put("cone", M(m, T(0, -.13f, 0), RZ(Mathf.PI), Sc(.06f, .14f, .06f)), c); break;
                case "cone": put("sph", M(m, Sc(.1f, .15f, .1f)), c); for (int j = 0; j < 3; j++) put("sph", M(m, T(0, -.06f + j * .06f, .04f), Sc(.1f - j * .02f, .025f, .08f)), "#c08a54"); break;
                case "cane": put("cyl", M(m, T(0, -.17f, .04f), Sc(.03f, .22f, .03f)), "#ffffff"); put("cyl", M(m, T(.05f, .1f, .04f), RZ(-1.1f), Sc(.03f, .11f, .03f)), c); break;
                case "flake": for (int j = 0; j < 3; j++) put("box", M(m, T(0, 0, .06f), RZ(j * 1.047f), Sc(.025f, .3f, .02f)), c); break;
                case "bell": put("cone", M(m, T(0, -.14f, 0), Sc(.12f, .2f, .12f)), c); put("sph", M(m, T(0, -.14f, 0), Sc(.045f)), "#b9861e"); break;
                case "bow": foreach (var s in new[] { -1f, 1f }) put("sph", M(m, T(.08f * s, 0, .05f), RZ(s * .4f), Sc(.09f, .06f, .03f)), c); put("sph", M(m, T(0, 0, .06f), Sc(.045f)), "#c23a32"); break;
                case "star": StarD(M(m, T(0, 0, .06f), Sc(.2f))); break;
                case "acorn": put("sph", M(m, T(0, -.02f, 0), Sc(.09f, .11f, .09f)), c); put("sph", M(m, T(0, .06f, 0), Sc(.1f, .05f, .1f)), "#7a4d27"); break;
                case "heart": foreach (var s in new[] { -1f, 1f }) put("sph", M(m, T(.05f * s, .03f, .03f), Sc(.075f)), c); put("cone", M(m, T(0, .02f, .03f), RZ(Mathf.PI), Sc(.11f, .12f, .06f)), c); break;
                case "cookie": put("sph", M(m, T(0, -.04f, .04f), Sc(.1f, .11f, .03f)), c); put("sph", M(m, T(0, .11f, .04f), Sc(.065f, .065f, .03f)), c); break;
                case "sock": put("box", M(m, T(0, 0, .03f), Sc(.09f, .18f, .06f)), c); put("box", M(m, T(.05f, -.1f, .03f), Sc(.13f, .07f, .06f)), c); put("box", M(m, T(0, .1f, .03f), Sc(.11f, .05f, .07f)), "#ffffff"); break;
                case "angel": put("cone", M(m, T(0, -.14f, .03f), Sc(.08f, .18f, .08f)), c); put("sph", M(m, T(0, .1f, .03f), Sc(.05f)), "#ffdcc0"); foreach (var s in new[] { -1f, 1f }) put("sph", M(m, T(.08f * s, .02f, 0), RZ(s * .6f), Sc(.07f, .035f, .02f)), "#e8f2ff"); break;
                default: put("sph", M(m, Sc(.14f)), c); break;
            }
        }
        void Cottage(float x, float z, float a, string wall, string roof, string trim, float k = 1)
        {
            Matrix4x4 A(params Matrix4x4[] m) { var r = M(T(x, outH(x, z), z), RY(a), Sc(k)); foreach (var mm in m) r = r * mm; return r; }
            const float W = 1.5f, D = 1.25f, H = 1.05f;
            put("box", A(T(0, .06f, 0), Sc(W + .25f, .12f, D + .25f)), "#8d97ad"); put("box", A(T(0, H / 2 + .1f, 0), Sc(W, H, D)), wall);
            foreach (var s in new[] { -1f, 1f }) { put("box", A(T(.4f * s, H * .97f, 0), RZ(-s * .62f), Sc(1.02f, .1f, D + .32f)), roof); put("box", A(T(.21f * s, H * 1.11f + .06f, 0), RZ(-s * .62f), Sc(.5f, .07f, D + .36f)), "#f4f7ff"); }
            foreach (var s in new[] { -1f, 1f }) foreach (var f in new[] { -1f, 1f }) put("box", A(T((W / 2 - .03f) * s, H / 2 + .1f, (D / 2 - .03f) * f), Sc(.09f, H + .02f, .09f)), trim);
            put("box", A(T(0, H + .25f, D / 2 - .02f), Sc(.9f, .42f, .04f)), wall); put("box", A(T(0, H + .25f, -D / 2 + .02f), Sc(.9f, .42f, .04f)), wall);
            put("box", A(T(.42f, H + .62f, -.25f), Sc(.2f, .5f, .2f)), "#9a6b52"); put("low", A(T(.42f, H + .9f, -.25f), Sc(.15f, .06f, .15f)), "#f4f7ff");
            put("box", A(T(-.2f, .45f, D / 2 + .01f), Sc(.36f, .62f, .04f)), trim); put("box", A(T(.42f, .62f, D / 2 + .01f), Sc(.34f, .3f, .03f)), "#ffe9b0");
        }
    }
}
