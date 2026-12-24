// 눈 굴리고! 차고! 치우고! — 게임 규칙 (웹 버전 Ver.10을 유니티로 옮김)
// 좌표는 웹 버전과 똑같이 쓰고, World 오브젝트의 z 크기를 -1로 뒤집어서 유니티에 맞춰요.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public class Stuck { public string t; public float k; public int i; public int v; public Vector3 u; public Transform tr; }

    public class Ball
    {
        public float ck, sink, sk, mlt, mlw, x, z, g, rt, xd, ov, stR = -1, inv, show, kt, kx, kz, rec, isl, en = -1, ex = -1, wob, vx, vz, warned, isp, px = float.NaN, pz, lh;
        public readonly SKGame.SlideMem sl = new SKGame.SlideMem(); // 절벽 옆에서 미끄러지던 방향
        public int n, cnt, bank, cn, ms = 1, add;
        public bool head, hitCamp; public bool Gone => sink > 0 || mlt > 0; // 가라앉거나 녹는 중
        public Quaternion R = Quaternion.identity;
        public List<Stuck> st = new List<Stuck>();
        public Transform root, vis;
    }

    public class Ob
    {
        public int i; public string t; public float x, z, ox, oz, k, a, r, need, hop, wob, sn = -1; public int s; public bool paid, dyn; // dyn = 놀다가 생긴 물건 (저장 안 함)
        public Transform tr;
    }

    public class Fly { public Transform tr; public float x, y, z, vx, vy, vz, a, w, l, k; }
    public class CoinFly { public float x, z, y, t; public int v; public Ball b; public Transform tr; }

    public partial class SKGame : MonoBehaviour
    {
        public static SKGame I;
        public SaveState S = new SaveState();
        const int N = B.N;
        public int MI;
        public MapDef MD => Maps.MP[MI];
        public int TOTAL;
        public readonly byte[] play = new byte[N * N], snow = new byte[N * N], disp = new byte[N * N], hard = new byte[N * N], outA = new byte[N * N];
        public readonly HashSet<int> fading = new HashSet<int>();
        public bool maskDirty = true;
        public readonly List<Ball> balls = new List<Ball>();
        public Ball ball;
        public readonly List<Ob> OB = new List<Ob>();
        public readonly List<Fly> fly = new List<Fly>();
        public readonly List<CoinFly> cf = new List<CoinFly>();
        public bool started;
        public string panel = "title";
        int stuck;
        float combo, comboT, finT, saveT, shake, flash;
        public float finD;

        // 플레이어
        public class PState { public float x = -.8f, z = 1.9f, a, y, ph, sp, fall, safe, runT, kick, step, moved; public int side = 1; public bool rolling, hit, run, dash, sit; }
        public PState P = new PState();

        // 숫자 도우미
        public static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        public static float Mix(float a, float b, float t) => a + (b - a) * t;
        public static float Sm(float a, float b, float x) => Maps.smooth(a, b, x);
        public static float Rnd => UnityEngine.Random.value;
        static float hs(float i, float j) { float s = Mathf.Sin(i * 127.1f + j * 311.7f) * 43758.5453f; return s - Mathf.Floor(s); }
        public static float vn(float x, float z)
        {
            float i = Mathf.Floor(x), j = Mathf.Floor(z), u = Sm(0, 1, x - i), v = Sm(0, 1, z - j);
            return Mix(Mix(hs(i, j), hs(i + 1, j), u), Mix(hs(i, j + 1), hs(i + 1, j + 1), u), v);
        }
        float h2(float i, float j) { float q = Mathf.Sin(i * 127.1f + j * 311.7f + MI * 17) * 43758.5453f; return q - Mathf.Floor(q); }
        float n2(float x, float z)
        {
            float i = Mathf.Floor(x), j = Mathf.Floor(z), u = Sm(0, 1, x - i), v = Sm(0, 1, z - j);
            return Mix(Mix(h2(i, j), h2(i + 1, j), u), Mix(h2(i, j + 1), h2(i + 1, j + 1), u), v);
        }

        public float sd(float x, float z) => MD.sd(x, z);
        public static float cx(int i) => (i + .5f) * B.cell - B.W / 2;
        public float cz(int j) => cx(j) + MD.wz;
        public static int ci(float x) => Mathf.FloorToInt((x + B.W / 2) / B.cell);
        public int ciz(float z) => ci(z - MD.wz);
        public float outH(float x, float z)
        {
            var m = MD; float s = m.sd(x, z), h = m.h(x, z);
            if (s < (m.drop.y > 0 ? .55f : 1.5f)) return h;
            if (m.drop.y > 0 || MI == 7) return OutFar(m, x, z, s, h); // 낭떠러지, 동굴 산
            if (m.peak) return h - Sm(1.5f, 26, s) * 11 + Sm(1, 4, s) * vn(x * .4f, z * .4f) * .5f;
            return h + Sm(1.5f, 16, s) * (1 + vn(x * .11f, z * .11f) * 3.4f) + Sm(1, 4, s) * vn(x * .4f, z * .4f) * .35f;
        }
        public static float rad(float g) => Mix(B.ballMin, B.ballMax, Mathf.Pow(Mathf.Max(0, g), .8f)) / 2;
        public static float dia(Ball b) => rad(b.g) * 2;
        public static float gOf(float D) { float q = (Mathf.Max(D, .5f) - .5f) / 2.8f; return q > 0 ? Mathf.Pow(q, 1.25f) : 0; }
        public static void setD(Ball b, float D) { D = Mathf.Max(.5f, D); b.xd = 0; b.rt = Mathf.Pow((D - .5f) / .4f, 2); b.g = gOf(D); }
        public static int shine(Ball b) => Mathf.FloorToInt(b.ov / B.shineT);
        public static int tier(float g) => g >= 1 ? 4 : Mathf.FloorToInt(g * 4);
        public static string mt(float v) => (Mathf.Floor(v * 10 + 1e-4f) / 10).ToString("0.0") + "m";
        int coinV(float v) => Mathf.Max(1, Mathf.RoundToInt(v * MD.cm));
        float shoeK => GearData.G["shoe"].v[Mathf.Clamp(S.shoe, 0, 10)];
        public bool isNight => S.t >= B.dusk;
        bool inCamp => Hyp(P.x, P.z) < B.CAMP;
        public float CleanPct => TOTAL > 0 ? (float)cleaned / TOTAL : 0;
        public int cleaned, left;
        static int pickW(float[] w) { float s = 0; foreach (var q in w) s += q; s *= Rnd; for (int i = 0; i < w.Length; i++) if ((s -= w[i]) < 0) return i; return 0; }

        // ───────── 맵과 눈 ─────────
        void MakePlay()
        {
            TOTAL = 0; Array.Clear(play, 0, play.Length);
            for (int q = 0; q < N * N; q++) { disp[q] = 255; outA[q] = 1; }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                {
                    float x = cx(i), z = cz(j); int q = j * N + i;
                    if (sd(x, z) < 0)
                    {
                        outA[q] = 0;
                        if (Hyp(x, z) > B.CAMP && (MI > 0 || Hyp(x - B.EGG.x, z - B.EGG.y) > .8f) && !(MD.noPlay != null && MD.noPlay(x, z))) { play[q] = 1; TOTAL++; }
                        else disp[q] = 0;
                    }
                }
            // 울타리 바로 옆의 얇은 띠는 치우기 어려워서 뺀다
            var C = new byte[N * N]; float dg = MD.drop.y > 0 ? .3f : .17f;
            for (int q = 0; q < N * N; q++) if (play[q] == 1) { float x = cx(q % N), z = cz(q / N); if (sd(x, z) < -dg && Hyp(x, z) > B.CAMP - .1f && !Steep(x, z)) C[q] = 1; }
            const int rr = 2;
            for (int q = 0; q < N * N; q++)
            {
                if (play[q] == 0 || C[q] == 1) continue;
                int i = q % N, j = q / N; bool f = false;
                for (int b = -rr; b <= rr && !f; b++) for (int a = -rr; a <= rr; a++)
                    {
                        if (a * a + b * b > rr * rr + 1) continue;
                        int ii = i + a, jj = j + b;
                        if (ii >= 0 && jj >= 0 && ii < N && jj < N && C[jj * N + ii] == 1) { f = true; break; }
                    }
                if (!f) { play[q] = 0; disp[q] = 0; TOTAL--; }
            }
            MarkBridge(); MarkSteep(); MarkEgg();
            // 단단한 눈 (맵 2부터)
            Array.Clear(hard, 0, hard.Length);
            float ra = MD.iceR; int lv = MD.iceL;
            if (ra > 0)
            {
                var vals = new List<float>(); var ids = new List<int>();
                for (int q = 0; q < N * N; q++)
                {
                    if (play[q] == 0) continue;
                    float x = cx(q % N), z = cz(q / N);
                    if (Hyp(x, z) < B.CAMP + 2.5f || Narrow(x, z) || Steep(x, z)) continue;
                    float wx = x + (n2(x * .23f + 40, z * .23f) - .5f) * 6, wy = z + (n2(x * .23f, z * .23f + 70) - .5f) * 6, rx = wx * .8f + wy * .6f, rz = wy * .8f - wx * .6f;
                    vals.Add(n2(rx * .17f + 5, rz * .17f) * .68f + n2(rz * .37f + 9, rx * .37f) * .32f); ids.Add(q);
                }
                if (vals.Count > 0)
                {
                    var sorted = new List<float>(vals); sorted.Sort((a, b) => b.CompareTo(a));
                    float t = sorted[Mathf.Min(sorted.Count - 1, Mathf.FloorToInt(sorted.Count * ra))];
                    for (int k = 0; k < ids.Count; k++) if (vals[k] > t) hard[ids[k]] = (byte)lv;
                }
            }
            hardDirty = true;
        }
        public bool hardDirty = true;

        string PackSnow()
        {
            var bytes = new byte[N * N / 8];
            for (int q = 0; q < N * N; q += 8) { int b = 0; for (int k = 0; k < 8; k++) b |= snow[q + k] << k; bytes[q >> 3] = (byte)b; }
            return Convert.ToBase64String(bytes);
        }
        void ApplySnow(Func<int, int> bit)
        {
            int n = 0;
            for (int q = 0; q < N * N; q++) { snow[q] = (byte)(play[q] & bit(q)); n += snow[q]; if (play[q] == 1) disp[q] = (byte)(snow[q] == 1 ? 255 : 0); }
            left = n; cleaned = TOTAL - n; fading.Clear(); maskDirty = true;
        }

        void Stash()
        {
            storeNew[MI] = true; var o = S.store[MI]; o.has = true; o.m = PackSnow();
            o.balls.Clear();
            foreach (var b in balls)
            {
                var bs = new BallSave { x = b.x, z = b.z, g = b.g, n = b.n, cnt = b.cnt, bank = b.bank, cn = b.cn, ov = b.ov, rt = b.rt, xd = b.xd, head = b.head, R = b.R };
                foreach (var q in b.st) bs.st.Add(new StuckSave { t = q.t, k = q.k, i = q.i, v = q.v, u = q.u });
                o.balls.Add(bs);
            }
            o.ob.Clear();
            foreach (var ob in OB) if (!ob.dyn && (ob.paid || ob.s != 0)) o.ob.Add(new ObSave { i = ob.i, s = ob.s, x = ob.x, z = ob.z });
            o.miles = S.miles; o.cleared = S.cleared; o.round = S.round; o.doneRound = S.doneRound; o.pc = Mathf.FloorToInt(CleanPct * 100);
        }

        readonly bool[] storeNew = new bool[20]; // 아직 저장 안 한 맵
        /// 조금 있다가 저장: 눈덩이가 터지는 것처럼 바쁜 순간을 피한다
        void SaveSoon() => saveT = Mathf.Max(saveT, 28.8f);
        /// 처음부터 다시 할 때 맵마다 저장한 것도 지운다
        void WipeMaps() { for (int i = 0; i < 20; i++) { PlayerPrefs.DeleteKey("snowkick-m" + i); storeNew[i] = false; } }
        public void Save()
        {
            if (!started) return;
            try
            {
                S.x = climb.on ? climb.x1 : P.x; S.z = climb.on ? climb.z1 : P.z; S.a = P.a; S.map = MI; Stash();
                // 맵마다 따로 저장하고, 바뀐 맵만 새로 쓴다 (스무 개를 통째로 쓰면 그 순간 화면이 멈칫한다)
                var all = S.store; S.store = null; string js; try { js = JsonUtility.ToJson(S); } finally { S.store = all; }
                for (int i = 0; i < all.Length; i++) if (storeNew[i]) { PlayerPrefs.SetString("snowkick-m" + i, JsonUtility.ToJson(all[i])); storeNew[i] = false; }
                PlayerPrefs.SetString("snowkick-v1", js);
                PlayerPrefs.Save(); SavedUI();
            }
            catch (Exception e) { Debug.LogWarning(e); }
        }
        bool Load()
        {
            try
            {
                var s = PlayerPrefs.GetString("snowkick-v1", "");
                if (string.IsNullOrEmpty(s)) return false;
                S = JsonUtility.FromJson<SaveState>(s); if (S == null) { S = new SaveState(); return false; }
                S.Fix(); for (int i = 0; i < 20; i++) { var ms = PlayerPrefs.GetString("snowkick-m" + i, ""); if (ms != "") S.store[i] = JsonUtility.FromJson<MapStore>(ms) ?? S.store[i]; else storeNew[i] = S.store[i].has; } // 예전 저장은 한 파일에 다 들어 있었다
                Enter(S.map);
                P.x = S.x; P.z = S.z; P.a = S.a; if (sd(P.x, P.z) > .3f || Steep(P.x, P.z)) { P.x = B.FIRE.x; P.z = 1.9f; }
                P.y = outH(P.x, P.z); return true;
            }
            catch (Exception e) { Debug.LogWarning(e); S = new SaveState(); return false; }
        }

        void Enter(int k)
        {
            MI = S.map = Mathf.Clamp(k, 0, Maps.ReadyCount - 1);
            MakePlay();
            foreach (var b in balls) if (b.root) Destroy(b.root.gameObject);
            balls.Clear(); ball = null;
            foreach (var f in fly) if (f.tr) Destroy(f.tr.gameObject);
            fly.Clear(); foreach (var c in cf) if (c.tr) Destroy(c.tr.gameObject); cf.Clear();
            BuildWorld();
            var o = S.store[MI];
            if (o.has && !string.IsNullOrEmpty(o.m))
            {
                var bytes = Convert.FromBase64String(o.m);
                ApplySnow(q => (q >> 3) < bytes.Length ? (bytes[q >> 3] >> (q & 7)) & 1 : 1);
                S.miles = o.miles; S.cleared = o.cleared; S.round = o.round; S.doneRound = o.doneRound;
                foreach (var os in o.ob) if (os.i >= 0 && os.i < OB.Count) { var q = OB[os.i]; q.s = os.s; q.paid = true; q.x = os.x; q.z = os.z; PlaceOb(q); }
                foreach (var bs in o.balls)
                {
                    var b = MkBall(bs.x, bs.z, bs.g); b.n = bs.n; b.head = bs.head; b.cnt = bs.cnt; b.bank = bs.bank; b.cn = bs.cn; b.ov = bs.ov; b.rt = bs.rt; b.xd = bs.xd; b.R = bs.R;
                    foreach (var q in bs.st) if (TY.D.ContainsKey(q.t)) AddStuckVisual(b, new Stuck { t = q.t, k = q.k, i = q.i, v = q.v, u = q.u });
                    if (b.head) MakeHeadLook(b);
                    FixBall(b); balls.Add(b);
                }
            }
            else { ApplySnow(q => 1); S.miles = 0; S.cleared = false; S.round = 1; S.doneRound = -1; }
            finT = 0; climb.on = false; EG.find = 0; EG.lost = 0; EG.hasT = false;
            RefreshVillage();
        }

        public void GoMap(int k)
        {
            if (k > S.unl || k >= Maps.ReadyCount) return;
            Stash(); cine = null; Enter(k);
            P.x = B.FIRE.x; P.z = 1.9f; P.a = 0; P.y = 0; P.rolling = false; P.fall = 0; P.kick = 0; Kroll = false;
            if (S.egg.has) { if (S.egg.off) { S.egg.off = false; S.egg.h = .5f; } S.egg.x = 3; S.egg.z = 6.3f; EG.y = 0; EG.vy = 0; EG.fx = EG.fz = 0; EggSay("여기도 같이 치우자!", 3); }
            Near(); cam.x = P.x; cam.z = P.z; cam.h = 0; Show(null);
            Toast($"맵 {k + 1}. {MD.n}\n{MD.d}", 4.5f, "map"); Save();
        }

        void FillSnow() { Array.Copy(play, snow, play.Length); for (int q = 0; q < N * N; q++) if (play[q] == 1) disp[q] = 255; maskDirty = true; fading.Clear(); }

        // ───────── 눈덩이 ─────────
        Ball MkBall(float x, float z, float g = 0)
        {
            var b = new Ball { x = x, z = z, g = g };
            b.root = new GameObject("눈덩이").transform; b.root.SetParent(worldRoot, false);
            b.vis = Part.Add(b.root, "ball", new Color(.95f, .97f, 1f), Vector3.zero, Vector3.one); b.vis.GetComponent<MeshRenderer>().sharedMaterial = SnowBallMat(); b.vis.GetComponent<MeshFilter>().sharedMesh = SnowBallMesh();
            UpdateBallTransform(b);
            return b;
        }
        void MakeHeadLook(Ball b) { }

        void Near()
        {
            float d = 1e9f; ball = null;
            foreach (var b in balls) { if (b.Gone) continue; float e = Hyp(b.x - P.x, b.z - P.z) - rad(b.g); if (e < d) { d = e; ball = b; } }
        }
        bool Facing(Ball b) => Mathf.Cos(Mathf.Atan2(b.x - P.x, b.z - P.z) - P.a) > .25f;

        int ClearAt(float x, float z, float R, int t = 4)
        {
            int n = 0; stuck = 0; bool cl = MD.cliff; float lo = cl ? outH(x, z) - 1 : 0;
            int i0 = Mathf.Max(ci(x - R), 0), i1 = Mathf.Min(ci(x + R), N - 1), j0 = Mathf.Max(ciz(z - R), 0), j1 = Mathf.Min(ciz(z + R), N - 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    int q = j * N + i;
                    if (snow[q] == 1 && (cx(i) - x) * (cx(i) - x) + (cz(j) - z) * (cz(j) - z) <= R * R)
                    {
                        if (cl && gBase[j * GN + i] < lo) continue; // 위층 눈덩이가 아래층 눈까지 치우지는 않는다
                        if (hard[q] > t) { stuck++; continue; }
                        snow[q] = 0; fading.Add(q); n++;
                    }
                }
            return n;
        }
        readonly HashSet<int> isSeen = new HashSet<int>(), isBig = new HashSet<int>(); readonly Stack<int> isSt = new Stack<int>(); readonly List<int> isG = new List<int>(); static readonly int[] isD = { 1, -1, N, -N };
        // 눈덩이 근처의 작은 자투리 눈은 함께 붙는다. 막바지일수록 더 큰 자투리도 붙는다
        int Islands(float x, float z, float R, int t = 4)
        {
            int n = 0, lim = left < TOTAL * .04f ? 220 : left < TOTAL * .12f ? 70 : 14;
            var seen = isSeen; var bigs = isBig; seen.Clear(); bigs.Clear(); // 매번 새로 만들지 않고 다시 쓴다
            int i0 = Mathf.Max(ci(x - R), 1), i1 = Mathf.Min(ci(x + R), N - 2), j0 = Mathf.Max(ciz(z - R), 1), j1 = Mathf.Min(ciz(z + R), N - 2);
            var st = isSt; var g = isG; var dd = isD;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    int q0 = j * N + i;
                    if (snow[q0] == 0 || hard[q0] > t || seen.Contains(q0)) continue;
                    st.Clear(); g.Clear(); st.Push(q0); seen.Add(q0); bool big = false;
                    while (st.Count > 0)
                    {
                        int q = st.Pop(); g.Add(q);
                        if (g.Count > lim) { big = true; break; }
                        foreach (var d in dd)
                        {
                            int w = q + d; if (w < 0 || w >= N * N) continue;
                            if (snow[w] == 1)
                            {
                                if (bigs.Contains(w)) { big = true; break; }
                                if (!seen.Contains(w)) { seen.Add(w); st.Push(w); }
                            }
                        }
                        if (big) break;
                    }
                    if (big) { foreach (var q in g) bigs.Add(q); foreach (var q in st) bigs.Add(q); }
                    else foreach (var q in g) { if (hard[q] > t) continue; snow[q] = 0; fading.Add(q); n++; }
                }
            return n;
        }

        /// 눈덩이 가운데가 울타리·벽·낭떠러지 끝에서 떨어져 있어야 하는 거리. 클수록 멀리 둬서 벽에 파묻히거나 밖으로 튀어나가지 않게 한다
        /// (눈은 반지름보다 조금 더 멀리까지 치워지므로 벽 바로 옆 눈도 남지 않는다)
        float WallGap(Ball b, float R, bool narrow)
        {
            if (b.head || narrow) return .15f;
            return .15f + (MD.drop.y > 0 ? Mathf.Min(R * .5f, .9f) : Mathf.Min(R * (MI == 7 ? .75f : .6f), 1.5f));
        }
        void FixBall(Ball b)
        {
            float R = rad(b.g); bool narrow = MI == 6 && Mathf.Abs(Mathf.Abs(b.x) - Maps.BRX) < 1.7f && b.z < -4 && b.z > -21; // 다리와 다리 앞은 좁아도 들어갈 수 있게
            float mg = WallGap(b, R, narrow); if (MD.lad != null && !b.head) LadderPush(b, R);
            if (MI == 12) { float fx = b.x - Maps.FISHC.x, fz = b.z - Maps.FISHC.y, fd = Mathf.Max(.01f, Hyp(fx, fz)), fr = R + 1.3f; if (fd < fr) { b.x += fx / fd * (fr - fd); b.z += fz / fd * (fr - fd); } } // 낚시 구멍과 의자는 비켜 간다
            for (int k = 0; k < 3; k++)
            {
                float d = Hyp(b.x, b.z); if (d < 1e-4f) d = 1;
                if (d < B.CAMP + R - .4f) { float q = (B.CAMP + R - .4f) / d; b.x *= q; b.z *= q; b.hitCamp = true; }
                float s = sd(b.x, b.z);
                if (s <= -mg) continue;
                const float e = .01f; float gx = (sd(b.x + e, b.z) - s) / e, gz = (sd(b.x, b.z + e) - s) / e;
                // 벽 쪽으로 그만큼 가도 길이 이어지면 벽이 아니라 입구다 (동굴 입구에서 큰 눈덩이가 튕겨 나가지 않게)
                if (s <= -.15f && sd(b.x + gx * mg, b.z + gz * mg) < -.15f) break;
                // 좁은 길목에서는 양쪽 벽이나 모닥불 구역이 서로 밀어내 떨릴 수 있다. 정말 벽에서 멀어질 때만 움직인다
                float mv = s + mg; bool far = false;
                for (int h = 0; h < 4 && !far; h++, mv *= .5f)
                {
                    float qx = b.x - gx * mv, qz = b.z - gz * mv, sq = sd(qx, qz);
                    if (s <= -.15f && Hyp(qx, qz) < B.CAMP + R - .42f) continue;
                    if (sq < s - mv * .3f || s > -.15f && h == 0 && sq < s) { b.x = qx; b.z = qz; far = true; }
                }
                if (!far) break;
            }
            if (MD.cliff) CliffBall(b);
        }

        // 굴리는 눈덩이가 다른 눈덩이에 닿으면 합쳐지고, 아니면 밀어낸다
        void Bump(Ball b)
        {
            for (int bi = balls.Count - 1; bi >= 0; bi--)
            {
                if (bi >= balls.Count) continue; var o = balls[bi];
                if (o == b || o.Gone || b.Gone || MD.cliff && Mathf.Abs(outH(o.x, o.z) - outH(b.x, b.z)) > .9f) continue; // 다른 층에 있는 눈덩이는 안 닿는다
                if (b == ball && P.rolling && !b.head && !o.head && Hyp(o.x - b.x, o.z - b.z) < rad(b.g) + rad(o.g) + .04f) { Merge(b, o); continue; } // 닿기만 해도 합체
                float dx = o.x - b.x, dz = o.z - b.z, d = Mathf.Max(.01f, Hyp(dx, dz)), m = rad(b.g) + rad(o.g) - d;
                if (m <= 0) continue;
                float R = rad(o.g);
                o.x += dx / d * m; o.z += dz / d * m;
                o.R = Quaternion.AngleAxis(m / R * Mathf.Rad2Deg, new Vector3(dz / d, 0, -dx / d)) * o.R;
                FixBall(o);
                float e2 = rad(b.g) + R - Hyp(o.x - b.x, o.z - b.z);
                if (e2 > .001f) { b.x -= dx / d * e2; b.z -= dz / d * e2; FixBall(b); }
            }
        }
        void Merge(Ball b, Ball o)
        {
            float D = Mathf.Pow(Mathf.Pow(dia(b), 3) + Mathf.Pow(dia(o), 3), 1f / 3);
            foreach (var q in o.st) { if (q.tr) q.tr.SetParent(b.root, true); b.st.Add(q); }
            o.st.Clear(); b.stR = -1; Trim(b);
            b.bank += o.bank; b.n += o.n; b.cnt += o.cnt; b.ov = Mathf.Max(b.ov, o.ov); b.cn += o.cn;
            Puff(o.x, rad(o.g), o.z, 30, PSnow, 2.5f, 3, .07f, 1); Shock(b.x, b.z, rad(b.g) + .4f, ICEC, .6f);
            RemoveBall(o);
            setD(b, D); b.ms = Mathf.FloorToInt(D * 2); b.wob = 1;
            Pop("합체!", "", b.x, dia(b) + .6f, b.z); Snd("item"); shake = Mathf.Max(shake, .15f);
        }
        void RemoveBall(Ball b)
        {
            balls.Remove(b); if (ball == b) { ball = null; P.rolling = false; Kroll = false; }
            foreach (var q in b.st) if (q.tr) Destroy(q.tr.gameObject);
            if (b.root) Destroy(b.root.gameObject);
        }

        void Grow(Ball b, float d, bool roll)
        {
            if (b.head) return;
            int a = Mathf.FloorToInt(dia(b) * 2); float D0 = dia(b);
            b.g = Mathf.Max(0, b.g + d);
            if (!roll) b.xd += dia(b) - D0;
            int k = Mathf.FloorToInt(dia(b) * 2);
            if (k > a && k > b.ms && (k < 8 || k % 2 == 0)) { b.ms = k; Pop($"{k / 2f:0.#}m!", "", b.x, dia(b) + .5f, b.z); Snd("item"); }
        }
        // 너무 많이 붙으면 오래된 작은 것부터 눈 속에 묻힌다
        void Trim(Ball b)
        {
            int c = 0; foreach (var q in b.st) if (q.t == "coin") c++;
            while (c > 26) { int i = b.st.FindIndex(q => q.t == "coin"); if (b.st[i].tr) Destroy(b.st[i].tr.gameObject); b.st.RemoveAt(i); c--; }
            while (b.st.Count > StuckMax)
            {
                int j = 0;
                for (int i = 0; i < b.st.Count; i++) if (TY.D[b.st[i].t].r * b.st[i].k < TY.D[b.st[j].t].r * b.st[j].k) j = i;
                if (b.st[j].tr) Destroy(b.st[j].tr.gameObject); b.st.RemoveAt(j);
            }
        }
        Vector3 ToLocal(Ball b, float x, float y, float z) { var v = new Vector3(x, y, z); if (v.sqrMagnitude < 1e-8f) v = Vector3.up; return Quaternion.Inverse(b.R) * v.normalized; }
        void StickTo(Ball b, string t, float k, int i, float x, float y, float z, int v = 0)
        {
            var q = new Stuck { t = t, k = k, i = i, v = v, u = ToLocal(b, x, y, z) };
            AddStuckVisual(b, q); Trim(b);
        }
        void AddStuckVisual(Ball b, Stuck q)
        {
            b.st.Add(q);
            Transform tr = null;
            if (q.i >= 0 && q.i < OB.Count && OB[q.i].tr && OB[q.i].t == q.t) { tr = OB[q.i].tr; OB[q.i].tr = null; }
            if (tr == null) tr = MakeObjVisual(q.t, b.root).transform;
            tr.SetParent(b.root, false);
            tr.localScale = Vector3.one * q.k * (TY.D[q.t].need > 1.8f ? .8f : 1);
            if (TY.D[q.t].need < 1) { var sr = tr.GetComponent<MeshRenderer>(); if (sr) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } // 작은 물건 그림자는 눈덩이 그림자에 묻힌다
            q.tr = tr; PlaceStuck(b, q);
        }
        void PlaceStuck(Ball b, Stuck q)
        {
            if (!q.tr) return;
            float R = rad(b.g), off = q.t == "coin" ? R : R * .95f - Mathf.Min(.2f, TY.D[q.t].r * q.k * .25f);
            q.tr.localRotation = Quaternion.FromToRotation(Vector3.up, q.u);
            q.tr.localPosition = q.u * off;
        }
        void UpdateBallTransform(Ball b)
        {
            float R = rad(b.g);
            b.root.localPosition = new Vector3(b.x, R * .97f + outH(b.x, b.z) + Bob(b.x, b.z) - b.sk, b.z);
            b.root.localRotation = b.R;
            float w = b.wob > 0 ? 1 + Mathf.Sin(Time.time * 40) * .04f * b.wob : 1;
            b.vis.localScale = Vector3.one * R * w;
            // 붙은 물건 자리는 눈덩이 크기가 바뀌었을 때만 다시 맞춘다 (가만히 있는 눈덩이는 계산 안 함)
            if (Mathf.Abs(R - b.stR) > .004f || b.stR < 0) { b.stR = R; foreach (var q in b.st) PlaceStuck(b, q); }
        }

        // 눈을 모으면 커지고, 눈 속에서 코인이 튀어나와 붙는다
        void Gain(Ball b, int n)
        {
            if (n == 0) return; b.n += n; if (b.head) return;
            b.cn += n;
            var mg = GearData.G["magnet"];
            while (b.cn >= B.coinCells)
            {
                b.cn -= B.coinCells;
                if (Rnd >= mg.v[S.magnet] / 100f) continue;
                int v = coinV((B.snowCoinLo + Rnd * (B.snowCoinHi - B.snowCoinLo)) * (1 + mg.b[S.magnet])) * (boostT > 0 ? 2 : 1);
                float R = rad(b.g), a = P.a + (Rnd - .5f) * 2;
                b.bank += v;
                cf.Add(new CoinFly { x = b.x + Mathf.Sin(a) * (R + .7f), z = b.z + Mathf.Cos(a) * (R + .7f), y = .1f, t = 0, v = v, b = b });
            }
        }
        void Take(Ball b, Ob o)
        {
            var t = TY.D[o.t]; float dx = o.x - b.x, dz = o.z - b.z, R = rad(b.g);
            o.s = 1; bool first = !o.paid; o.paid = true;
            combo = comboT > 0 ? Mathf.Min(combo + 1, 14) : 0; comboT = 1.6f; Snd("stick", (int)combo);
            Puff(o.x, .3f, o.z, o.need > 1.5f ? 26 : 8, PSnow, 1.5f + o.r, 2.5f, .06f, .7f);
            { float ty = Mathf.Min(R * 1.2f, .5f + o.r); int c0 = spk.Count; Spark(RING, J2U(o.x, outH(o.x, o.z) + ty, o.z), Vector3.zero, .16f + o.r * .3f, .32f, STARC[1], 0, 0, 5.5f); if (spk.Count > c0) spk[c0].al = .7f; Stars(o.x, ty, o.z, o.need > 1.5f ? 7 : 4, .12f + o.r * .4f, 1.5f + o.r, STARC); } // 뽁! 하고 붙는 느낌
            if (o.need > 2) shake = Mathf.Max(shake, .12f);
            int v = t.c > 0 ? coinV(t.c * o.k) * (boostT > 0 ? 2 : 1) : 0;
            StickTo(b, o.t, o.k, o.i, dx, Mathf.Min(R, o.r + .15f) - R, dz, v);
            b.cnt++; if (first) S.stk++; b.bank += v;
            if (o.t != "drift") Pop("+" + t.n, "item", b.x, dia(b) + .6f, b.z);
            Grow(b, (o.t == "drift" ? .06f : .006f * o.need) * (first ? 1 : .4f), false);
            for (int i = 0; i < Mathf.Min(4, Mathf.CeilToInt(t.c / 6f)); i++)
                cf.Add(new CoinFly { x = o.x + (Rnd - .5f) * .8f, z = o.z + (Rnd - .5f) * .8f, y = .4f, t = -i * .12f, v = i > 0 ? 0 : v, b = b });
        }
        void Hurt(Ball b) { b.inv = B.hurtSafe; b.wob = 1; shake = Mathf.Max(shake, .08f); Snd("bonk"); Puff(b.x, rad(b.g), b.z, 10, PSnow, 1.6f, 2, .06f, .6f); }

        void ObStep(Ball b, bool moving)
        {
            if (b.head) return;
            float R = rad(b.g), D = R * 2;
            foreach (var o in OB)
            {
                if (o.s != 0 || o.hop > .2f) continue;
                float dx = o.x - b.x, dz = o.z - b.z, d = Mathf.Max(.01f, Hyp(dx, dz)), c = R * .82f + o.r;
                if (d >= c) continue;
                if (D >= o.need - 1e-6f) { Take(b, o); continue; }
                float nx = dx / d, nz = dz / d;
                b.x -= nx * (c - d); b.z -= nz * (c - d); FixBall(b);
                if (moving && b.inv <= 0 && nx * Mathf.Sin(P.a) + nz * Mathf.Cos(P.a) > .45f)
                {
                    o.wob = 1; b.kt = .2f; b.kx = -nx * 3.4f; b.kz = -nz * 3.4f; Hurt(b);
                    if (S.time > bonkWarnT) { bonkWarnT = S.time + 8; Warn($"{TY.D[o.t].n}에 쿵! {mt(o.need + .0999f)}가 되면 붙일 수 있어요 (지금 {mt(D)})"); }
                }
            }
        }

        bool Kroll; float bonkWarnT;
        void Grab()
        {
            Near();
            if (ball != null && Hyp(ball.x - P.x, ball.z - P.z) < rad(ball.g) + 1.3f && Facing(ball)) { P.a = Mathf.Atan2(ball.x - P.x, ball.z - P.z); P.rolling = true; return; }
            if (inCamp) { Warn("모닥불 구역에는 눈이 없어요. 눈밭으로 나가요"); return; }
            if (sd(P.x, P.z) > .1f) { Warn("울타리 안쪽에서 굴려요"); return; }
            if (SnowFrac(P.x + Mathf.Sin(P.a) * .7f, P.z + Mathf.Cos(P.a) * .7f, .7f) < (CleanPct > .7f ? .1f : .25f)) { Warn("눈이 없는 곳에서는 눈덩이를 만들 수 없어요. 눈이 쌓인 곳에서 굴려요"); return; }
            float R = rad(0) + .34f, bx = P.x + Mathf.Sin(P.a) * R, bz = P.z + Mathf.Cos(P.a) * R;
            if (Hyp(bx, bz) < B.CAMP + rad(0)) { Warn("모닥불 반대쪽을 보고 굴려요"); return; }
            if (Steep(bx, bz) || MD.cliff && Mathf.Abs(outH(bx, bz) - outH(P.x, P.z)) > .35f || MD.drop.y > 0 && sd(bx, bz) > -.1f) { Warn("여기는 가팔라요. 평평한 곳에서 굴려요"); return; }
            if (balls.Count >= B.MAXB) MeltOne();
            var b = MkBall(bx, bz); FixBall(b); balls.Add(b); ball = b; P.rolling = true; Snd("make");
        }
        /// 놓아둔 눈덩이가 너무 많으면 가장 작은 것이 사르르 녹아 코인이 된다 (예전에는 새 눈덩이를 못 만들어서 막혔다)
        void MeltOne()
        {
            Ball m = null; foreach (var b in balls) if (!b.head && (m == null || b.g < m.g)) m = b;
            if (m == null) return;
            S.coin += m.bank; Puff(m.x, rad(m.g), m.z, 24, PSnow, 2, 2, .06f, .9f); if (m.bank > 0) Pop($"+{m.bank}", "coin", m.x, dia(m) + .4f, m.z);
            RemoveBall(m); if (S.time > meltT) { meltT = S.time + 60; Toast("눈덩이가 너무 많아서 가장 작은 것이 녹았어요. 모은 코인은 받았어요", 3.5f, "ball"); }
        }
        float meltT;
        public void ToggleRoll() { if (Busy) { BusyKick(); return; } Kroll = !P.rolling; }
        public void Kick()
        {
            if (P.kick > 0 || climb.on || BusyKick() || P.fall > 0) return;
            P.kick = .5f; if (!P.rolling) Near();
            P.hit = ball != null && Hyp(ball.x - P.x, ball.z - P.z) < rad(ball.g) + 1.4f;
            if (P.hit) { P.a = Mathf.Atan2(ball.x - P.x, ball.z - P.z); P.rolling = false; }
            Snd("whoosh");
        }

        void Burst(Ball b)
        {
            float R = rad(b.g); bool end = left <= 0;
            balls.Remove(b); if (ball == b) ball = null; P.rolling = false; S.kicks++;
            shake = .12f + .4f * Mathf.Min(1.5f, b.g); if (end) flash = Mathf.Max(flash, .55f); Snd("burst", Mathf.Min(1, b.g));
            int n = Mathf.FloorToInt(40 + 160 * Mathf.Min(1.6f, b.g));
            BurstFx(b.x, R, b.z, R, n);
            // 붙은 물건은 사방으로 날아간다
            foreach (var q in b.st)
            {
                if (!q.tr) continue;
                var w = b.R * q.u; float v = 3 + Rnd * 5;
                q.tr.SetParent(worldRoot, true);
                fly.Add(new Fly { tr = q.tr, x = b.x + w.x * R, y = Mathf.Max(.2f, R + w.y * R), z = b.z + w.z * R, vx = w.x * v + Mathf.Sin(P.a) * 2, vy = 5 + Rnd * 7, vz = w.z * v + Mathf.Cos(P.a) * 2, a = Rnd * 6, w = (Rnd - .5f) * 14, l = 3.4f + Rnd, k = q.tr.localScale.x });
                q.tr = null;
            }
            if (b.root) Destroy(b.root.gameObject);
            if (b.head) return;
            finD = Mathf.Max(finD, R * 2); if (end) finT = 2.2f;
            if (b.bank > 0) { int k = b.bank; S.coin += k; Pop($"+{k}", "coin", b.x, R + .8f, b.z); CoinFx(b.x, R, b.z, Mathf.Min(40, 6 + k / 4)); Snd("coin"); }
            if (b.n < B.minCells) Warn("눈을 너무 조금 모아서 수집품이 안 나왔어요");
            else
            {
                int q = shine(b); float m = GearData.G["clover"].v[S.clover] * MD.rare;
                float av = q > 0 ? 1 + (q - 1) * .5f : 0;
                int cnt = q > 0 ? Mathf.FloorToInt(av) + (Rnd < av % 1 ? 1 : 0) : Rnd < .35f ? 1 : 0;
                var got = new List<Vector2Int>();
                for (int i = 0; i < Mathf.Min(cnt, 40); i++)
                {
                    var w = (float[])B.rar[Mathf.Min(5, q >> 1)].Clone(); for (int j = 2; j < 5; j++) w[j] *= m;
                    int ra = pickW(w); got.Add(new Vector2Int(ra, UnityEngine.Random.Range(0, Dex.R[ra].Count)));
                }
                got.Sort((a, c) => a.x.CompareTo(c.x));
                for (int i = 0; i < got.Count; i++) { var g = got[i]; Later(i * Mathf.Min(.38f, 5f / got.Count), () => Give(g.x, g.y)); }
                Pop(got.Count > 0 ? $"수집품 {got.Count}개!" : "수집품은 꽝!", "name", b.x, R + .1f, b.z);
            }
            if (S.tut == 3) TutNext();
            if (EggNear(b)) { EG.vy = 5; EggSay("우와아, 뻥!!", 2.4f); }
            SaveSoon();
        }

        // 청소 게이지는 굴리는 즉시 오른다. 1%마다 숫자가 뜨고, 구간을 넘으면 바로 보상
        void Progress(float x, float z, float y, int add)
        {
            float now = CleanPct; int pc = Mathf.FloorToInt(now * 100 + 1e-6f);
            if (pc > Mathf.FloorToInt((float)(cleaned - add) / TOTAL * 100 + 1e-6f)) { Pop($"청소 {pc}%", "green", x, y, z); Snd("tick", pc); CleanHop(); }
            int ms = S.miles, sum = 0;
            while (ms < 4 && now >= (ms + 1) / 4f - 1e-6f) { int c = MD.mile[ms++]; sum += c; Toast($"청소 {ms * 25}% 달성! 코인 +{c}"); }
            if (sum > 0) { S.miles = ms; S.coin += sum; Pop($"+{sum}", "coin", x, y, z); Snd("fan"); Puff(x, y, z, 70, PParty, 3.6f, 5.5f, .07f, 1.5f); SaveSoon(); }
        }

        public bool Give(int ra, int id, bool quiet = false)
        {
            int idx = Dex.Index(ra, id); bool nw = S.dex[idx] == 0; S.dex[idx]++;
            var d = Dex.R[ra][id];
            if (!quiet) { ItemToast(d, nw, S.dex[idx]); Later(.45f, () => Snd(ra > 2 ? "fan" : "item")); }
            if (nw && !S.dexDone[ra])
            {
                bool all = true; for (int i = 0; i < Dex.R[ra].Count; i++) if (S.dex[Dex.Index(ra, i)] == 0) { all = false; break; }
                if (all)
                {
                    S.dexDone[ra] = true; S.coin += B.dexR[ra]; Toast($"{Pal.RN[ra]} 도감 완성! 코인 +{B.dexR[ra]}");
                    if (!S.dexDone[5]) { bool a5 = true; for (int r = 0; r < 5; r++) a5 &= S.dexDone[r]; if (a5) { S.dexDone[5] = true; S.coin += B.dexAll; Toast($"도감 50종 모두 완성! 코인 +{B.dexAll}"); } }
                }
            }
            if (nw) { AddVillage(idx, d.k); Puff(B.DECO.x, 1.3f, B.DECO.y, 36, PParty, 2.2f, 3, .06f, 1.2f); }
            return nw;
        }

        void Tumble() { P.fall = B.fallT; P.safe = B.fallSafe; P.sp = 0; Snd("fall"); Pop("꽈당!", "", P.x, 1.5f, P.z); Puff(P.x, .2f, P.z, 14, PSnow, 1.6f, 2, .06f, .8f); }

        public float SnowFrac(float x, float z, float r = .6f)
        {
            int n = 0, c = 0;
            for (int j = ciz(z - r); j <= ciz(z + r); j += 2) for (int i = ci(x - r); i <= ci(x + r); i += 2)
                {
                    if (i < 0 || j < 0 || i >= N || j >= N) continue;
                    int q = j * N + i; if (play[q] == 0) continue; c++; if (snow[q] == 1) n++;
                }
            return c > 0 ? (float)n / c : 0;
        }

        public void BuyGear(string k)
        {
            var g = GearData.G[k]; int lv = S.Gear(k);
            if (lv >= 10 || lv >= GMaxL || S.coin < g.cost[lv]) return;
            S.coin -= g.cost[lv]; S.SetGear(k, lv + 1);
            Toast($"{g.lv[lv + 1]} 장착!"); Snd("fan"); if (S.tut == 5) TutNext();
            RefreshHeroGear(); ShopUI(); Save();
        }
        public int GMaxL => S.unl >= 15 ? 10 : S.unl >= 11 ? 9 : S.unl >= 5 ? 7 : 5;
        public int GachaC => 300 + S.unl * 30;
        public void Gacha(int n)
        {
            int c = n == 5 ? GachaC * 5 - GachaC / 2 : GachaC; if (S.coin < c) return; S.coin -= c;
            var got = new List<(int, int, bool)>();
            for (int i = 0; i < n; i++) { int ra = pickW(new float[] { 52, 28, 13, 5.5f, 1.5f }), id = UnityEngine.Random.Range(0, Dex.R[ra].Count); bool nw = Give(ra, id, true); got.Add((ra, id, nw)); }
            Snd("item"); ShopUI(); Save(); GachaResult(got);
        }
        public void ResetMap()
        {
            FillSnow(); climb.on = false; ClearDyn(); fl = null; sledOn = fishOn = false; P.sit = false; SledHome();
            foreach (var o in OB) { o.s = 0; o.paid = false; o.x = o.ox; o.z = o.oz; if (!o.tr) o.tr = MakeObjVisual(o.t, worldRoot).transform; PlaceOb(o); }
            foreach (var b in balls.ToArray()) RemoveBall(b);
            cleaned = 0; left = TOTAL; P.rolling = false; P.x = B.FIRE.x; P.z = 1.9f; P.a = 0; S.round++; cine = null;
            Show(null); Toast("눈이 다시 소복이 쌓였어요"); Save();
        }
        void StartClear(int sum)
        {
            Later(60, () => finD = 0);
            bool first = !S.cleared; S.cleared = true;
            if (MI < Maps.ReadyCount - 1) S.unl = Mathf.Max(S.unl, MI + 1);
            if (sum > 0) S.coin += 0; // 100% 보상은 마일스톤에서 이미 받는다
            if (MI == 10) S.t = 12; // 정상을 다 치우면 해가 떠오른다
            cine = new Cine { t = 0, first = first };
            P.rolling = false; Show(null); Save();
        }
        public class Cine { public float t; public bool first, done; }
        public Cine cine;
    }
}
