// 캐릭터와 눈사람 친구 (맵 1 이스터에그)
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        Transform heroRoot, hBody, hHead, eggRoot, eggHeadT, eggHatGround, eggCarrot, eggHatOnHead;
        readonly Transform[] hLeg = new Transform[2], hArm = new Transform[2], hShoe = new Transform[2], hGlove = new Transform[2], eggArm = new Transform[2];
        Transform[] hEyes = new Transform[2];

        static readonly Color CL_H = Pal.H("#6f9fe0"), CL_H2 = Pal.H("#eef3ff"), CL_LEG = Pal.H("#3f4964");
        const float LEN = .08f, WW = 1.14f;

        void BuildHero()
        {
            heroRoot = new GameObject("캐릭터").transform; heroRoot.SetParent(worldRoot, false);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1;
                var lp = Part.Pivot(heroRoot, "다리", new Vector3(.085f * s, .34f, 0)); hLeg[k] = lp;
                Part.Add(lp, "cyl", CL_LEG, new Vector3(0, -.27f, 0), new Vector3(.068f, .27f, .068f));
                hShoe[k] = Part.Add(lp, "sph", Color.white, new Vector3(0, -.28f, .035f), new Vector3(.078f, .055f, .12f));
            }
            hBody = Part.Pivot(heroRoot, "몸", new Vector3(0, .34f, 0));
            Part.Add(hBody, "sph", CL_H, new Vector3(0, .14f, 0), new Vector3(.185f * WW, .2f, .155f * WW));
            Part.Add(hBody, "tap", CL_H, new Vector3(0, -.06f - LEN, 0), new Vector3((.185f + LEN * .14f) * WW, .2f + LEN, (.16f + LEN * .14f) * WW));
            Part.Add(hBody, "box", CL_H2, new Vector3(0, .1f - LEN / 2, .15f * WW + LEN * .08f), new Vector3(.022f, .26f + LEN, .03f));
            for (int i = 0; i < 3; i++) Part.Add(hBody, "sph", CL_H, new Vector3(0, .2f - i * .105f, 0), new Vector3((.2f + (i > 1 ? i * .012f : 0)) * WW, .062f, (.175f + (i > 1 ? i * .012f : 0)) * WW));
            Part.Add(hBody, "sph", CL_H2, new Vector3(0, .29f, -.1f), new Vector3(.15f, .08f, .1f));
            Part.Add(hBody, "sph", "#7fd6c4", new Vector3(0, .3f, 0), new Vector3(.12f, .05f, .11f));
            Part.Add(hBody, "box", "#7fd6c4", new Vector3(.08f, .16f, .15f), new Vector3(.07f, .2f, .03f), new Vector3(0, 0, 8.6f));
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1;
                var ap = Part.Pivot(hBody, "팔", new Vector3(.19f * s * WW, .25f, 0)); hArm[k] = ap;
                Part.Add(ap, "cyl", CL_H, new Vector3(0, -.2f, 0), new Vector3(.058f * WW, .2f, .058f * WW));
                Part.Add(ap, "sph", CL_H, Vector3.zero, Vector3.one * .066f * WW);
                hGlove[k] = Part.Add(ap, "sph", Color.white, new Vector3(0, -.24f, 0), Vector3.one * .07f);
            }
            hHead = Part.Pivot(hBody, "머리", new Vector3(0, .5f, 0));
            const string sk = "#ffd8ba";
            Part.Add(hHead, "sph", sk, Vector3.zero, new Vector3(.245f, .232f, .228f));
            Part.Add(hHead, "sph", "#6b4433", new Vector3(0, .035f, -.035f), new Vector3(.268f, .25f, .246f));
            Part.Add(hHead, "sph", "#7fd6c4", new Vector3(0, .15f, -.03f), new Vector3(.272f, .2f, .258f));
            Part.Add(hHead, "cyl", "#eef3ff", new Vector3(0, .11f, -.03f), new Vector3(.278f, .05f, .264f));
            Part.Add(hHead, "sph", "#eef3ff", new Vector3(0, .37f, -.04f), Vector3.one * .075f);
            foreach (var b in new[] { new Vector3(-.12f, .13f, .5f), new Vector3(0, .165f, 0), new Vector3(.12f, .13f, -.5f) })
                Part.Add(hHead, "sph", "#7a4e3a", new Vector3(b.x, b.y, .165f), new Vector3(.095f, .06f, .065f), new Vector3(0, 0, b.z * Mathf.Rad2Deg));
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1;
                hEyes[k] = Part.Add(hHead, "sph", "#33221d", new Vector3(.087f * s, -.015f, .208f), new Vector3(.026f, .037f, .016f));
                Part.Add(hHead, "sph", "#f9ab9f", new Vector3(.145f * s, -.075f, .172f), new Vector3(.034f, .021f, .016f));
                Part.Add(hHead, "sph", sk, new Vector3(.235f * s, -.02f, .02f), new Vector3(.035f, .05f, .04f));
            }
            Part.Add(hHead, "sph", "#b05a4c", new Vector3(0, -.09f, .212f), new Vector3(.024f, .009f, .012f));
            RefreshHeroGear();
            TryHeroModel();
        }
        void RefreshHeroGear()
        {
            if (!heroRoot) return;
            var gc = GearData.GLC[Mathf.Clamp(S.glove, 0, 10)]; var shc = Pal.H(GearData.SHC[Mathf.Clamp(S.shoe, 0, 10)]);
            for (int k = 0; k < 2; k++) { Part.SetColor(hGlove[k], gc[0]); Part.SetColor(hShoe[k], shc); }
        }

        void DrawHero(float t)
        {
            if (!heroRoot) return;
            if (HeroModelStep()) return;
            float mv = Mathf.Min(1, P.sp / 2.5f), sw = Mathf.Sin(P.ph) * .75f * mv, idle = Mathf.Sin(t * 2.2f) * .012f;
            float fall = P.fall > 0 ? Sm(0, .18f, B.fallT - P.fall) * Sm(0, .25f, P.fall) : 0;
            float kk = P.kick > 0 ? Mathf.Sin(Mathf.Clamp01((.5f - P.kick) / .42f) * Mathf.PI) : 0;
            bool roll = P.rolling; float lean = roll ? .34f : P.run ? .2f * mv : 0, bob = Mathf.Abs(Mathf.Cos(P.ph)) * .045f * mv;
            heroRoot.localPosition = new Vector3(P.x, P.y + bob - fall * .2f, P.z);
            heroRoot.localRotation = Quaternion.Euler(0, P.a * Mathf.Rad2Deg, 0) * Quaternion.Euler((lean * .5f - fall * .75f - kk * .28f) * Mathf.Rad2Deg, 0, 0);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1, a = s < 0 ? sw : -sw, f = s > 0 ? kk * 1.75f : 0;
                hLeg[k].localRotation = Quaternion.Euler((-(a + f) - fall * 1.1f - (roll ? .25f : 0) - (P.sit ? 1.35f : 0)) * Mathf.Rad2Deg, 0, 0) * Quaternion.Euler(0, 0, fall * .3f * s * Mathf.Rad2Deg);
                float up = roll ? -1.45f : (s < 0 ? -sw : sw) * .9f - kk * s * .9f - fall * 1.6f - (P.sit ? .75f : 0);
                hArm[k].localRotation = Quaternion.Euler(0, 0, s * (roll ? .02f : .28f + kk * .7f + fall * .9f) * Mathf.Rad2Deg) * Quaternion.Euler(up * Mathf.Rad2Deg, 0, 0);
            }
            hBody.localRotation = Quaternion.Euler(lean * .5f * Mathf.Rad2Deg, 0, 0);
            hHead.localPosition = new Vector3(0, .5f + idle, 0);
            hHead.localRotation = Quaternion.Euler((-lean * .7f + fall * .5f) * Mathf.Rad2Deg, 0, 0);
            float bl = t % 3.7f < .12f || fall > .3f ? .2f : 1;
            foreach (var e in hEyes) e.localScale = new Vector3(.026f, .037f * bl, .016f);
        }

        // ───────── 눈사람 친구 ─────────
        public class EggS { public float y, vy, spin, ph, tx, tz, wx, wz, nx, nz, lost, jam, find, sayT, warn, fx, fz, safe, idle; public bool hasT; public string say = ""; }
        public EggS EG = new EggS();
        public void EggSay(string t, float sec = 2.6f) { EG.say = t; EG.sayT = sec; }
        bool NoMan => !S.egg.has && MI > 0;
        bool EggOff => !S.egg.has || S.egg.off;
        Vector2 EggAt() => S.egg.has ? new Vector2(S.egg.x, S.egg.z) : B.EGG;
        bool EggNear(Ball b) => !EggOff && Hyp(S.egg.x - b.x, S.egg.z - b.z) < 14;
        public Vector3 EggSayPos() { var e = EggAt(); bool on = !EggOff; return new Vector3(e.x, (on ? 1.7f + S.egg.h * 2.3f : 1.85f) + EG.y + outH(e.x, e.y), e.y); }

        void BuildSnowman()
        {
            eggRoot = new GameObject("눈사람 친구").transform; eggRoot.SetParent(worldRoot, false);
            const string w = "#f4f7ff";
            Part.Add(eggRoot, "sph", w, new Vector3(0, .5f, 0), new Vector3(.62f, .58f, .62f));
            for (int i = 0; i < 3; i++) Part.Add(eggRoot, "low", "#3a3540", new Vector3(0, .36f + i * .2f, .6f - Mathf.Abs(i - 1) * .035f), Vector3.one * .05f);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? -1 : 1; var ap = Part.Pivot(eggRoot, "팔", new Vector3(.5f * s, .66f, 0)); eggArm[k] = ap;
                Part.Add(ap, "cyl", "#7a5236", Vector3.zero, new Vector3(.03f, .6f, .03f));
                Part.Add(ap, "cyl", "#7a5236", new Vector3(0, .42f, 0), new Vector3(.02f, .2f, .02f), new Vector3(0, 0, 40));
            }
            Part.Add(eggRoot, "sph", "#e0483e", new Vector3(0, 1.02f, 0), new Vector3(.4f, .1f, .4f));
            Part.Add(eggRoot, "box", "#e0483e", new Vector3(.24f, .82f, .42f), new Vector3(.16f, .4f, .06f), new Vector3(-14, 0, 0));
            Part.Add(eggRoot, "sph", w, new Vector3(0, 1.05f, 0), new Vector3(.3f, .1f, .3f));
            eggHeadT = Part.Pivot(eggRoot, "머리", new Vector3(0, 1.5f, 0));
            Part.Add(eggHeadT, "sph", w, Vector3.zero, Vector3.one);
            foreach (var s in new[] { -1f, 1f })
            {
                Part.Add(eggHeadT, "sph", "#2c2630", new Vector3(.34f * s, .18f, .9f), new Vector3(.11f, .14f, .07f));
                Part.Add(eggHeadT, "sph", "#f7a9a0", new Vector3(.58f * s, -.1f, .8f), new Vector3(.13f, .08f, .05f));
            }
            Part.Add(eggHeadT, "cone", "#f08a2c", new Vector3(0, 0, .9f), new Vector3(.13f, .6f, .13f), new Vector3(90, 0, 0));
            for (int i = -2; i < 3; i++) Part.Add(eggHeadT, "low", "#2c2630", new Vector3(i * .13f, -.36f + Mathf.Abs(i) * .05f, .9f), Vector3.one * .045f);
            eggHatOnHead = Hat(eggHeadT, new Vector3(.04f, .9f, 0), new Vector3(0, 0, -5.7f), 1.5f);
            eggHatGround = Hat(worldRoot, Vector3.zero, Vector3.zero, 1.15f);
            eggCarrot = Part.Add(worldRoot, "cone", "#f08a2c", Vector3.zero, new Vector3(.08f, .42f, .08f));
        }
        Transform Hat(Transform parent, Vector3 pos, Vector3 eul, float k)
        {
            var h = Part.Pivot(parent, "모자", pos); h.localRotation = Quaternion.Euler(eul); h.localScale = Vector3.one * k;
            Part.Add(h, "cyl", "#34415f", Vector3.zero, new Vector3(.34f, .04f, .34f));
            Part.Add(h, "cyl", "#34415f", Vector3.zero, new Vector3(.22f, .3f, .22f));
            Part.Add(h, "cyl", "#f2b93d", new Vector3(0, .04f, 0), new Vector3(.228f, .07f, .228f));
            return h;
        }

        void DrawSnowman(float t)
        {
            if (!eggRoot || !eggHatGround || !eggCarrot || S == null) return;
            bool show = !NoMan; eggRoot.gameObject.SetActive(show);
            bool on = show && !EggOff; var at = EggAt();
            eggHatGround.gameObject.SetActive(show && !on && !S.egg.has); eggCarrot.gameObject.SetActive(show && !on && !S.egg.has);
            if (!show) return;
            float hop = on ? Mathf.Abs(Mathf.Sin(EG.ph)) * .22f + EG.y : EG.y, sq = on ? 1 - .1f * (1 - Mathf.Min(1, hop * 5)) : 1, gy = outH(at.x, at.y), k = B.EBR / .62f;
            eggRoot.localPosition = new Vector3(at.x, hop + gy, at.y);
            eggRoot.localRotation = Quaternion.Euler(0, (S.egg.has ? S.egg.a : .1f) * Mathf.Rad2Deg, 0);
            eggRoot.localScale = new Vector3(k, k * sq, k);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, a = on || EG.y > 0 ? .5f + Mathf.Sin(t * (on ? 5 : 25) + s) * .35f + EG.y * .3f : -.35f;
                eggArm[i].localRotation = Quaternion.Euler(0, 0, s * (-Mathf.PI / 2 + a) * Mathf.Rad2Deg);
            }
            eggHeadT.gameObject.SetActive(on);
            if (on) { float h = S.egg.h / k; eggHeadT.localPosition = new Vector3(0, 1.04f + h * .88f, 0); eggHeadT.localScale = Vector3.one * h; eggHeadT.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3) * 3); }
            else if (!S.egg.has)
            {
                eggHatGround.localPosition = new Vector3(at.x + 1.25f, outH(at.x + 1.25f, at.y + .5f) + .2f, at.y + .5f); eggHatGround.localRotation = Quaternion.Euler(0, 0, -20);
                eggCarrot.localPosition = new Vector3(at.x - 1, outH(at.x - 1, at.y + .85f) + .26f, at.y + .85f); eggCarrot.localRotation = Quaternion.Euler(0, 23, 83);
            }
        }

        bool EggTouch(Ball b)
        {
            float R = rad(b.g); var e = EggAt();
            if (NoMan || !EggOff || EG.y > 0 || Hyp(b.x - e.x, b.z - e.y) > R + B.EBR) return false;
            if (R < B.EHMIN || R >= B.EBR)
            {
                float dx = b.x - e.x, dz = b.z - e.y, d = Mathf.Max(1e-4f, Hyp(dx, dz)); b.x = e.x + dx / d * (R + B.EBR); b.z = e.y + dz / d * (R + B.EBR);
                if (S.time > EG.warn) { EG.warn = S.time + 4; EggSay(R < B.EHMIN ? "머리가 되기엔 너무 작아…" : "그건 내 몸통보다 크잖아! 더 작은 걸로!", 3.2f); Snd("no"); }
                return false;
            }
            S.coin += b.bank; RemoveBall(b); P.rolling = false; Kroll = false; EG.safe = S.time + 4;
            if (S.egg.has)
            {
                S.egg.off = false; S.egg.h = R * .95f; EG.vy = 5; EG.spin = 6.283f;
                EggSay(new[] { "휴, 다시 보인다! 조심해 줘~", "내 머리 돌아왔다!", "이번엔 꽉 붙여 줘!" }[Random.Range(0, 3)], 3.5f); Toast("눈사람 머리를 다시 붙였어요"); Snd("item"); Save(); return true;
            }
            S.egg.has = true; S.egg.off = false; S.egg.x = B.EGG.x; S.egg.z = B.EGG.y; S.egg.a = 0; S.egg.h = R * .95f; S.coin += 100; EG.y = 0; EG.vy = 6; EG.spin = 12.57f; shake = .15f;
            Puff(B.EGG.x, 1.2f, B.EGG.y, 60, PParty, 3, 4, .06f, 1.2f);
            Toast("이벤트 발견! 눈사람 친구가 생겼어요. 코인 +100", 5); Pop("+100", "coin", B.EGG.x, 2, B.EGG.y); EggSay("앞이 보인다! 고마워!", 4); Snd("fan"); Save();
            return true;
        }
        // 발차기에 같이 맞으면 날아가면서 머리가 빠진다. 빠진 머리를 굴려 붙이면 낫는다
        void EggKick(Ball b)
        {
            var e = S.egg; if (!e.has || e.off || EG.y > .8f || S.time < EG.safe) return;
            float dx = e.x - P.x, dz = e.z - P.z, d = Mathf.Max(1e-4f, Hyp(dx, dz)); bool front = (dx * Mathf.Sin(P.a) + dz * Mathf.Cos(P.a)) / d > .2f;
            if (!(d < 2.2f && front) && !(b != null && Hyp(e.x - b.x, e.z - b.z) < rad(b.g) + 1)) return;
            float a = d > .3f ? Mathf.Atan2(dx, dz) : P.a;
            e.off = true; EG.vy = 6.5f; EG.y = .01f; EG.spin = 12.57f; EG.fx = Mathf.Sin(a) * 5; EG.fz = Mathf.Cos(a) * 5;
            var h = MkBall(e.x, e.z, .12f); h.head = true; h.vx = Mathf.Sin(a + .9f) * 5; h.vz = Mathf.Cos(a + .9f) * 5; FixBall(h); balls.Add(h);
            shake = Mathf.Max(shake, .2f); Puff(e.x, 1.2f, e.z, 24, PSnow, 2, 3, .06f, .9f);
            EggSay(new[] { "으아아, 내 머리!!", "나 말고 눈덩이를 차야지!", "머리야, 어디 가!" }[Random.Range(0, 3)], 3);
            Toast("앗, 눈사람까지 차 버렸어요! 머리를 굴려서 다시 붙여 줘요", 4); Snd("fall");
        }
        // ── 눈사람 친구 길찾기: 0.5m 칸으로 가까운 부드러운 눈까지 걸어갈 길을 찾는다 ──
        const int EM = N / 2; readonly byte[] egOk = new byte[EM * EM]; readonly int[] egPrev = new int[EM * EM], egQ = new int[EM * EM];
        float EgX(int c) => (c % EM + .5f) * B.cell * 2 - B.W / 2; float EgZ(int c) => (c / EM + .5f) * B.cell * 2 - B.W / 2 + MD.wz;
        int EgAt(float x, float z) => Mathf.Clamp(ciz(z) / 2, 0, EM - 1) * EM + Mathf.Clamp(ci(x) / 2, 0, EM - 1);
        void MarkEgg() { for (int c = 0; c < EM * EM; c++) { float x = EgX(c), z = EgZ(c); egOk[c] = (byte)(sd(x, z) < -.3f && Hyp(x, z) > B.CAMP + .5f && !Steep(x, z) ? 1 : 0); } }
        void EggPath()
        {
            var e = S.egg; EG.hasT = false; int s = EgAt(e.x, e.z);
            if (egOk[s] == 0)
            {
                float bd = 9; int bs = -1; for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) { int a = s % EM + i, b = s / EM + j; if (a < 0 || b < 0 || a >= EM || b >= EM) continue; int c = b * EM + a; float d = Hyp(EgX(c) - e.x, EgZ(c) - e.z) + Mathf.Abs(outH(EgX(c), EgZ(c)) - outH(e.x, e.z)) * 3; if (egOk[c] == 1 && d < bd) { bd = d; bs = c; } }
                if (bs < 0) { EggHopToMe(); return; } s = bs;
            }
            for (int i = 0; i < egPrev.Length; i++) egPrev[i] = -2;
            int me = EgAt(P.x, P.z), head = 0, tail = 0, hit = -1, near = -1; float nb = 1e9f; egQ[tail++] = s; egPrev[s] = -1;
            while (head < tail)
            {
                int c = egQ[head++], ci0 = c % EM, cj = c / EM, q = cj * 2 * N + ci0 * 2;
                bool sn(int k) => snow[k] == 1 && hard[k] == 0;
                if (sn(q) || sn(q + 1) || sn(q + N) || sn(q + N + 1)) { hit = c; break; }
                float dp = Hyp(EgX(c) - P.x, EgZ(c) - P.z); if (dp < nb) { nb = dp; near = c; }
                for (int k = 0; k < 4; k++)
                {
                    int a = ci0 + (k == 0 ? 1 : k == 1 ? -1 : 0), b = cj + (k == 2 ? 1 : k == 3 ? -1 : 0); if (a < 0 || b < 0 || a >= EM || b >= EM) continue;
                    int m = b * EM + a; if (egPrev[m] != -2 || egOk[m] == 0) continue; egPrev[m] = c; egQ[tail++] = m;
                }
            }
            if (hit < 0 && nb > 3 && !inCamp && P.fall <= 0 && !climb.on) { EG.lost += .7f; if (EG.lost > 6) { EggHopToMe(); return; } } else EG.lost = 0; // 걸어서 못 오는 곳이면 폴짝 뛰어온다
            int g = hit >= 0 ? hit : near; if (g < 0) return; EG.hasT = hit >= 0; EG.tx = EgX(g); EG.tz = EgZ(g);
            int n = 0; for (int c = g; c >= 0; c = egPrev[c]) n++;
            int w = g, w1 = g; for (int c = g, k = n - 1; c >= 0; c = egPrev[c], k--) { if (k == Mathf.Min(3, n - 1)) w = c; if (k == Mathf.Min(1, n - 1)) w1 = c; }
            EG.wx = EgX(w); EG.wz = EgZ(w); EG.nx = EgX(w1); EG.nz = EgZ(w1);
        }
        void EggHopToMe()
        {
            EG.lost = 0; if (inCamp || climb.on) return; var e = S.egg;
            for (int k = 0; k < 12; k++) { float a = P.a + Mathf.PI + k * .52f, x = P.x + Mathf.Sin(a) * 1.8f, z = P.z + Mathf.Cos(a) * 1.8f; if (egOk[EgAt(x, z)] == 0 || Mathf.Abs(outH(x, z) - outH(P.x, P.z)) > .4f) continue; Puff(e.x, .4f, e.z, 14, PSnow, 1.5f, 2, .05f, .7f); e.x = x; e.z = z; EG.y = .01f; EG.vy = 5; EG.fx = EG.fz = 0; EggSay("나도 같이 가!", 2.5f); return; }
        }

        void EggStep(float dt)
        {
            for (int bi = 0; bi < balls.Count; bi++)
            {
                var b = balls[bi];
                if (b.vx == 0 && b.vz == 0) continue;
                float v = Hyp(b.vx, b.vz);
                if (v < .3f || b == ball && P.rolling) { b.vx = b.vz = 0; continue; }
                b.x += b.vx * dt; b.z += b.vz * dt;
                b.R = Quaternion.AngleAxis(v * dt / rad(b.g) * Mathf.Rad2Deg, new Vector3(b.vz / v, 0, -b.vx / v)) * b.R;
                float k = Mathf.Exp(-dt * 1.7f); b.vx *= k; b.vz *= k; FixBall(b);
            }
            EG.sayT -= dt;
            if (EG.sayT <= 0) { var at = EggAt(); EG.say = NoMan || !EggOff || Hyp(P.x - at.x, P.z - at.y) > 9 ? "" : S.egg.has ? "내 머리 좀 찾아 줘…" : "내 머리 좀 만들어 줘…"; }
            var e = S.egg; if (!e.has) return;
            if (EG.vy != 0 || EG.y > 0)
            {
                EG.y += EG.vy * dt; EG.vy -= 14 * dt;
                if (EG.fx != 0 || EG.fz != 0)
                {
                    e.x += EG.fx * dt; e.z += EG.fz * dt; float q = sd(e.x, e.z);
                    if (q > -1) { const float g = .01f; float gx = (sd(e.x + g, e.z) - q) / g, gz = (sd(e.x, e.z + g) - q) / g; e.x -= gx * (q + 1); e.z -= gz * (q + 1); }
                    float r = Mathf.Max(1e-4f, Hyp(e.x, e.z)); if (r < B.CAMP + 1) { e.x *= (B.CAMP + 1) / r; e.z *= (B.CAMP + 1) / r; }
                }
                if (EG.y <= 0) { EG.y = 0; EG.vy = 0; if (EG.fx != 0 || EG.fz != 0) { EG.fx = EG.fz = 0; Snd("burst", .1f); } }
            }
            float sp = Mathf.Min(EG.spin, dt * 11); EG.spin -= sp; e.a += sp;
            if (EG.y > 0 || e.off) return;
            EG.find -= dt;
            if (EG.find <= 0)
            {
                EG.find = .7f; EggPath();
                if (Rnd < .03f) EggSay(new[] { "영차, 영차!", "같이 치우니까 좋다!", "잔뜩 붙었네!", "나 녹는 거 아니지?" }[Random.Range(0, 4)]);
            }
            // 길을 따라 걷는다 (울타리, 낭떠러지, 광장을 지나가지 않게)
            float dd = Hyp(EG.tx - e.x, EG.tz - e.z);
            if (!EG.hasT && Hyp(P.x - e.x, P.z - e.z) < 2.2f) return;
            float dx = EG.wx - e.x, dz = EG.wz - e.z, wd = Mathf.Max(.02f, Hyp(dx, dz)); dx /= wd; dz /= wd; float ex0 = e.x, ez0 = e.z;
            EG.ph += dt * 6.5f; float vv = Mathf.Abs(Mathf.Sin(EG.ph)) * 1.6f; e.x += dx * vv * dt; e.z += dz * vv * dt;
            bool wall = sd(e.x, e.z) > -.15f && sd(e.x, e.z) > sd(ex0, ez0) || MD.cliff && Steep(e.x, e.z) && !Steep(ex0, ez0);
            if (!wall) EG.jam = Mathf.Max(0, EG.jam - dt * .5f); else if (EG.jam < .8f) { EG.jam += dt; e.x = ex0; e.z = ez0; EG.wx = EG.nx; EG.wz = EG.nz; } // 모퉁이에 걸리면 바로 옆 칸으로, 그래도 걸리면 비집고 지나간다
            float r2 = Hyp(e.x, e.z); if (r2 < B.CAMP + .45f) { e.x *= (B.CAMP + .45f) / r2; e.z *= (B.CAMP + .45f) / r2; }
            float ta = Mathf.Atan2(dx, dz) - e.a; e.a += Mathf.Atan2(Mathf.Sin(ta), Mathf.Cos(ta)) * Mathf.Min(1, dt * 5);
            int n = ClearAt(e.x, e.z, .45f, 0) + (EG.hasT && dd < 1 ? ClearAt(EG.tx, EG.tz, .2f, 0) : 0) + (EG.idle > 8 && EG.hasT ? ClearAt(EG.tx, EG.tz, .3f, 0) : 0);
            EG.idle = n > 0 ? 0 : EG.idle + dt;
            if (n > 0) { left -= n; cleaned += n; Progress(P.x, P.z, 1.5f, n); }
        }
    }
}
