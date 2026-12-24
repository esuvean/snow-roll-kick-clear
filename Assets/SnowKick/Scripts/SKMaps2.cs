// 맵 6~10 (맵 11~15는 SKMaps3.cs): 층과 사다리, 흔들다리, 고드름 동굴, 얼음 폭포, 눈보라 능선
//  - 땅 모양(높이)과 크기는 SKData.cs 의 BuildSixToTen 에서 정한다
//  - 이 파일에는 사다리 타기, 낭떠러지 규칙, 다리 흔들림, 동굴 어둠, 풍경, 이벤트가 있다
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        // ───────── 땅 높이 ─────────
        /// 맵 바깥쪽 높이: 낭떠러지 맵은 아래로 뚝 떨어지고, 동굴 맵은 동굴 둘레가 산으로 솟는다
        float OutFar(MapDef m, float x, float z, float s, float h)
        {
            if (m.drop.y > 0) return h - Sm(.55f, m.drop.x * .5f + .55f, s) * m.drop.y + Sm(1, 4, s) * vn(x * .4f, z * .4f) * .4f;
            float o = h + Sm(1.5f, 16, s) * (1 + vn(x * .11f, z * .11f) * 3.4f) + Sm(1, 4, s) * vn(x * .4f, z * .4f) * .35f;
            float dc = Hyp(x - Maps.CAVE.x, z - Maps.CAVE.y) - Maps.CAVE.z;
            return o + CaveSide(z) * Sm(1.5f, 4.6f, dc) * (1 - Sm(9, 24, dc)) * (7 + vn(x * .35f, z * .35f) * 3);
        }
        static float CaveSide(float z) => Sm(6, -1, z - Maps.CAVE.y); // 1 = 동굴 뒤쪽 산, 0 = 카메라 쪽(낮게)
        static float Fld1(float x, float z) => Maps.rbox(x, z - 4, 20, 11, 5);
        static float Fld2(float x, float z) => Maps.rbox(x, z + 24, 20, 6, 4);
        /// 눈 바닥 그림이 놓일 높이. 흔들다리 밑은 골짜기 바닥
        float MeshH(float x, float z)
        {
            if (MI != 6) return outH(x, z);
            float s = Mathf.Min(Fld1(x, z), Fld2(x, z));
            return s < .55f ? 0 : -Sm(.55f, 1.15f, s) * MD.drop.y + Sm(1, 4, s) * vn(x * .4f, z * .4f) * .4f;
        }
        void MarkBridge()
        {
            if (MI != 6) return;
            for (int q = 0; q < N * N; q++) if (outA[q] == 0) { float x = cx(q % N), z = cz(q / N); if (Mathf.Min(Fld1(x, z), Fld2(x, z)) > .45f) outA[q] = 2; }
        }
        public bool Steep(float x, float z)
        {
            if (!MD.cliff) return false;
            return Hyp(outH(x + .25f, z) - outH(x - .25f, z), outH(x, z + .25f) - outH(x, z - .25f)) > .6f;
        }
        readonly byte[] steepA = new byte[N * N]; // 칸마다 미리 계산해 둔 낭떠러지
        void MarkSteep() { if (!MD.cliff) return; for (int q = 0; q < N * N; q++) steepA[q] = (byte)(Steep(cx(q % N), cz(q / N)) ? 1 : 0); }
        bool StepAt(float x, float z) { int i = ci(x), j = ciz(z); return i >= 0 && j >= 0 && i < N && j < N && steepA[j * N + i] == 1; }
        /// 다리와 동굴 통로: 좁은 길
        bool Narrow(float x, float z) => MI == 6 ? Maps.OnBridge(x, z) : MI == 7 && Mathf.Abs(x - Maps.CAVE.x) < 2.4f && z < -7.2f && z > -17.4f;

        // ───────── 낭떠러지와 눈덩이 ─────────
        static readonly float[] SLA = { 0, .2f, .4f, .65f, .9f, 1.2f };
        /// 막혔을 때 멈추거나 떨지 않고, 막힌 쪽을 알아내서 그 옆을 따라 부드럽게 미끄러진다.
        /// me = 방금 움직인 방향. 구석에서 같은 쪽으로 계속 밀 때 앞뒤로 덜덜 떨지 않게, 되돌아가는 움직임은 하지 않는다
        /// ok = 거기로 갈 수 있는지. 왼쪽·오른쪽을 번갈아 찍어 보지 않고, 가려던 방향에 가까운 한쪽으로만 간다
        static void Slide(ref float x, ref float z, float x0, float z0, SlideMem me, Func<float, float, bool> ok)
        {
            float dx = x - x0, dz = z - z0, d = Hyp(dx, dz); x = x0; z = z0; if (d < 1e-5f) return;
            // 둘레를 살펴서 막힌 쪽(n)을 찾는다. 가까이에 없으면 조금 더 멀리
            float nx = 0, nz = 0, nl = 0;
            for (float q = .12f; q < .5f && nl < .3f; q += .12f)
            {
                nx = nz = 0;
                for (int k = 0; k < 24; k++) { float a = k * .2618f, sx = Mathf.Sin(a), sz = Mathf.Cos(a); if (!ok(x0 + sx * q, z0 + sz * q)) { nx += sx; nz += sz; } }
                nl = Hyp(nx, nz);
            }
            if (nl < .3f) return; nx /= nl; nz /= nl;
            float tx = -nz, tz = nx, v = dx * tx + dz * tz; if (v < 0) { tx = -tx; tz = -tz; v = -v; }
            if (v < d * .1f) return; // 거의 정면으로 미는 중이면 가만히
            foreach (var a in SLA)
            {
                // 옆 방향에서 시작해 절벽 반대쪽으로 조금씩 튼다
                float c = Mathf.Cos(a), w = Mathf.Sin(a), mx = tx * c - nx * w, mz = tz * c - nz * w; if (mx * dx + mz * dz <= 0) break;
                if (!ok(x0 + mx * v, z0 + mz * v)) continue;
                if (me.Back(dx / d, dz / d, mx, mz)) return;
                x = x0 + mx * v; z = z0 + mz * v; return;
            }
        }
        /// 마지막으로 밀던 방향과 실제로 움직인 방향
        public class SlideMem
        {
            float wx, wz, mx, mz;
            public bool Back(float ix, float iz, float x, float z) => wx * ix + wz * iz > .9f && mx * x + mz * z < -.2f;
            public void Moved(float ix, float iz, float dx, float dz)
            {
                float d = Hyp(dx, dz), l = Hyp(ix, iz); if (l < 1e-5f) return; ix /= l; iz /= l;
                if (d > 1e-4f) { wx = ix; wz = iz; mx = dx / d; mz = dz / d; } else if (wx * ix + wz * iz < .9f) { wx = ix; wz = iz; mx = mz = 0; }
            }
        }
        readonly SlideMem slP = new SlideMem();
        void CliffBall(Ball b)
        {
            if (!float.IsNaN(b.px))
            {
                float wx = b.x - b.px, wz = b.z - b.pz;
                bool st0 = Steep(b.px, b.pz);
                bool ok(float x, float z) => Mathf.Abs(outH(x, z) - b.lh) <= Hyp(x - b.px, z - b.pz) * .9f + .002f && (st0 || !Steep(x, z));
                if (!ok(b.x, b.z)) Slide(ref b.x, ref b.z, b.px, b.pz, b.sl, ok);
                b.sl.Moved(wx, wz, b.x - b.px, b.z - b.pz);
            }
            OffSteep(ref b.x, ref b.z, .04f);
            b.px = b.x; b.pz = b.z; b.lh = outH(b.x, b.z);
        }
        /// 낭떠러지 비탈에 끼면 가까운 평평한 곳으로 살살 내려 보낸다
        bool OffSteep(ref float x, ref float z, float step)
        {
            if (!Steep(x, z)) return false;
            float h = outH(x, z), best = 1e9f, bx = 0, bz = 0;
            for (int k = 0; k < 16; k++) for (float q = .25f; q <= 1.3f; q += .2f)
                {
                    float a = k * .3927f, nx = x + Mathf.Sin(a) * q, nz = z + Mathf.Cos(a) * q; if (sd(nx, nz) > -.2f || Steep(nx, nz)) continue;
                    float c = q + Mathf.Abs(outH(nx, nz) - h) * 1.5f; if (c < best) { best = c; bx = Mathf.Sin(a); bz = Mathf.Cos(a); } break;
                }
            if (best > 1e8f) return false;
            x += bx * step; z += bz * step; return true;
        }
        float ladT;
        /// 굴리는 눈덩이가 사다리 옆을 지나갈 때: 앞을 막지 않고 절벽 반대쪽으로만 살짝 비켜 준다 (가던 방향으로는 그대로 지나간다)
        void LadderPush(Ball b, float R)
        {
            if (b != ball || !P.rolling) return;
            foreach (var l in MD.lad)
            {
                float ax = l.z > 0 ? 1 : 0, az = 1 - ax, dx = b.x - l.x, dz = b.z - l.y, al = dx * ax + dz * az, lat = Mathf.Abs(dx * az + dz * ax);
                if (Mathf.Abs(al) > R + 1.4f || lat > R + 1.6f) continue;
                float s = al > 0 ? 1 : -1, hs = outH(l.x + ax * s, l.y + az * s), ho = outH(l.x - ax * s, l.y - az * s);
                if (Mathf.Abs(hs - outH(b.x, b.z)) > .6f) continue;
                if (S.time > ladT && lat < .75f && Mathf.Abs(al) < R + .9f && -(Mathf.Sin(P.a) * ax + Mathf.Cos(P.a) * az) * s > .75f)
                { ladT = S.time + 40; Toast(IsMob ? "사다리는 눈덩이를 두고 타요. 반대로 끌면 놓아요" : "사다리는 눈덩이를 두고 타요. E를 눌러 놓아요", 3.5f, "ball"); }
                if (hs > ho) continue; // 사다리는 낮은 쪽으로만 튀어나와 있다
                float push = .55f + Mathf.Min(R, 1.6f) * .7f - Mathf.Max(0, lat - .5f) * .7f - Mathf.Abs(al); if (push <= 0) continue;
                push = Mathf.Min(push, .06f); b.x += ax * s * push; b.z += az * s * push;
            }
        }
        /// 세워 둔 눈덩이가 사다리 앞을 막고 있으면 옆으로 천천히 굴러 비켜난다
        void LadderClear(Ball b, float dt)
        {
            if (b.head || b == ball && P.rolling) return;
            float R = rad(b.g), hb = outH(b.x, b.z);
            foreach (var l in MD.lad) for (int e = -1; e <= 1; e += 2)
                {
                    float fx = l.x + (l.z > 0 ? e * .95f : 0), fz = l.y + (l.z > 0 ? 0 : e * .95f), dx = b.x - fx, dz = b.z - fz, d = Mathf.Max(.01f, Hyp(dx, dz)), r = R + .4f;
                    if (d >= r || Mathf.Abs(outH(fx, fz) - hb) > .6f) continue;
                    float mv = Mathf.Min(r - d, dt * 1.6f), x0 = b.x, z0 = b.z; b.x += dx / d * mv; b.z += dz / d * mv; FixBall(b);
                    float mx = b.x - x0, mz = b.z - z0, m = Hyp(mx, mz); if (m > 1e-5f) b.R = Quaternion.AngleAxis(m / R * Mathf.Rad2Deg, new Vector3(mz / m, 0, -mx / m)) * b.R;
                    return;
                }
        }
        /// 낭떠러지나 울타리 바로 옆 눈은 조금 더 멀리까지 치워진다
        float EdgeReach(Ball b, float R)
        {
            if (b.head) return 0;
            if (MD.drop.y > 0) return sd(b.x, b.z) > -R - .6f ? .55f : 0;
            if (!MD.cliff) return 0;
            // 네 방향으로 눈덩이 너비만큼 훑어서 낭떠러지가 걸리는지 본다 (낭떠러지가 얇아서 한 점만 보면 지나쳐 버린다)
            for (float q = .2f; q <= R + .5f; q += .25f) if (StepAt(b.x + q, b.z) || StepAt(b.x - q, b.z) || StepAt(b.x, b.z + q) || StepAt(b.x, b.z - q)) return .6f;
            return 0;
        }
        /// 흔들다리 위에서는 다리 너비만큼 한 줄씩 싹 치운다
        int BridgeSweep(Ball b, float R, int t)
        {
            if (MI != 6 || b.head || !Maps.OnBridge(b.x, b.z)) return 0;
            float bx = b.x > 0 ? Maps.BRX : -Maps.BRX; int n = 0;
            for (int j = ciz(b.z - R * .8f); j <= ciz(b.z + R * .8f); j++) for (int i = ci(bx - 1.3f); i <= ci(bx + 1.3f); i++)
                { int q = j * N + i; if (q < 0 || q >= N * N || snow[q] == 0 || hard[q] > t) continue; snow[q] = 0; fading.Add(q); n++; }
            if (n > 0 && Rnd < .5f) Puff(bx + (Rnd - .5f) * 2.4f, .3f, b.z, 5, PSnow, 2, 2.2f, .06f, .8f);
            return n;
        }

        // ───────── 사다리 ─────────
        public class Climb { public bool on; public float t, d, x0, z0, y0, x1, z1, y1, lx, lz, ox, oz, ph; }
        public readonly Climb climb = new Climb();
        float wallT;

        bool TryClimb(float ix, float iz)
        {
            if (MD.lad == null || climb.on || P.rolling || P.fall > 0) return false;
            foreach (var l in MD.lad)
            {
                float ax = l.z > 0 ? 1 : 0, az = 1 - ax, dx = P.x - l.x, dz = P.z - l.y, al = dx * ax + dz * az, lat = dx * az + dz * ax;
                if (Mathf.Abs(al) > 1.3f || Mathf.Abs(lat) > .75f) continue;
                float s = al > 0 ? 1 : -1; if (-(ix * ax + iz * az) * s < .75f * Mathf.Max(.01f, Hyp(ix, iz))) continue; // 사다리를 마주 보고 걸을 때만 (옆으로 지나갈 때는 안 탄다)
                var c = climb; c.on = true; c.t = 0; c.d = 1.45f; c.ph = 0; c.x0 = P.x; c.z0 = P.z; c.y0 = outH(P.x, P.z); c.lx = l.x; c.lz = l.y;
                c.x1 = l.x - ax * s * 1.05f; c.z1 = l.y - az * s * 1.05f; c.y1 = outH(c.x1, c.z1);
                float up = c.y1 > c.y0 ? 1 : -1; c.ox = ax * s * up; c.oz = az * s * up; // 낮은 쪽 방향
                P.a = Mathf.Atan2((c.x1 - c.x0) * up * ax, (c.z1 - c.z0) * up * az); // 내려올 때도 사다리를 본다
                P.sp = 0; P.run = false; Kroll = false; Snd("step2"); return true;
            }
            return false;
        }
        bool LadderAhead()
        {
            if (MD.lad == null) return false;
            foreach (var l in MD.lad) { float dx = l.x - P.x, dz = l.y - P.z, d = Hyp(dx, dz); float f = dx * Mathf.Sin(P.a) + dz * Mathf.Cos(P.a); if (d < 2 && f > d * .5f || d < 3.5f && f > d * .9f) return true; }
            return false;
        }
        void ClimbStep(float dt)
        {
            var c = climb; c.t += dt; float u = Mathf.Min(1, c.t / c.d); bool up = c.y1 > c.y0;
            float k = up ? Sm(.08f, .82f, u) : Sm(.2f, .92f, u), j = up ? Sm(.7f, 1, u) : Sm(.85f, 1, u), a = Sm(0, .22f, u);
            P.y = Mix(c.y0, c.y1, k) + .05f; P.sp = 0; P.kick = 0;
            // 사다리는 낮은 쪽으로 살짝 기울어 있다. 높이에 맞춰 사다리 바로 앞에 붙는다 (몸이 기둥에 파묻히지 않게)
            float hi = P.y - Mathf.Min(c.y0, c.y1), off = .42f - .16f * hi + .36f, sx = c.lx + c.ox * off, sz = c.lz + c.oz * off;
            P.x = Mix(Mix(c.x0, sx, a), c.x1, j); P.z = Mix(Mix(c.z0, sz, a), c.z1, j);
            // 발판 하나를 지날 때마다 손발을 한 번씩 바꾼다
            float o = c.ph; c.ph = hi / RUNG * Mathf.PI; if (Mathf.FloorToInt(o / Mathf.PI) != Mathf.FloorToInt(c.ph / Mathf.PI)) Snd("step2");
            if (u >= 1) { c.on = false; P.x = c.x1; P.z = c.z1; arCd = .5f; }
        }
        /// 층이 있는 맵에서 걷기: 낭떠러지는 못 지나가고, 사다리 쪽으로 걸으면 저절로 탄다
        static readonly float[] SHORT = { .6f, .35f, .18f };
        void CliffWalk(ref float nx, ref float nz, float ix, float iz)
        {
            float h0 = outH(P.x, P.z); bool st0 = Steep(P.x, P.z);
            bool blocked(float x, float z) => Mathf.Abs(outH(x, z) - h0) > .25f || !st0 && Steep(x, z);
            if (!blocked(nx, nz)) { slP.Moved(ix, iz, nx - P.x, nz - P.z); return; }
            if ((ix != 0 || iz != 0) && TryClimb(ix, iz)) { nx = P.x; nz = P.z; return; }
            // 빨리 달리거나 화면이 느려서 한 걸음이 크면, 걸어갈 수 있는 비탈도 막힌 것처럼 보인다 → 걸음을 잘게 나눠서 다시 본다
            float fx = nx - P.x, fz = nz - P.z, fd = Hyp(fx, fz);
            foreach (var f in SHORT) { float sx = P.x + fx * f, sz = P.z + fz * f; if (blocked(sx, sz) || Mathf.Abs(outH(sx, sz) - h0) > fd * f * 1.2f + .01f) continue; nx = sx; nz = sz; slP.Moved(ix, iz, nx - P.x, nz - P.z); return; }
            if (S.time > wallT && (ix != 0 || iz != 0)) { wallT = S.time + 25; Toast("여기는 너무 높아요. 사다리 쪽으로 걸으면 저절로 타요", 3.2f, "map"); }
            Slide(ref nx, ref nz, P.x, P.z, slP, (x, z) => !blocked(x, z) && sd(x, z) < -.2f && Mathf.Abs(outH(x, z) - h0) <= Hyp(x - P.x, z - P.z) * 1.15f + .02f);
            slP.Moved(ix, iz, nx - P.x, nz - P.z);
        }
        /// 눈덩이나 물건에 밀려서 다른 층으로 넘어가지 않게
        void CliffGuard(float ox, float oz)
        {
            if (OffSteep(ref ox, ref oz, .05f)) { P.x = ox; P.z = oz; return; }
            float d = Hyp(P.x - ox, P.z - oz); if (d < 1e-4f) return;
            if (Mathf.Abs(outH(P.x, P.z) - outH(ox, oz)) <= d * .9f + .1f) return;
            P.x = ox; P.z = oz;
            if (P.rolling && ball != null && Hyp(P.x - ball.x, P.z - ball.z) > rad(ball.g) + 1.5f) { P.rolling = false; Kroll = false; }
        }
        float slowT, boostT;
        float SlowK => slowT > 0 && MI == 6 && Maps.OnBridge(P.x, P.z) ? .5f : 1;

        // ───────── 흔들다리 ─────────
        class BrSeg { public Transform t; public float bx, z, y; }
        class BrCap { public GameObject g; public int[] cells; public bool on = true; }
        readonly List<BrSeg> brSegs = new List<BrSeg>(); readonly List<BrCap> brCaps = new List<BrCap>(); float brT;
        const float BRL = Maps.BRZ1 - Maps.BRZ0;

        /// 다리가 지금 얼마나 출렁이는지 (다리가 아니면 0)
        float Bob(float x, float z)
        {
            if (MI != 6 || !Maps.OnBridge(x, z)) return 0;
            return BobAt(x > 0 ? 1 : -1, z);
        }
        float BobAt(int side, float z)
        {
            float u = Mathf.Clamp01((z - Maps.BRZ0) / BRL), on = Maps.OnBridge(P.x, P.z) && (P.x > 0 ? 1 : -1) == side ? 1 : 0, w = wdOn ? wdV : 0;
            float a = Mathf.Sin(tt * 2.3f + u * 3) * (.05f + on * .05f + w * .12f);
            if (on > 0) a -= .12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((P.z - Maps.BRZ0) / BRL)) * Mathf.Exp(-(z - P.z) * (z - P.z) / 4);
            return Mathf.Sin(Mathf.PI * u) * a;
        }
        void BuildBridges()
        {
            const int n = 28, G = 4; const float z0 = -18.45f, st = 11.9f / (n - 1); bool wood = Has("plank"); var pk = new List<CombineInstance>();
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = Maps.BRX * side; var k = new Baker();
                float rope(float z) { float u = Mathf.Clamp01((z + 19.1f) / 13.2f); return .95f * Sm(-.02f, .12f, u) * Sm(1.02f, .88f, u) + .12f - .2f * Mathf.Sin(Mathf.PI * u) * .5f; }
                for (int g = 0; g < n / G; g++)
                {
                    k.Clear(); float za = z0 + g * G * st, zc = za + (G - 1) * st / 2, yc = outH(bx, zc);
                    var seg = Part.Pivot(mapRoot, "흔들다리 조각", new Vector3(bx, yc, zc)); brSegs.Add(new BrSeg { t = seg, bx = bx, z = zc, y = yc });
                    for (int i = 0; i < G; i++)
                    {
                        float z = za + i * st, y = outH(bx, z) - yc, r = Mathf.Sin((g * G + i) * 7.3f) * .04f;
                        if (wood) { var q = Low("plank").size; pk.Add(new CombineInstance { mesh = Low("plank").mesh, transform = M(T(0, y - .15f, z - zc), RY(r + ((g * G + i) % 2) * Mathf.PI), Sc(2.95f / q.x, .19f / q.y, .4f / q.z)) }); }
                        else k.Put("box", M(T(0, y - .05f, z - zc), RY(r), Sc(2.7f, .09f, .33f)), (g * G + i) % 2 == 0 ? "#a8754a" : "#966640");
                        // 판자 위에 쌓인 눈
                        var cap = Part.Add(seg, "mid", SN, new Vector3(0, y + .06f, z - zc), new Vector3(1.32f, .17f, .27f));
                        cap.localRotation = Quaternion.Euler(0, r * Mathf.Rad2Deg, 0); cap.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        var L = new List<int>();
                        for (int j = ciz(z - .18f); j <= ciz(z + .18f); j++) for (int a = ci(bx - 1.2f); a <= ci(bx + 1.2f); a++) { int q = j * N + a; if (q >= 0 && q < N * N && play[q] == 1) L.Add(q); }
                        brCaps.Add(new BrCap { g = cap.gameObject, cells = L.ToArray() });
                    }
                    // 밧줄: 손잡이 줄, 아래 줄, 세로 줄
                    float e0 = za - st / 2 - zc, e1 = za + (G - .5f) * st - zc;
                    for (int e = -1; e <= 1; e += 2)
                    {
                        for (int h = 0; h < 2; h++)
                        {
                            float zz0 = Mix(e0, e1, h * .5f), zz1 = Mix(e0, e1, h * .5f + .5f), y0 = outH(bx, zz0 + zc) - yc + rope(zz0 + zc), y1 = outH(bx, zz1 + zc) - yc + rope(zz1 + zc), L = zz1 - zz0;
                            k.Put("box", M(T(1.42f * e, (y0 + y1) / 2, (zz0 + zz1) / 2), RX(-Mathf.Atan2(y1 - y0, L)), Sc(.055f, .055f, Hyp(L, y1 - y0) + .02f)), "#c9a878");
                            float d0 = outH(bx, zz0 + zc) - yc - .08f; k.Put("box", M(T(1.42f * e, (y0 + d0) / 2, zz0), Sc(.03f, Mathf.Max(.05f, y0 - d0), .03f)), "#b8956a");
                        }
                        k.Put("box", M(T(1.3f * e, -.1f, (e0 + e1) / 2), Sc(.06f, .06f, e1 - e0 + .03f)), "#b8956a");
                    }
                    k.Make("판자", seg); if (wood) { Merge(pk, seg, "나무 판자", ModelMat("plank")); pk.Clear(); }
                }
                foreach (var ze in new[] { -19.05f, -5.95f }) for (int e = -1; e <= 1; e += 2)
                    { float x = bx + 1.45f * e, h = outH(x, ze); if (Stake(x, h, ze, 1.55f, e)) continue; k.Clear(); k.Put("cyl", M(T(x, h - .2f, ze), Sc(.1f, 1.45f, .1f)), "#8b5e3c"); k.Put("mid", M(T(x, h + 1.28f, ze), Sc(.16f, .1f, .16f)), SN); k.Put("rnd", M(T(x, h + 1.0f, ze), Sc(.13f, .08f, .13f)), "#c9a878"); k.Make("다리 기둥", mapRoot); }
            }
        }
        void BridgeStep(float dt)
        {
            if (cam.z > 8) return; // 다리가 화면에 안 보이면 쉰다
            foreach (var s in brSegs)
            {
                int side = s.bx > 0 ? 1 : -1; float b = BobAt(side, s.z), d = (BobAt(side, s.z + .8f) - BobAt(side, s.z - .8f)) / 1.6f;
                s.t.localPosition = new Vector3(s.bx, s.y + b, s.z); s.t.localRotation = Quaternion.Euler(-Mathf.Atan2(d, 1) * Mathf.Rad2Deg, 0, 0);
            }
            brT -= dt; if (brT > 0) return; brT = .12f;
            foreach (var c in brCaps) { int k = 0; foreach (var q in c.cells) k += snow[q]; bool on = c.cells.Length > 0 && k > c.cells.Length * .15f; if (on != c.on) { c.on = on; c.g.SetActive(on); } }
        }

        // ───────── 동굴 어둠과 올려다보기 ─────────
        float caveK, stillT, lookD, lookP, lookU; Transform caveRoof;
        bool InCave(float x, float z) => MI == 7 && Hyp(x - Maps.CAVE.x, z - Maps.CAVE.y) < Maps.CAVE.z + .5f;
        void CaveLight(float dt)
        {
            IceStep(); FlagWind(dt); WindFlagStep();
            float want = MI == 7 && P.x < -6 && cine == null && panel != "title" ? Mathf.Clamp01((-10 - P.z) / 5) : MI == 10 && cine == null ? Mathf.Min(.8f, aubT / 3) : 0; // 소원 종을 울리면 낮에도 밤하늘처럼 어두워지고 오로라가 보인다
            caveK = Mix(caveK, want, Mathf.Min(1, dt * 2)); float c = caveK; if (c < .01f) { caveK = c = 0; return; }
            void mx(int k, float r, float g, float b) { E[k][0] = Mix(E[k][0], r, c); E[k][1] = Mix(E[k][1], g, c); E[k][2] = Mix(E[k][2], b, c); }
            mx(0, .20f, .24f, .42f); mx(1, .15f, .16f, .38f); mx(2, .08f, .07f, .20f); mx(3, .05f, .05f, .14f);
        }
        /// 동굴 안이나 폭포 앞에서 가만히 서 있으면 카메라가 내려가서 위를 올려다본다
        bool LookStep2(float dt, bool title)
        {
            bool cave = InCave(P.x, P.z) && P.z < -25.5f, fall = MI == 8 && P.z < -19, top = MI == 10 && P.z < -16.5f;
            bool can = (cave || fall || top) && !title && started && cine == null && panel == null && !P.rolling && P.sp < .2f && P.kick <= 0 && P.fall <= 0;
            stillT = can ? stillT + dt : 0; bool on = stillT > 1.4f;
            if (on) { if (cave) { lookD = 8; lookP = -.28f; lookU = 2.4f; } else if (top) { lookD = 11; lookP = -.16f; lookU = 3; } else { lookD = 13; lookP = -.24f; lookU = 3.6f; } }
            if (caveRoof) { bool r = on || cam.p < .55f && InCave(cam.x, cam.z); if (caveRoof.gameObject.activeSelf != r) caveRoof.gameObject.SetActive(r); }
            return on;
        }

        // ───────── 풍경 ─────────
        static Material crysA, crysB;
        static Material Crys(bool a)
        {
            if (!crysA) { crysA = KeepMat("glow", "_EMISSION"); SetGlow(crysA, new Color(.55f, .88f, 1), 1.1f); crysB = KeepMat("glow", "_EMISSION"); SetGlow(crysB, new Color(.74f, .6f, 1), 1.1f); }
            return a ? crysA : crysB;
        }
        /// 빛나는 수정처럼 한 재질로 칠한 덩어리
        GameObject MakeGlow(Baker b, string name, Transform parent, Material m)
        {
            var g = b.Make(name, parent, false); var r = g.GetComponent<MeshRenderer>(); if (r) { var L = new Material[r.sharedMaterials.Length]; for (int i = 0; i < L.Length; i++) L[i] = m; r.sharedMaterials = L; }
            return g;
        }
        readonly List<UnityEngine.Object> mapRes = new List<UnityEngine.Object>(); // 이 맵에서만 쓰는 그림과 재질 (맵을 바꿀 때 지움)
        void FreeMapRes() { foreach (var o in mapRes) if (o) Destroy(o); mapRes.Clear(); brSegs.Clear(); brCaps.Clear(); caveRoof = null; ics.Clear(); windFlags.Clear(); climb.on = false; slowT = 0; boostT = 0; Reset3(); evTm = 30 + Rnd * 20; evW = false; }

        static readonly string[] RK = { "#7d89a5", "#8d99b4", "#6e7a97" }, RKC = { "#4a4f6e", "#565b7c", "#3f4462" };
        void RimRocks(List<Vector2> ps, float depth, float y0 = -.9f)
        {
            for (int i = 0; i < ps.Count; i++)
            {
                var v = ps[i]; if (MI == 6 && Mathf.Abs(Mathf.Abs(v.x) - Maps.BRX) < 1.9f && v.y < -5.5f && v.y > -19.5f) continue;
                for (float y = y0; y > -depth; y -= (Mob ? 3.4f : 2.6f) + R1())
                {
                    float k = (1.5f + R1() * 1.2f) * (Mob ? 1.25f : 1);
                    if (!PlaceModel("rock", v.x + (R1() - .5f) * .7f, y - k * .75f, v.y + (R1() - .5f) * .7f, k * 1.7f, false, R1() * 6.28f)) put("low", M(T(v.x, y - k * .5f, v.y), RY(R1() * 6), Sc(k, k * .9f, k * .9f)), RK[i % 3]);
                }
            }
        }
        /// 층 사이 낭떠러지에 박힌 바위들 (사다리와 비탈은 비워 둔다)
        void CliffRocks()
        {
            float wz = MD.wz; var L = new List<Vector2>();
            for (float z = wz - 26; z < wz + 26; z += .5f) for (float x = -25; x < 25; x += .5f)
                {
                    if (sd(x, z) > -.2f || !Steep(x, z) || R1() > .5f) continue; bool bad = false;
                    foreach (var l in MD.lad) if (Hyp(x - l.x, z - l.y) < 1.5f) bad = true;
                    foreach (var p in L) if ((p - new Vector2(x, z)).sqrMagnitude < 1.7f) bad = true;
                    if (bad) continue; L.Add(new Vector2(x, z)); float k = .8f + R1() * .55f;
                    if (!PlaceModel("rock", x, outH(x, z) - .75f, z, k * 1.5f, false, R1() * 6.28f)) Rock(x, z, k * .7f);
                }
        }
        void Ladder(Vector3 l)
        {
            bool o = l.z > 0; float a = o ? Mathf.PI / 2 : 0, h0 = Mathf.Min(outH(l.x - (o ? .8f : 0), l.y - (o ? 0 : .8f)), outH(l.x + (o ? .8f : 0), l.y + (o ? 0 : .8f)));
            // 낮은 쪽으로 살짝 기대어 세운다
            float s = outH(l.x + (o ? .8f : 0), l.y + (o ? 0 : .8f)) > h0 + .5f ? -1 : 1; var b = M(T(l.x + (o ? .42f * s : 0), h0, l.y + (o ? 0 : .42f * s)), RY(a), RX(-.16f * s * (o ? -1 : 1) * (o ? -1 : 1)));
            if (Has("ladder")) { var q = Low("ladder").size; Lay("ladder", b * M(T(0, -.12f, 0), Sc(1.02f / q.x, LADH / q.y, .26f / q.z))); return; }
            foreach (var e in new[] { -1f, 1f }) { put("box", b * M(T(.38f * e, 1.35f, 0), Sc(.1f, 2.9f, .1f)), "#8b5e3c"); put("mid", b * M(T(.38f * e, 2.82f, 0), Sc(.11f, .08f, .11f)), SN); }
            for (int i = 0; i < 9; i++) put("box", b * M(T(0, .2f + i * .3f, 0), Sc(.76f, .07f, .09f)), "#d0a069");
        }

        /// 나무와 바위를 두지 않을 곳: 폭포 앞과 절벽, 동굴 둘레
        bool NoScenery(float x, float z) => NoScenery3(x, z) || MI == 8 && z < -26 && z > -37 || MI == 7 && Hyp(x - Maps.CAVE.x, z - Maps.CAVE.y) < Maps.CAVE.z + 5.5f;

        /// BuildScenery 안에서 부른다 (나무·바위를 합치는 중)
        void MoreRocks()
        {
            if (MD.cliff) CliffRocks();
            if (MI == 6)
            {
                RimRocks(Contour(1.15f, Mob ? 2.4f : 1.7f, Fld1), 14); RimRocks(Contour(1.15f, Mob ? 2.4f : 1.7f, Fld2), 14);
                // 골짜기에서 솟은 바위기둥과 소나무
                var L = new List<Vector2> { new Vector2(0, -12.5f) };
                for (int i = 0; i < 400 && L.Count < (Mob ? 16 : 24); i++)
                {
                    float x = (R1() - .5f) * 84, z = -12 + (R1() - .5f) * 70, s = Mathf.Min(Mathf.Min(Fld1(x, z), Fld2(x, z)), sd(x, z)); if (s < 5.5f || s > 26 || z > 4 && Mathf.Abs(x) < 24) continue;
                    bool bad = false; foreach (var p in L) if ((p - new Vector2(x, z)).magnitude < 6.5f) bad = true; if (!bad) L.Add(new Vector2(x, z));
                }
                for (int i = 0; i < L.Count; i++)
                {
                    var p = L[i]; float top = i == 0 ? -4.5f : -1.5f - R1() * 6, w = 1.7f + R1() * 1.5f;
                    if (Has("pillar")) { float ph = top + 17; LaySize("pillar", p.x, -17, p.y, R1() * 6.28f, w * 2.5f, ph + .6f, w * 2.5f); if (i % 3 != 1) PlaceModel("pine", p.x, top + .1f, p.y, 2 + R1() * 1.2f, true, R1() * 6.28f); continue; }
                    for (float y = top; y > -16; y -= 2.4f) { put("low", M(T(p.x + (R1() - .5f) * .5f, y - 1.3f, p.y + (R1() - .5f) * .5f), RY(R1() * 6), Sc(w, 1.9f, w * .9f)), RK[Mathf.FloorToInt(R1() * 2.99f)]); w *= 1.12f; }
                    put("mid", M(T(p.x, top + .35f, p.y), Sc(1.7f, .5f, 1.6f)), SN);
                    if (i % 3 != 1) PlaceModel("pine", p.x, top + .55f, p.y, 2 + R1() * 1.2f, true, R1() * 6.28f);
                }
                for (int i = 0; i < 26; i++) { float x = (R1() - .5f) * 86, z = -12 + (R1() - .5f) * (Mathf.Abs(x) > 22 ? 60 : 9); put("low", M(T(x, -13 + R1() * 2, z), Sc(3 + R1() * 3, .8f, 2 + R1() * 1.6f)), "#e8eefc"); } // 골짜기 안개
            }
            if (MI == 9) { RimRocks(Contour(1.5f, 2.2f), 5, -1.2f); RimRocks(Contour(1.5f, 2.2f, null, 0, -14, 1), 5, -1.2f); }
        }

        void MoreScenery()
        {
            if (MD.lad != null) foreach (var l in MD.lad) Ladder(l);
            if (MI == 5)
            {
                Cabin(-13, -34, .15f, "#b98258", "#7d4c2b"); Cabin(10, -35, -.12f, "#8fa58a", "#5b4632", .9f);
                Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); });
            }
            if (MI == 6)
            {
                BorderRope(Contour(.4f, .8f, Fld1)); BorderRope(Contour(.4f, .8f, Fld2));
                foreach (var p in new[] { new Vector2(-19.4f, 8), new Vector2(19.4f, 8), new Vector2(-12, -5.6f), new Vector2(12, -5.6f), new Vector2(-12, -19.4f), new Vector2(12, -19.4f), new Vector2(0, -29.4f) }) Post(p.x, p.y);
            }
            if (MI == 9)
            {
                BorderRope(Contour(.4f, .8f)); BorderRope(Contour(.4f, .8f, null, 0, -14, 1));
                foreach (var p in new[] { new Vector2(12, -9), new Vector2(18, -18.5f), new Vector2(5, -30.5f), new Vector2(-5, -30.5f), new Vector2(-18, -18.5f), new Vector2(-12, -9) }) { float x = p.x, z = p.y; for (int k = 0; k < 40 && sd(x, z) > -.3f; k++) { x *= .98f; z = -14 + (z + 14) * .98f; } Post(x, z); }
            }
            if (MI >= 10) Scenery3();
            if (MI == 7) CaveScenery();
            if (MI == 8) { Waterfall(); Ring(22, 1.2f, (x, z, i) => { if (z < -22) return; if (i % 4 == 0) Post(x, z); else if (i % 4 == 2) Ice(x, z, 1.4f); }); }
        }
        /// 낭떠러지 가장자리: 말뚝과 밧줄
        void BorderRope(List<Vector2> ps)
        {
            bool gap(Vector2 v) => MI == 6 && Mathf.Abs(Mathf.Abs(v.x) - Maps.BRX) < 1.75f && v.y < -5.5f && v.y > -19.5f;
            Vector2 o = default; bool has = false; int n = ps.Count;
            for (int i = 0; i <= n; i += 2)
            {
                var v = ps[i % n]; if (gap(v)) { has = false; continue; }
                float h = outH(v.x, v.y);
                if (i < n && !Stake(v.x, h, v.y, 1.1f, i)) { put("cyl", M(T(v.x, h - .1f, v.y), Sc(.065f, 1.05f, .065f)), "#8b6a4c"); put("low", M(T(v.x, h + .97f, v.y), Sc(.11f, .08f, .11f)), SN); }
                if (has && (o - v).magnitude < 3.2f) { Rail(o, v, .7f, .045f, .045f, "#c9a878"); Rail(o, v, .37f, .04f, .04f, "#c9a878"); }
                o = v; has = true;
            }
        }

        void CaveScenery()
        {
            if (CaveArt()) return;
            float x0 = Maps.CAVE.x, z0 = Maps.CAVE.y, cr = Maps.CAVE.z; var ga = new Baker(); var gb = new Baker();
            // 안쪽 벽: 뒤쪽은 높고, 카메라 쪽은 낮은 바위만 둬서 캐릭터를 가리지 않는다
            for (int i = 0; i < 46; i++)
            {
                float a = i / 46f * 6.283f, q = cr + 1.3f + R1() * .7f, x = x0 + Mathf.Sin(a) * q, z = z0 + Mathf.Cos(a) * q, m = CaveSide(z); if (z > z0 + cr - 1.6f && Mathf.Abs(x - x0) < 3.6f) continue;
                float k = Mix(.75f, 2.1f, m) + R1() * .6f; float h = outH(x0 + Mathf.Sin(a) * (cr + .3f), z0 + Mathf.Cos(a) * (cr + .3f));
                put("low", M(T(x, h + .35f * k, z), RY(R1() * 6), Sc(k * .95f, 1.25f * k, k * .85f)), RKC[i % 3]);
                if (m > .5f)
                {
                    float X = x0 + Mathf.Sin(a) * (cr + 1.9f), Z = z0 + Mathf.Cos(a) * (cr + 1.9f); // 처마처럼 나온 바위와 매달린 고드름
                    put("low", M(T(X, h + 5.4f + R1() * .8f, Z), RY(R1() * 6), Sc(2.3f, 1.1f + R1() * .5f, 2)), RKC[(i + 1) % 3]);
                    put("mid", M(T(X, h + 6.6f + R1() * .5f, Z), Sc(1.9f, .5f, 1.7f)), SN);
                    for (int j = 0; j < 2; j++) { float ia = a + (R1() - .5f) * .16f, iq = cr + .5f + R1() * .8f; (R1() < .5f ? ga : gb).Put("cone", M(T(x0 + Mathf.Sin(ia) * iq, h + 5 + R1() * .4f, z0 + Mathf.Cos(ia) * iq), RX(Mathf.PI), Sc(.13f + R1() * .07f, .9f + R1() * 1.7f, .13f + R1() * .07f)), "#bfe8fb"); }
                }
            }
            // 통로 양옆 바위
            foreach (var s in new[] { -1f, 1f }) for (float z = -17.2f; z <= -8.6f; z += 1.25f) { float k = .95f + R1() * .4f; put("low", M(T(x0 + s * (3.05f + R1() * .3f), .35f * k, z), RY(R1() * 6), Sc(k * .8f, 1.25f * k, k * .8f)), RKC[Mathf.FloorToInt(R1() * 2.99f)]); }
            // 바위 문
            { float ez = -7.7f; foreach (var s in new[] { -1f, 1f }) { put("low", M(T(x0 + s * 3.2f, 1.3f, ez), RY(.3f * s), Sc(1.35f, 2.7f, 1.4f)), "#565b7c"); put("low", M(T(x0 + s * 2.6f, 3.3f, ez), RY(-.4f * s), Sc(1.2f, 1, 1.2f)), "#4a4f6e"); }
              for (int i = 0; i < 5; i++) { float x = x0 - 2.4f + i * 1.2f, up = 3.75f + .35f * Mathf.Sin(i * .785f); put("low", M(T(x, up, ez), RY(R1() * 6), Sc(1, .75f, 1)), RKC[i % 3]); put("mid", M(T(x, up + .6f, ez), Sc(.9f, .35f, .85f)), SN); ga.Put("cone", M(T(x + .2f, up - .5f, ez + .35f), RX(Mathf.PI), Sc(.1f, .35f + R1() * .4f, .1f)), "#bfe8fb"); } }
            // 벽을 따라 빛나는 수정
            for (int i = 0; i < 15; i++)
            {
                float a = i / 15f * 6.283f + .2f, x = x0 + Mathf.Sin(a) * (cr + .55f), z = z0 + Mathf.Cos(a) * (cr + .55f); if (z > z0 + cr - 2 && Mathf.Abs(x - x0) < 4) continue;
                float h = outH(x, z), sz = CaveSide(z) > .3f ? 1 : .55f; var g = i % 2 == 0 ? ga : gb;
                for (int j = 0; j < 4; j++) g.Put("cone", M(T(x + (R1() - .5f) * .7f, h + .1f, z + (R1() - .5f) * .5f), RZ((R1() - .5f) * .8f), RX((R1() - .5f) * .6f), Sc(.2f * sz, (.9f + R1() * 1.1f) * sz, .2f * sz)), "#bfe8fb");
                if (i % 2 == 0) { var l = AddLamp(x0 + Mathf.Sin(a) * (cr - .8f), h + 1.4f, z0 + Mathf.Cos(a) * (cr - .8f), 6.5f); if (l) l.color = i % 4 == 0 ? new Color(.35f, .75f, 1) : new Color(.62f, .42f, 1); }
            }
            foreach (var p in new[] { new Vector2(-4, 3), new Vector2(4, -3), new Vector2(0, 0) }) { var l = AddLamp(x0 + p.x, 2.2f, z0 + p.y, 9); if (l) l.color = new Color(.5f, .62f, 1); }
            MakeGlow(ga, "하늘빛 수정", mapRoot, Crys(true)); MakeGlow(gb, "보랏빛 수정", mapRoot, Crys(false));
            // 올려다볼 때만 보이는 천장 (평소에는 위에서 보는 화면을 가리지 않게 꺼 둔다)
            caveRoof = Part.Pivot(mapRoot, "동굴 천장", Vector3.zero); var rb = new Baker(); ga.Clear(); gb.Clear();
            rb.Put("low", M(T(x0, 10.6f, z0), Sc(cr + 3, 1.6f, cr + 3)), "#2e3352");
            for (int i = 0; i < 34; i++) { float a = i / 34f * 6.283f, q = cr - .6f + R1() * 2; rb.Put("low", M(T(x0 + Mathf.Sin(a) * q, 7.4f + R1() * 2.2f, z0 + Mathf.Cos(a) * q), Sc(2.4f, 2, 2.4f)), "#3a3f5e"); }
            for (int i = 0; i < 110; i++) { float a = R1() * 6.283f, q = Mathf.Sqrt(R1()) * (cr + .3f), w = .12f + R1() * .12f; (i % 2 == 0 ? ga : gb).Put("cone", M(T(x0 + Mathf.Sin(a) * q, 10.1f - q * q / (cr * cr) * 2.3f, z0 + Mathf.Cos(a) * q), RX(Mathf.PI), Sc(w, 1 + R1() * 3, w)), "#bfe8fb"); }
            rb.Make("천장 바위", caveRoof, false); MakeGlow(ga, "천장 고드름 1", caveRoof, Crys(true)); MakeGlow(gb, "천장 고드름 2", caveRoof, Crys(false));
            caveRoof.gameObject.SetActive(false);
        }

        /// 굽은 면 하나: 점마다 색을 정하고 그 색을 작은 그림으로 만들어 입힌다
        void Surf(string name, int nu, int nv, float smooth, Func<float, float, (Vector3, Color)> f)
        {
            int W = nu + 1, H = nv + 1; var v = new Vector3[W * H]; var uv = new Vector2[W * H]; var px = new Color32[W * H]; var t = new int[nu * nv * 6];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { var q = f((float)i / nu, (float)j / nv); int o = j * W + i; v[o] = q.Item1; px[o] = q.Item2; uv[o] = new Vector2((i + .5f) / W, (j + .5f) / H); }
            for (int j = 0, k = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int o = j * W + i; t[k++] = o; t[k++] = o + 1; t[k++] = o + W; t[k++] = o + 1; t[k++] = o + W + 1; t[k++] = o + W; }
            var me = new Mesh { name = Baker.TAG + name }; me.vertices = v; me.uv = uv; me.triangles = t; me.RecalculateNormals(); me.RecalculateBounds();
            var tx = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; tx.SetPixels32(px); tx.Apply(false);
            var m = new Material(Mats.Base); m.color = Color.white; m.SetColor("_BaseColor", Color.white); m.mainTexture = tx; m.SetTexture("_BaseMap", tx); m.SetFloat("_Smoothness", smooth); mapRes.Add(tx); mapRes.Add(m);
            var go = new GameObject(name); go.transform.SetParent(mapRoot, false); go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
        void Waterfall()
        {
            const float z0 = -31; float h0 = outH(0, -26), top = h0 + 19;
            Color[] rk = { Pal.H("#66718c"), Pal.H("#7b87a4"), Pal.H("#58627e") }; Color snw = Pal.H("#f2f6ff"), fr = Pal.H("#f0faff"), md = Pal.H("#a9def5"), dp = Pal.H("#63b3e0"), tq = Pal.H("#8fdcec");
            float fm(float y) { float q = (y - h0) / 4.6f; return q - Mathf.Floor(q); }
            float cl(float x, float y) => z0 - 1.6f + .012f * x * x + 1.1f * vn(x * .3f, y * .3f) + .5f * vn(x * .9f + 7, y * .8f) - .9f * Sm(.55f, .95f, fm(y));
            Surf("폭포 절벽", 52, 26, .1f, (u, v) =>
            {
                float x = -27 + u * 54, y = h0 - 3 + v * (top - h0 + 3), sn = Mathf.Clamp01(Sm(.9f, 1, fm(y)) * (Mathf.Abs(x) > 6.8f ? 1 : 0) + Sm(top - 1.2f, top, y));
                var c = Color.Lerp(rk[((Mathf.FloorToInt(x * .7f + y * .5f) % 3) + 3) % 3], Pal.H("#8c97b4"), .35f * vn(x * .5f, y * .5f)); return (new Vector3(x, y, cl(x, y)), Color.Lerp(c, snw, sn));
            });
            for (int i = 0; i < 36; i++) { float x = -26 + i * 1.5f; put("mid", M(T(x, top + .2f, cl(x, top) + .6f), Sc(1.3f, .55f + R1() * .3f, 1.4f)), SN); }
            if (WaterfallArt(h0, z0)) { for (int i = 0; i < 2; i++) { var l = AddLamp(0, h0 + 2.5f + i * 7, z0 + 6, 11); if (l) l.color = new Color(.5f, .82f, 1); } return; }
            const float H = 16.2f; float wd(float v) => 5.2f + 1.6f * (1 - v); float gs(float v, float a, float w) => Mathf.Exp(-(v - a) / w * ((v - a) / w));
            float lip(float v) => 1.15f * gs(v, .36f, .045f) + gs(v, .68f, .04f) + .7f * gs(v, .97f, .03f); // 폭포가 층층이 얼어서 튀어나온 턱
            float fl(float x, float v) => Mathf.Pow(Mathf.Abs(Mathf.Sin(x * 2.3f + 3 * vn(x * .8f, v * 5))), .6f); // 세로 주름
            float fz(float u, float v) { float x = u * wd(v); return z0 + .25f + 3.4f * Mathf.Pow(1 - Sm(0, .3f, v), 1.6f) * (1 - .35f * u * u) + lip(v) + .42f * fl(x, v) * (1 - .4f * Mathf.Abs(u)) + .25f * vn(x * 1.3f, v * 9) - 1.4f * Sm(.78f, 1, Mathf.Abs(u)); }
            Surf("언 폭포", Mob ? 48 : 64, Mob ? 56 : 80, .55f, (u0, v) =>
            {
                float u = u0 * 2 - 1, x = u * wd(v), r = fl(x, v), k = Mathf.Clamp01(.25f + .6f * r + .5f * Mathf.Min(1, lip(v) * 1.2f) + .4f * Sm(.8f, 1, Mathf.Abs(u)));
                var c = k > .6f ? Color.Lerp(md, fr, (k - .6f) / .4f) : Color.Lerp(dp, md, k / .6f); c = Color.Lerp(c, tq, .35f * (1 - Sm(0, .25f, v)) * (1 - r)); return (new Vector3(x, h0 - .25f + v * H, fz(u, v)), c);
            });
            var g = new Baker();
            foreach (var lv in new[] { .36f, .68f, .97f }) for (float x = -wd(lv) + .3f; x < wd(lv) - .3f; x += .34f + R1() * .2f) { float u = x / wd(lv), l = .5f + R1() * 1.5f * (1 - Mathf.Abs(u) * .5f), w = .07f + R1() * .05f; g.Put("cone", M(T(x, h0 - .25f + (lv - .012f) * H, fz(u, lv) - .15f), RX(Mathf.PI), Sc(w, l, w)), "#bfe8fb"); }
            MakeGlow(g, "폭포 고드름", mapRoot, Crys(true));
            put("mid", M(T(0, h0 + .02f, z0 + 3.9f), Sc(8.5f, .1f, 1.7f)), "#9fdcf2"); put("mid", M(T(0, h0 + .06f, z0 + 3.9f), Sc(5.5f, .1f, 1.1f)), "#c8f0fb");
            for (int i = 0; i < 16; i++) { float x = (R1() - .5f) * 16, k = .4f + R1() * .5f; put("low", M(T(x, h0 + .15f * k, z0 + 4.1f + R1() * .7f), RY(R1() * 6), Sc(k, .45f * k, .8f * k)), i % 2 == 0 ? "#bfe8fb" : "#d8f3ff"); }
            for (int i = 0; i < 2; i++) { var l = AddLamp(0, h0 + 2.5f + i * 7, z0 + 5, 11); if (l) l.color = new Color(.5f, .82f, 1); }
        }

        // ───────── 이벤트 ─────────
        float evTm; bool evW;
        class IcFall { public float x, z, t; public Transform sh, ic; public bool hit, art; }
        readonly List<IcFall> ics = new List<IcFall>();

        void BuildMore()
        {
            if (MI >= 10) Build3();
            if (MI == 6) BuildBridges();
            if (MI == 9)
            {
                var c = Contour(.45f, 1); for (int i = 0; i < 9 && c.Count > 0; i++) { var v = c[i * c.Count / 9]; var p = EvP("바람 깃발", v.x, v.y); if (WindFlag(p, i)) continue; EA(p, "cyl", "#8b5e3c", Vector3.zero, new Vector3(.06f, 2.2f, .06f)); Flag(p, i % 2 == 0 ? "#e0483e" : "#f2b93d", new Vector3(.06f, 1.95f, 0), 1.7f); }
            }
        }

        /// 놀다가 생기는 물건 (눈 더미, 얼음 조각). 너무 쌓이면 오래된 것부터 사라진다
        void SpawnOb(string t, float x, float z, float k, float hop)
        {
            if (sd(x, z) > -.6f || Steep(x, z)) return;
            int live = 0; foreach (var q in OB) if (q.dyn && q.s == 0) live++;
            if (live >= 24) foreach (var q in OB) if (q.dyn && q.s == 0) { q.s = 2; if (q.tr) Destroy(q.tr.gameObject); q.tr = null; break; }
            long sv = seed; seed = 1 + (long)(Rnd * 1e6f); var o = AddOb(t, x, z, k); seed = sv; o.dyn = true; o.hop = hop;
        }
        void ClearDyn() { for (int i = OB.Count - 1; i >= 0; i--) if (OB[i].dyn) { if (OB[i].tr) Destroy(OB[i].tr.gameObject); OB.RemoveAt(i); } }

        void MoreStep(float dt)
        {
            slowT = Mathf.Max(0, slowT - dt);
            if (boostT > 0) { boostT -= dt; if (boostT <= 0) Toast("코인 2배 시간이 끝났어요", 2.5f, "coin"); }
            if (MI >= 10) Step3(dt);
            if (MI == 5) Cornice(dt); else if (MI == 6) BridgeWind(dt); else if (MI == 7) IcicleStep(dt); else if (MI == 8) IceFall(dt);
            else if (MI == 9 && wdOn && wdV > .5f && P.rolling) EvDone("gust", 170, "돌풍이 눈덩이를 밀어요! 바람 반대쪽으로 굴려요.", P.x, P.z);
        }

        // 맵 6: 윗층 가장자리를 걸으면 눈처마가 무너져 아래층에 눈 더미가 쌓인다
        void Cornice(float dt)
        {
            evTm -= dt; if (evTm > 0) return;
            float hp = outH(P.x, P.z); if (hp > .9f && !climb.on)
                for (int k = 0; k < 8; k++)
                {
                    float a = k / 8f * 6.283f, sx = Mathf.Sin(a), sz = Mathf.Cos(a), x = P.x + sx * 1.8f, z = P.z + sz * 1.8f, lx = P.x + sx * 3.4f, lz = P.z + sz * 3.4f;
                    if (sd(x, z) > -1 || hp - outH(x, z) < .9f || sd(lx, lz) > -1 || Hyp(lx, lz) < B.CAMP + 2.5f) continue;
                    evTm = 45 + Rnd * 25; shake = Mathf.Max(shake, .3f); Snd("burst", .7f); Puff(x, hp - outH(x, z), z, 70, PSnow, 4, 3, .12f, 1.4f);
                    for (int j = 0; j < 4; j++) { float px = lx + (Rnd - .5f) * 2.6f, pz = lz + (Rnd - .5f) * 2.6f; if (Mathf.Abs(outH(px, pz) - outH(lx, lz)) < .3f) SpawnOb("drift", px, pz, .9f + Rnd * .5f, .8f); }
                    if (!EvHas("cornice")) EvDone("cornice", 120, "눈처마가 와르르! 아래층 눈 더미를 붙이면 눈덩이가 커져요.", P.x, P.z);
                    else Toast("와르르! 아래층에 눈 더미가 쌓였어요", 3, "ball");
                    return;
                }
            evTm = 3;
        }
        // 맵 7: 다리 위에서 바람이 불면 잠깐 느려진다
        void BridgeWind(float dt)
        {
            BridgeStep(dt); bool on = wdOn && wdV > .2f;
            if (on && !evW && Maps.OnBridge(P.x, P.z)) { evW = true; slowT = 10; Snd("wind"); if (!EvHas("wind7")) EvDone("wind7", 130, "다리가 흔들흔들! 10초 동안 천천히 건너요.", P.x, P.z); else Toast("바람에 다리가 흔들려요. 잠깐 느려져요", 3, "map"); }
            if (!wdOn) evW = false;
        }
        // 맵 8: 천장에서 고드름이 떨어진다 (그림자 → 2초 뒤 쿵)
        void IcicleStep(float dt)
        {
            bool inC = InCave(P.x, P.z); evTm -= dt; if (evTm > 9) evTm = 4;
            if (evTm <= 0 && inC)
            {
                evTm = 5 + Rnd * 4;
                for (int k = 0; k < 10; k++)
                {
                    float x = P.x + (Rnd - .5f) * 8, z = P.z + (Rnd - .5f) * 8; if (sd(x, z) > -1 || !InCave(x, z)) continue;
                    var f = new IcFall { x = x, z = z }; f.sh = Part.Add(mapRoot, "cyl", "#2b3159", new Vector3(x, outH(x, z) + .5f, z), new Vector3(.1f, .012f, .1f)); f.sh.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (HasIce()) { f.art = true; f.ic = LowPart(mapRoot, ICEK[Rnd < .5f ? 0 : 1], IceMat(Rnd < .5f), new Vector3(x, 14, z), 1.5f); }
                    else { f.ic = Part.Add(mapRoot, "cone", "#bfe8fb", new Vector3(x, 14, z), new Vector3(.26f, 1.2f, .26f), new Vector3(180, 0, 0)); f.ic.GetComponent<MeshRenderer>().sharedMaterial = Crys(true); }
                    ics.Add(f);
                    if (!EvHas("icedrop")) EvDone("icedrop", 140, "천장에서 고드름이 떨어져요! 그림자를 피해요.", P.x, P.z);
                    break;
                }
            }
            for (int i = ics.Count - 1; i >= 0; i--)
            {
                var c = ics[i]; c.t += dt; float g = outH(c.x, c.z), u = Mathf.Clamp01(c.t / 2);
                if (c.sh) { float r = .15f + .5f * u; c.sh.localScale = new Vector3(r, .012f, r); int q = Mathf.Clamp(ciz(c.z), 0, N - 1) * N + Mathf.Clamp(ci(c.x), 0, N - 1); c.sh.localPosition = new Vector3(c.x, g + (snow[q] == 1 ? SNOWH + .12f : .04f), c.z); }
                if (c.ic) { float f = Mathf.Clamp01((c.t - 1.45f) / .55f); c.ic.localPosition = new Vector3(c.x, g + (c.art ? 0 : 1.2f) + 11 * (1 - f * f), c.z); }
                if (c.t < 2) continue;
                shake = Mathf.Max(shake, .15f); Snd("burst", .25f); Snd("cling"); Puff(c.x, .3f, c.z, 26, PIce, 3, 3, .06f, .9f);
                foreach (var b in balls) { float dx = b.x - c.x, dz = b.z - c.z, d = Mathf.Max(.01f, Hyp(dx, dz)); if (!b.head && d < rad(b.g) + .4f) { b.wob = 1; b.kt = .15f; b.kx = dx / d * 1.6f; b.kz = dz / d * 1.6f; } } // 눈덩이는 살짝 튕기기만
                if (Hyp(P.x - c.x, P.z - c.z) < .8f && P.fall <= 0) Tumble();
                SpawnOb("ice", c.x, c.z, .5f, .6f);
                if (c.sh) Destroy(c.sh.gameObject); if (c.ic) Destroy(c.ic.gameObject); ics.RemoveAt(i);
            }
        }
        // 맵 9: 폭포 얼음이 깨져 얼음 조각이 쏟아지고 20초 동안 코인 2배
        void IceFall(float dt)
        {
            if (Mathf.Abs(P.x) < 14 && P.z < -16 && Rnd < dt * 8) Puff((Rnd - .5f) * 6, 13 + Rnd * 2, -27.6f, 1, PIce, .2f, .1f, .03f, 1.6f); // 똑똑 떨어지는 얼음 가루
            evTm -= dt;
            if (evTm < 3 && !evW) { evW = true; Toast("쩌저적… 폭포 얼음에 금이 가요!", 3, "map"); Snd("bonk"); }
            if (evTm < 3 && evTm > 0) shake = Mathf.Max(shake, .05f);
            if (evTm > 0) return;
            evTm = 60 + Rnd * 30; evW = false; shake = Mathf.Max(shake, .35f); Snd("burst", .9f); Snd("cling");
            for (int j = 0; j < 9; j++) Puff((Rnd - .5f) * 9, 3 + Rnd * 9, -26.8f, 9, PIce, 2.5f, 1.5f, .08f, 1.5f);
            for (int j = 0; j < 9; j++) SpawnOb("ice", (Rnd - .5f) * 16, -24.5f + Rnd * 5, .45f + Rnd * .25f, 1);
            boostT = 20;
            if (!EvHas("icefall")) EvDone("icefall", 160, "폭포 얼음이 와장창! 20초 동안 코인이 2배예요.", P.x, P.z);
            else Toast("와장창! 얼음 조각이 쏟아졌어요. 20초 동안 코인 2배", 3.5f, "coin");
        }
    }
}
