// 맵 11~15: 별빛 산 정상, 산사태 비탈, 얼어붙은 호수, 썰매 내리막, 북극곰 골짜기
//  - 땅 모양과 크기는 SKData.cs 의 BuildElevenToFifteen 에서 정한다
//  - 한 손 조작: 썰매와 낚시 의자는 옆에 가만히 서면 저절로 타고 앉는다. 타는 동안 KICK은 '내리기', '낚기'가 된다
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        // ───────── 맵을 바꿀 때 처음으로 ─────────
        void Reset3()
        {
            fl = null; sledOn = false; sledB = 0; sledCd = 1; fishOn = false; fishCd = 1; fishBite = false; fishShow = 0; idleT = 0; P.sit = false; ivx = ivz = 0;
            wishCd = 0; wishSw = 0; aubT = 0; wishT = null; SparkClear(); avT = 50; avW = false; avWarnT = 0; rogueOn = false; rogueT = 40 + Rnd * 20; rogueW = false; rogue = null; sledTr = null; rodTr = lineTr = bobTr = fishItem = null;
            mom = cub = null; toyTr = null; calmT = 0; fedT = 0; denCd = 0; chests.Clear(); cracks.Clear(); melts.Clear(); Reset4();
        }

        /// 눈이 있으면 눈 위, 없으면 땅 위 높이
        float TopY(float x, float z) { int q = Mathf.Clamp(ciz(z), 0, N - 1) * N + Mathf.Clamp(ci(x), 0, N - 1); return outH(x, z) + (disp[q] > 128 ? SNOWH * (hard[q] > 0 ? .3f : .72f) : 0); }
        float TopSoft(float x, float z) { float a = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) a += TopY(x + i * .3f, z + j * .3f) - outH(x + i * .3f, z + j * .3f); return outH(x, z) + a / 9; }
        void RockAt(float x, float y, float z, float size, float yaw) { bool o = batching; batching = true; if (!PlaceModel("rock", x, y, z, size, false, yaw)) put("mid", M(T(x, y + size * .3f, z), RY(yaw), Sc(size * .5f, size * .38f, size * .45f)), "#8d99b4"); batching = o; }
        /// 곰 굴 둘레에는 나무와 바위를 두지 않는다. 구름 위 정상 둘레에는 아무것도 없다
        bool NoScenery3(float x, float z) => MI >= 15 ? NoScenery4(x, z) : MI == 10 || MI == 14 && sd(x, z) < 4 && Maps.rbox(x, z + 6, 23, 21, 10) < 0 || MI == 11 && z < -27 && z > -37;

        // ───────── 저절로 움직이는 동안 (날아가기, 썰매, 낚시). true면 보통 조작을 쉰다 ─────────
        class FlS { public float vx, vz, t, d; }
        FlS fl;
        public bool Busy => fl != null || sledOn || fishOn || photoOn;
        bool RideStep(float dt)
        {
            if (fl != null)
            {
                fl.t -= dt; P.fall = B.fallT - .25f; P.sp = 0; float nx = P.x + fl.vx * dt, nz = P.z + fl.vz * dt;
                if (sd(nx, nz) < -.35f && Hyp(nx, nz) > B.CAMP - .2f) { P.x = nx; P.z = nz; }
                P.y = TopY(P.x, P.z) + Mathf.Sin(Mathf.Clamp01(fl.t / fl.d) * Mathf.PI) * 1.8f; if (fl.t <= 0) { fl = null; Snd("fall"); Puff(P.x, .2f, P.z, 20, PSnow, 2, 2, .07f, .8f); }
                return true;
            }
            if (sledOn) { SledRide(dt); return true; }
            if (fishOn) { FishSit(dt); return true; }
            return photoOn;
        }
        /// 휙 날아가기. 날아갈 곳이 벽이면 맵 가운데 쪽으로 날린다
        void Fling(float a, float v, float sec)
        {
            float ex = P.x + Mathf.Sin(a) * v * sec, ez = P.z + Mathf.Cos(a) * v * sec;
            if (sd(ex, ez) > -.8f || Hyp(ex, ez) < B.CAMP) { float bestS = 1e9f; for (int k = 0; k < 16; k++) { float b = a + k * .3927f, x = P.x + Mathf.Sin(b) * v * sec, z = P.z + Mathf.Cos(b) * v * sec, s = Mathf.Max(sd(x, z), -3) + (Hyp(x, z) < B.CAMP ? 5 : 0) + Mathf.Min(k, 16 - k) * .12f; if (s < bestS) { bestS = s; a = b; } } }
            fl = new FlS { vx = Mathf.Sin(a) * v, vz = Mathf.Cos(a) * v, t = sec, d = sec }; P.a = a + Mathf.PI; P.rolling = false; Kroll = false; P.kick = 0; P.run = false; P.safe = B.fallSafe; shake = Mathf.Max(shake, .3f); Snd("bonk"); Snd("whoosh");
        }
        /// KICK을 눌렀을 때 먼저 확인. true면 발차기를 하지 않는다
        bool BusyKick()
        {
            if (fl != null) return true;
            if (sledOn) { SledEnd(false, "썰매에서 내렸어요"); return true; }
            if (fishOn) { FishPull(); return true; }
            return photoOn || MI == 19 && Knock();
        }
        string KickWord => fishOn ? "낚기!" : sledOn ? "내리기" : MI == 19 && NearDoor() >= 0 ? "노크" : "KICK";
        string RideHint()
        {
            if (fishOn) return fishBite ? (IsMob ? "지금! 낚기!" : "지금! Space로 낚아채요!") : "찌가 쑥 들어갈 때까지 기다려요. 움직이면 일어나요";
            if (sledOn) return "눈이 쌓인 쪽으로 방향을 잡아요. 눈이 없으면 느려져요";
            if (P.rolling || P.fall > 0) return null;
            if (MI == 12 && fishCd <= 0 && Hyp(P.x - Maps.SEAT.x, P.z - Maps.SEAT.y) < 2.2f) return "의자 옆에 가만히 서면 앉아서 낚시해요";
            if (MI == 13 && sledCd <= 0 && Hyp(P.x - Maps.SlHome.x, P.z - Maps.SlHome.y) < 2.6f) return "썰매 옆에 가만히 서면 타요";
            return MI >= 15 ? RideHint4() : null;
        }
        float idleT; float SeatY(float x, float z, float top) => outH(x, z) + top - heroHip + .08f;

        // ───────── 매 프레임 (이벤트) ─────────
        void Step3(float dt)
        {
            var mi = MoveInput(); bool still = mi.sqrMagnitude < .01f && P.sp < .4f && !P.rolling && P.fall <= 0 && P.kick <= 0 && !Busy; idleT = still ? idleT + dt : 0;
            if (MI == 10) SummitStep(dt); else if (MI == 11) AvalStep(dt); else if (MI == 12) { LakeStep(dt); FishStep(dt); } else if (MI == 13) { SledStep(dt); RogueStep(dt); } else if (MI == 14) BearStep(dt); else if (MI >= 15) Step4(dt);
        }
        /// 이벤트를 다시 만났을 때는 짧은 알림만
        void Ev3(string k, int coin, string first, string again, float x, float z, string icon = "o_star") { if (!EvHas(k)) EvDone(k, coin, first, x, z); else if (again != null) Toast(again, 3, icon); }

        void Build3()
        {
            if (MI == 10) BuildWish(); else if (MI == 12) BuildFishing(); else if (MI == 13) BuildSled(); else if (MI == 14) BuildBears(); else if (MI >= 15) Build4();
        }
        void Scenery3()
        {
            if (MI == 10) SummitScenery();
            if (MI == 11)
            {
                // 비탈 위: 눈이 잔뜩 쌓인 바위 능선 (여기서 산사태가 시작된다)
                bool rg = Has("ridge"); // 앞줄은 낮게, 뒷줄은 높게 겹쳐서 길게 이어진 능선
                if (rg) for (int i = 0; i < 17; i++) { bool back = i >= 9; float x = back ? -23.5f + (i - 9) * 6.7f : -27 + i * 6.7f, z = back ? -33.6f - R1() * .8f : -30.2f - R1() * .9f; LaySize("ridge", x, outH(x, z) - .35f, z, (R1() - .5f) * .3f + (i % 3 == 1 ? Mathf.PI : 0), 8.6f + R1(), back ? 4.6f + R1() * 1.1f : 2.7f + R1() * .7f, 4); }
                for (int i = 0; i < 24 && !rg; i++) { float x = -25 + i * 2.2f, z = -30 - R1() * 2.6f, k = 2.6f + R1() * 1.8f; RockAt(x, outH(x, z) - .4f, z, k, R1() * 6.28f); put("mid", M(T(x, outH(x, z) + k * .66f, z), Sc(k * .62f, .6f, k * .5f)), SN); }
                for (int i = 0; i < 14 && !rg; i++) { float x = -24 + i * 3.7f, z = -34 - R1() * 2; put("mid", M(T(x, outH(x, z) + 1.6f, z), Sc(3.4f, 2.4f + R1(), 2.4f)), SN); }
                Ring(20, 1.1f, (x, z, i) => { if (z > -26 && i % 2 == 1) Post(x, z); }); Cabin(29, 4, -1.2f, "#b98258", "#7d4c2b", .85f);
            }
            if (MI == 12) LakeScenery();
            if (MI == 13)
            {
                BorderRope(Contour(.45f, .8f, Maps.SlSoft));
                var rc = Contour(1.15f, 1, Maps.SlSoft); for (int k = 0; k < 22 && rc.Count > 0; k++) { var rv = rc[k * rc.Count / 22]; Flags(rv.x, rv.y, k); }
                void Flags(float x, float z, int i) { float h = outH(x, z); if (i % 3 == 0) { Post(x, z); return; } put("cyl", M(T(x, h, z), Sc(.06f, 1.35f, .06f)), i % 2 == 0 ? "#e0483e" : "#ffffff"); put("low", M(T(x, h + 1.37f, z), Sc(.1f, .06f, .1f)), SN); }
                // 출발 문
                Maps.SlAt(4.2f, out var g, out var gd); float ya = Mathf.Atan2(gd.x, gd.y), gh = outH(g.x, g.y);
                bool gm = LaySize("sledgate", g.x, gh - .15f, g.y, ya, 5.6f, 3.9f, 1.05f);
                foreach (var e in new[] { -1f, 1f }) { float x = g.x + Mathf.Cos(ya) * e * 2.3f, z = g.y - Mathf.Sin(ya) * e * 2.3f, h = outH(x, z); if (gm) { evBlock.Add(new Vector3(x, z, .42f)); continue; } put("cyl", M(T(x, h, z), Sc(.1f, 3.1f, .1f)), WOOD); put("low", M(T(x, h + 3.12f, z), Sc(.16f, .1f, .16f)), SN); evBlock.Add(new Vector3(x, z, .4f)); }
                if (!gm) put("box", M(T(g.x, gh + 2.7f, g.y), RY(ya), Sc(4.7f, .6f, .1f)), "#e0584e"); if (!gm) put("box", M(T(g.x, gh + 2.7f, g.y), RY(ya), Sc(3.6f, .2f, .13f)), "#fff3c4");
                for (int i = 0; i < 6 && !gm; i++) put("mid", M(T(g.x, gh + 3.04f, g.y), RY(ya), T(-1.95f + i * .78f, 0, 0), Sc(.46f, .15f, .22f)), SN);
            }
            if (MI == 14) BearScenery();
            if (MI == 15) SprScenery(); else if (MI == 16) Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); }); else if (MI == 17) RanchScenery(); else if (MI == 18) RailScenery(); else if (MI == 19) TownScenery();
        }
        /// 이 맵에서만 있는 움직이는 것들을 지도에 점으로
        void Mini3(Action<float, float, int, Color32> dot)
        {
            Color32 white = new Color32(250, 246, 236, 255), red = new Color32(224, 72, 62, 255), gold = new Color32(255, 200, 60, 255), blue = new Color32(90, 160, 220, 255);
            if (MI == 10) dot(Maps.WISH.x, Maps.WISH.y, 2, gold); if (MI >= 15) Mini4(dot);
            if (MI == 12) dot(Maps.HOLE.x, Maps.HOLE.y, 2, blue);
            if (MI == 13) { if (sledTr && !sledOn) dot(sledTr.localPosition.x, sledTr.localPosition.z, 2, red); if (rogueOn) dot(rogueX, rogueZ, 3, blue); }
            if (MI == 14) { if (cub != null) dot(cub.x, cub.z, 2, new Color32(196, 160, 110, 255)); if (mom != null && !mom.hide) dot(mom.x, mom.z, 3, mom.rage > 0 || mom.ch > 0 ? red : new Color32(150, 110, 70, 255)); }
        }

        // ═════════ 맵 11 별빛 산 정상 ═════════
        Transform wishT; float wishCd, wishSw, wishPh, aubT;
        void BuildWish()
        {
            float x = Maps.WISH.x, z = Maps.WISH.y; var b = EvP("소원 종", x, z); const float K = 3f;
            var fr = LowPart(b, "bellframe", ModelMat("bell"), Vector3.zero, K);
            wishT = Part.Pivot(b, "종", fr ? new Vector3(-.061f, .74f, .012f) * K : new Vector3(0, 2.45f, 0));
            if (fr) { var m = ModelMat("bell3", "SnowKickLow/bell3"); if (!LowPart(wishT, "bellbody", m ? m : ModelMat("bell"), Vector3.zero, K)) fr = null; }
            if (!fr)
            {
                foreach (var e in new[] { -1f, 1f }) EA(b, "cyl", WOOD, new Vector3(e * .9f, 0, 0), new Vector3(.08f, 2.6f, .08f));
                EA(b, "box", WOOD, new Vector3(0, 2.55f, 0), new Vector3(2.1f, .14f, .16f)); EA(b, "box", SNW, new Vector3(0, 2.66f, 0), new Vector3(2.2f, .1f, .3f));
                EA(wishT, "cone", "#f2b93d", new Vector3(0, -.8f, 0), new Vector3(.45f, .76f, .45f)); EA(wishT, "sph", "#d9a62a", new Vector3(0, -.8f, 0), new Vector3(.46f, .09f, .46f)); EA(wishT, "sph", "#b9861e", new Vector3(0, -.88f, 0), Vector3.one * .1f);
            }
            evBlock.Add(new Vector3(x, z, .7f)); AuroraAt(new Vector3(0, 25, -48), 1.2f);
        }
        void SummitScenery()
        {
            BorderRope(Contour(.4f, .8f)); RimRocks(Contour(1.5f, 2.4f), 9, -1.2f);
            Ring(26, 1, (x, z, i) => { if (i % 4 == 0) Post(x, z); else if (i % 4 == 2) Ice(x, z, 1.2f); });
            // 꼭대기 깃발
            { float x = 0, z = -21, h = outH(x, z); if (!WindFlag(EvP("정상 깃발", x, z), 0, 4.2f)) { put("cyl", M(T(x, h, z), Sc(.08f, 3.8f, .08f)), "#c9a878"); put("box", M(T(x + .75f, h + 3.35f, z), Sc(1.5f, .85f, .04f)), "#e0584e"); } for (int i = 0; i < 6; i++) RockAt(x + (R1() - .5f) * .7f, h + i * .1f - .15f, z + (R1() - .5f) * .7f, 1.1f - i * .12f, i); }
            // 구름 바다와 멀리 보이는 봉우리
            put("cyl2", M(T(0, -7.6f, -3), Sc(95, .5f, 95)), "#c4d4f4");
            int n = BuildClouds() ? 0 : Mob ? 46 : 74; // 움직이는 구름(SKClouds.cs)을 쓸 수 있으면 멈춰 있는 구름은 안 만든다
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f + R1() * .5f, r = 25 + 46 * Mathf.Sqrt((i + .5f) / n), x = Mathf.Sin(a) * r, z = -3 + Mathf.Cos(a) * r, k = 2.2f + R1() * 1.6f, y = -6.9f + R1() * .9f, w = R1() * 6; if (sd(x, z) < k + 1.4f) continue;
                // 뭉게구름: 큰 덩어리 하나에 작은 덩어리들이 붙는다
                put("sph", M(T(x, y, z), Sc(k * 1.25f, k * .85f, k * 1.1f)), "#fbfcff");
                for (int q = 0; q < 3; q++) { float b = w + q * 2.1f, m = k * (.55f + R1() * .25f); put("mid", M(T(x + Mathf.Sin(b) * k * 1.15f, y - k * .12f, z + Mathf.Cos(b) * k * .95f), Sc(m * 1.15f, m * .8f, m)), q == 1 ? "#edf2ff" : "#f8faff"); }
            }
            for (int i = 0; i < 11; i++) { float a = i / 11f * 6.283f + R1() * .3f, r = 66 + R1() * 12, x = Mathf.Sin(a) * r, z = -3 + Mathf.Cos(a) * r, w = 7 + R1() * 6, hh = 13 + R1() * 11; if (LaySize("peak", x, -8.6f, z, R1() * 6.28f, w * 2.5f, hh * 1.05f, w * 2.3f)) continue; put("cone", M(T(x, -8, z), Sc(w, hh, w)), "#8a96b4"); put("cone", M(T(x, -8 + hh * .6f, z), Sc(w * .42f, hh * .42f, w * .42f)), SN); }
        }
        void SummitStep(float dt)
        {
            if (cloudMat) CloudColor();
            // 별똥별: 8~15초마다 근처에 떨어져 별 조각이 된다
            evTm -= dt; if (evTm > 16) evTm = 6;
            if (evTm <= 0)
            {
                evTm = 8 + Rnd * 7;
                for (int n = Rnd < .3f ? 2 : 1; n > 0; n--) for (int k = 0; k < 30; k++)
                    {
                        float x = P.x + (Rnd - .5f) * 16, z = P.z + (Rnd - .5f) * 16; if (sd(x, z) > -1.2f || Hyp(x, z) < B.CAMP + 1.5f || Steep(x, z)) continue;
                        ShootStar(x, z, () => { shake = Mathf.Max(shake, .05f); Snd("cling"); SpawnOb("star", x, z, .9f + Rnd * .3f, .6f); Ev3("meteor", 180, "별똥별이 떨어졌어요! 별 조각을 눈덩이에 붙여 봐요.", null, x, z); }); break;
                    }
            }
            // 소원 종: 차거나 눈덩이로 부딪치면 오로라가 핀다
            wishCd = Mathf.Max(0, wishCd - dt); wishSw = Mathf.Max(0, wishSw - dt * .22f); wishPh += dt * 7; aubT = Mathf.Max(0, aubT - dt);
            if (wishT) wishT.localRotation = Quaternion.Euler(Mathf.Sin(wishPh) * wishSw * 26, 0, 0);
            if (wishCd <= 0 && P.rolling && ball != null && Hyp(ball.x - Maps.WISH.x, ball.z - Maps.WISH.y) < rad(ball.g) + .9f && P.sp > .3f) RingWish();
            bool night = nightK > .5f || aubT > 0; if (aurora) { if (aurora.gameObject.activeSelf != night) aurora.gameObject.SetActive(night); if (night) { aurora.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .1f) * 6, 0); AuroraPaint(dt); } }
        }
        void RingWish()
        {
            wishSw = 1; wishPh = 0; Snd("bell"); for (int i = 0; i < 26; i++) { float q = Rnd * 6.283f; Spark(STAR, J2U(Maps.WISH.x + Mathf.Sin(q) * .5f, outH(Maps.WISH.x, Maps.WISH.y) + 1.9f, Maps.WISH.y + Mathf.Cos(q) * .5f), new Vector3(Mathf.Sin(q) * 2.2f, 1 + Rnd * 2.4f, Mathf.Cos(q) * 2.2f), .12f + Rnd * .16f, 1 + Rnd * .9f, STARC[i % 5], 2.4f, 9 + Rnd * 8); } Later(.35f, () => Snd("bell", .6f)); Puff(Maps.WISH.x, 2, Maps.WISH.y, 50, PGold, 3, 3, .06f, 1.4f);
            if (wishCd > 0) return; // 40초에 한 번만 오로라와 코인
            wishCd = 40; aubT = 35; Snd("fan");
            if (!EvHas("wish")) EvDone("wish", 190, "댕~ 소원이 하늘에 닿았어요! 오로라가 피어올라요.", Maps.WISH.x, Maps.WISH.y);
            else { S.coin += 80; Pop("+80", "coin", Maps.WISH.x, 3, Maps.WISH.y); Toast("댕~ 오로라가 피어올라요", 3, "o_bell"); }
        }

        // ═════════ 맵 12 산사태 비탈 ═════════
        float avT, avWarnT; bool avW;
        /// 산사태 뒤 40초 동안은 눈덩이가 1.5배 빨리 큰다
        float GrowK => MI == 11 && boostT > 0 ? 1.5f : 1;
        void AvalStep(float dt)
        {
            if (left < TOTAL * .12f) return; // 거의 다 치웠으면 더는 쌓이지 않는다
            avT -= dt;
            if (avT < 3 && !avW) { avW = true; Toast("산사태 주의! 땅이 우르르 흔들려요", 3, "snow"); Snd("wind"); }
            if (avT < 3) { shake = Mathf.Max(shake, .07f); if (Rnd < dt * 10) Puff((Rnd - .5f) * 40, 1.5f, -29.5f, 6, PSnow, 2, 2, .1f, 1.2f); }
            if (avT > 0) return;
            avT = 75 + Rnd * 40; avW = false;
            // 치운 곳 가운데 하나를 골라 둥글게 눈이 다시 쌓인다 (한 번에 많아야 4%)
            int q0 = -1, seen = 0; for (int q = Mathf.FloorToInt(Rnd * 3); q < N * N; q += 3) if (play[q] == 1 && snow[q] == 0) { seen++; if (Rnd * seen < 1) q0 = q; }
            if (q0 < 0) return;
            float x0 = cx(q0 % N), z0 = cz(q0 / N); int cap = Mathf.FloorToInt(TOTAL * .04f), n = 0; float ph = Rnd * 6;
            for (int j = ciz(z0 - 6); j <= ciz(z0 + 6); j++) for (int i = ci(x0 - 6); i <= ci(x0 + 6); i++)
                {
                    if (i < 0 || j < 0 || i >= N || j >= N || n >= cap) continue; int q = j * N + i; float dx = cx(i) - x0, dz = cz(j) - z0;
                    if (play[q] == 0 || snow[q] == 1 || Hyp(dx, dz) > 5.2f + .7f * Mathf.Sin(Mathf.Atan2(dx, dz) * 4 + ph)) continue; snow[q] = 1; disp[q] = 255; fading.Remove(q); MarkCell(q); n++;
                }
            left += n; cleaned -= n; boostT = 40; shake = Mathf.Max(shake, .4f); Snd("burst", .9f); Snd("wind");
            for (int k = 0; k < 7; k++) { float u = k / 6f; Later(u * .5f, () => Puff(x0 + (Rnd - .5f) * 5, 1.6f, z0 - 7 * (1 - u), 24, PSnow, 4, 3.5f, .13f, 1.4f)); }
            Ev3("aval", 200, "와르르! 눈이 다시 쌓였어요. 대신 40초 동안 코인 2배, 눈덩이도 쑥쑥 커져요.", "와르르! 눈이 다시 쌓였어요. 40초 동안 코인 2배", x0, z0, "coin");
        }

        // ═════════ 맵 13 얼어붙은 호수 ═════════
        float ivx, ivz; bool iceSaid; // 얼음판에서 미끄러지는 속도
        bool OnIce(float x, float z) => MI == 12 && Hyp(x - Maps.LAKE.x, z - Maps.LAKE.y) < Maps.LAKE.z - .3f;
        /// 땅 색: 호수 안쪽은 반들반들한 얼음 (1 = 얼음)
        float LakeK(float x, float z) => MI == 12 ? Sm(Maps.LAKE.z + .35f, Maps.LAKE.z - .35f, Hyp(x - Maps.LAKE.x, z - Maps.LAKE.y)) : 0;
        class Crack { public Ball b; public Transform t; }
        readonly List<Crack> cracks = new List<Crack>();
        class Melt { public Transform t; public float a, r; }
        readonly List<Melt> melts = new List<Melt>(); // 깨진 물구멍 (조금 뒤 다시 언다)
        void LakeStep(float dt)
        {
            if (!iceSaid && OnIce(P.x, P.z) && !P.rolling) { iceSaid = true; Toast("얼음판이 미끄러워요! 멈추려면 미리 손을 떼요", 3.5f, "snow"); }
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i]; if (b.head) continue; float D = dia(b);
                if (b.sink > 0)
                {
                    b.sink += dt; float u = Mathf.Min(1, b.sink / 2.6f); b.sk = u * u * (3 - 2 * u) * D * 1.15f; if (Rnd < dt * 20) Puff(b.x + (Rnd - .5f) * D, .1f, b.z + (Rnd - .5f) * D, 2, PIce, 1.2f, 2.4f, .07f, .7f);
                    if (b.sink > 2.8f) { int k = b.bank / 2; S.coin += k; if (k > 0) Pop($"+{k}", "coin", b.x, 1.5f, b.z); Toast($"풍덩… 눈덩이가 가라앉았어요. 붙은 코인은 절반만 건졌어요", 3.5f, "coin"); Puff(b.x, .2f, b.z, 40, PIce, 3, 3, .08f, 1); RemoveBall(b); Save(); }
                    continue;
                }
                bool on = D > 3 && OnIce(b.x, b.z); var c = cracks.Find(e => e.b == b);
                if (!on) { b.ck = Mathf.Max(0, b.ck - dt); if (c != null && b.ck <= 0) { if (c.t) Destroy(c.t.gameObject); cracks.Remove(c); } continue; }
                float o = b.ck; b.ck += dt;
                if (c == null)
                {
                    c = new Crack { b = b, t = Part.Pivot(mapRoot, "얼음 금", Vector3.zero) }; cracks.Add(c);
                    for (int k = 0; k < 9; k++) { float a = k * .698f + Rnd * .3f, l = .8f + Rnd * .5f; for (int s = 0; s < 3; s++) { var p = EA(c.t, "box", "#3f86b8", new Vector3(Mathf.Sin(a) * l * (s + .5f), .03f, Mathf.Cos(a) * l * (s + .5f)), new Vector3(.055f - s * .012f, .015f, l * 1.05f), new Vector3(0, a * Mathf.Rad2Deg, 0)); p.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; a += (Rnd - .5f) * .5f; } }
                    Warn("얼음에 금이 가요! 5초 안에 호수 밖으로 굴려요"); Ev3("crack", 210, "3m가 넘는 눈덩이는 얼음이 못 버텨요. 얼른 빼요!", null, b.x, b.z);
                }
                if (Mathf.FloorToInt(o * 1.4f) != Mathf.FloorToInt(b.ck * 1.4f)) { Pop("쩌적!", "hurt", b.x, D + .4f, b.z); Snd("cling"); Snd("bonk", .5f); shake = Mathf.Max(shake, .08f); }
                if (b.ck < 5) continue;
                b.sink = .001f; if (ball == b) { ball = null; P.rolling = false; Kroll = false; } shake = Mathf.Max(shake, .4f); Snd("burst", .8f); Snd("cling"); Pop("와장창!", "hurt", b.x, D + .5f, b.z); Puff(b.x, .3f, b.z, 70, PIce, 5, 5, .1f, 1.2f);
                if (c.t) Destroy(c.t.gameObject); cracks.Remove(c);
                var w = EA(mapRoot, "cyl2", "#2f6f9c", new Vector3(b.x, outH(b.x, b.z) + .02f, b.z), new Vector3(D * .56f, .02f, D * .56f)); w.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; melts.Add(new Melt { t = w, r = D * .56f });
            }
            foreach (var c in cracks) if (c.t) { float R = rad(c.b.g), k = .45f + .55f * Mathf.Min(1, c.b.ck / 4); c.t.localPosition = new Vector3(c.b.x, outH(c.b.x, c.b.z) + .02f, c.b.z); c.t.localScale = new Vector3(R * k, 1, R * k); }
            for (int i = cracks.Count - 1; i >= 0; i--) if (!balls.Contains(cracks[i].b)) { if (cracks[i].t) Destroy(cracks[i].t.gameObject); cracks.RemoveAt(i); }
            for (int i = melts.Count - 1; i >= 0; i--) { var m = melts[i]; m.a += dt; float k = m.a < 5 ? 1 : 1 - (m.a - 5) / 3; if (k <= 0) { Destroy(m.t.gameObject); melts.RemoveAt(i); } else m.t.localScale = new Vector3(m.r * k, .02f, m.r * k); }
        }
        void LakeScenery()
        {
            Vector3 L = Maps.LAKE;
            for (int i = 0; i < 46; i++) { float a = i / 46f * 6.283f + R1() * .08f, r = L.z + .3f + R1() * .35f, x = L.x + Mathf.Sin(a) * r, z = L.y + Mathf.Cos(a) * r, h = outH(x, z), t = .6f + R1() * .35f; if (i % 6 > 2) continue; put("cyl", M(T(x, h, z), RZ((R1() - .5f) * .3f), Sc(.025f, t, .025f)), "#8a6a48"); put("low", M(T(x, h + t, z), Sc(.055f, .15f, .055f)), "#7a4a24"); }
            Cabin(28, -12, -1.1f, "#9db4cf", "#5a6b86", .9f); Cabin(-27, 8, 1.2f, "#c98a9c", "#7a4a5c", .85f); Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); });
            // 낚시 구멍: 얼음 테두리와 물, 양동이
            float fx = Maps.HOLE.x, fz = Maps.HOLE.y, hh = outH(fx, fz);
            bool hole = LaySize("fishhole", fx, hh - .07f, fz, .4f, 2.0f, .40f, 1.9f), set = SeatModel();
            if (!hole) {
            put("cyl2", M(T(fx, hh + .01f, fz), Sc(.62f, .03f, .62f)), "#1d5278"); put("cyl2", M(T(fx, hh + .02f, fz), Sc(.5f, .03f, .5f)), "#2f77a4");
            for (int i = 0; i < 13; i++) { float a = i / 13f * 6.283f, k = .17f + R1() * .06f; put("low", M(T(fx + Mathf.Sin(a) * .7f, hh + .05f, fz + Mathf.Cos(a) * .7f), RY(R1() * 6), Sc(k * 1.35f, k * .8f, k)), i % 2 == 0 ? "#dff5ff" : "#b7e4f8"); }
            }
            if (set) return;
            put("tap", M(T(fx + 1.1f, hh, fz - .55f), Sc(.2f, .3f, .2f)), "#7a8aa6"); put("cyl2", M(T(fx + 1.1f, hh + .27f, fz - .55f), Sc(.15f, .02f, .15f)), "#5a9fc8"); put("sph", M(T(fx + 1.08f, hh + .32f, fz - .52f), RZ(.6f), Sc(.05f, .13f, .04f)), "#9fc4dc");
            // 의자
            float sx = Maps.SEAT.x, sz = Maps.SEAT.y; put("cyl2", M(T(sx, outH(sx, sz) + .3f, sz), Sc(.25f, .07f, .25f)), "#c08a54"); for (int i = 0; i < 3; i++) { float a = i * 2.094f; put("cyl", M(T(sx + Mathf.Sin(a) * .17f, outH(sx, sz), sz + Mathf.Cos(a) * .17f), Sc(.035f, .32f, .035f)), WOOD); }
        }

        /// 의자와 양동이 모델: 의자가 앉는 자리에 오고, 양동이는 오른쪽(카메라 쪽)에 놓인다
        const float SETA = -1.15f; float SeatTop => Has("fishset") ? .43f : .37f;
        bool SeatModel()
        {
            if (!Has("fishset")) return false; var s = Low("fishset").size; float sx = Maps.SEAT.x, sz = Maps.SEAT.y;
            Lay("fishset", M(T(sx, outH(sx, sz), sz), RY(SETA), T(.17f, 0, 0), Sc(.86f / s.x, .45f / s.y, .6f / s.z))); return true;
        }

        // ── 얼음낚시: 의자 옆에 가만히 서면 앉고, 찌가 쑥 들어갈 때 KICK ──
        bool fishOn, fishBite, fishSaid; float fishCd, fishT, fishWait, fishShow; Transform rodTr, lineTr, bobTr, fishItem;
        static readonly string[] FN = { "코인 주머니", "묵직한 코인 주머니", "장식", "보물상자" };
        void BuildFishing()
        {
            float sx = Maps.SEAT.x, sz = Maps.SEAT.y, fx = Maps.HOLE.x, fz = Maps.HOLE.y; evBlock.Add(new Vector3(fx, fz, .95f)); if (Has("fishset")) evBlock.Add(new Vector3(sx + Mathf.Cos(SETA) * .45f, sz - Mathf.Sin(SETA) * .45f, .2f)); else evBlock.Add(new Vector3(fx + 1.1f, fz - .55f, .35f));
            var g = EvP("낚싯대", sx, sz); float a = Mathf.Atan2(fx - sx, fz - sz); g.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
            rodTr = Part.Pivot(g, "대", new Vector3(.12f, .62f, .3f)); EA(rodTr, "tap", "#8a5e3c", Vector3.zero, new Vector3(.028f, 1.25f, .028f)); EA(rodTr, "cyl", "#e0584e", new Vector3(0, -.05f, 0), new Vector3(.035f, .2f, .035f));
            lineTr = EA(g, "cyl", "#eef3ff", Vector3.zero, new Vector3(.007f, 1, .007f)); bobTr = Part.Pivot(g, "찌", new Vector3(0, .1f, Hyp(fx - sx, fz - sz))); EA(bobTr, "sph", "#e0483e", new Vector3(0, .05f, 0), Vector3.one * .085f); EA(bobTr, "sph", "#ffffff", Vector3.zero, new Vector3(.08f, .06f, .08f));
            g.gameObject.SetActive(false);
        }
        void FishStep(float dt)
        {
            fishCd = Mathf.Max(0, fishCd - dt);
            if (fishShow > 0) { fishShow -= dt * 1.1f; if (fishItem) { float u = 1 - Mathf.Clamp01(fishShow); fishItem.localPosition = new Vector3(Mix(Maps.HOLE.x, P.x, u), outH(P.x, P.z) + .2f + u * 1.1f + Mathf.Sin(u * Mathf.PI) * 1.5f, Mix(Maps.HOLE.y, P.z, u)); fishItem.localRotation = Quaternion.Euler(0, u * 540, 0); if (fishShow <= 0) { Destroy(fishItem.gameObject); fishItem = null; } } }
            if (rodTr) { var g = rodTr.parent.gameObject; if (g.activeSelf != fishOn) g.SetActive(fishOn); }
            if (fishOn || fishCd > 0 || idleT < .3f || Hyp(P.x - Maps.SEAT.x, P.z - Maps.SEAT.y) > 1.35f) return;
            fishOn = true; fishBite = false; fishT = 0; fishWait = 2.5f + Rnd * 3.5f; P.sp = 0; ivx = ivz = 0; P.sit = true; Snd("step2");
            if (!fishSaid) { fishSaid = true; Toast(IsMob ? "얼음낚시! 찌가 쑥 들어가면 낚기 버튼을 눌러요" : "얼음낚시! 찌가 쑥 들어가면 Space를 눌러요", 4, "map"); }
        }
        void FishSit(float dt)
        {
            if (MoveInput().sqrMagnitude > .09f) { FishUp(); return; }
            P.x = Mathf.MoveTowards(P.x, Maps.SEAT.x, dt * 3); P.z = Mathf.MoveTowards(P.z, Maps.SEAT.y, dt * 3); P.sp = 0; P.y = SeatY(P.x, P.z, SeatTop); P.sit = true;
            float ta = Mathf.Atan2(Maps.HOLE.x - Maps.SEAT.x, Maps.HOLE.y - Maps.SEAT.y); P.a = Mathf.LerpAngle(P.a * Mathf.Rad2Deg, ta * Mathf.Rad2Deg, Mathf.Min(1, dt * 10)) * Mathf.Deg2Rad;
            fishT += dt;
            if (!fishBite && fishT >= fishWait) { fishBite = true; fishT = 0; Pop("입질! 지금!", "hurt", Maps.HOLE.x, 1.3f, Maps.HOLE.y); Snd("tick", 30); Snd("cling"); shake = Mathf.Max(shake, .04f); }
            else if (fishBite && fishT > 1.4f) { fishBite = false; fishT = 0; fishWait = 2.5f + Rnd * 3.5f; Pop("도망갔어요…", "", Maps.HOLE.x, 1.1f, Maps.HOLE.y); }
            // 낚싯대와 줄, 찌
            float dip = fishBite ? Mathf.Abs(Mathf.Sin(tt * 17)) : 0, ra = 42 + (fishBite ? 10 + dip * 8 : Mathf.Sin(tt * 1.7f) * 1.5f); rodTr.localRotation = Quaternion.Euler(ra, 0, 0);
            var bp = bobTr.localPosition; bp.y = .07f + (fishBite ? -.1f * dip : .015f * Mathf.Sin(tt * 3)); bobTr.localPosition = bp;
            var tip = rodTr.localPosition + rodTr.localRotation * new Vector3(0, 1.25f, 0); var d = tip - bp; lineTr.localPosition = bp; lineTr.localRotation = Quaternion.FromToRotation(Vector3.up, d); lineTr.localScale = new Vector3(.007f, d.magnitude, .007f);
        }
        void FishUp() { fishOn = false; fishBite = false; fishCd = 1.6f; idleT = 0; P.sit = false; P.y = outH(P.x, P.z); Snd("step2"); }
        void FishPull()
        {
            if (!fishBite) { Pop("너무 빨랐어요…", "", Maps.HOLE.x, 1.2f, Maps.HOLE.y); Snd("no"); fishT = 0; fishWait = 2.5f + Rnd * 3.5f; return; }
            int k = pickW(new[] { .68f, .25f, .04f, .03f }), c = k == 0 ? 10 + Mathf.FloorToInt(Rnd * 11) : k == 1 ? 30 + Mathf.FloorToInt(Rnd * 21) : k == 2 ? 5 : 100;
            fishBite = false; fishT = -1.2f; fishWait = 2.5f + Rnd * 3.5f; S.coin += c; Pop($"{FN[k]}! +{c}", "coin", P.x, 2, P.z); Snd(k >= 2 ? "fan" : "coin"); Puff(Maps.HOLE.x, .3f, Maps.HOLE.y, 24, PIce, 2, 4, .06f, .8f);
            if (fishItem) Destroy(fishItem.gameObject); fishItem = Part.Pivot(mapRoot, "낚은 것", new Vector3(Maps.HOLE.x, .3f, Maps.HOLE.y)); string mk = k >= 2 ? "gift" : "coin"; if (!LowPart(fishItem, mk, ModelMat(mk), Vector3.zero, k == 0 ? .4f : .55f)) EA(fishItem, "sph", "#f2c14e", Vector3.zero, Vector3.one * .2f); fishShow = 1;
            if (k == 2) { int r = pickW(new[] { 55f, 30, 11, 3.5f, .5f }), id = UnityEngine.Random.Range(0, Dex.R[r].Count); Later(.6f, () => Give(r, id)); }
            Ev3("fish", 210, "처음으로 낚았어요! 가끔 장식이나 보물상자도 올라와요.", null, P.x, P.z);
        }

        // ═════════ 맵 14 썰매 내리막 ═════════
        bool sledOn, sledNo, sledSaid; float sledS, sledV, sledOff, sledCd, sledB, sledY, sledVy, sledStop, sledRY; Transform sledTr;
        void BuildSled()
        {
            sledTr = Part.Pivot(mapRoot, "썰매", Vector3.zero); var m = LowPart(sledTr, "sled", ModelMat("sled"), new Vector3(0, -.02f, 0), 1.7f);
            if (m) m.localRotation = Quaternion.Euler(0, -90, 0);
            else { EA(sledTr, "box", "#d8443a", new Vector3(0, .2f, 0), new Vector3(.62f, .07f, 1.3f)); foreach (var e in new[] { -1f, 1f }) EA(sledTr, "box", WOOD, new Vector3(.3f * e, .06f, 0), new Vector3(.05f, .06f, 1.5f)); }
            SledHome();
        }
        void SledHome() { if (!sledTr) return; Maps.SlAt(1.4f, out var p, out var d); sledTr.localPosition = new Vector3(p.x, TopSoft(p.x, p.y), p.y); sledTr.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0); }
        float Frac1(float x, float z) { int n = 0, c = 0; for (int j = ciz(z - .6f); j <= ciz(z + .6f); j += 2) for (int i = ci(x - .6f); i <= ci(x + .6f); i += 2) { int q = Mathf.Clamp(j, 0, N - 1) * N + Mathf.Clamp(i, 0, N - 1); if (play[q] == 0) continue; c++; n += snow[q]; } return c == 0 ? 1 : (float)n / c; }
        void SledStep(float dt)
        {
            sledCd = Mathf.Max(0, sledCd - dt);
            if (sledB > 0) { sledB -= dt; if (sledB <= 0) { SledHome(); Puff(sledTr.localPosition.x, .4f, sledTr.localPosition.z, 16, PSnow, 1.5f, 2, .06f, .8f); } }
            if (sledOn || sledCd > 0 || sledB > 0 || idleT < .3f || Hyp(P.x - Maps.SlHome.x, P.z - Maps.SlHome.y) > 1.7f) return;
            Maps.SlAt(4.5f, out var a, out _); if (SnowFrac(a.x, a.y, 1.6f) < .15f) { sledCd = 6; Warn("출발하는 곳에 눈이 없어서 썰매가 안 미끄러져요"); return; }
            sledOn = true; sledS = 1.4f; sledV = 2.4f; sledOff = 0; sledY = 0; sledVy = 0; sledStop = 0; sledNo = false; P.sit = true; P.sp = 0; P.run = false; Snd("whoosh");
            if (!sledSaid) { sledSaid = true; Toast("썰매 출발! 눈이 쌓인 쪽으로 방향을 잡아요", 3, "o_star"); }
        }
        void SledRide(float dt)
        {
            float end = Maps.SlEnd; Maps.SlAt(sledS, out var a, out var d); float nx = d.y, nz = -d.x; var mi = MoveInput(); if (mi.sqrMagnitude > 1) mi.Normalize();
            sledOff = Mathf.Clamp(sledOff + (mi.x * nx + mi.y * nz) * 4.5f * dt, -3.4f, 3.4f);
            for (int k = 0; k < 12 && sd(a.x + nx * sledOff, a.y + nz * sledOff) > -1; k++) sledOff *= .9f;
            float x = a.x + nx * sledOff, z = a.y + nz * sledOff; Maps.SlAt(Mathf.Min(end + 1, sledS + .6f), out var b, out var d2);
            float g = (outH(b.x + d2.y * sledOff, b.y - d2.x * sledOff) - outH(x, z)) / .6f, sf = Frac1(x, z);
            sledV = Mathf.Clamp(sledV + (1.8f - g * 10 - (sf > .35f ? .5f : 11 * (1 - sf)) - .045f * sledV * sledV) * dt, 0, 11);
            if (sf <= .35f && !sledNo) { sledNo = true; Pop("눈이 없어요!", "hurt", x, 1.8f, z); } if (sf > .5f) sledNo = false;
            if (g < -.42f && sledY <= 0 && sledV > 4) { sledVy = 2.2f + sledV * .15f; sledY = .01f; Pop("점프!", "", x, 1.8f, z); Snd("whoosh"); }
            if (sledY > 0) { sledVy -= 12 * dt; sledY += sledVy * dt; if (sledY <= 0) { sledY = 0; shake = Mathf.Max(shake, .07f); Puff(x, .2f, z, 14, PSnow, 2, 2, .07f, .7f); } }
            sledS += sledV * dt; P.x = x; P.z = z; float ya = Mathf.Atan2(d.x, d.y) + (mi.x * nx + mi.y * nz) * .25f; sledRY = Mathf.LerpAngle(sledS < 2 ? ya * Mathf.Rad2Deg : sledRY, ya * Mathf.Rad2Deg, Mathf.Min(1, dt * 9)); P.a = sledRY * Mathf.Deg2Rad;
            float gy = TopSoft(x, z) + sledY, tilt = Mathf.Atan(-g) * Mathf.Rad2Deg; sledTr.localPosition = new Vector3(x, Mix(sledTr.localPosition.y, gy, Mathf.Min(1, dt * 14)), z); sledTr.localRotation = Quaternion.Euler(tilt, sledRY, 0);
            P.y = sledTr.localPosition.y + .4f - heroHip + .05f; P.sp = 0; P.sit = true;
            if (sf > .35f && sledV > 2 && Rnd < dt * 26) Puff(x - d.x * .8f, .2f, z - d.y * .8f, 3, PSnow, .9f, 1.6f, .06f, .6f);
            foreach (var q in balls) if (!q.head && Hyp(q.x - x, q.z - z) < rad(q.g) + .55f) { q.wob = 1; Snd("bonk"); SledEnd(false, "눈덩이에 콩! 썰매가 멈췄어요"); return; }
            if (sledS >= end) { SledEnd(true, null); return; }
            if (sledV < .3f && sledS > 2.2f) { sledStop += dt; if (sledStop > .5f) SledEnd(false, "눈이 없어서 썰매가 멈췄어요"); } else sledStop = 0;
        }
        void SledEnd(bool done, string msg)
        {
            sledOn = false; P.sit = false; sledCd = 1.5f; sledB = 3; idleT = 0; Kroll = false; P.y = TopY(P.x, P.z);
            // 옆으로 한 발 내려선다 (썰매가 사라질 때까지 겹치지 않게)
            Maps.SlAt(sledS, out _, out var d); for (int s = -1; s <= 1; s += 2) { float x = P.x + d.y * s * .9f, z = P.z - d.x * s * .9f; if (sd(x, z) < -.4f) { P.x = x; P.z = z; break; } }
            int far = Mathf.FloorToInt(Mathf.Max(0, sledS - 1.4f) * .8f) + (done ? 40 : 0); if (far > 0) { S.coin += far; Pop($"+{far}", "coin", P.x, 2, P.z); }
            Snd(done ? "fan" : "coin"); if (done) Puff(P.x, 1.2f, P.z, 40, PParty, 3, 4, .06f, 1.2f);
            if (sledS > 8) Ev3("sled", 220, "씽씽! 썰매를 타고 내려왔어요.", null, P.x, P.z);
            Toast(done ? $"썰매 완주! 코인 +{far}" : msg + (far > 0 ? $"\n코인 +{far}" : ""), 3, "coin");
        }
        // ── 위에서 굴러 내려오는 주인 없는 눈덩이 ──
        bool rogueOn, rogueW; float rogueT, rogueS, rogueOff, rogueD, rogueV, rogueX, rogueZ; Transform rogue;
        void RogueStep(float dt)
        {
            if (!rogueOn)
            {
                rogueT -= dt; if (sledOn && rogueT < 4) rogueT = 4;
                if (rogueT < 3 && !rogueW) { rogueW = true; Toast("위에서 큰 눈덩이가 굴러와요!\n피하거나 더 큰 눈덩이로 붙여 버려요", 3.2f, "ball"); Snd("wind"); }
                if (rogueT > 0) return;
                rogueOn = true; rogueW = false; rogueS = .6f; rogueOff = (Rnd - .5f) * 4; rogueD = 1.8f + Rnd * 1.2f; rogueV = 2;
                rogue = Part.Add(mapRoot, "ball", Color.white, Vector3.zero, Vector3.one * rogueD / 2); rogue.gameObject.name = "굴러온 눈덩이"; rogue.GetComponent<MeshRenderer>().sharedMaterial = SnowBallMat(); rogue.GetComponent<MeshFilter>().sharedMesh = SnowBallMesh();
            }
            Maps.SlAt(rogueS, out var a, out var d); float nx = d.y, nz = -d.x, R = rogueD / 2; for (int k = 0; k < 10 && sd(a.x + nx * rogueOff, a.y + nz * rogueOff) > -R * .6f; k++) rogueOff *= .85f;
            float x = rogueX = a.x + nx * rogueOff, z = rogueZ = a.y + nz * rogueOff; Maps.SlAt(rogueS + .6f, out var b2, out _); float g = (outH(b2.x, b2.y) - outH(a.x, a.y)) / .6f;
            rogueV = Mathf.Clamp(rogueV + (1.2f - g * 8 - .05f * rogueV * rogueV) * dt, 1.5f, 7); rogueS += rogueV * dt;
            rogue.localPosition = new Vector3(x, TopSoft(x, z) + R * .95f, z); rogue.localRotation = Quaternion.AngleAxis(rogueV * dt / R * Mathf.Rad2Deg, new Vector3(d.y, 0, -d.x)) * rogue.localRotation; if (Rnd < dt * 14) Puff(x, .2f, z, 3, PSnow, 1.4f, 1.6f, .07f, .7f);
            if (!EvHas("rogue") && Hyp(P.x - x, P.z - z) < 12) EvDone("rogue", 230, "데굴데굴! 내 눈덩이가 더 크면 붙여 버릴 수 있어요.", P.x, P.z);
            if (Hyp(P.x - x, P.z - z) < R + .4f && P.fall <= 0 && !Busy) { float s = (P.x - x) * nx + (P.z - z) * nz >= 0 ? 1 : -1; Pop("쿵!", "hurt", P.x, 1.6f, P.z); Fling(Mathf.Atan2(nx * s, nz * s), 6, .45f); }
            foreach (var b in balls)
            {
                if (b.head) continue; float bx = b.x - x, bz = b.z - z, l = Mathf.Max(.01f, Hyp(bx, bz)); if (l > rad(b.g) + R) continue;
                if (dia(b) > rogueD) { Grow(b, gOf(dia(b) + rogueD * .4f) - b.g, false); b.n += 60; b.wob = 1; Pop("굴러온 눈덩이를 붙였어요!", "coin", b.x, dia(b) + .5f, b.z); Snd("fan"); RogueEnd(x, z); return; }
                b.wob = 1; b.kt = .25f; b.kx = bx / l * 3; b.kz = bz / l * 3; if (b != ball || !P.rolling) { b.x += bx / l * .5f; b.z += bz / l * .5f; FixBall(b); } Pop("콩!", "hurt", b.x, dia(b) + .4f, b.z); Snd("bonk"); RogueEnd(x, z); return;
            }
            if (rogueS >= Maps.SlEnd) RogueEnd(x, z);
        }
        void RogueEnd(float x, float z) { rogueOn = false; rogueT = 45 + Rnd * 25; Puff(x, rogueD / 2, z, 50, PSnow, 4, 4, .12f, 1.2f); Snd("burst", .6f); if (rogue) Destroy(rogue.gameObject); rogue = null; }

        // ═════════ 맵 15 북극곰 골짜기 ═════════
        class Beast { public Transform t, body; public readonly Transform[] leg = new Transform[4]; public float x, z, a, ph, k, sit, tx, tz, w, hurt, cd, pc, pt, pa, rage, ch, big; public string st = "idle"; public Ball pb; public bool hide; public LowData md; public Mesh me; public float S; public Vector3[] v, n; public float[] lw; public sbyte[] li; public Vector3[] hip; }
        Beast mom, cub; Transform toyTr; float toyX, toyZ, toyVx, toyVz, calmT, fedT, denCd; bool cubSaid;
        class Chest { public Transform t, lid, gold; public int i; public float open; }
        readonly List<Chest> chests = new List<Chest>();
        static void LidAt(Chest c) { c.lid.localRotation = Quaternion.Euler(-105 * c.open, 0, 0); if (c.gold && !c.gold.gameObject.activeSelf) c.gold.gameObject.SetActive(true); }
        bool ChestOpen(int i) => (S.chest ?? "").Contains("|" + i + "|");
        static readonly Vector2 MOMH = new Vector2(18.5f, -4.6f); // 엄마 곰이 지키는 굴 앞

        void BearScenery()
        {
            for (int i = 0; i < Maps.DEN.Length; i++)
            {
                float a = Maps.DEN[i].x, c = Maps.DEN[i].y, h = outH(a, c);
                if (LaySize("bearden", a, h - .15f, c - .35f, 0, 5.7f, 3.7f, 5.1f)) { put("dome", M(T(a, h - .02f, c + .55f), Sc(.9f, 1.3f, .5f)), "#141a30"); continue; } // 굴 안쪽은 깊고 어둡게
                for (int k = 0; k < 9; k++) { float q = Mathf.PI * .42f + k / 8f * Mathf.PI * 1.16f; RockAt(a + Mathf.Sin(q) * 1.75f, h - .25f, c + Mathf.Cos(q) * 1.65f, 2.5f + R1() * .5f, R1() * 6.28f); }
                for (int k = 0; k < 6; k++) { float q = k * 1.047f; RockAt(a + Mathf.Sin(q) * .8f, h + .95f + (k % 2) * .15f, c - .1f + Mathf.Cos(q) * .75f, 2.1f, R1() * 6.28f); }
                put("mid", M(T(a, h + 2.15f, c - .1f), Sc(1.75f, .55f, 1.55f)), SN); put("mid", M(T(a - 1.2f, h + 1.75f, c - .5f), Sc(1, .4f, 1.1f)), SN); put("mid", M(T(a + 1.2f, h + 1.75f, c - .5f), Sc(1, .4f, 1.1f)), SN);
                put("dome", M(T(a, h - .02f, c + 1.42f), Sc(.95f, 1.35f, .5f)), "#1d2235"); // 어두운 입구
                RockAt(a - 1.35f, h - .15f, c + 1.55f, 1.25f, 1); RockAt(a + 1.35f, h - .15f, c + 1.55f, 1.2f, 2);
            }
            Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1 && Maps.DenD(x, z) > 3.2f) Post(x, z); });
        }
        void BuildBears()
        {
            cub = MakeBear(.62f, -3, -8, true); mom = MakeBear(1.2f, MOMH.x, MOMH.y, false); mom.tx = mom.x; mom.tz = mom.z; cub.tx = cub.x; cub.tz = cub.z;
            toyX = -1; toyZ = -9; toyVx = toyVz = 0; toyTr = Part.Pivot(mapRoot, "아기 곰 공", Vector3.zero); EA(toyTr, "sph", "#f7f9ff", Vector3.zero, Vector3.one * .3f); EA(toyTr, "sph", "#e0584e", Vector3.zero, new Vector3(.306f, .075f, .306f)); EA(toyTr, "sph", "#f2b93d", new Vector3(0, .27f, 0), new Vector3(.08f, .05f, .08f));
            for (int i = 0; i < Maps.DEN.Length; i++)
            {
                var c = new Chest { i = i, t = EvP("보물상자", Maps.DEN[i].x, Maps.DEN[i].y + 1.95f, outH(Maps.DEN[i].x, Maps.DEN[i].y + 1.95f)) };
                if (Has("chest") && Low("chestlid") != null)
                {
                    // 뚜껑은 뒤쪽 경첩에서 열리고, 안에는 금화가 가득하다
                    const float K = .95f; LowPart(c.t, "chest", ModelMat("chest"), new Vector3(0, -.02f, 0), K); c.lid = Part.Pivot(c.t, "뚜껑", new Vector3(0, .47f * K - .02f, -.416f * K)); LowPart(c.lid, "chestlid", ModelMat("chest"), Vector3.zero, K);
                    c.gold = Part.Pivot(c.t, "금화", new Vector3(0, .47f * K - .02f, 0)); EA(c.gold, "sph", "#f2b93d", Vector3.zero, new Vector3(.32f, .1f, .26f)); for (int k = 0; k < 7; k++) { float q = k * .9f; EA(c.gold, "cyl2", k % 2 == 0 ? "#ffd75e" : "#e9a92c", new Vector3(Mathf.Sin(q) * .17f, .06f, Mathf.Cos(q) * .13f), new Vector3(.075f, .025f, .075f), new Vector3(20 * Mathf.Cos(q), 0, -25 * Mathf.Sin(q))); }
                    c.gold.gameObject.SetActive(false); if (ChestOpen(i)) { c.open = 1; LidAt(c); }
                    chests.Add(c); continue;
                }
                EA(c.t, "box", "#a8683a", new Vector3(0, .17f, 0), new Vector3(.62f, .34f, .42f)); foreach (var e in new[] { -1f, 1f }) EA(c.t, "box", "#f2c14e", new Vector3(.2f * e, .17f, 0), new Vector3(.07f, .36f, .44f));
                c.lid = Part.Pivot(c.t, "뚜껑", new Vector3(0, .34f, -.21f)); EA(c.lid, "box", "#b97846", new Vector3(0, .07f, .21f), new Vector3(.64f, .14f, .44f)); EA(c.lid, "box", "#f2c14e", new Vector3(0, .05f, .44f), new Vector3(.12f, .14f, .04f));
                if (ChestOpen(i)) { c.open = 1; c.lid.localRotation = Quaternion.Euler(-105, 0, 0); }
                chests.Add(c);
            }
        }
        Beast MakeBear(float k, float x, float z, bool baby)
        {
            const string W = "#f8f5ec", W2 = "#ebe5d6", BK = "#23222c", PK = "#f3b3ac"; var b = new Beast { k = k, x = x, z = z, t = Part.Pivot(mapRoot, baby ? "아기 곰" : "엄마 곰", Vector3.zero) }; b.t.localScale = Vector3.one * k; b.body = Part.Pivot(b.t, "몸", Vector3.zero);
            if (BearModel(b, baby)) return b;
            float hd = baby ? 1.22f : 1; var q = new Baker(); // 아기는 머리가 더 크다
            q.Put("ball", M(T(0, .66f, -.05f), Sc(.56f, .5f, .74f)), W); q.Put("sph", M(T(0, .62f, -.78f), Sc(.12f)), W);
            var H = M(T(0, .9f, .66f), Sc(hd)); q.Put("ball", M(H, Sc(.38f, .35f, .36f)), W); q.Put("sph", M(H, T(0, -.09f, .3f), Sc(.19f, .145f, .16f)), W2); q.Put("sph", M(H, T(0, -.035f, .45f), Sc(.068f, .05f, .045f)), BK);
            foreach (var e in new[] { -1f, 1f })
            {
                q.Put("sph", M(H, T(.145f * e, .055f, .315f), Sc(.04f, .05f, .03f)), BK); q.Put("tiny", M(H, T(.135f * e, .075f, .345f), Sc(.014f)), "#ffffff"); q.Put("sph", M(H, T(.235f * e, -.045f, .275f), Sc(.06f, .04f, .02f)), PK);
                q.Put("sph", M(H, T(.27f * e, .27f, -.02f), Sc(.115f, .115f, .06f)), W); q.Put("sph", M(H, T(.27f * e, .27f, .035f), Sc(.065f, .065f, .025f)), PK);
            }
            if (baby) { q.Put("cyl2", M(T(0, .74f, .5f), RX(-.5f), Sc(.36f, .1f, .34f)), "#e0584e"); q.Put("box", M(T(.17f, .55f, .76f), RX(-.25f), Sc(.13f, .3f, .05f)), "#e0584e"); } // 빨간 목도리
            q.Make("곰 몸", b.body);
            float[,] L = { { -.28f, .36f }, { .28f, .36f }, { -.28f, -.44f }, { .28f, -.44f } };
            for (int i = 0; i < 4; i++) { b.leg[i] = Part.Pivot(b.t, "다리", new Vector3(L[i, 0], .5f, L[i, 1])); EA(b.leg[i], "cyl2", W, new Vector3(0, -.42f, 0), new Vector3(.17f, .45f, .18f)); EA(b.leg[i], "sph", W2, new Vector3(0, -.42f, .03f), new Vector3(.18f, .09f, .22f)); }
            return b;
        }
        // ── 곰 모델: 한 덩어리라서, 다리 쪽 점들만 엉덩이·어깨를 축으로 부드럽게 휘어 걷게 한다 ──
        bool BearModel(Beast b, bool baby)
        {
            string k = baby ? "bearcub" : "bearmom"; if (!Has(k)) return false; var d = b.md = Low(k); int n = d.v.Length;
            b.S = baby ? 1.62f : 2.0f; // 모델 길이 1 → 게임 크기
            b.v = new Vector3[n]; b.n = new Vector3[n]; b.lw = new float[n]; b.li = new sbyte[n]; float H = d.size.y, top = H * (baby ? .30f : .44f), low = H * (baby ? .14f : .20f), zf = 0, zb = 0, xs = 0; int cf = 0, cb = 0;
            foreach (var p in d.v) if (p.y < H * .06f) { xs += Mathf.Abs(p.x); if (p.z > 0) { zf += p.z; cf++; } else { zb += p.z; cb++; } }
            xs /= Mathf.Max(1, cf + cb); zf /= Mathf.Max(1, cf); zb /= Mathf.Max(1, cb); float mid = (zf + zb) / 2;
            b.hip = new[] { new Vector3(-xs, top, zf), new Vector3(xs, top, zf), new Vector3(-xs, top, zb), new Vector3(xs, top, zb) };
            for (int i = 0; i < n; i++) { var p = d.v[i]; b.li[i] = (sbyte)((p.z > mid ? 0 : 2) + (p.x > 0 ? 1 : 0)); b.lw[i] = Sm(top, low, p.y); }
            b.me = new Mesh { name = Baker.TAG + k }; b.me.MarkDynamic(); b.me.vertices = d.v; b.me.normals = d.n; b.me.uv = d.uv; b.me.triangles = d.t; b.me.bounds = new Bounds(new Vector3(0, H * .5f, 0), Vector3.one * 2.4f);
            var go = new GameObject(k); go.transform.SetParent(b.body, false); go.transform.localScale = Vector3.one * b.S; go.AddComponent<MeshFilter>().sharedMesh = b.me; go.AddComponent<MeshRenderer>().sharedMaterial = ModelMat(k); return true;
        }
        void BearPose(Beast b, float hop, float wk)
        {
            var d = b.md; float H = d.size.y; var R = Quaternion.Euler(-24 * b.sit + Mathf.Sin(tt * 1.8f) * 1.2f, 0, wk * 2.5f); var c = new Vector3(0, H * .45f, b.hip[2].z * .6f); var up = new Vector3(0, (hop - b.sit * .16f) / b.S, 0);
            Quaternion q0 = Leg(0), q1 = Leg(1), q2 = Leg(2), q3 = Leg(3); Quaternion Leg(int i) => Quaternion.Euler(Mathf.Sin(b.ph + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 22 * (1 - b.sit) - (i < 2 ? 0 : 50 * b.sit), 0, 0);
            for (int i = 0; i < b.v.Length; i++)
            {
                var p = d.v[i]; var o = c + R * (p - c) + up; float w = b.lw[i];
                if (w <= 0) { b.v[i] = o; b.n[i] = R * d.n[i]; continue; }
                int l = b.li[i]; var h = b.hip[l]; var q = l == 0 ? q0 : l == 1 ? q1 : l == 2 ? q2 : q3; b.v[i] = o * (1 - w) + (h + q * (p - h)) * w; b.n[i] = q * d.n[i];
            }
            b.me.SetVertices(b.v, 0, b.v.Length, NOCHK); b.me.SetNormals(b.n, 0, b.n.Length, NOCHK);
        }
        const UnityEngine.Rendering.MeshUpdateFlags NOCHK = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
        void DrawBeast(Beast b, float dt)
        {
            if (b.t.gameObject.activeSelf == b.hide) b.t.gameObject.SetActive(!b.hide); if (b.hide) return;
            float wk = Mathf.Sin(b.ph); b.t.localPosition = new Vector3(b.x, Mix(b.t.localPosition.y, TopY(b.x, b.z), Mathf.Min(1, dt * 10)), b.z); b.t.localRotation = Quaternion.Euler(0, b.a * Mathf.Rad2Deg, 0);
            float hop = b.st == "play" || b.st == "chase" || b.rage > 0 ? Mathf.Abs(wk) * .09f : Mathf.Abs(wk) * .03f; if (b.md != null) { BearPose(b, hop, wk); return; } b.body.localPosition = new Vector3(0, hop - b.sit * .16f, 0); b.body.localRotation = Quaternion.Euler(-24 * b.sit + Mathf.Sin(tt * 1.8f) * 1.2f, 0, wk * 2.5f);
            for (int i = 0; i < 4; i++) b.leg[i].localRotation = Quaternion.Euler(Mathf.Sin(b.ph + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 24 * (1 - b.sit) - (i < 2 ? 0 : 62 * b.sit), 0, 0);
        }
        /// 목표 쪽으로 걷기. 남은 거리를 돌려준다
        float Walk(Beast o, float tx, float tz, float sp, float dt)
        {
            float dx = tx - o.x, dz = tz - o.z, d = Hyp(dx, dz); if (d < .05f) return d; float st = Mathf.Min(d, sp * dt), nx = o.x + dx / d * st, nz = o.z + dz / d * st;
            bool ok(float x, float z) => sd(x, z) < -.6f && Hyp(x, z) > B.CAMP + .4f;
            if (ok(nx, nz)) { o.x = nx; o.z = nz; } else if (ok(nx, o.z)) o.x = nx; else if (ok(o.x, nz)) o.z = nz;
            o.a = Mathf.LerpAngle(o.a * Mathf.Rad2Deg, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, Mathf.Min(1, dt * 6)) * Mathf.Deg2Rad; o.ph += dt * sp * 4; return d;
        }
        void BearStep(float dt)
        {
            if (mom == null) return; calmT = Mathf.Max(0, calmT - dt); denCd = Mathf.Max(0, denCd - dt); if (fedT > 0) { fedT -= dt; if (fedT <= 0) Toast("엄마 곰이 생선을 다 먹었어요", 2.5f, "map"); }
            // 공
            toyX += toyVx * dt; toyZ += toyVz * dt; float k = Mathf.Exp(-dt * 1.4f), sp = Hyp(toyVx, toyVz); toyVx *= k; toyVz *= k;
            if (sd(toyX, toyZ) > -.6f || Hyp(toyX, toyZ) < B.CAMP + .3f) { toyX -= toyVx * dt / k; toyZ -= toyVz * dt / k; toyVx *= -.6f; toyVz *= -.6f; }
            toyTr.localPosition = new Vector3(toyX, TopY(toyX, toyZ) + .3f, toyZ); if (sp > .05f) toyTr.localRotation = Quaternion.AngleAxis(sp * dt / .3f * Mathf.Rad2Deg, new Vector3(toyVz, 0, -toyVx)) * toyTr.localRotation;
            CubStep(dt, sp); MomStep(dt); DrawBeast(cub, dt); DrawBeast(mom, dt); DenStep(dt);
        }
        void CubStep(float dt, float toySp)
        {
            var c = cub; if (c.hurt > 0) { c.hurt -= dt; c.sit = Mix(c.sit, 1, Mathf.Min(1, dt * 8)); return; } c.sit = Mix(c.sit, 0, Mathf.Min(1, dt * 6)); c.cd -= dt; c.pc -= dt;
            if (!cubSaid && Hyp(P.x - c.x, P.z - c.z) < 5) { cubSaid = true; Toast("아기 곰이에요! 옆에 눈덩이를 내려놓거나\n빨간 줄 공을 차 주면 같이 놀아요", 4.5f, "o_heart"); }
            if (c.st == "idle" && c.pc <= 0)
                foreach (var b in balls)
                {
                    if (b.head || P.rolling && b == ball || Hyp(b.x - c.x, b.z - c.z) > 5) continue;
                    if (dia(b) > 2.6f) { if (tt > c.big) { c.big = tt + 8; Pop("너무 커서 못 굴려요…", "name", c.x, 1.3f, c.z); } continue; }
                    c.st = "play"; c.pb = b; c.pt = 10; c.pa = Rnd * 6.283f; Pop("꺄웅! 눈덩이다!", "name", c.x, 1.3f, c.z); Snd("item"); Ev3("cub", 240, "아기 곰이 눈덩이를 굴려 줘요! 다 놀면 코인도 줘요.", null, c.x, c.z); break;
                }
            if (c.st == "play")
            {
                var b = c.pb; if (b == null || !balls.Contains(b) || P.rolling && b == ball) { c.st = "idle"; c.pc = 4; return; }
                c.pt -= dt; float R = rad(b.g); if (Rnd < dt * .8f) c.pa += (Rnd - .5f) * 2.4f; float bx = b.x + Mathf.Sin(c.pa) * 1.6f * dt, bz = b.z + Mathf.Cos(c.pa) * 1.6f * dt;
                if (sd(bx, bz) > -R - .3f || Hyp(bx, bz) < B.CAMP + R + .2f) c.pa += 2.2f;
                else
                {
                    float ox = b.x, oz = b.z; b.x = bx; b.z = bz; FixBall(b); float dx = b.x - ox, dz = b.z - oz, ds = Hyp(dx, dz); if (ds > 1e-5f) b.R = Quaternion.AngleAxis(ds / R * Mathf.Rad2Deg, new Vector3(dz / ds, 0, -dx / ds)) * b.R;
                    int st = stuck, n = ClearAt(b.x, b.z, R + .15f, tier(b.g)); stuck = st; if (n > 0) { Gain(b, n); left -= n; cleaned += n; Progress(b.x, b.z, dia(b) + .5f, n); }
                }
                Walk(c, b.x - Mathf.Sin(c.pa) * (R + .5f), b.z - Mathf.Cos(c.pa) * (R + .5f), 3.2f, dt);
                if (c.pt <= 0) { c.st = "idle"; c.w = 2; c.pc = 15; int v = 20 + Mathf.FloorToInt(Rnd * 21); S.coin += v; Pop($"신나게 놀았어요! +{v}", "coin", c.x, 1.4f, c.z); Snd("coin"); }
                return;
            }
            if (c.st == "chase") { if (Walk(c, toyX, toyZ, 4.2f, dt) < .8f && toySp < 2.5f) c.st = "fetch"; return; }
            if (c.st == "fetch")
            {
                float d = Walk(c, P.x, P.z, 3, dt); toyX = c.x + Mathf.Sin(c.a) * .75f; toyZ = c.z + Mathf.Cos(c.a) * .75f; toyVx = toyVz = 0; c.pt -= dt;
                if (d < 1.7f || inCamp && d < 7 || c.pt <= 0) { c.st = "idle"; c.w = 2; if (d < 1.7f && c.cd <= 0) { int v = 15 + Mathf.FloorToInt(Rnd * 16); S.coin += v; c.cd = 6; Pop($"공을 물어 왔어요! +{v}", "coin", c.x, 1.4f, c.z); Snd("coin"); } }
                return;
            }
            // 심심할 때: 굴리는 눈덩이를 따라오거나 공 둘레를 어슬렁
            if (P.rolling && ball != null && Hyp(ball.x - c.x, ball.z - c.z) < 10) { float a = Mathf.Atan2(c.x - ball.x, c.z - ball.z), R = rad(ball.g) + 1.8f; if (Hyp(c.x - ball.x - Mathf.Sin(a) * R, c.z - ball.z - Mathf.Cos(a) * R) > .3f) Walk(c, ball.x + Mathf.Sin(a) * R, ball.z + Mathf.Cos(a) * R, 3.4f, dt); }
            else if ((c.w -= dt) <= 0 && Walk(c, c.tx, c.tz, 1.4f, dt) < .3f) { c.w = 1.5f + Rnd * 3; Roam(c, toyX, toyZ, 8, 8); }
        }
        void Roam(Beast o, float x0, float z0, float wx, float wz) { for (int k = 0; k < 20; k++) { float x = x0 + (Rnd - .5f) * wx, z = z0 + (Rnd - .5f) * wz; if (sd(x, z) < -1.5f && Hyp(x, z) > B.CAMP + 2) { o.tx = x; o.tz = z; return; } } }
        void MomStep(float dt)
        {
            var m = mom; bool night = isNight; m.sit = Mix(m.sit, fedT > 0 ? 1 : 0, Mathf.Min(1, dt * 5)); float dp = Hyp(P.x - m.x, P.z - m.z);
            if (m.rage > 0)
            {
                m.rage -= dt; m.hide = false; m.sit = 0; if (!inCamp) Walk(m, P.x, P.z, 4.3f, dt); if (Rnd < dt * 5) Puff(m.x, .2f, m.z, 3, PSnow, 1, 1, .06f, .5f);
                if (dp < 1.7f && !Busy && P.fall <= 0 && !inCamp) MomHit("퍽!! 우리 아기 건드리지 마!", 13, .7f); if (m.rage <= 0) calmT = Mathf.Max(calmT, 6); return;
            }
            m.hide = night; if (night) { m.x = MOMH.x; m.z = MOMH.y - 1; m.ch = 0; return; }
            if (fedT > 0) { m.a = Mathf.LerpAngle(m.a * Mathf.Rad2Deg, Mathf.Atan2(P.x - m.x, P.z - m.z) * Mathf.Rad2Deg, dt * 4) * Mathf.Deg2Rad; return; }
            if (dp < (P.rolling ? 3.4f : 5) && calmT <= 0 && !Busy && P.fall <= 0 && !inCamp)
            {
                if (m.ch <= 0) { m.ch = 3; Pop("그르르…", "hurt", m.x, 2.2f, m.z); Snd("no"); }
                m.ch -= dt; if (m.ch > 0) Walk(m, P.x, P.z, 2.3f, dt); else { calmT = 4; m.ch = 0; }
                if (dp < 1.7f) MomHit("크앙!", 11, .62f);
                return;
            }
            m.ch = 0; if ((m.w -= dt) <= 0 && Walk(m, m.tx, m.tz, calmT > 8 ? 2.2f : 1.1f, dt) < .3f) { m.w = 2 + Rnd * 3; Roam(m, MOMH.x, MOMH.y, 11, 9); }
        }
        void MomHit(string say, float v, float sec)
        {
            Pop(say, "hurt", mom.x, 2.6f, mom.z); mom.rage = 0; mom.ch = 0; calmT = 14; mom.tx = MOMH.x; mom.tz = MOMH.y; mom.w = 0; Fling(Mathf.Atan2(P.x - mom.x, P.z - mom.z), v, sec);
            Ev3("mom", 200, "엄마 곰이 휙 날려 버렸어요! 상점에서 생선을 사 주면 얌전해져요.", "엄마 곰이 휙! 조금 떨어져서 다녀요", P.x, P.z, "map");
        }
        void DenStep(float dt)
        {
            for (int i = 0; i < chests.Count; i++)
            {
                var c = chests[i]; { var cp = c.t.localPosition; float cy = TopSoft(cp.x, cp.z) - .04f; if (Mathf.Abs(cp.y - cy) > .004f) { cp.y = Mix(cp.y, cy, Mathf.Min(1, dt * 6)); c.t.localPosition = cp; } } // 눈 위에 얹혀 있다가 눈을 치우면 내려온다
                if (ChestOpen(i)) { if (c.open < 1) { c.open = Mathf.Min(1, c.open + dt * 2.5f); LidAt(c); } continue; }
                float ex = Maps.DEN[i].x, ez = Maps.DEN[i].y + 2.6f; if (Busy || P.rolling || P.fall > 0 || denCd > 0 || Hyp(P.x - ex, P.z - ez) > 1.35f) continue;
                bool quiet = !P.run;
                if (fedT > 0 || isNight && quiet)
                {
                    S.chest = (S.chest ?? "") + "|" + i + "|"; int ra = 2 + (Rnd < .35f ? 1 : 0) + (Rnd < .1f ? 1 : 0), id = UnityEngine.Random.Range(0, Dex.R[ra].Count), v = coinV(25); S.coin += v; Pop($"+{v}", "coin", ex, 1.6f, ez); Snd("fan"); Puff(ex, .6f, ez - .6f, 50, PGold, 2.5f, 4, .06f, 1.2f); Later(.7f, () => Give(ra, id));
                    Ev3("chest", 250, isNight ? "쉿… 곰이 자는 동안 보물상자를 열었어요!" : "곰이 생선을 먹는 동안 보물상자를 열었어요!", $"보물상자를 열었어요! ({ChestN}/3)", ex, ez); Save(); continue;
                }
                denCd = 2; Pop("크앙!", "hurt", ex, 2.4f, ez - 1); Fling((Rnd - .5f) * .6f, 13, .62f); Toast(isNight ? "달려서 곰이 깼어요! 밤에는 살금살금 걸어요" : "굴 속 곰이 휙! 밤에 몰래 가거나 생선을 사 줘요", 4, "map");
            }
        }
        int ChestN { get { int n = 0; for (int i = 0; i < 3; i++) if (ChestOpen(i)) n++; return n; } }
        public const int FISHC = 500;
        void BuyFish()
        {
            if (S.coin < FISHC || fedT > 0) return; S.coin -= FISHC; fedT = 60; if (mom != null) { mom.rage = 0; mom.ch = 0; } Snd("item"); Toast("엄마 곰이 생선을 냠냠!\n1분 동안 얌전해요. 보물상자를 찾아봐요", 4, "o_heart"); ShopUI(); Save();
        }

        // ───────── 발차기 ─────────
        void Kick3(float dia)
        {
            float fx = P.x + Mathf.Sin(P.a) * .9f, fz = P.z + Mathf.Cos(P.a) * .9f;
            if (MI == 10 && Hyp(fx - Maps.WISH.x, fz - Maps.WISH.y) < 1.7f) { RingWish(); return; }
            if (MI >= 15) { Kick4(dia); return; }
            if (MI != 14 || dia > 0 || cub == null) return;
            bool hit(float x, float z, float r) { float dx = x - P.x, dz = z - P.z, d = Hyp(dx, dz); return d < r && (dx * Mathf.Sin(P.a) + dz * Mathf.Cos(P.a)) > d * .2f; }
            if (hit(toyX, toyZ, 1.8f))
            {
                toyVx = Mathf.Sin(P.a) * 9; toyVz = Mathf.Cos(P.a) * 9; Snd("bonk"); Puff(toyX, .3f, toyZ, 12, PSnow, 2, 2, .05f, .6f); if (cub.st != "play") { cub.st = "chase"; cub.pt = 12; } Pop("꺄웅!", "name", cub.x, 1.2f, cub.z);
                Ev3("cub", 240, "아기 곰이 공을 쫓아가요! 물어 오면 코인을 줘요.", null, toyX, toyZ);
            }
            else if (cub.hurt <= 0 && hit(cub.x, cub.z, 1.8f))
            {
                cub.hurt = 2; cub.st = "idle"; cub.w = 2; cub.pc = 4; Pop("끼잉…!", "hurt", cub.x, 1.3f, cub.z); Snd("bonk"); Puff(cub.x, .4f, cub.z, 16, PSnow, 2, 3, .06f, .8f);
                if (fedT <= 0) { mom.rage = 9; mom.hide = false; mom.ch = 0; calmT = 0; Pop("크아앙!!", "hurt", mom.x, 2.6f, mom.z); Toast("아기 곰이 울어요! 엄마 곰이 달려와요. 모닥불로 도망쳐요!", 4, "map"); }
            }
        }
    }
}
