// 맵 16~20: 온천 계곡, 자작나무 숲, 산기슭 목장, 기찻길 마을 어귀, 포근한 겨울마을
//  - 땅 모양과 크기는 SKData.cs 의 BuildSixteenToTwenty, 동물과 사람 모양은 SKCast.cs
//  - 한 손 조작: 노크는 문 앞에서 KICK. 나머지는 다가가거나 차면 저절로 일어난다
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        void Reset4()
        {
            wadeK = 0; wade = wadeSaid = nearSaid = false; stT = 35 + Rnd * 20; stOn = 0; steamK = 0; mk.Clear(); mkOn = false; mkT = 8;
            dr.Clear(); drT = 25; drOn = drW = false; sq = null; sqT = 12; owl = null; owlT = null; owCd = 0; owSaid = false;
            sheep.Clear(); dog = null; dogSaid = false; train = null; armA = armB = null; trOn = false; trPh = 0; trT = 5; trCk = 0; rb = null; blinkA = blinkB = null;
            men.Clear(); kids.Clear(); sbs.Clear(); kidSaid = false; stun = 0; gatherT = 0; knH = -1; knW = null; Array.Clear(knCd, 0, knCd.Length); photoOn = false;
        }
        bool NoScenery4(float x, float z)
        {
            if (MI == 17) return z < -26 && z > -36 && Mathf.Abs(x) < 27;
            if (MI == 18) return Mathf.Abs(z - Maps.RAIL) < 3.4f || Hyp(x + 29, z + 6) < 5;
            if (MI == 19) return Maps.rbox(x, z + 5, 24, 22, 8) < 0; // 마을 안쪽 (집과 트리 자리)
            return false;
        }
        void Build4()
        {
            if (MI == 15) { for (int i = 0; i < 3; i++) { var q = MakeMonkey(0, 0, i == 2 ? .72f : 1f); q.hide = true; q.t.gameObject.SetActive(false); mk.Add(q); } } // 온천에 나타날 때 갑자기 만들지 않게 미리 만들어 둔다
            else if (MI == 16) BuildForest(); else if (MI == 17) BuildRanch(); else if (MI == 18) BuildRail(); else if (MI == 19) BuildTown();
        }
        void Step4(float dt)
        {
            if (MI == 15) { SprStep(dt); MonkeyStep(dt); } else if (MI == 16) { DeerStep(dt); SquirrelStep(dt); OwlStep(dt); }
            else if (MI == 17) { SheepStep(dt); DogStep(dt); } else if (MI == 18) TrainStep(dt); else if (MI == 19) { MenStep(dt); KidStep(dt); KnockStep(dt); PhotoStep(dt); }
        }
        void Mini4(Action<float, float, int, Color32> dot)
        {
            Color32 brown = new Color32(170, 116, 72, 255), blue = new Color32(70, 170, 200, 255), red = new Color32(224, 72, 62, 255), gold = new Color32(255, 200, 60, 255), cream = new Color32(255, 240, 205, 255), green = new Color32(70, 150, 90, 255);
            if (MI == 15) { foreach (var s in Maps.SPR) dot(s.x, s.y, 4, blue); foreach (var m in mk) if (!m.hide) dot(m.x, m.z, 1, brown); }
            if (MI == 16) { foreach (var d in dr) if (!d.hide && Mathf.Abs(d.x) < 26) dot(d.x, d.z, 1, brown); if (sq != null && !sq.hide) dot(sq.x, sq.z, 1, red); dot(Maps.OWL.x, Maps.OWL.y, 2, gold); }
            if (MI == 17) { foreach (var s in sheep) dot(s.x, s.z, 1, cream); if (dog != null && !dog.hide) dot(dog.x, dog.z, 2, gold); }
            if (MI == 18 && trPh == 2) for (int i = 0; i < 5; i++) { float x = trX - i * CARL; if (Mathf.Abs(x) < 26) dot(x, Maps.RAIL, 2, i == 0 ? red : gold); }
            if (MI == 19) { foreach (var h in Maps.HOUSE) dot(h.x, h.y, 3, brown); dot(Maps.TREE20.x, Maps.TREE20.y, 3, green); foreach (var m in men) if (!m.hide) dot(m.x, m.z, 1, cream); foreach (var k in kids) dot(k.x, k.z, 1, red); }
        }
        string RideHint4()
        {
            if (MI == 19 && NearDoor() >= 0) return IsMob ? "문 앞에서 KICK을 누르면 노크해요" : "문 앞에서 Space를 누르면 노크해요";
            if (MI == 16 && owCd <= 0 && Hyp(P.x - Maps.OWL.x, P.z - Maps.OWL.y) < 2.6f) return IsMob ? "나무를 KICK으로 뻥 차 봐요" : "나무를 Space로 뻥 차 봐요";
            return null;
        }
        /// 마주 보는 가까운 것을 찼는지
        bool Aim(float x, float z, float r) { float dx = x - P.x, dz = z - P.z, d = Hyp(dx, dz); return d < r && dx * Mathf.Sin(P.a) + dz * Mathf.Cos(P.a) > d * .15f; }
        Vector2 Spot(float m, float r = 46, float cx0 = 0, float cz0 = float.NaN)
        {
            if (float.IsNaN(cz0)) cz0 = MD.wz;
            for (int k = 0; k < 300; k++) { float x = cx0 + (Rnd - .5f) * r, z = cz0 + (Rnd - .5f) * r; if (sd(x, z) < -m && Hyp(x, z) > B.CAMP + 2 && !Steep(x, z)) return new Vector2(x, z); }
            return new Vector2(6, 6);
        }
        /// 어슬렁거리기: 같은 층 안에서만 다니고, 막히면 다른 곳으로 간다
        void Wander(Act o, float dt, float range)
        {
            if (o.w > 0) { o.w -= dt; return; }
            if (WalkA(o, o.tx, o.tz, o.sp, dt) < .3f || o.stuck > .6f)
            {
                o.stuck = 0; o.w = .8f + Rnd * 3; float h = outH(o.x, o.z);
                for (int k = 0; k < 24; k++) { float x = o.x + (Rnd - .5f) * range, z = o.z + (Rnd - .5f) * range; if (sd(x, z) < -1.2f && Hyp(x, z) > B.CAMP + 1 && Mathf.Abs(outH(x, z) - h) < .7f && !Steep(x, z)) { o.tx = x; o.tz = z; return; } }
            }
        }
        /// 걷기: 낭떠러지는 넘지 않는다. 남은 거리를 돌려준다
        float WalkA(Act o, float tx, float tz, float sp, float dt)
        {
            float x0 = o.x, z0 = o.z, a0 = o.a, p0 = o.ph, d = Walk(o, tx, tz, sp, dt); if (MD.cliff && Steep(o.x, o.z) && !Steep(x0, z0)) { o.x = x0; o.z = z0; }
            if (d > .3f && Hyp(o.x - x0, o.z - z0) < sp * dt * .3f) o.stuck += dt; else o.stuck = Mathf.Max(0, o.stuck - dt * 2); return d;
        }
        void Face(Act o, float x, float z, float dt) => o.a = Mathf.LerpAngle(o.a * Mathf.Rad2Deg, Mathf.Atan2(x - o.x, z - o.z) * Mathf.Rad2Deg, Mathf.Min(1, dt * 6)) * Mathf.Deg2Rad;
        /// 눈덩이에 닿으면 옆으로 비켜난다. 닿은 눈덩이를 돌려준다
        Ball ShoveByBalls(Act o)
        {
            Ball hit = null;
            foreach (var b in balls)
            {
                if (b.head || b.sink > 0) continue; float R = rad(b.g), dx = o.x - b.x, dz = o.z - b.z, d = Hyp(dx, dz); if (d >= R + o.r || d < 1e-3f) continue; hit = b;
                float nx = b.x + dx / d * (R + o.r + .05f), nz = b.z + dz / d * (R + o.r + .05f); if (sd(nx, nz) < -.3f) { o.x = nx; o.z = nz; }
            }
            return hit;
        }
        bool FallStepA(Act o, float dt)
        {
            if (o.down <= 0) return false; float u0 = DOWN - o.down; o.down -= dt; float u1 = DOWN - o.down; if (u0 < .2f && u1 >= .2f) { Puff(o.x, .12f, o.z, 16, PSnow, 1.6f, 1.6f, .06f, .7f); Snd("step2"); } if (u1 > 2.05f && Rnd < dt * 34) Puff(o.x, .8f * o.k, o.z, 2, PSnow, 1.5f, 1.2f, .04f, .5f); if (o.down <= 0 && o.kind == "마을 사람") o.mad = 1.3f; float k = Mathf.Exp(-dt * 3); o.kx *= k; o.kz *= k; float nx = o.x + o.kx * dt, nz = o.z + o.kz * dt; if (sd(nx, nz) < -.4f && Hyp(nx, nz) > B.CAMP) { o.x = nx; o.z = nz; } return true;
        }
        void KickOver(Act o) { float a = Mathf.Atan2(o.x - P.x, o.z - P.z); o.down = 2.6f; o.fa = a; o.kx = Mathf.Sin(a) * 5; o.kz = Mathf.Cos(a) * 5; o.sit = 0; o.tx = o.x; o.tz = o.z; Snd("bonk"); shake = Mathf.Max(shake, .12f); Puff(o.x, .4f, o.z, 24, PSnow, 2, 3, .06f, .8f); }
        void SinkBall(Ball b) { if (ball == b) { ball = null; P.rolling = false; Kroll = false; } }

        // ═════════ 맵 16 온천 계곡 ═════════
        bool wade, wadeSaid, nearSaid; float wadeK, stT, stOn, steamK; // wadeK = 몸이 물에 잠긴 정도, steamK = 뿌연 정도
        void SprScenery()
        {
            for (int si = 0; si < Maps.SPR.Length; si++)
            {
                var s = Maps.SPR[si]; float h = outH(s.x, s.y), r = s.z;
                put("cyl2", M(T(s.x, h - .1f, s.y), Sc(r + .15f, .125f, r + .15f)), "#b4ece4"); put("cyl2", M(T(s.x, h - .1f, s.y), Sc(r * .84f, .135f, r * .84f)), "#8fdcd6"); put("cyl2", M(T(s.x, h - .1f, s.y), RY(.157f), Sc(r * .56f, .142f, r * .56f)), "#73cdca");
                int n = Mathf.RoundToInt(r * 6.6f); for (int i = 0; i < n; i++)
                {
                    float a = (i + (R1() - .5f) * .3f) / n * 6.283f, q = r + .32f, x = s.x + Mathf.Sin(a) * q, z = s.y + Mathf.Cos(a) * q, k = .95f + R1() * .5f; bool front = Mathf.Cos(a) > .82f; // 남쪽은 낮은 돌로 열어 둔다 (들어가는 길)
                    if (front) { put("low", M(T(x, outH(x, z) + .02f, z), RY(R1() * 6), Sc(.34f, .10f, .28f)), "#a9b0c2"); continue; }
                    RockAt(x, outH(x, z) - .12f, z, k, R1() * 6.28f);
                }
                foreach (var e in new[] { -1f, 1f }) SprLamp(s.x + e * (r + 1.1f), s.y + r * .35f);
                // 나무 바가지와 물통
                float bx = s.x + (r + .75f) * .82f, bz = s.y + (r + .75f) * .62f, bh = outH(bx, bz); put("tap", M(T(bx, bh + .3f, bz), RX(Mathf.PI), Sc(.24f, .3f, .24f)), "#d9a566"); put("cyl", M(T(bx, bh + .08f, bz), Sc(.225f, .05f, .225f)), "#a8733f"); put("cyl", M(T(bx, bh + .24f, bz), Sc(.2f, .02f, .2f)), "#8fdfe0");
            }
            Ring(16, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); }); Cabin(29, -2, -1.25f, "#c98a5a", "#7d4c2b", .9f);
        }
        void SprLamp(float x, float z)
        {
            float h = outH(x, z); put("cyl", M(T(x, h, z), Sc(.075f, 1.15f, .075f)), "#7d4c2b"); put("box", M(T(x, h + 1.15f, z), Sc(.46f, .07f, .46f)), "#6b3f24"); foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -1f, 1f }) put("box", M(T(x + .17f * a, h + 1.38f, z + .17f * b), Sc(.045f, .4f, .045f)), "#6b3f24");
            put("cone", M(T(x, h + 1.57f, z), RY(.785f), Sc(.36f, .24f, .36f)), "#7d4c2b"); put("mid", M(T(x, h + 1.72f, z), Sc(.23f, .09f, .23f)), SN); put("mid", M(T(x, h + 1.37f, z), Sc(.14f, .17f, .14f)), "#ffd98a"); AddLampGlow(mapRoot, new Vector3(x, h + 1.37f, z), .15f); AddLamp(x, h + 1.4f, z, 4.5f);
        }
        void Ripple(float x, float z, float R) { int c = spk.Count; Spark(RING, J2U(x, outH(x, z) + .075f, z), Vector3.zero, R * .28f, 1.3f, WATERC, 0, 0, 2.4f, true); if (spk.Count > c) spk[c].al = .6f; }
        void SprStep(float dt)
        {
            bool near = false; wade = false;
            foreach (var s in Maps.SPR)
            {
                float d = Hyp(P.x - s.x, P.z - s.y); if (d < s.z + 2.6f) near = true; if (d < s.z - .15f && !Busy) wade = true;
                if (Hyp(cam.x - s.x, cam.z - s.y) < 17 && Rnd < dt * (Mob ? 5 : 8) * s.z / 3) { float a = Rnd * 6.283f, u = Mathf.Sqrt(Rnd) * s.z; Steam(s.x + Mathf.Sin(a) * u, .15f, s.y + Mathf.Cos(a) * u, .55f, .30f); }
                for (int i = balls.Count - 1; i >= 0; i--)
                {
                    var b = balls[i]; if (b.head || b.mlt > 0) continue; float e = Hyp(b.x - s.x, b.z - s.y), D = dia(b);
                    if (e < s.z - .2f)
                    {
                        b.mlt = .001f; SinkBall(b); b.bank = 0; Pop("치이익!!", "hurt", b.x, D + .6f, b.z); Snd("burst", .6f); Snd("wind"); shake = Mathf.Max(shake, .2f); for (int k = 0; k < 26; k++) Steam(b.x + (Rnd - .5f) * D * 1.2f, .3f + Rnd * D, b.z + (Rnd - .5f) * D * 1.2f, .9f, .5f, 1.6f);
                        Ev3("hiss", 240, "눈덩이가 온천에 녹아 사라졌어요. 붙은 코인과 물건도 같이 녹아요!", "치이익! 눈덩이가 다 녹았어요", b.x, b.z, "ball");
                    }
                    else if (e < s.z + D / 2 + 1.1f && D > .8f)
                    {
                        Grow(b, gOf(D * (1 - (e < s.z ? .035f : .012f) * dt)) - gOf(D), false); if (tt > b.mlw) { b.mlw = tt + 5; Pop("녹아요…", "hurt", b.x, D + .4f, b.z); }
                    }
                }
            }
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i]; if (b.mlt <= 0) continue; b.mlt += dt; float D = dia(b) * (1 - dt * 2.4f); b.xd = 0; if (Rnd < dt * 26) Steam(b.x + (Rnd - .5f) * D, .2f, b.z + (Rnd - .5f) * D, .7f, .42f, 1.3f);
                if (D < .56f || b.mlt > 3) { Puff(b.x, .1f, b.z, 20, PIce, 1.5f, 2.2f, .06f, .7f); RemoveBall(b); Save(); } else { setD(b, D); b.bank = 0; b.sk = Mathf.Min(D * .3f, b.mlt * .5f); }
            }
            wadeK = Mix(wadeK, wade ? 1 : 0, Mathf.Min(1, dt * 6));
            if (near && !nearSaid) { nearSaid = true; Toast("온천 김이 모락모락! 몸은 풍덩, 눈덩이는 멀리 두고 와요", 3.6f, "o_heart"); }
            if (wade && !wadeSaid) { wadeSaid = true; Puff(P.x, .1f, P.z, 24, PIce, 2, 3, .06f, .7f); Snd("step2"); Ev3("wade", 240, "따뜻한 온천에 풍덩! 아이 좋아~", null, P.x, P.z); }
            if (wade && P.sp > .5f && Rnd < dt * 12) Puff(P.x, .1f, P.z, 1, PIce, 1, 1.6f, .05f, .5f);
            if (wade && Rnd < dt * (P.sp > .5f ? 4.5f : 1.1f)) Ripple(P.x, P.z, .8f); foreach (var m in mk) if (m.wet && !m.hide && Rnd < dt * .9f) Ripple(m.x, m.z, .55f); // 물결
            // 온천 김: 물에 들어가 있으면 가끔 뿌옇게
            if (stOn > 0) { stOn = wade ? stOn - dt : 0; if (stOn <= 0) { stT = 50 + Rnd * 30; Toast("김이 걷혔어요", 2, "o_heart"); } else if (Rnd < dt * 12) Steam(P.x + (Rnd - .5f) * 14, .2f, P.z + (Rnd - .5f) * 12, 1.2f, .22f); }
            else if ((stT -= dt) <= 0 && wade) { stOn = 10; Snd("wind"); Ev3("steam", 240, "온천 김이 뭉게뭉게! 잠깐 앞이 뿌옇게 보여요.", "온천 김이 뭉게뭉게 피어올라요", P.x, P.z, "o_heart"); }
            steamK = Mix(steamK, stOn > 0 ? 1 : 0, Mathf.Min(1, dt * 1.4f));
        }
        // ── 눈원숭이 세 마리 ──
        readonly List<Act> mk = new List<Act>(); bool mkOn, mkG, mkOut; float mkT, mkLeft; Vector3 mkS;
        void MonkeyStep(float dt)
        {
            if (!mkOn)
            {
                if ((mkT -= dt) > 0) return; mkOn = true; mkG = mkOut = false; mkLeft = 35; mkS = Maps.SPR[(int)(Rnd * 2.99f)]; if (mk.Count == 0) for (int i = 0; i < 3; i++) mk.Add(MakeMonkey(0, 0, i == 2 ? .72f : 1f));
                for (int i = 0; i < 3; i++)
                {
                    var m = mk[i]; m.hide = false; m.wet = false; m.cheer = false; m.off = 0; m.dy = 0; m.x = mkS.x; m.z = mkS.y + mkS.z + 1.5f; for (int k = 0; k < 60; k++) { float a = Rnd * 6.283f, q = mkS.z + 3 + Rnd * 4, x = mkS.x + Mathf.Sin(a) * q, z = mkS.y + Mathf.Cos(a) * q; if (sd(x, z) < -1 && Mathf.Abs(outH(x, z) - outH(mkS.x, mkS.y)) < .2f) { m.x = x; m.z = z; break; } }
                    m.pose = new Vector2(mkS.x + Mathf.Sin(i * 2.1f + .5f) * mkS.z * .52f, mkS.y + Mathf.Cos(i * 2.1f + .5f) * mkS.z * .52f); m.t.localPosition = new Vector3(m.x, TopY(m.x, m.z), m.z);
                }
                Ev3("monkey", 250, "눈원숭이들이 온천욕을 하러 왔어요! 같이 들어가 볼까요?", "눈원숭이들이 또 온천에 왔어요!", P.x, P.z); return;
            }
            mkLeft -= dt; if (mkLeft <= 0) mkOut = true; bool any = false;
            foreach (var m in mk)
            {
                if (m.hide) continue;
                if (mkOut)
                {
                    m.wet = false; m.dy = 0; float a = Mathf.Atan2(m.x - mkS.x, m.z - mkS.y), v = 3.4f * dt; m.x += Mathf.Sin(a) * v; m.z += Mathf.Cos(a) * v; m.a = a; m.ph += dt * 14;
                    if (Hyp(m.x - mkS.x, m.z - mkS.y) > mkS.z + 8 || mkLeft < -5) { m.hide = true; Puff(m.x, .4f, m.z, 16, PSnow, 1.6f, 2, .06f, .7f); }
                }
                else
                {
                    float dx = m.pose.x - m.x, dz = m.pose.y - m.z, d = Hyp(dx, dz); if (d > .15f) { m.x += dx / d * Mathf.Min(d, 1.9f * dt); m.z += dz / d * Mathf.Min(d, 1.9f * dt); m.a = Mathf.Atan2(dx, dz); m.ph += dt * 8; }
                    bool w = Hyp(m.x - mkS.x, m.z - mkS.y) < mkS.z - .1f; if (w && !m.wet) { Puff(m.x, .1f, m.z, 12, PIce, 1.4f, 2.4f, .05f, .6f); Snd("step2"); } m.wet = w; m.dy = w ? -.46f * m.k + Mathf.Sin(tt * 1.6f + m.k * 9) * .02f : 0; if (d <= .15f) { any = true; Face(m, P.x, P.z, dt); }
                }
                if (m.extra.gameObject.activeSelf != m.wet) m.extra.gameObject.SetActive(m.wet); DrawAct(m, dt);
            }
            if (!mkOut && !mkG && any && Hyp(P.x - mkS.x, P.z - mkS.y) < mkS.z - .1f) { mkG = true; S.coin += 30; Pop("원숭이들이 등을 밀어 줬어요 +30", "coin", P.x, 1.9f, P.z); Snd("coin"); CoinFx(P.x, 1, P.z, 12); }
            if (mkOut && mk.TrueForAll(m => m.hide)) { mkOn = false; mkT = 18 + Rnd * 14; }
        }
        bool MonkeyKick()
        {
            if (!mkOn || mkOut) return false; var m = mk.Find(q => !q.hide && Aim(q.x, q.z, 1.9f)); if (m == null) return false;
            int n = Mathf.Min(S.coin, Mathf.Clamp(S.coin / 10, 10, 300)); S.coin -= n; Snd("bonk"); shake = Mathf.Max(shake, .15f); Puff(m.x, .5f, m.z, 26, PIce, 2, 3, .06f, .8f); Pop("끼끼끽!!", "hurt", m.x, 1.5f, m.z); if (n > 0) Pop($"-{n}", "hurt", P.x, 2, P.z);
            Toast($"원숭이들이 화나서 코인 {n}개를 들고 도망갔어요!", 3.6f, "coin"); mkLeft = 0; mkG = true; mkOut = true; foreach (var q in mk) { q.cheer = true; q.off = 1; } return true;
        }

        // ═════════ 맵 17 자작나무 숲 ═════════
        readonly List<Act> dr = new List<Act>(); float drT, drZ; bool drOn, drW; Act sq, owl; float sqT, sqDig, sqLt; int sqN; bool sqGo, sqSaid; Vector2 sqP; Transform owlT; float owCd, owSh, owFly; bool owSaid;
        void BuildForest()
        {
            for (int i = 0; i < 6; i++) { var d = MakeDeer(0, 0, i == 5 ? .72f : .95f + (i % 3) * .06f, i % 2 == 0 && i != 5); d.hide = true; d.hopK = 3; dr.Add(d); }
            sq = MakeSquirrel(0, 0); sq.hide = true;
            // 부엉이가 사는 큰 자작나무
            float x = Maps.OWL.x, z = Maps.OWL.y; const float K = 1.55f; owlT = EvP("부엉이 나무", x, z); evBlock.Add(new Vector3(x, z, .55f));
            Cast("owltree", owlT, Vector3.zero, q =>
            {
                q.Put("tap", M(T(0, -.1f, 0), Sc(.21f * K, 3.3f * K, .19f * K)), "#f6f2ea"); for (int i = 0; i < 3; i++) q.Put("low", M(T(Mathf.Sin(i * 2.1f) * .3f, .02f, Mathf.Cos(i * 2.1f) * .3f), RY(i * 2.1f), Sc(.16f, .16f, .3f)), "#e6dfd2");
                for (int i = 0; i < 12; i++) { float y = .3f + i * .37f; q.Put("box", M(T(0, y, 0), RY(i * 2.3f), T(0, 0, (.205f - y * .012f) * K * .93f), Sc(.2f + (i % 3) * .07f, .055f, .06f)), "#3a3238"); }
                for (int i = 0; i < 7; i++) q.Put("tap", M(T(0, (1.75f + i * .26f) * K, 0), RY(i * 2.4f), RX(.85f), Sc(.05f * K, .85f * K, .05f * K)), "#ebe5d9");
                for (int i = 0; i < 9; i++) { float a = i * 2.399f, r = i == 0 ? 0 : .62f * K; q.Put("mid", M(T(Mathf.Sin(a) * r, (3.0f + (i % 3) * .22f) * K, Mathf.Cos(a) * r), Sc(.62f * K, .42f * K, .58f * K)), i % 3 == 1 ? "#e2e9f6" : SN); }
                q.Put("tap", M(T(0, 1.42f, .1f), RX(1.45f), Sc(.085f, 1.25f, .085f)), "#ebe5d9"); q.Put("low", M(T(0, 1.56f, .55f), Sc(.09f, .05f, .3f)), SN);
                q.Put("mid", M(T(0, 2.35f, .27f), Sc(.19f, .24f, .08f)), "#5a4438"); // 나무 구멍 집
            });
            owl = MakeOwl(x, z); owl.t.SetParent(owlT, false); owl.t.localPosition = new Vector3(0, 1.55f, .95f); owl.t.localRotation = Quaternion.identity;
        }
        void DeerStep(float dt)
        {
            if (!drOn)
            {
                drT -= dt; if (drT < 3 && !drW) { drW = true; Snd("wind"); Ev3("deer", 250, "두두두! 사슴 무리가 숲을 가로질러요. 눈덩이를 조심해요!", "두두두! 사슴 무리가 지나가요", P.x, P.z, "map"); }
                if (drT > 0) return; drOn = true; drW = false; drZ = MD.wz + (Rnd - .5f) * 24; float dir = Rnd < .5f ? 1 : -1;
                for (int i = 0; i < dr.Count; i++) { var d = dr[i]; d.hide = false; d.x = -dir * (30 + i * 1.9f + Rnd); d.z = drZ + (Rnd - .5f) * 5; d.vx = dir * (5 + Rnd); d.vz = (Rnd - .5f) * .6f; d.dy = 0; d.t.localPosition = new Vector3(d.x, TopY(d.x, d.z), d.z); }
            }
            bool go = false; if (Rnd < dt * 3) shake = Mathf.Max(shake, .03f);
            foreach (var d in dr)
            {
                if (d.hide) continue; d.x += d.vx * dt; d.z += d.vz * dt; d.a = Mathf.Atan2(d.vx, d.vz); d.ph += dt * 13; if (Mathf.Abs(d.x) > 37 && d.x * d.vx > 0) { d.hide = true; DrawAct(d, dt); continue; }
                go = true; float dp = Hyp(d.x - P.x, d.z - P.z), jump = Sm(2.2f, .5f, dp) * 1.5f; foreach (var o in OB) if (o.s == 0 && o.r > .3f && Mathf.Abs(o.x - d.x) < 1.4f && Mathf.Abs(o.z - d.z) < .7f) { jump = Mathf.Max(jump, .9f); break; }
                d.dy = Mix(d.dy, jump, Mathf.Min(1, dt * 7)); if (Rnd < dt * 6 && Mathf.Abs(d.x) < 26) Puff(d.x, .1f, d.z, 2, PSnow, 1.2f, 1.6f, .06f, .6f);
                foreach (var b in balls)
                {
                    if (b.head || b.inv > 0) continue; float bx = b.x - d.x, bz = b.z - d.z, l = Mathf.Max(.01f, Hyp(bx, bz)); if (l > rad(b.g) + d.r) continue;
                    Hurt(b); b.kt = .25f; b.kx = bx / l * 3; b.kz = bz / l * 3; if (b != ball || !P.rolling) { b.x += bx / l * .5f; b.z += bz / l * .5f; FixBall(b); } Pop("히잉!", "name", d.x, 2.3f, d.z);
                }
                DrawAct(d, dt);
            }
            if (go) return; drOn = false; drT = 45 + Rnd * 30;
            // 지나간 자리에 버섯 밭
            for (int k = 0; k < 60; k++)
            {
                float x = (Rnd - .5f) * 30, z = drZ + (Rnd - .5f) * 5; if (sd(x, z) > -3 || Hyp(x, z) < B.CAMP + 3 || Hyp(x - Maps.OWL.x, z - Maps.OWL.y) < 3) continue;
                for (int j = 0; j < 8; j++) SpawnOb(j == 0 ? "mush2" : "mush", x + Mathf.Sin(j * 2.4f) * Mathf.Sqrt(j) * .7f, z + Mathf.Cos(j * 2.4f) * Mathf.Sqrt(j) * .7f, .9f + Rnd * .3f, .7f);
                Puff(x, .3f, z, 40, PParty, 3, 3, .05f, 1.1f); Ev3("mushfield", 250, "사슴이 지나간 자리에 버섯이 퐁퐁! 굴려서 붙여요.", "사슴이 지나간 자리에 버섯이 퐁퐁!", x, z, "o_mush"); break;
            }
        }
        void SquirrelStep(float dt)
        {
            if (sq.hide)
            {
                if ((sqT -= dt) > 0) return; bool ok = false; for (int k = 0; k < 40 && !ok; k++) { float a = Rnd * 6.283f, x = P.x + Mathf.Sin(a) * 8, z = P.z + Mathf.Cos(a) * 8; if (sd(x, z) < -1.5f && Hyp(x, z) > B.CAMP + 1.5f) { sq.x = x; sq.z = z; ok = true; } }
                if (!ok) { sqT = 3; return; }
                sq.hide = false; sq.t.localPosition = new Vector3(sq.x, TopY(sq.x, sq.z), sq.z); sqN = 4; sqDig = 0; sqGo = false; sqLt = 0; Pop("찍찍!", "name", sq.x, 1, sq.z); sq.hopK = 2.4f;
                if (!sqSaid) { sqSaid = true; Ev3("squirrel", 250, "다람쥐가 도토리를 숨기러 왔어요! 숨긴 도토리는 굴려서 붙여요.", null, sq.x, sq.z); }
            }
            if (sqDig > 0)
            {
                sqDig -= dt; sq.ph += dt * 25; if (Rnd < dt * 20) Puff(sq.x, .05f, sq.z, 1, PSnow, 1.2f, 2, .04f, .5f);
                if (sqDig <= 0) { for (int j = 0; j < 2; j++) SpawnOb("acorn", sq.x + (Rnd - .5f) * .7f, sq.z + (Rnd - .5f) * .7f, 1, .4f); sqN--; sqGo = false; }
            }
            else if (sqN > 0)
            {
                if (!sqGo) { for (int k = 0; k < 30; k++) { float x = sq.x + (Rnd - .5f) * 12, z = sq.z + (Rnd - .5f) * 12; if (sd(x, z) < -1.2f && Hyp(x, z) > B.CAMP + 1.2f) { sqP = new Vector2(x, z); sqGo = true; sq.stuck = 0; break; } } }
                if (sqGo && (WalkA(sq, sqP.x, sqP.y, 4.4f, dt) < .2f || sq.stuck > .5f)) sqDig = 1.2f;
            }
            else { sqLt += dt; float a = Mathf.Atan2(sq.x - P.x, sq.z - P.z); if (WalkA(sq, sq.x + Mathf.Sin(a) * 4, sq.z + Mathf.Cos(a) * 4, 5.4f, dt) < 0 || sqLt > 5 || Hyp(sq.x - P.x, sq.z - P.z) > 22 || sq.stuck > .4f) { Puff(sq.x, .2f, sq.z, 14, PSnow, 1.4f, 2, .05f, .6f); sq.hide = true; sqT = 25 + Rnd * 15; } }
            DrawAct(sq, dt);
        }
        void OwlStep(float dt)
        {
            owCd -= dt; owSh = Mathf.Max(0, owSh - dt * 1.5f); owlT.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tt * 30) * owSh * 3.4f);
            if (!owSaid && Hyp(P.x - Maps.OWL.x, P.z - Maps.OWL.y) < 9) { owSaid = true; Toast("큰 자작나무에 부엉이가 살아요!\n나무를 뻥 차 보세요", 4, "o_star"); }
            bool sit = owCd <= 0; if (owFly > 0) owFly -= dt; bool show = sit || owFly > 0; if (owl.t.gameObject.activeSelf != show) owl.t.gameObject.SetActive(show); if (!show) return;
            float u = owFly > 0 ? 3 - owFly : 0; owl.t.localPosition = new Vector3(u * 4.4f, 1.55f + u * 1.7f + (u > 0 ? Mathf.Sin(tt * 18) * .12f : 0), .95f - u * 1.5f); owl.t.localRotation = Quaternion.Euler(0, u > 0 ? 100 : Mathf.Sin(tt * .7f) * 34, 0);
            float fl = u > 0 ? Mathf.Sin(tt * 26) * 55 + 75 : Mathf.Max(0, Mathf.Sin(tt * .9f) - .93f) * 300; owl.armL.localRotation = Quaternion.Euler(0, 0, -fl); owl.armR.localRotation = Quaternion.Euler(0, 0, fl);
        }
        bool ForestKick()
        {
            if (sq != null && !sq.hide && Aim(sq.x, sq.z, 1.8f)) { for (int j = 0; j < 5; j++) SpawnOb("acorn", sq.x + (Rnd - .5f) * 1.8f, sq.z + (Rnd - .5f) * 1.8f, 1, 1); sqN = 0; sqDig = 0; sqLt = 0; Snd("bonk"); Pop("찍찍찍!!", "hurt", sq.x, 1, sq.z); Toast("다람쥐가 놀라서 도토리를 다 떨구고 갔어요", 3, "o_acorn"); return true; }
            float x = Maps.OWL.x, z = Maps.OWL.y; if (!Aim(x, z, 2.3f)) return false; owSh = 1; Snd("bonk"); Snd("burst", .4f); shake = Mathf.Max(shake, .2f); for (int k = 0; k < 4; k++) Puff(x + (Rnd - .5f) * 2.4f, 3.6f + Rnd * 1.4f, z + (Rnd - .5f) * 2.4f, 18, PSnow, 1, .3f, .1f, 1.3f);
            float a = P.a + Mathf.PI, px = x + Mathf.Sin(a) * 1.7f, pz = z + Mathf.Cos(a) * 1.7f; SpawnOb("drift", px + Mathf.Cos(a) * 1.1f, pz - Mathf.Sin(a) * 1.1f, 1.1f, .9f);
            if (owCd > 0) { Toast("눈이 우수수! 부엉이는 아직 안 돌아왔어요", 2.6f, "snow"); return true; }
            owCd = 60; owFly = 3; Pop("부엉!!", "name", x, 4.2f, z); bool gift = Rnd < .6f; if (gift) SpawnOb("gift", px - Mathf.Cos(a) * 1.1f, pz + Mathf.Sin(a) * 1.1f, 1, 1.4f); else { int n = 20 + (int)(Rnd * 20.99f); S.coin += n; Pop($"+{n}", "coin", x, 3, z); Snd("coin"); }
            string s = gift ? "부엉이가 날아가면서 선물 상자를 떨궜어요!" : "부엉이가 반짝이는 코인을 떨궜어요!"; Ev3("owl", 260, s, s, x, z, "o_star"); return true;
        }

        // ═════════ 맵 18 산기슭 목장 ═════════
        readonly List<Act> sheep = new List<Act>(); Act dog; bool dogSaid, dogMad; float dogMt; public const int TREATC = 500;
        void BuildRanch()
        {
            for (int i = 0; i < 7; i++) { var v = Spot(1.5f); sheep.Add(MakeSheep(v.x, v.y, i)); }
            if (S.dog == 2) return; var p = Spot(2, 14, 0, 0); dog = MakeDog(p.x, p.y);
        }
        void RanchScenery()
        {
            Cabin(0, -30.5f, 0, "#c9584a", "#f4ead8", 1.35f); Cabin(-13, -31, .15f, "#c9584a", "#f4ead8", .95f);
            for (int i = 0; i < 11; i++)
            {
                float x = -24 + i * 4.8f + R1(), z = -27.6f - R1() * 1.6f; if (Mathf.Abs(x) < 5 || Mathf.Abs(x + 13) < 3.5f) continue; float h = outH(x, z), a = R1() * 3; // 동글동글 건초 더미
                put("cyl2", M(T(x, h + .62f, z), RY(a), RZ(Mathf.PI / 2), T(0, -.6f, 0), Sc(.68f, 1.2f, .68f)), "#e9c566"); foreach (var e in new[] { -.61f, .56f }) { put("cyl2", M(T(x, h + .62f, z), RY(a), RZ(Mathf.PI / 2), T(0, e, 0), Sc(.5f, .05f, .5f)), "#d3a743"); put("cyl2", M(T(x, h + .62f, z), RY(a), RZ(Mathf.PI / 2), T(0, e * 1.01f, 0), Sc(.25f, .055f, .25f)), "#f3d685"); } put("mid", M(T(x, h + 1.24f, z), RY(a), Sc(.62f, .14f, .42f)), SN);
            }
            // 여물통과 우유 통
            foreach (var e in new[] { -1f, 1f }) { float x = 8.5f * e + 1, z = -26.6f, h = outH(x, z); put("box", M(T(x, h + .32f, z), Sc(2.2f, .36f, .6f)), "#9a6a42"); put("box", M(T(x, h + .5f, z), Sc(2.0f, .1f, .44f)), "#e9c566"); for (int i = 0; i < 3; i++) { float mx = x + 1.7f + i * .55f; put("cyl", M(T(mx, h, z + (i % 2) * .2f), Sc(.2f, .5f, .2f)), "#b9c4d6"); put("cyl", M(T(mx, h + .5f, z + (i % 2) * .2f), Sc(.13f, .14f, .13f)), "#dfe6f2"); } }
            Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); });
        }
        void SheepStep(float dt)
        {
            foreach (var s in sheep)
            {
                if (!FallStepA(s, dt))
                {
                    float dx = s.x - P.x, dz = s.z - P.z, d = Hyp(dx, dz); if (d < .85f && d > .01f && !P.rolling) { float nx = P.x + dx / d * .87f, nz = P.z + dz / d * .87f; if (sd(nx, nz) < -.5f) { s.x = nx; s.z = nz; } }
                    Wander(s, dt, 14); if (s.w > 0 && Rnd < dt * .05f && d < 9) Pop("메에~", "name", s.x, 1.5f, s.z);
                    var b = ShoveByBalls(s); if (b != null && b.inv <= 0) { Hurt(b); Pop("메에~!", "name", s.x, 1.5f, s.z); s.w = 0; }
                }
                DrawAct(s, dt);
            }
        }
        void DogStep(float dt)
        {
            var o = dog; if (o == null || o.hide) return; float dp = Hyp(P.x - o.x, P.z - o.z); if (!o.posed) { o.extra.gameObject.SetActive(dogMad); o.posed = true; }
            void Near(float r0) { for (int k = 0; k < 40; k++) { float a = Rnd * 6.283f, r = r0 + Rnd * 3, x = P.x + Mathf.Sin(a) * r, z = P.z + Mathf.Cos(a) * r; if (sd(x, z) < -1 && Hyp(x, z) > B.CAMP + .6f && Mathf.Abs(outH(x, z) - outH(P.x, P.z)) < .6f) { o.tx = x; o.tz = z; return; } } }
            if (o.tmp) // 떠나는 중
            {
                o.off += dt; float a = Mathf.Atan2(o.x - P.x, o.z - P.z); o.x += Mathf.Sin(a) * 5.5f * dt; o.z += Mathf.Cos(a) * 5.5f * dt; o.a = a; o.ph += dt * 24; if (dp > 17 || o.off > 4.5f) { o.hide = true; Puff(o.x, .4f, o.z, 16, PSnow, 2, 2, .06f, .8f); }
            }
            else if (dogMad)
            {
                dogMt += dt; if (dogMt > .8f && !inCamp) WalkA(o, P.x, P.z, 4.6f, dt); else Face(o, P.x, P.z, dt); if (dp < 1 && dogMt > .8f && P.fall <= 0 && !Busy) { Pop("왕!!", "hurt", o.x, 1.4f, o.z); Fling(Mathf.Atan2(P.x - o.x, P.z - o.z), 9, .45f); DogLeave("강아지가 밀치고 떠나 버렸어요… 이제 돌아오지 않아요"); } else if (dogMt > 9) DogLeave("강아지가 화나서 떠나 버렸어요… 이제 돌아오지 않아요");
            }
            else
            {
                if (dp > 15) { float x0 = o.x, z0 = o.z; Near(6); o.x = o.tx; o.z = o.tz; o.t.localPosition = new Vector3(o.x, TopY(o.x, o.z), o.z); } // 멀어지면 근처에서 다시 나타난다
                if (S.dog == 1) { float tx = P.x - Mathf.Sin(P.a) * 1.5f, tz = P.z - Mathf.Cos(P.a) * 1.5f, d = Hyp(tx - o.x, tz - o.z); if (d > .5f) WalkA(o, tx, tz, d > 3 ? 5.4f : d > 1.5f ? 3.4f : 2, dt); else Face(o, P.x, P.z, dt); if (Rnd < dt * .06f) Pop("멍!", "name", o.x, 1.4f, o.z); }
                else
                {
                    if (o.w > 0) o.w -= dt; else if (WalkA(o, o.tx, o.tz, dp > 8 ? 4 : 2.3f, dt) < .4f || o.stuck > .5f) { o.stuck = 0; o.w = .6f + Rnd * 1.5f; Near(2.5f); }
                    if (!dogSaid && dp < 6) { dogSaid = true; Toast("목장 강아지예요!\n상점 간식을 주면 친구가 돼요\n차면 떠나 버려요", 4.8f, "o_heart"); }
                }
                ShoveByBalls(o);
            }
            DrawAct(o, dt);
        }
        void DogLeave(string s) { dogMad = false; dog.extra.gameObject.SetActive(false); dog.tmp = true; dog.off = 0; S.dog = 2; Later(.5f, () => Toast(s, 4, "o_heart")); Save(); }
        void BuyTreat()
        {
            if (S.coin < TREATC || S.dog != 0 || dog == null) return; S.coin -= TREATC; S.dog = 1; dogMad = false; Snd("item"); Pop("멍멍! 냠냠", "name", dog.x, 1.4f, dog.z); Puff(dog.x, .6f, dog.z, 24, PParty, 2, 3, .05f, 1);
            Ev3("dog", 260, "강아지랑 친구가 됐어요! 이제 어디든 졸졸 따라와요.", null, dog.x, dog.z); ShopUI(); Save();
        }
        bool RanchKick()
        {
            if (dog != null && !dog.hide && !dog.tmp && Aim(dog.x, dog.z, 1.9f))
            {
                KickFx(dog); if (S.dog == 1) { Pop("끼잉…", "hurt", dog.x, 1.4f, dog.z); DogLeave("강아지가 상처받고 떠났어요… 이제 돌아오지 않아요"); } else { dogMad = true; dogMt = 0; dog.extra.gameObject.SetActive(true); Pop("으르르릉!!", "hurt", dog.x, 1.4f, dog.z); Toast("강아지가 화났어요! 한 번 밀치고 떠나 버릴 거예요", 3.6f, "o_heart"); } return true;
            }
            Act best = null; foreach (var s in sheep) if (s.down <= 0 && Aim(s.x, s.z, 2) && (best == null || Hyp(s.x - P.x, s.z - P.z) < Hyp(best.x - P.x, best.z - P.z))) best = s; if (best == null) return false; KickOver(best); Pop("메에에에!", "hurt", best.x, 1.5f, best.z); return true;
        }
        void KickFx(Act o) { Snd("bonk"); shake = Mathf.Max(shake, .12f); Puff(o.x, .4f, o.z, 18, PSnow, 2, 3, .06f, .8f); }

        // ═════════ 맵 19 기찻길 ═════════
        Transform train, armA, armB, blinkA, blinkB; bool trOn; int trPh; float trT, trX, trCk, trBl, trPc; List<int> rb; float smT, armO = 84;
        void RailScenery()
        {
            float y(float x) => RailY(x);
            for (float x = -58; x <= 58; x += .95f) put("box", M(T(x, y(x) + .035f, Maps.RAIL), RY((R1() - .5f) * .05f), Sc(.36f, .08f, 2.1f)), Mathf.RoundToInt(x * 7) % 2 == 0 ? "#7a573c" : "#6b4b33");
            foreach (var s in new[] { -1f, 1f }) for (float x = -58; x < 58;) { float l = Mathf.Abs(x + .01f) < 22 ? 4 : 1, y0 = y(x), y1 = y(x + l), t = Mathf.Atan2(y1 - y0, l); put("box", M(T(x + l / 2, (y0 + y1) / 2 + .09f, Maps.RAIL + .78f * s), RZ(t), Sc(l + .004f, .05f, .17f)), "#6d7488"); put("box", M(T(x + l / 2, (y0 + y1) / 2 + .15f, Maps.RAIL + .78f * s), RZ(t), Sc(l + .004f, .09f, .09f)), "#aab3c6"); x += l; }
            for (int i = 0; i < 90; i++) { float x = (R1() - .5f) * 112, z = Maps.RAIL + (R1() < .5f ? -1 : 1) * (.95f + R1() * .5f); put("low", M(T(x, y(x) + .02f, z), RY(R1() * 6), Sc(.12f + R1() * .1f, .07f, .1f)), i % 2 == 0 ? "#a7adbd" : "#8d95a8"); } // 자갈
            Cabin(-29.5f, -5.5f, Mathf.PI / 2, "#e8c47e", "#8a6434", .95f); Cabin(29, 6, -1.4f, "#9db4cf", "#5a6b86", .85f); Ring(16, 1.1f, (x, z, i) => { if (i % 2 == 1 && Mathf.Abs(z - Maps.RAIL) > 3.6f) Post(x, z); });
        }
        /// 기찻길 높이: 맵 안에서는 땅에 붙어 눈에 덮이고, 맵 밖에서는 눈 위로 올라온다
        float RailY(float x) => outH(x, Maps.RAIL) + Sm(23, 25.5f, Mathf.Abs(x)) * (SNOWH + DriftAt(x, Maps.RAIL) + .02f);
        void BuildRail()
        {
            train = Part.Pivot(mapRoot, "기차", new Vector3(-80, outH(0, Maps.RAIL), Maps.RAIL)); train.localRotation = Quaternion.Euler(0, 90, 0); MakeTrain(train); train.gameObject.SetActive(false);
            foreach (var s in new[] { -1f, 1f })
            {
                float x = 3.6f * s, z = Maps.RAIL + 2.35f * s; var g = EvP("건널목", x, z); evBlock.Add(new Vector3(x, z, .3f));
                Cast("gate", g, Vector3.zero, q => { q.Put("cyl", M(T(0, 0, 0), Sc(.2f, .12f, .2f)), "#59617a"); for (int i = 0; i < 6; i++) q.Put("cyl", M(T(0, .1f + i * .34f, 0), Sc(.085f, .345f, .085f)), i % 2 == 0 ? "#fdfdff" : "#e8483e"); foreach (var a in new[] { .785f, -.785f }) q.Put("box", M(T(0, 2.4f, .02f), RZ(a), Sc(.95f, .17f, .05f)), "#ffd75e"); q.Put("box", M(T(0, 1.86f, .05f), Sc(.62f, .28f, .1f)), "#3f4660"); q.Put("low", M(T(0, 2.75f, 0), Sc(.13f, .08f, .13f)), SN); q.Put("box", M(T(0, 1.02f, 0), Sc(.3f, .3f, .26f)), "#59617a"); });
                var bl = EA(g, "sph", "#ff5a48", new Vector3(-.16f, 1.86f, .1f), Vector3.one * .11f); var br = EA(g, "sph", "#ff5a48", new Vector3(.16f, 1.86f, .1f), Vector3.one * .11f); if (s < 0) { blinkA = bl; blinkB = br; } else { EA(bl, "low", "#ff5a48", Vector3.zero, Vector3.one * .9f); }
                var arm = Part.Pivot(g, "차단기", new Vector3(0, 1.02f, .14f)); Cast("gatearm", arm, Vector3.zero, q => { for (int i = 0; i < 8; i++) q.Put("box", M(T(.3f + i * .42f, 0, 0), Sc(.43f, .13f, .09f)), i % 2 == 0 ? "#e8483e" : "#fdfdff"); q.Put("low", M(T(3.55f, 0, 0), Sc(.1f)), "#ffd75e"); }); arm.localRotation = Quaternion.Euler(0, s < 0 ? 0 : 180, 84); if (s < 0) armA = arm; else armB = arm;
            }
        }
        void TrainStep(float dt)
        {
            float R = Maps.RAIL; if (rb == null) { rb = new List<int>(); for (int q = 0; q < N * N; q++) if (play[q] == 1 && Mathf.Abs(cz(q / N) - R) < 1.1f) rb.Add(q); }
            trCk -= dt; if (trCk <= 0) { trCk = .5f; int n = 0; foreach (int q in rb) if (snow[q] == 0) n++; trPc = rb.Count > 0 ? (float)n / rb.Count : 1; if (trOn && trPc < .5f && trPh == 0) trOn = false; if (!trOn && trPc >= .7f) { trOn = true; trPh = 0; trT = 5; Ev3("train", 270, "기찻길 눈을 치웠더니 기차가 다시 달려요! 띵띵띵 소리가 나면 비켜요.", "기찻길이 열렸어요! 이제 기차가 다녀요", P.x, P.z, "map"); } }
            float open = armO = Mix(armO, trPh > 0 ? 0 : 84, Mathf.Min(1, dt * 3)); armA.localRotation = Quaternion.Euler(0, 0, open); armB.localRotation = Quaternion.Euler(0, 180, open);
            bool bA = trPh > 0 && Mathf.Sin(tt * 12) > 0; blinkA.localScale = Vector3.one * (bA ? .16f : .1f); blinkB.localScale = Vector3.one * (trPh > 0 && !bA ? .16f : .1f);
            if (!trOn) return; trT -= dt; float vol = Mathf.Clamp(1.2f - Hyp(P.x, P.z - R) / 40, .25f, .9f);
            if (trPh == 0) { if (trT <= 0) { trPh = 1; trT = 4; trBl = 0; if (Mathf.Abs(P.z - R) < 5) Warn("띵띵띵! 기차가 와요. 철로에서 비켜요"); else Toast("띵띵띵! 기차가 와요", 2.4f, "map"); } return; }
            trBl -= dt; if (trBl <= 0 && (trPh == 1 || trX < 8)) { trBl = .5f; Snd("bell", vol * .5f); }
            if (trPh == 1) { if (trT <= 0) { trPh = 2; trT = 12; trX = -58; train.gameObject.SetActive(true); Snd("wind"); } return; }
            trX += 12 * dt; train.localPosition = new Vector3(trX, .10f, R); for (int i = 0; i < train.childCount; i++) { var c = train.GetChild(i); float cx1 = trX - i * CARL, ya = RailY(cx1 - 1.8f), yb = RailY(cx1 + 1.8f); c.localPosition = new Vector3(0, (ya + yb) / 2 + Mathf.Abs(Mathf.Sin(tt * 9 + i)) * .025f, -i * CARL); c.localRotation = Quaternion.Euler(-Mathf.Atan2(yb - ya, 3.6f) * Mathf.Rad2Deg, 0, Mathf.Sin(tt * 7 - i * 1.3f) * .8f); }
            smT += dt * 9; while (smT > 1) { smT--; if (Mathf.Abs(trX - cam.x) < 24) Steam(trX + 1.17f, 2.95f, R, .75f, .55f, 1.5f, 2); } if (Mathf.Abs(trX - P.x) < 16 && Hyp(0, P.z - R) < 9) shake = Mathf.Max(shake, .05f); if (Rnd < dt * 20 && trPc < .97f) Puff(trX + 2.6f, .2f, R + (Rnd - .5f) * 2, 4, PSnow, 2.4f, 2.4f, .07f, .7f);
            float x0 = trX - 4 * CARL - 2.6f, x1 = trX + 3;
            if (Mathf.Abs(P.z - R) < 1.55f && P.x > x0 && P.x < x1 && !Busy) { float s = P.z > R ? 1 : -1; Pop("빵빵!", "hurt", P.x, 2.2f, P.z); Fling(Mathf.Atan2(.27f, s), s > 0 ? 11 : 7, .62f); shake = .4f; Toast("기차에 콩! 띵띵띵 소리가 나면 철로에서 나와요", 3.4f, "map"); }
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i]; float Rb = rad(b.g); if (b.head || Mathf.Abs(b.z - R) >= Rb + 1.15f || b.x + Rb < x0 || b.x - Rb > x1) continue; b.z = R + (b.z > R ? 1 : -1) * (Rb + 1.3f); FixBall(b); if (b.inv <= 0) { Hurt(b); b.inv = 2; Toast("기차가 눈덩이를 옆으로 밀었어요", 2.6f, "ball"); }
            }
            if (S.egg.has && Mathf.Abs(S.egg.z - R) < 1.7f && S.egg.x > x0 && S.egg.x < x1) S.egg.z = R + (S.egg.z > R ? 1.9f : -1.9f);
            if (trT <= 0) { trPh = 0; trT = 14.5f; train.gameObject.SetActive(false); }
        }

        // ═════════ 맵 20 포근한 겨울마을 ═════════
        readonly List<Act> men = new List<Act>(), kids = new List<Act>(); class SBall { public Transform t; public Vector3 a, b; public float u; public bool me; } readonly List<SBall> sbs = new List<SBall>();
        float gatherT, stun; bool kidSaid; static readonly Vector2 KIDC = new Vector2(7, 6.5f); public const int GATHERC = 800;
        void TownScenery()
        {
            string[] c1 = { "#e2a78a", "#9db4cf", "#e8c47e", "#c98a9c", "#b98258", "#8fa58a" }, c2 = { "#8a5a44", "#5a6b86", "#8a6434", "#7a4a5c", "#7d4c2b", "#5b4632" };
            for (int i = 0; i < 6; i++)
            {
                var q = Maps.HOUSE[i]; Cabin(q.x, q.y, 0, c1[i], c2[i], 1.5f); var d = Maps.Door(i); float h = outH(d.x, d.y);
                foreach (var e in new[] { -1f, 1f }) { float x = d.x + 1.25f * e, z = d.y - .25f; put("tap", M(T(x, h + .34f, z), RX(Mathf.PI), Sc(.24f, .34f, .24f)), "#c9764e"); put("mid", M(T(x, h + .52f, z), Sc(.27f, .24f, .27f)), "#4f9a68"); for (int k = 0; k < 4; k++) put("tiny", M(T(x + Mathf.Sin(k * 1.6f) * .2f, h + .56f + (k % 2) * .08f, z + Mathf.Cos(k * 1.6f) * .2f), Sc(.05f)), k % 2 == 0 ? "#e8483e" : "#ffd23f"); } // 문 앞 화분
            }
            // 구석 집 옆과 뒤는 눈 쌓인 덤불로 막혀 있다
            foreach (var e in new[] { -1f, 1f }) foreach (var v in new[] { new Vector3(21.9f, -20.1f, 1.5f), new Vector3(23.1f, -19.9f, 1.3f), new Vector3(14.9f, -25.3f, 1.2f), new Vector3(15f, -26.4f, 1.4f) })
                { float x = v.x * e, z = v.y; if (!PlaceModel("bush", x, outH(x, z) + .1f, z, v.z, false, R1() * 6.28f)) Bush(x, z, v.z * .6f); }
            // 광장의 큰 트리
            float tx = Maps.TREE20.x, tz = Maps.TREE20.y, th = outH(tx, tz); if (!PlaceModel("decotree", tx, th - .05f, tz, 6.6f, true, 0))
            {
                Tree(tx, tz, 1.9f, false); for (int i = 0; i < 26; i++) { float a = i * 2.4f, y = .9f + i * .15f, w = 1.95f - i * .068f; put("low", M(T(tx + Mathf.Cos(a) * w, th + y, tz + Mathf.Sin(a) * w), Sc(.13f)), new[] { "#ffd23f", "#ff6f61", "#6ad1ff", "#8be37a" }[i % 4]); }
                put("sph", M(T(tx, th + 5.6f, tz), Sc(.3f)), "#ffd23f");
            }
            for (int i = 0; i < 14; i++) { float a = i * 2.399f, y = 1.1f + i * .26f, w = 1.95f - i * .125f; AddLampGlow(mapRoot, new Vector3(tx + Mathf.Cos(a) * w, th + y, tz + Mathf.Sin(a) * w), .1f); }
            AddLamp(tx, th + 2.6f, tz + 1.8f, 9); for (int i = 0; i < 7; i++) { float a = -1.3f + i * .43f, x = tx + Mathf.Sin(a) * 1.55f, z = tz + Mathf.Cos(a) * 1.55f; string[] G = { "#e8483e", "#4f8fd8", "#57ab6c", "#f2b340" }; float s = .22f + (i % 3) * .06f; put("box", M(T(x, th + s, z), RY(i), Sc(s * 2, s * 2, s * 2)), G[i % 4]); put("box", M(T(x, th + s, z), RY(i), Sc(s * 2.04f, s * 2.04f, s * .4f)), CREAM); put("low", M(T(x, th + s * 2.05f, z), Sc(s * .5f, s * .26f, s * .3f)), CREAM); }
            Ring(18, 1.1f, (x, z, i) => { if (i % 2 == 1) Post(x, z); });
        }
        void BuildTown()
        {
            for (int i = 0; i < 13; i++)
            {
                var v = Spot(1.3f); var m = MakeMan(v.x, v.y, i, false); m.sp = .8f + Rnd * .5f; float bd = 1e9f; for (int k = 0; k < 6; k++) { var d = Maps.Door(k); float q = Hyp(m.x - d.x, m.z - d.y) + Mathf.Abs(outH(d.x, d.y) - outH(m.x, m.z)) * 20; if (q < bd) { bd = q; m.home = k; } }
                men.Add(m);
            }
            for (int i = 0; i < 3; i++) { var k = MakeMan(KIDC.x + new[] { -1.7f, 1.7f, 0 }[i], KIDC.y + new[] { 0, 0, 1.8f }[i], new[] { 0, 1, 3 }[i], true); k.home = 1; k.pose = new Vector2(k.x, k.z); k.pt = 1 + i * .7f; kids.Add(k); }
        }
        bool homeS, homeN; bool Evening => !photoOn && gatherT <= 0 && !isNight && S.t >= B.dusk - 26; // 밤이 되기 조금 전
        void MenStep(float dt)
        {
            bool nt = isNight && !photoOn, ev = Evening; // 해 질 무렵(ev)부터 집에 가고, 밤(nt)에는 길에 아무도 없다
            if (nt) gatherT = Mathf.Min(gatherT, .01f); if (ev != homeS) { homeS = ev; if (ev) { homeN = true; Toast("해가 져요. 마을 사람들이\n집으로 돌아가요", 3, "v_h1"); } } if (nt && homeN) { homeN = false; Toast("길에 아무도 없어요!\n지금이 눈 치우기 좋은 때예요", 3.4f, "ball"); }
            if (gatherT > 0) { gatherT -= dt; if (gatherT <= 0) Toast("집합 끝! 다들 흩어져요", 2.4f, "bell"); }
            for (int i = 0; i < men.Count; i++)
            {
                var m = men[i]; bool alarm = false; m.off = Mathf.Max(0, m.off - dt * 2);
                if (photoOn) { m.hide = false; m.down = m.mad = m.jolt = m.fear = m.ch = 0; m.cheer = true; m.sit = 0; m.w = 0; m.x = m.pose.x; m.z = m.pose.y; m.a = 0; m.off = phT > 4 ? .5f + .5f * Mathf.Abs(Mathf.Sin(tt * 5 + i)) : 0; m.rage = 0; m.mark.gameObject.SetActive(false); DrawAct(m, dt); continue; }
                if (nt && !m.hide) { m.hide = true; m.pa = m.stuck = m.ch = m.sit = m.down = m.mad = m.fear = m.off = 0; if (Hyp(m.x - cam.x, m.z - cam.z) < 18) Puff(m.x, .4f, m.z, 6, PSnow, 1, 1, .05f, .5f); m.mark.gameObject.SetActive(false); DrawAct(m, dt); continue; }
                if (m.hide) { if (!nt && !ev) { var d = Maps.Door(m.home); m.hide = false; m.x = d.x; m.z = d.y + .5f; m.tx = m.x; m.tz = m.z + 1.6f; m.w = 0; m.stuck = 0; m.t.localPosition = new Vector3(m.x, TopY(m.x, m.z), m.z); Puff(m.x, .4f, m.z, 6, PSnow, 1, 1, .05f, .5f); } else continue; }
                if (FallStepA(m, dt)) { m.mark.gameObject.SetActive(false); m.fear = 0; DrawAct(m, dt); continue; }
                if (m.mad > 0) { m.mad -= dt; Face(m, P.x, P.z, dt); m.mark.gameObject.SetActive(false); DrawAct(m, dt); continue; }
                m.cheer = gatherT > 0;
                if (m.ch > 0) { m.ch -= dt; m.sit = Mix(m.sit, m.ch > .3f ? 1 : 0, Mathf.Min(1, dt * (m.ch > .3f ? 14 : 8))); alarm = !m.slip; if (m.ch <= 0) { m.sit = 0; if (!m.slip) m.mad = 1.3f; m.slip = false; } }
                else if (ev)
                {
                    var d = Maps.Door(m.home); m.pa += dt; if (WalkA(m, d.x, d.y, 2.8f, dt) < 1 || m.pa > 14 || m.stuck > 2.5f) { m.pa = 0; m.stuck = 0; m.hide = true; if (Hyp(m.x - cam.x, m.z - cam.z) < 18) Puff(m.x, .4f, m.z, 6, PSnow, 1, 1, .05f, .5f); m.mark.gameObject.SetActive(false); DrawAct(m, dt); continue; }
                }
                else if (gatherT > 0)
                {
                    float a = -1.9f + i * .32f, r = i % 2 == 0 ? 3.1f : 4.3f, gx = Maps.TREE20.x + Mathf.Sin(a) * r, gz = Maps.TREE20.y + Mathf.Cos(a) * r; if (outH(m.x, m.z) > .7f) { gx = Mathf.Clamp(m.x, -1, 1); gz = -11.5f; } // 위층 사람은 가운데 비탈로 내려온다
                    if (Hyp(gx - m.x, gz - m.z) > .4f) { WalkA(m, gx, gz, 3.4f, dt); if (m.stuck > 1) { m.x = Mix(m.x, gx, .5f); m.z = Mix(m.z, gz, .5f); m.stuck = 0; } } else { m.a = Mathf.LerpAngle(m.a * Mathf.Rad2Deg, 0, dt * 5) * Mathf.Deg2Rad; m.off = Mathf.Max(m.off, Mathf.Sin(tt * 3 + i * 2) > .6f ? .8f : 0); }
                }
                else if (m.off <= .05f) Wander(m, dt, 16);
                float dx = m.x - P.x, dz = m.z - P.z, dp = Hyp(dx, dz);
                if (m.ch <= 0 && !ev && gatherT <= 0)
                {   // 가까이 가면 손을 흔들어 인사하고, 걷다가 가끔 혼자 미끄러진다
                    m.hi -= dt; if (m.hi <= 0 && dp < 3.6f && !P.rolling && m.fear < .1f) { m.hi = 16 + Rnd * 14; m.off = 3.4f; Pop(new[] { "안녕!", "춥죠?", "눈 치워 줘서 고마워요!" }[(int)(Rnd * 2.99f)], "name", m.x, 2.2f, m.z); }
                    if (m.off > .05f) Face(m, P.x, P.z, dt); else if (m.w <= 0 && dp < 13 && dp > 1.5f && Rnd < dt * .011f) { m.ch = 2.2f; m.slip = true; Pop(Rnd < .5f ? "어이쿠!" : "미끌!", "name", m.x, 2.2f, m.z); Puff(m.x, .15f, m.z, 14, PSnow, 1.6f, 1.6f, .05f, .6f); if (dp < 8) Snd("bonk", .35f); }
                }
 if (dp < .62f && dp > .01f && !P.rolling && P.fall <= 0) { float nx = P.x + dx / dp * .64f, nz = P.z + dz / dp * .64f; if (sd(nx, nz) < -.4f) { m.x = nx; m.z = nz; } }
                foreach (var b in balls) if (!b.head && Hyp(b.x - m.x, b.z - m.z) < rad(b.g) + 2.6f && (b == ball && P.rolling)) { alarm = true; if (!m.seen && m.ch <= 0) m.jolt = .5f; m.seen = true; } if (!alarm) m.seen = false; m.fear = Mix(m.fear, alarm && m.ch <= 0 ? 1 : 0, Mathf.Min(1, dt * 7));
                var hb = ShoveByBalls(m); if (hb != null && hb.inv <= 0 && m.ch <= 0 && gatherT <= 0 && !ev) { m.ch = 2.5f; m.slip = false; m.jolt = 0; m.off = 0; Puff(m.x, .15f, m.z, 18, PSnow, 1.8f, 1.8f, .05f, .6f); Snd("bonk", .5f); Hurt(hb); Pop("앗, 차가워!", "name", m.x, 2.3f, m.z); }
                if (m.mark.gameObject.activeSelf != alarm) m.mark.gameObject.SetActive(alarm); if (alarm) m.mark.localPosition = new Vector3(0, 1.72f - m.sit * .2f + Mathf.Sin(tt * 9) * .04f, 0); DrawAct(m, dt);
            }
        }
        void BuyGather()
        {
            if (S.coin < GATHERC || gatherT > 0 || isNight) return; S.coin -= GATHERC; gatherT = 60; Snd("fan"); Toast("삐익! 집합! 1분 동안 마을 사람들이\n트리 앞에 모여요", 3.6f, "o_star"); ShopUI(); Save();
        }
        // ── 아이들 눈싸움 ──
        void KidStep(float dt)
        {
            float dk = Hyp(P.x - KIDC.x, P.z - KIDC.y); bool nt = isNight && !photoOn; stun = Mathf.Max(0, stun - dt); if (dk < 10 && !kidSaid && !nt && !photoOn) { kidSaid = true; Ev3("fight", 280, "아이들이 눈싸움 중이에요! 던진 눈은 굴려서 붙일 수 있어요.", null, KIDC.x, KIDC.y); }
            foreach (var k in kids)
            {
                if (nt || Evening && k.hide) { k.hide = true; k.pa = 0; DrawAct(k, dt); continue; }
                if (Evening && k.down <= 0) { var hd = Maps.Door(k.home); k.off = 0; k.pa += dt; if (WalkA(k, hd.x, hd.y, 3, dt) < 1 || k.pa > 14 || k.stuck > 2.5f) { k.hide = true; k.stuck = 0; Puff(k.x, .4f, k.z, 6, PSnow, 1, 1, .05f, .5f); } DrawAct(k, dt); continue; }
                k.hide = false;
                if (photoOn) { k.hide = false; k.down = k.mad = k.jolt = 0; k.cheer = true; k.x = k.pose.x; k.z = k.pose.y; k.a = 0; k.off = phT > 4 ? .9f : 0; k.rage = 0; DrawAct(k, dt); continue; }
                k.off = 0; if (FallStepA(k, dt)) { DrawAct(k, dt); continue; } if (k.mad > 0) { k.mad -= dt; Face(k, P.x, P.z, dt); DrawAct(k, dt); continue; }
                ShoveByBalls(k); if (Hyp(k.pose.x - k.x, k.pose.y - k.z) > .25f) WalkA(k, k.pose.x, k.pose.y, 1.8f, dt);
                if ((k.pt -= dt) <= 0)
                {
                    k.pt = 1.6f + Rnd * 1.6f; bool me = dk < 9 && !P.rolling && !inCamp && P.fall <= 0 && Rnd < .5f; var o = kids[(int)(Rnd * 2.99f)]; float tx = me ? P.x : o == k ? k.x + 2 : o.x, tz = me ? P.z : o.z; k.a = Mathf.Atan2(tx - k.x, tz - k.z); k.arm = 1; tx += (Rnd - .5f) * .8f; tz += (Rnd - .5f) * .8f;
                    sbs.Add(new SBall { a = new Vector3(k.x, outH(k.x, k.z) + 1.1f, k.z), b = new Vector3(tx, outH(tx, tz) + .5f, tz), me = me, t = EA(mapRoot, "low", SNW, new Vector3(k.x, 1, k.z), Vector3.one * .14f) }); if (dk < 14) Snd("whoosh", .3f);
                }
                DrawAct(k, dt);
            }
            for (int i = sbs.Count - 1; i >= 0; i--)
            {
                var q = sbs[i]; q.u += dt / .85f; if (q.u < 1) { var p = q.a + (q.b - q.a) * q.u; p.y += Mathf.Sin(q.u * Mathf.PI) * 1.5f; q.t.localPosition = p; continue; }
                Destroy(q.t.gameObject); sbs.RemoveAt(i); Puff(q.b.x, .4f, q.b.z, 12, PSnow, 1.5f, 2, .05f, .6f); if (q.me && Hyp(P.x - q.b.x, P.z - q.b.z) < 1 && P.fall <= 0 && !Busy) { stun = .8f; Pop("퍽! 차가워!", "hurt", P.x, 1.8f, P.z); Snd("bonk", .6f); }
                foreach (var k in kids) if (!q.me && k.down <= 0 && Hyp(k.x - q.b.x, k.z - q.b.z) < .8f) { k.jolt = .5f; if (Hyp(P.x - k.x, P.z - k.z) < 12) Pop("꺄!", "name", k.x, 1.6f, k.z); } // 맞은 아이는 폴짝
                if (Rnd < .35f) { int n = 0; foreach (var o in OB) if (o.dyn && o.s == 0 && o.t == "drift") n++; if (n < 10) SpawnOb("drift", q.b.x, q.b.z, .35f, .5f); }
            }
        }
        // ── 노크하고 튀기 ──
        int knH = -1; float knT; bool knOut, knSaid; Act knW; readonly float[] knCd = new float[6];
        int NearDoor()
        {
            if (MI != 19 || P.rolling || knH >= 0 || photoOn || Busy || ball != null && Hyp(ball.x - P.x, ball.z - P.z) < rad(ball.g) + 1.4f) return -1; for (int i = 0; i < 6; i++) { var d = Maps.Door(i); if (Hyp(P.x - d.x, P.z - d.y) < 1.5f && knCd[i] <= tt) return i; } return -1;
        }
        bool Knock()
        {
            int i = NearDoor(); if (i < 0) return false; knH = i; knT = 0; knOut = false; knCd[i] = tt + 40; var d = Maps.Door(i); P.a = Mathf.PI; for (int j = 0; j < 3; j++) Later(j * .18f, () => Snd("bonk")); Pop("똑똑똑!", "name", d.x, 2.3f, d.y - 1); Toast(knSaid ? "똑똑똑! 얼른 튀어요!" : "똑똑똑! 주인이 나오기 전에 멀리 도망쳐요!", 2.6f, "v_h1"); knSaid = true; return true;
        }
        void KnockStep(float dt)
        {
            if (knH < 0) return; knT += dt; var d = Maps.Door(knH);
            if (!knOut && knT > 2.4f)
            {
                knOut = true; knW = MakeMan(d.x, d.y + .1f, knH + 2, false); knW.a = 0; if (Hyp(P.x - d.x, P.z - d.y) < 6) { int n = Mathf.Min(S.coin, 15); S.coin -= n; Pop("누구야! 장난치지 마!", "hurt", d.x, 2.4f, d.y); if (n > 0) Pop($"-{n}", "hurt", P.x, 2, P.z); Snd("no"); Toast("들켰어요! 주인한테 혼났어요…", 2.8f, "v_h1"); knW.mad = 2.6f; }
                else { Pop("어라? 아무도 없네…", "name", d.x, 2.4f, d.y); Later(.5f, () => { S.coin += 25; Pop("킥킥, 성공! +25", "coin", P.x, 2, P.z); Snd("coin"); Ev3("knock", 280, "노크하고 튀기 성공! 킥킥.", null, P.x, P.z); }); }
            }
            if (knW != null) { if (knW.mad > 0) { knW.mad -= dt; Face(knW, P.x, P.z, dt); } else knW.a = Mathf.Sin(knT * 2) * .9f; DrawAct(knW, dt); } if (knT > 6) { if (knW != null) Destroy(knW.t.gameObject); knW = null; knH = -1; }
        }
        bool TownKick()
        {
            Act best = null; void Try(Act m) { if (m.down <= 0 && !m.hide && Aim(m.x, m.z, 2) && (best == null || Hyp(m.x - P.x, m.z - P.z) < Hyp(best.x - P.x, best.z - P.z))) best = m; } foreach (var m in men) Try(m); foreach (var m in kids) Try(m); if (best == null) return false; KickOver(best); Pop(new[] { "아야! 뭐 하는 거야!", "으악, 넘어졌잖아!", "너무해!" }[(int)(Rnd * 2.99f)], "hurt", best.x, 2.2f, best.z); return true;
        }
        // ── 마지막 단체 사진 ──
        public bool photoOn; float phT; int phN; bool phShown;
        public void PhotoStart()
        {
            if (MI != 19 || photoOn) return; Show(null); cine = null; SinkBall(ball); photoOn = true; phT = 0; phN = 0; phShown = false; if (isNight) S.t = 200; S.wx = 0; float cx0 = Maps.TREE20.x, z0 = Maps.TREE20.y + 4.2f; gatherT = 0; if (knW != null) { Destroy(knW.t.gameObject); knW = null; } knH = -1;
            for (int i = 0; i < men.Count; i++) { int row = i < 7 ? 0 : 1, n = row == 1 ? men.Count - 7 : 7, j = row == 1 ? i - 7 : i; men[i].pose = new Vector2(cx0 + (j - (n - 1) / 2f) * .98f, z0 - .2f - row * 1.0f); }
            for (int i = 0; i < kids.Count; i++) { kids[i].pose = new Vector2(cx0 + new[] { -2.1f, -1.05f, 2.15f }[i], z0 + 1.1f); }
            foreach (var q in sbs) if (q.t) Destroy(q.t.gameObject); sbs.Clear(); if (S.egg.has) { S.egg.x = cx0 + 1.1f; S.egg.z = z0 + 1.1f; S.egg.a = 0; } P.sit = false; P.fall = 0; P.kick = 0; Toast("다들 모여요! 마지막 사진 찍을게요", 2.2f, "o_star");
        }
        void PhotoStep(float dt)
        {
            if (!photoOn) return; phT += dt; float cx0 = Maps.TREE20.x, z0 = Maps.TREE20.y + 4.2f; P.x = cx0; P.z = z0 + 1.1f; P.a = 0; P.sp = 0; P.y = outH(P.x, P.z); if (S.egg.has) { S.egg.x = cx0 + 1.1f; S.egg.z = z0 + 1.1f; }
            string[] c = { "하나", "둘", "셋!" }; if (phN < 3 && phT > 1.4f + phN * .9f) { Pop(c[phN], "name", cx0, 3.6f, z0 + .6f); Snd("tick"); phN++; }
            if (phN == 3 && phT > 4.3f) { phN = 4; flash = 1; Snd("fan"); Pop("김치~! 찰칵!", "coin", cx0, 3.6f, z0 + .6f); for (int i = 0; i < 4; i++) Puff(cx0 + (i - 1.5f) * 2, 2, z0, 40, PParty, 5, 7, .07f, 2); if (!EvHas("photo20")) EvDone("photo20", 500, "마을 사람들과 마지막 사진을 찍었어요!", cx0, z0); }
            if (phT > 5.4f && !phShown) { phShown = true; Show("photo"); }
        }
        public void PhotoEnd() { photoOn = false; Show(null); foreach (var m in men) { m.off = 0; m.tx = m.x; m.tz = m.z; m.w = Rnd * 2; } foreach (var k in kids) { k.off = 0; k.pose = new Vector2(KIDC.x + new[] { -1.7f, 1.7f, 0 }[kids.IndexOf(k)], KIDC.y + new[] { 0, 0, 1.8f }[kids.IndexOf(k)]); } P.z += 1.2f; Save(); }

        // ───────── 발차기 ─────────
        bool Kick4(float dia)
        {
            if (dia > 0) return false; if (MI == 15) return MonkeyKick(); if (MI == 16) return ForestKick(); if (MI == 17) return RanchKick(); if (MI == 19) return TownKick(); return false;
        }
    }
}
