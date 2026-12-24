// 맵 2~5 이벤트 (맵 6~10은 SKMaps2.cs) (웹 프로토타입의 이스터에그를 유니티로)
// 맵 2: 휘어진 나무의 선물, 그루터기 실로폰
// 맵 3: 언덕 눈덩이 볼링, 꽃으로 그린 웃는 얼굴
// 맵 4: 얼어붙은 종, 등불 끝의 이글루, 고드름 연주
// 맵 5: 떨어진 별, 오로라 불꽃놀이, 눈사람들의 단체 사진
// 찾은 이벤트는 저장(S.evs)되고, 한 번만 보상을 준다.
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        public static readonly string[] EVS = { "egg", "bent", "xylo", "bowl", "smile", "bell", "igloo", "icicle", "star", "aurora", "photo", "cornice", "wind7", "icedrop", "icefall", "gust", "meteor", "wish", "aval", "crack", "fish", "sled", "rogue", "chest", "cub", "mom", "wade", "hiss", "steam", "monkey", "deer", "mushfield", "squirrel", "owl", "dog", "train", "knock", "fight", "photo20" };
        public static readonly string[] EVN = { "눈사람 친구", "휘어진 나무의 선물", "그루터기 실로폰", "언덕 눈덩이 볼링", "꽃으로 그린 웃는 얼굴", "얼어붙은 종", "등불 끝의 이글루", "고드름 연주", "떨어진 별", "오로라 불꽃놀이", "눈사람들의 단체 사진", "눈처마 무너짐", "골짜기 바람", "떨어지는 고드름", "폭포 얼음 깨짐", "돌풍", "별똥별", "소원 종", "산사태", "얼음 금", "얼음낚시", "썰매 타기", "굴러 내려오는 눈덩이", "곰 굴 보물상자", "아기 곰 공놀이", "엄마 곰", "온천욕", "치이익 수증기", "온천 김", "눈원숭이 온천욕", "사슴 무리", "사슴 발자국 버섯 밭", "다람쥐 도토리", "부엉이 나무", "목장 강아지", "기차", "노크하고 튀기", "아이들 눈싸움", "마지막 단체 사진" };

        readonly HashSet<string> evSet = new HashSet<string>(); string evSrc;
        bool EvHas(string k)
        {
            if (k == "egg") return S.egg.has;
            if (!ReferenceEquals(evSrc, S.evs)) { evSrc = S.evs; evSet.Clear(); foreach (var q in (S.evs ?? "").Split('|')) if (q.Length > 0) evSet.Add(q); }
            return evSet.Contains(k);
        }
        const int EV1 = 10; // 맵 1~5 이벤트 수 (단체 사진 빼고). 단체 사진은 이것만 다 찾으면 찍을 수 있다
        int EvFirst() { int n = 0; for (int i = 0; i < EV1; i++) if (EvHas(EVS[i])) n++; return n; }
        public int EvCount() { int n = 0; foreach (var k in EVS) if (EvHas(k)) n++; return n; }

        void EvDone(string k, int coin, string msg, float x, float z)
        {
            if (EvHas(k)) return;
            S.evs = (S.evs ?? "") + "|" + k + "|";
            S.coin += coin;
            int i = System.Array.IndexOf(EVS, k);
            Toast($"<color={T_OR}>이벤트 발견! {EVN[i]}</color>\n{msg}\n코인 +{coin}", 5, "o_star");
            Pop($"+{coin}", "coin", x, 2.2f, z); CoinFx(x, 1.2f, z, 30); Puff(x, 1.4f, z, 50, PParty, 3, 4, .06f, 1.2f);
            Snd("fan"); shake = Mathf.Max(shake, .12f); Save();
        }

        // ───────── 만들기 ─────────
        class EvThing { public string k; public Transform t; public Vector3 p; public float r, a, v, s; public int i; public bool on; }
        readonly List<EvThing> evs = new List<EvThing>();
        int xyloNext, bellHits, icicleMask; float evT, starT = -1; Vector3 starP; Transform starT_; bool bowlGo; float bowlT; float aurT;
        Transform bentTop, bellIce, bellT, bellM, aurora; Light starL; readonly List<Vector3> evBlock = new List<Vector3>(); readonly List<Transform> pins = new List<Transform>();

        Transform EvP(string name, float x, float z, float y = float.NaN) { var t = Part.Pivot(mapRoot, name, new Vector3(x, float.IsNaN(y) ? outH(x, z) : y, z)); return t; }
        Transform EA(Transform p, string g, string c, Vector3 pos, Vector3 sc, Vector3 eu = default) => Part.Add(p, g, c, pos, sc, eu);
        void Glowify(Transform t, float k = 1) { if (glowMat == null) return; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = glowMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        /// 트리포 모델이 있으면 코드로 만든 모양을 숨기고 모델로 바꾼다 (keep은 남길 빛나는 조각)
        bool Swap(Transform pivot, string key, float size, bool byH, params Transform[] keep)
        {
            var pf = LoadModel(key); if (pf == null) return false;
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true)) { bool k = false; foreach (var q in keep) if (q && r.transform == q) k = true; if (!k) r.enabled = false; }
            FitModel(pf, pivot, size, byH);
            return true;
        }

        void BuildEvents()
        {
            evs.Clear(); pins.Clear(); flagSegs.Clear(); evBlock.Clear(); starL = null; bellM = null; aurT = 0; xyloNext = 0; bellHits = 0; icicleMask = 0; starT = -1; starT_ = null; bowlGo = false; aurora = null; bentTop = bellIce = bellT = null;
            if (MI == 1) BuildMap2(); else if (MI == 2) BuildMap3(); else if (MI == 3) BuildMap4(); else if (MI == 4) BuildMap5(); else if (MI >= 5) BuildMore();
        }

        const string SNW = "#f4f7ff", WOOD = "#8b5e3c", DARK = "#5f4636", ICE = "#bfe6ff";

        void BuildMap2()
        {
            // 휘어진 나무: 눈 무게에 휘어 있다가, 차면 눈이 우수수 떨어지고 똑바로 선다
            var t = EvP("휘어진 나무", 13.5f, -12);
            bentTop = Part.Pivot(t, "휘는 부분", new Vector3(0, .7f, 0));
            EA(t, "tap", WOOD, Vector3.zero, new Vector3(.22f, .75f, .22f));
            for (int i = 0; i < 4; i++) { float w = 1.15f - i * .25f; EA(bentTop, "mid", i % 2 == 0 ? "#3d9067" : "#49a073", new Vector3(0, .35f + i * .5f, 0), new Vector3(w, .45f, w)); }
            EA(bentTop, "low", SNW, new Vector3(0, 2.2f, 0), new Vector3(.9f, .55f, .9f));
            EA(bentTop, "low", SNW, new Vector3(.2f, 1.5f, .1f), new Vector3(1.1f, .4f, 1f));
            bentTop.localRotation = Quaternion.Euler(0, 0, 32);
            evs.Add(new EvThing { k = "bent", t = t, p = new Vector3(13.5f, 0, -12), r = 2.2f, on = !EvHas("bent") });
            if (EvHas("bent")) bentTop.localRotation = Quaternion.identity;

            // 그루터기 실로폰: 작은 것부터 차례로 밟으면 도레미솔라
            for (int i = 0; i < 5; i++)
            {
                float x = -14 + i * 1.6f, z = 10.5f + (i % 2) * .5f, r = .22f + i * .06f, h = .16f + i * .07f;
                var s = EvP("그루터기 " + (i + 1), x, z);
                EA(s, "cyl", "#8a5a34", Vector3.zero, new Vector3(r, h, r));
                EA(s, "cyl", "#e3c08e", new Vector3(0, h, 0), new Vector3(r * .9f, .01f, r * .9f));
                EA(s, "cyl", "#b8865a", new Vector3(0, h + .005f, 0), new Vector3(r * .5f, .01f, r * .5f));
                evs.Add(new EvThing { k = "xylo", t = s, p = new Vector3(x, 0, z), r = r + .18f, i = i, s = h });
            }
        }

        void BuildMap3()
        {
            // 언덕 꼭대기 깃발 (볼링 출발점 표시)
            var f = EvP("볼링 깃발", 12, -11);
            EA(f, "cyl", "#6b5a4a", Vector3.zero, new Vector3(.04f, 1.4f, .04f));
            Flag(f, "#e0483e", new Vector3(.04f, 1.25f, 0));
            // 언덕 아래 눈사람 핀 6개 (볼링 핀처럼 삼각형 배치)
            int n = 0;
            for (int row = 0; row < 3; row++) for (int c = 0; c <= row; c++)
                {
                    float x = 6.2f - row * .7f, z = -4.6f + (c - row * .5f) * .75f;
                    var p = EvP("눈사람 핀 " + (++n), x, z);
                    EA(p, "sph", SNW, new Vector3(0, .25f, 0), Vector3.one * .25f);
                    EA(p, "sph", SNW, new Vector3(0, .6f, 0), Vector3.one * .17f);
                    EA(p, "cyl", "#e0483e", new Vector3(0, .44f, 0), new Vector3(.17f, .05f, .17f));
                    EA(p, "sph", "#2c2630", new Vector3(.06f, .64f, .14f), Vector3.one * .025f); EA(p, "sph", "#2c2630", new Vector3(-.06f, .64f, .14f), Vector3.one * .025f);
                    pins.Add(p);
                    if (EvHas("bowl")) p.localRotation = Quaternion.Euler(80, n * 50, 0);
                }
            evs.Add(new EvThing { k = "bowl", p = new Vector3(12, 0, -11), r = 4.5f });
            // 왼쪽 아래 언덕: 눈을 다 치우면 꽃으로 웃는 얼굴이 피어난다
            evs.Add(new EvThing { k = "smile", p = new Vector3(-10, 0, -13), r = 3.6f, on = !EvHas("smile") });
            if (EvHas("smile")) Smile();
        }

        // 펄럭이는 깃발: 네 조각을 사슬처럼 이어 붙이고, 조각마다 시간차를 두고 흔든다
        readonly List<Transform> flagSegs = new List<Transform>();
        void Flag(Transform pole, string col, Vector3 at, float k = 1)
        {
            Transform par = Part.Pivot(pole, "깃발", new Vector3(0, at.y, 0)); // 깃대 가운데를 축으로 돈다
            for (int i = 0; i < 4; i++)
            {
                var seg = Part.Pivot(par, "깃발 조각", i == 0 ? Vector3.zero : new Vector3(.12f * k, 0, 0));
                EA(seg, "box", col, new Vector3(.06f * k, 0, 0), new Vector3(.125f * k, (.28f - i * .025f) * k, .025f));
                seg.name = "깃발 " + i; flagSegs.Add(seg); par = seg;
            }
        }
        void FlagStep()
        {
            // 첫 조각이 바람 쪽을 보고, 뒤 조각들이 물결처럼 따라온다. 바람이 약하면 아래로 처진다
            for (int i = 0; i < flagSegs.Count; i++)
            {
                var s = flagSegs[i]; if (!s) continue; int k = i % 4; float a = Mathf.Sin(flagT - k * 1.1f + i / 4 * 1.3f) * (4 + k * 5) * (.5f + flagS), dr = -(1 - flagS) * (1 - flagS) * (k == 0 ? 14 : 13);
                var q = Quaternion.Euler(0, a, dr); s.localRotation = k == 0 ? Quaternion.Inverse(s.parent.parent.localRotation) * FlagYaw(i / 4) * q : q;
            }
        }

        void Smile()
        {
            var c = new Vector3(-10, 0, -13);
            var pts = new List<Vector2> { new Vector2(-1.2f, -1.1f), new Vector2(1.2f, -1.1f) }; // 눈 (z가 -쪽이 화면 위)
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * (.15f + .7f * i / 8f); pts.Add(new Vector2(Mathf.Cos(a) * 2.2f, Mathf.Sin(a) * 1.6f + .1f)); }
            string[] col = { "#ff8fae", "#ffd23f", "#ff7a6b", "#b48af0" };
            for (int i = 0; i < pts.Count; i++)
            {
                float x = c.x + pts[i].x, z = c.z + pts[i].y;
                var fl = EvP("꽃", x, z);
                EA(fl, "cyl", "#3f8f6c", Vector3.zero, new Vector3(.03f, .22f, .03f));
                for (int k = 0; k < 5; k++) { float a = k * 1.2566f; EA(fl, "low", col[i % 4], new Vector3(Mathf.Cos(a) * .09f, .24f, Mathf.Sin(a) * .09f), new Vector3(.08f, .04f, .08f)); }
                EA(fl, "low", "#fff3b0", new Vector3(0, .25f, 0), Vector3.one * .05f);
            }
        }

        void BuildMap4()
        {
            // 얼어붙은 종: 얼음에 갇힌 종. 세 번 차면 얼음이 깨지고 맑게 울린다
            var b = EvP("얼어붙은 종", -19.5f, 10);
            EA(b, "cyl", DARK, new Vector3(-.6f, 0, 0), new Vector3(.07f, 2.1f, .07f)); EA(b, "cyl", DARK, new Vector3(.6f, 0, 0), new Vector3(.07f, 2.1f, .07f));
            EA(b, "box", DARK, new Vector3(0, 2.05f, 0), new Vector3(1.5f, .12f, .14f));
            EA(b, "box", SNW, new Vector3(0, 2.15f, 0), new Vector3(1.55f, .1f, .2f));
            bellT = Part.Pivot(b, "종", new Vector3(0, 2, 0));
            EA(bellT, "cone", "#f2b93d", new Vector3(0, -.6f, 0), new Vector3(.32f, .55f, .32f), new Vector3(0, 0, 0));
            EA(bellT, "sph", "#d9a62a", new Vector3(0, -.62f, 0), new Vector3(.32f, .08f, .32f));
            EA(bellT, "sph", "#b9861e", new Vector3(0, -.68f, 0), Vector3.one * .08f);
            bellIce = EA(b, "low", ICE, new Vector3(0, 1.6f, 0), new Vector3(.55f, .62f, .55f));
            if (EvHas("bell")) bellIce.gameObject.SetActive(false);
            BuildBellModel(b);
            evs.Add(new EvThing { k = "bell", t = b, p = new Vector3(-19.5f, 0, 10), r = 2.2f });

            // 등불 길과 이글루 (등불은 밤에 켜진다)
            float[,] L = { { 12, -1 }, { 17, -3.5f }, { 21.5f, -7 }, { 21, -12.5f }, { 18.5f, -17.5f } };
            for (int i = 0; i < 5; i++)
            {
                float x = L[i, 0] + 1.6f, z = L[i, 1];
                var lp = EvP("등불 " + (i + 1), x, z);
                EA(lp, "cyl", "#34415f", Vector3.zero, new Vector3(.05f, 1.1f, .05f));
                var gl = EA(lp, "sph", "#ffe9b0", new Vector3(0, 1.22f, 0), new Vector3(.15f, .17f, .15f)); Glowify(gl);
                lampGlow.Add(gl);
                EA(lp, "cone", "#34415f", new Vector3(0, 1.36f, 0), new Vector3(.2f, .14f, .2f));
                AddLamp(x, outH(x, z) + 1.25f, z, 3.2f);
                var lm = LowPart(lp, "lamp", ModelMat("lamp"), Vector3.zero, 1.5f);
                if (lm) { HideCode(lp, gl, lm); gl.localPosition = new Vector3(0, .97f, 0); gl.localScale = new Vector3(.32f, .175f, .32f); } // 유리 안의 불빛은 남겨서 밤에 빛나게
                else Swap(lp, "lamp", 1.5f, true, gl);
            }
            var ig = EvP("이글루", 13.5f, -20.5f);
            EA(ig, "dome", SNW, Vector3.zero, new Vector3(1.5f, 1.25f, 1.5f));
            for (int r = 1; r < 4; r++) EA(ig, "cyl", "#dfe8f5", new Vector3(0, r * .32f, 0), new Vector3(1.5f * Mathf.Cos(r * .32f / 1.25f * 1.1f) + .01f, .015f, 1.5f * Mathf.Cos(r * .32f / 1.25f * 1.1f) + .01f));
            EA(ig, "cyl", SNW, new Vector3(0, 0, 1.35f), new Vector3(.55f, .02f, .55f));
            EA(ig, "dome", SNW, new Vector3(0, 0, 1.45f), new Vector3(.55f, .7f, .55f));
            var door = EA(ig, "dome", "#ffcf7a", new Vector3(0, 0, 1.75f), new Vector3(.36f, .5f, .12f)); Glowify(door);
            AddLamp(13.5f, outH(13.5f, -20.5f) + .8f, -18.5f, 4);
            var im = LowPart(ig, "igloo", ModelMat("igloo"), Vector3.zero, 3.4f);
            if (im) { HideCode(ig, im); Glowify(EA(ig, "box", "#ffcf7a", new Vector3(0, .42f, .1f), new Vector3(.95f, .84f, .05f))); } // 문 안쪽 따뜻한 불빛
            else Swap(ig, "igloo", 3.4f, false);
            evBlock.Add(new Vector3(13.5f, -20.5f, 1.75f));
            evs.Add(new EvThing { k = "igloo", p = new Vector3(13.5f, 0, -18.6f), r = 2.4f });

            // 고드름 연주: 얼음 바위 처마에 매달린 길이가 다른 고드름 5개
            var ic = EvP("고드름 바위", -7, -22.2f);
            EA(ic, "low", "#8b8f9c", new Vector3(-1.9f, .7f, 0), new Vector3(.8f, 1.1f, .7f)); EA(ic, "low", "#a3a4ad", new Vector3(1.9f, .7f, 0), new Vector3(.8f, 1.1f, .7f));
            EA(ic, "box", "#a3a4ad", new Vector3(0, 1.75f, 0), new Vector3(4.4f, .4f, .9f)); EA(ic, "low", SNW, new Vector3(0, 2.0f, 0), new Vector3(2.4f, .25f, .6f));
            for (int i = 0; i < 5; i++)
            {
                bool low = Low("iciclerock") != null && Low("icicle" + i) != null;
                float x = low ? ICX[i] * 4.6f : -1.2f + i * .6f, len = .45f + i * .15f;
                var ip = Part.Pivot(ic, "고드름 " + (i + 1), low ? new Vector3(x, 1.72f, .2f) : new Vector3(x, 1.55f, 0));
                if (low) { var im2 = LowPart(ip, "icicle" + i, IcicleMat(), Vector3.zero, 4.6f); im2.localScale = new Vector3(6.4f, 4.9f, 6.4f); }
                else EA(ip, "cone", ICE, Vector3.zero, new Vector3(.1f, len, .1f), new Vector3(180, 0, 0));
                evs.Add(new EvThing { k = "icicle", t = ip, p = new Vector3(-7 + x, 0, -22.2f), r = .75f, i = i });
            }
            // 바위만 모델로 바꾸고, 고드름 5개는 따로 둬서 칠 때마다 흔들리게 한다
            var rk = LowPart(ic, "iciclerock", ModelMat("iciclerock"), Vector3.zero, 4.6f);
            if (rk) { foreach (Transform q in ic) if (q != rk && !q.name.StartsWith("고드름")) { var r = q.GetComponent<Renderer>(); if (r) r.enabled = false; } }
            else Swap(ic, "iciclerock", 4.6f, false);
        }
        static readonly float[] ICX = { -.181f, -.095f, -.004f, .093f, .186f }; // 고드름 자리 (바위 너비를 1로 봤을 때)
        Material IcicleMat() { var m = KeepMat("grass", null); var c = Pal.H("#9fdcf7"); m.color = c; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .6f); return m; }

        /// 코드로 만든 조각만 숨긴다 (keep은 남김)
        void HideCode(Transform pivot, params Transform[] keep)
        {
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true)) if (System.Array.IndexOf(keep, r.transform) < 0) r.enabled = false;
        }

        // ── 얼어붙은 종 ──
        // 트리포 종은 얼음까지 한 덩어리라 녹일 수가 없었다. 그래서 틀 / 언 종 / 녹은 금종으로 나눠 두고 단계마다 바꿔 끼운다.
        // 0 = 꽁꽁 언 종, 1·2 = 반쯤 녹음, 3 = 다 녹은 금종
        void BuildBellModel(Transform b)
        {
            const float K = 2.4f;
            var fr = LowPart(b, "bellframe", ModelMat("bell"), Vector3.zero, K);
            if (!fr) { if (Swap(b, "bell", K, true)) bellIce = null; return; }
            HideCode(b, fr); bellIce = null;
            bellT.localPosition = new Vector3(-.061f, .74f, .012f) * K; // 종을 매단 고리 자리: 여기를 중심으로 흔들린다
            bellM = LowPart(bellT, "bellfrozen", ModelMat("bell0", "SnowKickLow/bell0"), Vector3.zero, K);
            BellStage(EvHas("bell") ? 3 : 0);
        }
        void BellStage(int s)
        {
            if (!bellM) return;
            var d = Low(s >= 3 ? "bellbody" : "bellfrozen"); if (d != null) bellM.GetComponent<MeshFilter>().sharedMesh = d.mesh;
            var m = ModelMat("bell" + s, "SnowKickLow/bell" + s); if (m != null) bellM.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        void BuildMap5()
        {
            // 정상 표시 (단체 사진 장소)
            var pk = EvP("정상", 0, -41);
            EA(pk, "cyl", DARK, Vector3.zero, new Vector3(.06f, 1.6f, .06f));
            Flag(pk, "#7fd6c4", new Vector3(.06f, 1.42f, 0), 1.3f);
            evs.Add(new EvThing { k = "photo", p = new Vector3(0, 0, -41), r = 3.2f });
            if (EvHas("photo")) PhotoSnowmen();
            AuroraAt(new Vector3(0, 22, -46), 1);
        }
        /// 오로라: 밤하늘에 일렁이는 빛의 띠
        void AuroraAt(Vector3 at, float k)
        {
            aurora = new GameObject("오로라").transform; aurora.SetParent(mapRoot, false); aurora.localPosition = at; aurora.localScale = Vector3.one * k;
            // 물결치는 넓은 커튼 한 장. 그림의 어두운 곳은 하늘색과 똑같이 칠해서 네모난 가장자리가 안 보인다
            const int U = 36, V = 4; var v = new Vector3[(U + 1) * (V + 1)]; var uv = new Vector2[v.Length]; var t = new int[U * V * 6];
            for (int j = 0; j <= V; j++) for (int i = 0; i <= U; i++) { float a = (float)i / U, b = (float)j / V; int o = j * (U + 1) + i; v[o] = new Vector3((a - .5f) * 74, (b - .35f) * 20, Mathf.Sin(a * 11) * 2.2f + Mathf.Sin(a * 5 + 1) * 3 + (a - .5f) * (a - .5f) * 26); uv[o] = new Vector2(a, b); }
            for (int j = 0, q = 0; j < V; j++) for (int i = 0; i < U; i++) { int o = j * (U + 1) + i; t[q++] = o; t[q++] = o + 1; t[q++] = o + U + 1; t[q++] = o + 1; t[q++] = o + U + 2; t[q++] = o + U + 1; }
            var me = new Mesh { name = Baker.TAG + "오로라" }; me.vertices = v; me.uv = uv; me.triangles = t; me.RecalculateNormals(); me.RecalculateBounds();
            aurTex = new Texture2D(AUW, AUH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; aurPx = new Color32[AUW * AUH]; aurTick = 0;
            var m = KeepMat("glow", "_EMISSION"); SetGlow(m, Color.black, 0); m.SetFloat("_Metallic", 1); m.SetTexture("_EmissionMap", aurTex); m.SetColor("_EmissionColor", Color.white); mapRes.Add(aurTex); mapRes.Add(m);
            var go = new GameObject("오로라 커튼"); go.transform.SetParent(aurora, false); go.AddComponent<MeshFilter>().sharedMesh = me; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aurora.gameObject.SetActive(false);
        }
        const int AUW = 96, AUH = 32; Texture2D aurTex; Color32[] aurPx; float aurTick;
        /// 오로라 그림을 1초에 8번 새로 그려서 일렁이게 한다
        void AuroraPaint(float dt)
        {
            if (!aurTex || (aurTick -= dt) > 0) return; aurTick = .125f; float t = Time.time; Color sky = camU ? camU.backgroundColor : Color.black, c1 = new Color(.36f, .95f, .72f), c2 = new Color(.45f, .70f, 1), c3 = new Color(.72f, .52f, 1);
            for (int i = 0; i < AUW; i++)
            {
                float u = i / (AUW - 1f), side = Sm(0, .2f, u) * Sm(1, .8f, u), ray = .62f + .38f * vn(u * 26 + t * .15f, t * .35f), ray2 = .6f + .4f * vn(u * 19 - t * .12f + 40, t * .3f);
                float a = .2f + .07f * Mathf.Sin(u * 8 + t * .25f) + .035f * Mathf.Sin(u * 19 - t * .4f), b = .42f + .07f * Mathf.Sin(u * 6.5f - t * .2f + 2) + .03f * Mathf.Sin(u * 23 + t * .33f);
                for (int j = 0; j < AUH; j++)
                {
                    float v = j / (AUH - 1f), end = side * Sm(1, .72f, v) * Sm(0, .08f, v), da = v - a, db = v - b;
                    float ma = (da < 0 ? Mathf.Exp(-da * da * 900) : Mathf.Exp(-da * 5.5f)) * ray, mb = (db < 0 ? Mathf.Exp(-db * db * 900) : Mathf.Exp(-db * 6.5f)) * ray2 * .75f;
                    var c = Color.Lerp(sky, Color.Lerp(c1, c3, Mathf.Clamp01(da * 2.6f)), Mathf.Clamp01(ma) * end * .92f); c = Color.Lerp(c, Color.Lerp(c2, c3, Mathf.Clamp01(db * 3)), Mathf.Clamp01(mb) * end * .8f); aurPx[j * AUW + i] = c;
                }
            }
            aurTex.SetPixels32(aurPx); aurTex.Apply(false);
        }

        void PhotoSnowmen()
        {
            string[] sc = { "#e0483e", "#7fd6c4", "#ffd23f", "#4b8fe0", "#ff8fae" };
            for (int i = 0; i < 5; i++)
            {
                float a = -.9f + i * .45f, x = Mathf.Sin(a) * 2.6f, z = -41 + Mathf.Cos(a) * 2.6f;
                var m = EvP("단체 사진 눈사람", x, z);
                EA(m, "sph", SNW, new Vector3(0, .36f, 0), Vector3.one * .36f); EA(m, "sph", SNW, new Vector3(0, .86f, 0), Vector3.one * .25f);
                EA(m, "cyl", sc[i], new Vector3(0, .62f, 0), new Vector3(.25f, .07f, .25f));
                EA(m, "cone", "#f08a2c", new Vector3(0, .86f, .24f), new Vector3(.04f, .18f, .04f), new Vector3(90, 0, 0));
                m.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 180, 0);
            }
        }

        // ───────── 매 프레임 ─────────
        void EventStep(float dt)
        {
            FlagStep(); if (MI >= 5) { MoreStep(dt); return; }
            if (evs.Count == 0 && MI != 4) return;
            float t = Time.time;
            foreach (var e in evs)
            {
                float d = Hyp(P.x - e.p.x, P.z - e.p.z);
                switch (e.k)
                {
                    case "xylo":
                        bool onIt = d < e.r && P.y < outH(e.p.x, e.p.z) + e.s + .5f;
                        if (onIt && !e.on)
                        {
                            e.on = true; e.v = 1;
                            if (EvHas("xylo")) Snd("stick", e.i, .8f);
                            else if (e.i == xyloNext) { Snd("stick", e.i, .9f); xyloNext++; if (xyloNext == 5) { EvDone("xylo", 150, "도레미솔라~ 그루터기가 노래했어요!", e.p.x, e.p.z); } }
                            else { Snd("no"); xyloNext = e.i == 0 ? 1 : 0; if (e.i != 0) Toast("작은 그루터기부터 차례로 밟아 봐요", 2.5f); }
                        }
                        if (!onIt) e.on = false;
                        e.v = Mathf.Max(0, e.v - dt * 4);
                        if (e.t) e.t.localScale = new Vector3(1 + e.v * .08f, 1 - e.v * .12f, 1 + e.v * .08f);
                        break;
                    case "smile":
                        if (!e.on) break;
                        evT -= dt; if (evT > 0) break; evT = 1;
                        int all = 0, left2 = 0;
                        for (int j = ciz(e.p.z - e.r); j <= ciz(e.p.z + e.r); j++) for (int i = ci(e.p.x - e.r); i <= ci(e.p.x + e.r); i++)
                            {
                                if (i < 0 || j < 0 || i >= N || j >= N) continue;
                                if (Hyp(cx(i) - e.p.x, cz(j) - e.p.z) > e.r) continue;
                                int q = j * N + i; if (play[q] == 0) continue; all++; if (snow[q] == 1) left2++;
                            }
                        if (all > 20 && left2 <= all * .02f) { e.on = false; Smile(); EvDone("smile", 250, "언덕에 꽃으로 웃는 얼굴이 피었어요!", e.p.x, e.p.z); }
                        break;
                    case "igloo":
                        if (!EvHas("igloo") && nightK > .5f && d < e.r) EvDone("igloo", 400, "등불을 따라 이글루를 찾았어요! 핫초코 두 잔으로 몸을 녹여요.", e.p.x, e.p.z);
                        else if (!EvHas("igloo") && nightK <= .5f && d < e.r && Rnd < dt * .2f) Toast("밤이 되면 등불이 길을 알려 줄 것 같아요", 3);
                        break;
                    case "photo":
                        if (!EvHas("photo") && d < e.r)
                        {
                            int have = EvFirst();
                            if (have >= EV1) { PhotoSnowmen(); flash = Mathf.Max(flash, .9f); EvDone("photo", 600, "하나, 둘, 셋! 눈사람 친구들과 찰칵!", e.p.x, e.p.z); }
                            else if (Rnd < dt * .25f) Toast($"정상이에요! 이벤트 {have}/{EV1}개를 찾으면 특별한 일이 생겨요", 3);
                        }
                        break;
                    case "icicle":
                        if (e.v > 0) { e.v = Mathf.Max(0, e.v - dt * 1.5f); if (e.t) e.t.localRotation = Quaternion.Euler(Mathf.Sin(t * 30) * 14 * e.v, 0, Mathf.Cos(t * 26) * 10 * e.v); }
                        if (d < .55f && e.v <= 0) IcicleHit(e); // 몸으로 툭 쳐도 울린다
                        break;
                }
            }
            if (bentTop && EvHas("bent") && bentTop.localRotation != Quaternion.identity) bentTop.localRotation = Quaternion.RotateTowards(bentTop.localRotation, Quaternion.identity, dt * 120);
            if (bellT && aurT > 0) { float w = Mathf.Clamp01(aurT) * (EvHas("bell") ? 26 : 5); bellT.localRotation = Quaternion.Euler(Mathf.Sin(t * 7) * w, 0, Mathf.Sin(t * 5.3f) * w * .15f); } // 녹으면 크게, 얼어 있을 땐 살짝만 흔들린다
            aurT = Mathf.Max(0, aurT - dt * .4f);
            if (bowlGo)
            {
                bowlT += dt;
                for (int i = 0; i < pins.Count; i++) { float k = Mathf.Clamp01((bowlT - i * .08f) * 3); pins[i].localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(80, i * 50, 0), k); }
                if (bowlT > 1.2f) { bowlGo = false; EvDone("bowl", 250, "스트라이크! 눈사람 핀이 모두 쓰러졌어요!", 5.6f, -4.6f); }
            }
            if (MI == 4) Map5Night(dt);
        }

        void IcicleHit(EvThing e)
        {
            e.v = 1; Snd("stick", e.i + 5, .9f); Puff(e.p.x, 1.4f, e.p.z, 6, PSnow, .8f, 1, .03f, .6f);
            if (EvHas("icicle")) return;
            icicleMask |= 1 << e.i;
            if (icicleMask == 31) EvDone("icicle", 400, "고드름 다섯 개가 모두 노래했어요!", e.p.x, e.p.z);
        }

        /// 발차기가 닿는 순간 (눈덩이를 찼으면 그 지름과 위치가 들어온다)
        void EventKick(float dia, float bx, float bz)
        {
            if (MI >= 10) { Kick3(dia); return; }
            float fx = P.x + Mathf.Sin(P.a) * .9f, fz = P.z + Mathf.Cos(P.a) * .9f;
            foreach (var e in evs)
            {
                float d = Hyp(fx - e.p.x, fz - e.p.z);
                switch (e.k)
                {
                    case "bent":
                        if (e.on && d < e.r) { e.on = false; Puff(e.p.x, 2.2f, e.p.z, 70, PSnow, 2.5f, 1.5f, .08f, 1.4f); Snd("burst", .6f); EvDone("bent", 150, "눈이 우수수! 나무가 기지개를 켜며 선물을 줬어요.", e.p.x, e.p.z); }
                        break;
                    case "bell":
                        if (d < e.r)
                        {
                            aurT = 1.4f; if (EvHas("bell")) { Snd("bell"); Puff(e.p.x, 1.4f, e.p.z, 8, PGold, 1.2f, 1.5f, .04f, .8f); }
                            if (!EvHas("bell"))
                            {
                                bellHits++; Snd("cling"); Snd("stick", 4 + bellHits, .9f); Puff(e.p.x, 1.4f, e.p.z, bellHits >= 3 ? 60 : 18, PIce, 2, 2.2f, .06f, .9f); BellStage(bellHits);
                                if (bellIce) bellIce.localScale = new Vector3(.55f, .62f, .55f) * (1 - bellHits * .18f);
                                if (bellHits >= 3) { if (bellIce) bellIce.gameObject.SetActive(false); aurT = 2.4f; Snd("bell"); EvDone("bell", 400, "얼음이 깨지고 종이 맑게 울렸어요!", e.p.x, e.p.z); }
                                else Pop($"{bellHits}/3", "", e.p.x, 2.6f, e.p.z);
                            }
                        }
                        break;
                    case "icicle":
                        if (d < 1.1f) IcicleHit(e);
                        break;
                    case "bowl":
                        if (!EvHas("bowl") && !bowlGo && dia >= 2.5f && Hyp(P.x - e.p.x, P.z - e.p.z) < e.r) { bowlGo = true; bowlT = -.6f; Toast("데굴데굴… 핀을 향해 굴러가요!", 2); }
                        else if (!EvHas("bowl") && dia > 0 && dia < 2.5f && Hyp(P.x - e.p.x, P.z - e.p.z) < e.r) Toast("언덕 꼭대기에서 더 큰 눈덩이(2.5m)를 차 보세요", 3);
                        break;
                }
            }
            // 맵 5 오로라 불꽃놀이: 오로라가 뜬 밤에 아주 큰 눈덩이를 찬다
            if (MI == 4 && nightK > .5f && dia >= 3f && !EvHas("aurora"))
            {
                for (int i = 0; i < 6; i++) Puff(bx + (Rnd - .5f) * 8, 8 + Rnd * 5, bz + (Rnd - .5f) * 8, 40, PParty, 4, 2, .08f, 1.6f);
                flash = Mathf.Max(flash, .4f);
                EvDone("aurora", 600, "오로라 아래 불꽃놀이가 펑펑 터졌어요!", bx, bz);
            }
        }

        void StarLightOff() { if (starL) starL.transform.localPosition = new Vector3(0, -500, 0); }

        void Map5Night(float dt)
        {
            bool night = nightK > .5f;
            if (aurora) { aurora.gameObject.SetActive(night); if (night) { aurora.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .1f) * 6, 0); AuroraPaint(dt); } }
            if (EvHas("star")) return;
            if (!night) { if (starT_) { Destroy(starT_.gameObject); starT_ = null; } StarLightOff(); starT = -1; return; }
            if (starT < 0) { starT = 4; return; }
            if (starT_ == null)
            {
                starT -= dt; if (starT > 0) return;
                // 별똥별이 떨어질 자리: 길 안쪽 아무 곳
                for (int k = 0; k < 50; k++) { float x = (Rnd - .5f) * 20, z = -4 - Rnd * 34; if (sd(x, z) < -1.5f) { starP = new Vector3(x, 0, z); break; } }
                var s = EvP("떨어진 별", starP.x, starP.z);
                var core = EA(s, "sph", "#fff6b0", new Vector3(0, .35f, 0), Vector3.one * .22f); Glowify(core);
                var beam = EA(s, "cyl", "#fff6b0", Vector3.zero, new Vector3(.06f, 6, .06f)); Glowify(beam);
                var sm = LowPart(s, "star", ModelMat("star"), Vector3.zero, .9f); // fallenstar 파일에는 실수로 가로등이 들어 있어서 별 모델을 쓴다
                if (sm) { HideCode(s, sm, beam); sm.SetAsFirstSibling(); }
                if (!starL) starL = AddLamp(0, 0, 0, 4); // 별빛은 하나만 만들어 두고 옮겨 쓴다 (밤마다 쌓이지 않게)
                if (starL) starL.transform.localPosition = new Vector3(starP.x, outH(starP.x, starP.z) + .8f, starP.z);
                starT_ = s; s.gameObject.SetActive(false); if (starL) starL.enabled = false; ShootStar(starP.x, starP.z, () => { if (s) s.gameObject.SetActive(true); if (starL) starL.enabled = true; flash = Mathf.Max(flash, .25f); Snd("cling"); });
                Toast("반짝! 어딘가에 별똥별이 떨어졌어요. 빛기둥을 찾아가 봐요", 4, Pal.H("#ffd23f"));
                return;
            }
            if (!starT_.gameObject.activeSelf) return; if (Rnd < dt * 7) { float q = Rnd * 6.283f, r = Rnd * .7f; Spark(STAR, J2U(starP.x + Mathf.Cos(q) * r, outH(starP.x, starP.z) + .2f + Rnd * .6f, starP.z + Mathf.Sin(q) * r), new Vector3(0, .5f, 0), .10f + Rnd * .12f, 1.1f, STARC[(int)(Rnd * 4.99f)], 0, 8 + Rnd * 6); }
            starT_.GetChild(0).localPosition = new Vector3(0, .35f + Mathf.Sin(Time.time * 3) * .06f, 0); starT_.GetChild(0).localRotation = Quaternion.Euler(0, Time.time * 60, 0);
            if (Hyp(P.x - starP.x, P.z - starP.z) < 1.3f) { Destroy(starT_.gameObject); starT_ = null; StarLightOff(); EvDone("star", 600, "떨어진 별을 주웠어요!", starP.x, starP.z); }
        }
    }
}
