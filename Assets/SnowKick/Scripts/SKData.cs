// 눈 굴리고! 차고! 치우고! — 게임 수치와 데이터
// 숫자를 바꾸고 싶으면 이 파일만 고치면 돼요.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public static class B
    {
        public const float campfireK = 1f; public const float walk = 3f, run = 5f, ballMin = .5f, ballMax = 3.3f;
        public const float cell = .25f;
        public const int N = 256;                 // 눈 칸 개수 (가로, 세로)
        public const float W = N * cell;          // 눈밭 크기 64m
        public const int minCells = 40;           // 수집품이 나오려면 모아야 하는 눈 칸
        public const int coinCells = 110;         // 눈 110칸마다 코인
        public const float snowCoinLo = 6, snowCoinHi = 10;
        public const float dash = 1.6f, hurtSafe = .9f;
        public const float fallEvery = 5, fallP = .05f, fallT = 1.2f, fallSafe = 10;
        public const float day = 600, dawn = 30, noon = 330, dusk = 360;
        public const float shineT = 15;           // 덕지덕지 한 단계 = 15초
        public const float CAMP = 5.5f;           // 모닥불 광장 반지름
        public static readonly Vector2 FIRE = new Vector2(-.8f, .1f);
        public static readonly Vector2 SHOP = new Vector2(1.8f, -2.7f);
        public static readonly Vector2 SHOPT = new Vector2(1.8f, -1.35f);
        public static readonly Vector2 DECO = new Vector2(-3.3f, 2.7f);
        public const float DECOK = .95f;
        public static readonly Vector2 EGG = new Vector2(2.9f, 6.1f);
        public const float EBR = .85f, EHMIN = .35f;
        public const int MAXB = 20;
        // 덕지덕지 0~1, 2~3, 4~5, 6~7, 8~9, 10 이상일 때 희귀도 가중치 [일반, 고급, 희귀, 영웅, 전설]
        public static readonly float[][] rar = {
            new float[]{72,22,5,1,0}, new float[]{56,28,11,4,1}, new float[]{43,30,17,8,2},
            new float[]{33,29,23,11,4}, new float[]{25,27,28,15,5}, new float[]{20,24,32,18,6}};
        public static readonly int[] dexR = { 150, 300, 700, 1400, 2800 };
        public const int dexAll = 1500;
        public static readonly int[] RSELL = { 15, 40, 100, 250, 600 };
    }

    public static class Pal
    {
        public static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        public static readonly Color ivory = H("#f6faff"), beige = H("#e2ecf8"), line = H("#c5d6ec"), ink = H("#2e3c55"),
            sub = H("#66779a"), orange = H("#e2762b"), sky = H("#4ba8e0"), green = H("#57ab4c"), mint = H("#2f9e7c");
        public static readonly string[] RN = { "일반", "고급", "희귀", "영웅", "전설" };
        public static readonly Color[] RC = { H("#75808c"), H("#3d9350"), H("#2f7fc4"), H("#8452c4"), H("#c8780e") };
    }

    public class Weather { public string n; public float p; public Weather(string n, float p) { this.n = n; this.p = p; } }

    public class Gear
    {
        public string key, n; public string[] lv; public int[] cost; public float[] v; public float[] b;
        public Func<float, int, string> d;
    }

    public static class GearData
    {
        public static readonly Weather[] WX = { new Weather("맑음", .40f), new Weather("흐림", .25f), new Weather("눈", .30f), new Weather("폭설", .05f) };
        public static readonly string[] Keys = { "clover", "magnet", "glove", "shoe" };
        public static readonly Dictionary<string, Gear> G = new Dictionary<string, Gear>
        {
            ["clover"] = new Gear { key = "clover", n = "네잎클로버",
                lv = new[]{"없음","길거리 네잎클로버","미니 클로버 키링","클로버 키링","행운의 거북이 키링","진짜 네잎클로버","행운의 복주머니","황금 클로버 목걸이","에메랄드 클로버","별빛 클로버","오로라 클로버"},
                cost = new[]{100,280,800,2400,6000,8000,13000,21000,33000,50000},
                v = new[]{1f,1.2f,1.5f,2f,3f,5f,6f,7f,8.5f,10f,12f}, d = (v,i)=>$"희귀 이상 수집품 확률 {v}배" },
            ["magnet"] = new Gear { key = "magnet", n = "자석",
                lv = new[]{"없음","동전 자석","막대자석","말굽자석","초강력 자석","황금 자석","네오디뮴 자석","전자석","크리스탈 자석","중력 자석","오로라 자석"},
                cost = new[]{80,220,700,2000,5000,7000,12000,19000,30000,45000},
                v = new[]{65f,70,75,83,92,100,100,100,100,100,100}, b = new[]{0f,0,0,0,0,0,.2f,.4f,.6f,.8f,1f},
                d = (v,i)=>$"코인이 붙을 확률 {v}%" + (GearData.G["magnet"].b[i] > 0 ? $", 붙는 코인 +{Mathf.RoundToInt(GearData.G["magnet"].b[i]*100)}%" : "") },
            ["glove"] = new Gear { key = "glove", n = "장갑",
                lv = new[]{"맨손","목장갑","털장갑","가죽장갑","방한장갑","스키장갑","양털 방한장갑","발열장갑","극지 탐험 장갑","설산의 장갑","오로라 장갑"},
                cost = new[]{100,300,1000,3000,7500,10000,16000,26000,40000,60000},
                v = new[]{1f,1.2f,1.5f,1.9f,2.8f,4.2f,5f,6f,7f,8.5f,10f}, d = (v,i)=>$"눈덩이 커지는 속도 {v}배" },
            ["shoe"] = new Gear { key = "shoe", n = "신발",
                lv = new[]{"맨발","슬리퍼","크록스","운동화","장화","어그부츠","패딩부츠","등산화","극지 탐험화","눈꽃 부츠","오로라 부츠"},
                cost = new[]{0,150,650,1500,3500,8000,12000,20000,32000,50000},
                v = new[]{1f,1,1.1f,1.2f,1.3f,1.4f,1.5f,1.6f,1.7f,1.85f,2f}, d = (v,i)=>$"이동 속도 +{Mathf.RoundToInt((v-1)*100)}%" },
        };
        public static readonly Color[][] GLC = {
            new[]{Pal.H("#f3c7a4"),Pal.H("#e4ab83")}, new[]{Pal.H("#f2f0ea"),Pal.H("#d8514a")}, new[]{Pal.H("#e0656c"),Pal.H("#fff1e0")},
            new[]{Pal.H("#8f5a34"),Pal.H("#5f3a20")}, new[]{Pal.H("#5f79b8"),Pal.H("#e9eef8")}, new[]{Pal.H("#2d3a52"),Pal.H("#f08a2c")},
            new[]{Pal.H("#e9e0cc"),Pal.H("#b98b4a")}, new[]{Pal.H("#e2584e"),Pal.H("#ffd23f")}, new[]{Pal.H("#f08a2c"),Pal.H("#2d3a52")},
            new[]{Pal.H("#dfe9ff"),Pal.H("#7c9be0")}, new[]{Pal.H("#7fe0c4"),Pal.H("#b48af0")}};
        public static readonly string[] SHC = {"#f6f2ea","#7ab8f0","#57c07a","#f4f4f4","#e8c23a","#c99a63","#5a6b86","#8a5a34","#e2584e","#cfe4ff","#8fe0cc"};
    }

    /// 눈덩이에 붙는 물건. need = 붙일 수 있는 눈덩이 지름(m), r = 물건 반지름, c = 코인
    public class TyDef { public string n; public float need, r; public int c; public TyDef(string n, float need, float r, int c) { this.n = n; this.need = need; this.r = r; this.c = c; } }

    public static class TY
    {
        public static readonly Dictionary<string, TyDef> D = new Dictionary<string, TyDef>
        {
            ["coin"] = new TyDef("코인", 0, .15f, 0),
            ["cone"] = new TyDef("솔방울", .5f, .16f, 2), ["acorn"] = new TyDef("도토리", .5f, .14f, 2), ["mush"] = new TyDef("버섯", .5f, .18f, 3),
            ["orn"] = new TyDef("장식 방울", .6f, .18f, 4), ["glv"] = new TyDef("잃어버린 장갑", .7f, .2f, 4), ["candy"] = new TyDef("지팡이 사탕", .7f, .16f, 4),
            ["star"] = new TyDef("별 조각", .8f, .22f, 6), ["duck"] = new TyDef("고무 오리", .9f, .26f, 6), ["drift"] = new TyDef("눈 더미", .9f, .5f, 0),
            ["shovel"] = new TyDef("눈삽", 1.1f, .3f, 8), ["gift"] = new TyDef("선물 상자", 1.2f, .32f, 12), ["mush2"] = new TyDef("왕버섯", 1.3f, .42f, 10),
            ["stump"] = new TyDef("통나무", 1.5f, .4f, 10), ["mini"] = new TyDef("꼬마 눈사람", 1.7f, .45f, 15), ["ice"] = new TyDef("얼음 결정", 1.8f, .45f, 12),
            ["bush"] = new TyDef("덤불", 2f, .7f, 14), ["sign"] = new TyDef("표지판", 2.1f, .4f, 12), ["bench"] = new TyDef("벤치", 2.3f, .7f, 25),
            ["sled"] = new TyDef("썰매", 2.3f, .75f, 25), ["rock"] = new TyDef("바위", 2.8f, .85f, 24), ["tree"] = new TyDef("나무", 2.8f, .55f, 26),
            ["bloom"] = new TyDef("눈꽃 나무", 2.8f, .5f, 30), ["birch"] = new TyDef("자작나무", 2.8f, .35f, 28),
        };
        public static readonly string[] DK = { "cone", "acorn", "candy", "orn", "mush", "duck", "glv", "star" };
    }

    /// 장식(수집품) 50종. t = "o"(트리 장식) 또는 "v"(마을 장식)
    public class DexDef { public string n, t, k; public Color c; public int r, i; }

    public static class Dex
    {
        public static readonly List<DexDef>[] R = new List<DexDef>[5];
        public static readonly List<DexDef> All = new List<DexDef>();
        static void O(int r, string n, string k, string c) => Add(r, n, "o", k, c);
        static void V(int r, string n, string id, string c) => Add(r, n, "v", id, c);
        static void Add(int r, string n, string t, string k, string c)
        {
            var d = new DexDef { n = n, t = t, k = k, c = Pal.H(c), r = r, i = R[r].Count };
            R[r].Add(d); All.Add(d);
        }
        static Dex()
        {
            for (int i = 0; i < 5; i++) R[i] = new List<DexDef>();
            O(0,"빨간 방울","ball","#e0483e"); O(0,"파란 방울","ball","#4b8fe0"); O(0,"금빛 방울","ball","#f2b93d"); O(0,"민트 방울","ball","#58c9a5");
            O(0,"분홍 방울","ball","#ff8fae"); O(0,"은빛 방울","ball","#c9d3e0"); O(0,"솔방울 장식","cone","#8a5a33"); O(0,"지팡이 사탕","cane","#e0483e");
            O(0,"눈꽃 장식","flake","#dff3ff"); O(0,"작은 금종","bell","#f2b93d"); O(0,"빨간 리본","bow","#e0483e"); O(0,"작은 별","star","#ffd23f");
            O(0,"도토리 장식","acorn","#c68642"); O(0,"하트 장식","heart","#ff6f8a"); O(0,"진저브레드 쿠키","cookie","#c98a4b");
            O(1,"줄무늬 방울","stripe","#7fd6c4"); O(1,"반짝이 방울","glitter","#b48af0"); O(1,"털양말 장식","sock","#e0483e"); O(1,"꼬마 천사","angel","#fff6e0");
            V(1,"나무 벤치","bench","#a96f42"); V(1,"장작 더미","wood","#8b5e3c"); V(1,"꽃 화분","pots","#d0784a"); V(1,"나무 썰매","sled","#e0483e");
            V(1,"나무 울타리","fence","#a96f42"); V(1,"새집","birdh","#c76b5a"); V(1,"꼬마 눈사람","man","#7fd6c4"); V(1,"마을 표지판","sign","#a96f42");
            V(2,"알록달록 줄전구","bulb","#ffd23f"); V(2,"광장 등불","lamp","#ffe9b0"); V(2,"트리 꼬마전구","tlit","#6ad1ff"); V(2,"빨간 우체통","mail","#e0483e");
            V(2,"초록 리스","wreath","#3f8f6c"); V(2,"트리 아래 선물","gift","#e0483e"); V(2,"금빛 갈랜드","garland","#f2b93d"); V(2,"눈 등롱","snowlan","#ffd98a");
            O(2,"큰 크리스탈 방울","crystal","#bfe6ff"); V(2,"장식 깃발","flags","#7fd6c4");
            V(3,"첫 번째 오두막","h1","#c76b5a"); V(3,"두 번째 오두막","h2","#5f87c4"); V(3,"얼어붙은 분수","fountain","#bfe6ff"); V(3,"눈꽃 마을 아치","arch","#7fd6c4");
            V(3,"눈사람 가족","family","#e0483e"); V(3,"트리 꼭대기 별","topper","#ffd23f"); V(3,"큰 빨간 리본","ribbon","#e0483e"); V(3,"트리 눈 반짝이","tglit","#ffffff");
            V(4,"세 번째 오두막","h3","#58b7a0"); V(4,"오로라 트리 전구","aurora","#7fe0c4"); V(4,"눈꽃 축제","fly","#8fc3f0"); V(4,"황금 왕관 별","crown","#ffd23f"); V(4,"오로라 등불","alamp","#b48af0");
        }
        public static string Key(int r, int i) => r + "-" + i;
        public static int Index(int r, int i) { int n = 0; for (int k = 0; k < r; k++) n += R[k].Count; return n + i; }
    }

    public class MapDef
    {
        public string n, d; public float cm, rare, wz, mz, vd, wind;
        public int[] mile; public float iceR; public int iceL;
        public Func<float, float, float> sd, h;
        public Color gr1, gr2; public Color sn = Color.white;
        public bool peak; public int vb;
        public bool cliff;            // 층이 있는 맵 (낭떠러지는 사다리나 완만한 비탈로만 오르내림)
        public Vector3[] lad;         // 사다리 (x, z, 방향: 0 = 위아래로, 1 = 양옆으로)
        public Vector2 drop;          // 맵 밖이 낭떠러지일 때 (비탈 너비, 깊이)
        public Dictionary<string, Vector2> list;  // 붙일 물건 [개수, 크기]
        public bool ready = true;
        public bool down;             // 내리막에서 조금 빨라지는 맵 (맵 12부터)
        public Func<float, float, bool> noPlay; // 눈이 안 쌓이는 자리 (낚시 구멍, 썰매, 종 둘레)
        public Func<float, float, bool> avoid;  // 물건을 두지 않을 자리
    }

    public static class Maps
    {
        public static float rbox(float x, float z, float hx, float hz, float c)
        {
            float a = Mathf.Abs(x) - (hx - c), b = Mathf.Abs(z) - (hz - c);
            return new Vector2(Mathf.Max(a, 0), Mathf.Max(b, 0)).magnitude + Mathf.Min(Mathf.Max(a, b), 0) - c;
        }
        public static float road(float x, float z, float[,] p)
        {
            float d = 1e9f;
            for (int i = 1; i < p.GetLength(0); i++)
            {
                float ax = p[i - 1, 0], az = p[i - 1, 1], ra = p[i - 1, 2], bx = p[i, 0], bz = p[i, 1], rb = p[i, 2], dx = bx - ax, dz = bz - az;
                float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
                d = Mathf.Min(d, Hyp(x - ax - dx * t, z - az - dz * t) - Mathf.Lerp(ra, rb, t));
            }
            return d;
        }
        public static float Hyp(float a, float b) => Mathf.Sqrt(a * a + b * b);
        public static float smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static float hill(float x, float z, float a, float b, float h, float q) => h * Mathf.Exp(-((x - a) * (x - a) + (z - b) * (z - b)) / (2 * q * q));
        public static float flat(float x, float z) => smooth(B.CAMP + .8f, B.CAMP + 5, Hyp(x, z));

        static readonly float[,] PASS = { {10,22,5.4f},{-4,20.5f,5.4f},{-20,17,5.6f},{-22,4,5.4f},{-11,0,5.8f},{0,0,9.5f},{12,-1,5.8f},{22,-6,5.4f},{20,-18,5.6f},{6,-21,5.4f},{-11,-20,6.4f} };
        static readonly float[,] PEAK = { {0,0,12},{5,-12,13},{-5,-22,12.5f},{4,-32,11.5f},{0,-41,10} };
        static readonly float[] STEP5 = { -8.5f, -17.5f, -26.5f, -34f }; // 맵 5 계단 높이 (매번 새로 만들지 않게)
        public static readonly Vector2 TOP = new Vector2(0, -44.5f);

        static Dictionary<string, Vector2> L(params object[] a)
        {
            var d = new Dictionary<string, Vector2>();
            for (int i = 0; i < a.Length; i += 3) d[(string)a[i]] = new Vector2(Convert.ToSingle(a[i + 1]), Convert.ToSingle(a[i + 2]));
            return d;
        }

        public static readonly List<MapDef> MP = new List<MapDef>();

        static Maps()
        {
            MP.Add(new MapDef { n = "하얀 들판", d = "넓은 평지", cm = 1, rare = 1, wz = 0, mz = 1.5f, vd = 76, mile = new[] { 30, 40, 60, 120 },
                sd = (x, z) => rbox(x, z, 18.5f, 18.5f, 8), h = (x, z) => 0, gr1 = new Color(.17f, .30f, .09f), gr2 = new Color(.33f, .43f, .14f), vb = 0,
                list = L("tree",4,.9f,"bench",3,1,"sled",2,1,"sign",2,1,"bush",5,.8f,"mini",5,1,"stump",5,.9f,"gift",6,1,"shovel",4,1,"drift",11,1,"duck",5,1,"orn",10,1,"glv",7,1,"candy",10,1,"acorn",16,1,"cone",18,1) });
            MP.Add(new MapDef { n = "눈꽃 숲", d = "나무 사이를 다니며 치워요", cm = 2.2f, rare = 1.15f, wz = 0, mz = 1.32f, vd = 86, mile = new[] { 60, 90, 120, 230 }, iceR = .12f, iceL = 1,
                sd = (x, z) => rbox(x, z, 22, 19, 10), h = (x, z) => 0, gr1 = new Color(.13f, .23f, .09f), gr2 = new Color(.27f, .33f, .13f), sn = new Color(.95f, 1, 1), vb = 1,
                list = L("bush",7,.8f,"mini",4,1,"stump",4,.8f,"gift",6,1,"mush2",12,1,"drift",9,1,"orn",7,1,"mush",34,1,"acorn",18,1,"cone",16,1) });
            MP.Add(new MapDef { n = "눈 덮인 언덕", d = "오르막에서는 느려져요", cm = 4, rare = 1.3f, wz = 0, mz = 1.32f, vd = 90, mile = new[] { 100, 150, 200, 450 }, iceR = .2f, iceL = 2,
                sd = (x, z) => rbox(x, z, 21.5f, 21, 14),
                h = (x, z) => flat(x, z) * (hill(x, z, 12, -11, 3.6f, 5) + hill(x, z, -12, 8, 3.2f, 4.8f) + hill(x, z, -10, -13, 2.3f, 4.2f) + hill(x, z, 13, 12, 1.7f, 4)),
                gr1 = new Color(.19f, .33f, .10f), gr2 = new Color(.38f, .47f, .15f), sn = new Color(1, .965f, .955f), vb = 2,
                list = L("bloom",5,.8f,"bench",5,1,"sled",4,1,"sign",3,1,"bush",7,.8f,"mini",9,1,"gift",9,1,"drift",12,1,"duck",8,1,"orn",14,1,"candy",14,1,"glv",6,1,"cone",14,1) });
            MP.Add(new MapDef { n = "설산 입구", d = "좁고 추운 산길이에요", cm = 6.5f, rare = 1.5f, wz = 0, mz = 1.05f, vd = 96, mile = new[] { 180, 260, 360, 800 }, iceR = .28f, iceL = 3, wind = .5f,
                sd = (x, z) => road(x, z, PASS),
                h = (x, z) => flat(x, z) * (Mathf.Max(0, -z) * .06f + hill(x, z, 21, -11, 2.2f, 3.8f) + hill(x, z, -21, 10, 2.2f, 3.8f) + hill(x, z, -3, -21, 1.6f, 3.4f) + hill(x, z, -12, 18, 1.5f, 3.4f)),
                gr1 = new Color(.25f, .22f, .18f), gr2 = new Color(.38f, .35f, .30f), sn = new Color(.94f, .98f, 1), vb = 3,
                list = L("tree",8,.7f,"sign",2,1,"ice",12,.8f,"mini",6,1,"stump",6,.9f,"gift",8,1,"shovel",8,1,"drift",14,1,"glv",12,1,"candy",10,1,"cone",16,1,"acorn",10,1) });
            MP.Add(new MapDef { n = "오로라 설산", d = "산 아래에서 정상까지 올라가요", cm = 9, rare = 1.8f, wz = -19.5f, mz = .92f, vd = 100, mile = new[] { 250, 400, 550, 1300 }, iceR = .45f, iceL = 4, wind = .9f, peak = true,
                sd = (x, z) => road(x, z, PEAK),
                h = (x, z) => { float a = 0; foreach (var q in STEP5) a += 2.7f * smooth(0, 7.5f, q - z); return a; },
                gr1 = new Color(.22f, .25f, .31f), gr2 = new Color(.36f, .41f, .48f), sn = new Color(.96f, .95f, 1.02f), vb = 4,
                list = L("bloom",9,.8f,"ice",14,.9f,"mini",9,1,"gift",10,1,"drift",14,1,"star",26,1,"orn",14,1,"candy",8,1,"cone",10,1) });
            BuildSixToTen(); BuildElevenToFifteen(); BuildSixteenToTwenty();
        }
        static int ready = -1;
        public static int ReadyCount { get { if (ready < 0) { ready = 0; foreach (var m in MP) if (m.ready) ready++; } return ready; } }

        // ───────── 맵 6~10 ─────────
        static float St(float v, float w = .3f) => smooth(-w, w, v);                                        // 층이 올라가는 곳 (w가 작으면 낭떠러지)
        static float Rw(float x, float c, float k = 1.3f) => .3f + 3.2f * smooth(k + 1.3f, k, Mathf.Abs(x - c)); // x = c 근처만 완만한 비탈
        static float Smin(float a, float b, float k) { float h = Mathf.Clamp01(.5f + .5f * (b - a) / k); return b + (a - b) * h - k * h * (1 - h); }
        /// road와 같지만 이어지는 곳이 둥글다
        static float RoadS(float x, float z, float[,] p, float k)
        {
            float d = 1e9f;
            for (int i = 1; i < p.GetLength(0); i++)
            {
                float ax = p[i - 1, 0], az = p[i - 1, 1], ra = p[i - 1, 2], bx = p[i, 0], bz = p[i, 1], rb = p[i, 2], dx = bx - ax, dz = bz - az;
                float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
                d = Smin(d, Hyp(x - ax - dx * t, z - az - dz * t) - Mathf.Lerp(ra, rb, t), k);
            }
            return d;
        }
        static int[] ML(int t) => new[] { Mathf.RoundToInt(t * .12f), Mathf.RoundToInt(t * .16f), Mathf.RoundToInt(t * .24f), Mathf.RoundToInt(t * .48f) };
        static readonly float[,] RIDGE = { { 0, 0, 7.5f }, { 11, -5, 4.6f }, { 19, -14, 4.4f }, { 12, -23, 4.4f }, { 0, -27, 4.6f }, { -12, -23, 4.4f }, { -19, -14, 4.4f }, { -11, -5, 4.6f }, { 0, 0, 7.5f } };
        public static readonly Vector3 CAVE = new Vector3(-13, -27, 10);          // 동굴 가운데와 반지름
        public const float BRX = 9, BRZ0 = -18.6f, BRZ1 = -6.4f;                  // 흔들다리: x = ±9, z 범위
        public static bool OnBridge(float x, float z) => Mathf.Abs(Mathf.Abs(x) - BRX) < 1.6f && z < BRZ1 && z > BRZ0;

        static void BuildSixToTen()
        {
            MP.Add(new MapDef { n = "사다리 언덕", d = "사다리와 왼쪽 비탈로 층을 오르내려요", cm = 10, rare = 1.85f, wz = -6, mz = 1.22f, vd = 96, mile = ML(3500), iceR = .25f, iceL = 2,
                sd = (x, z) => rbox(x, z + 6, 23, 23, 10),
                h = (x, z) => 1.8f * (St(-z - 8, Rw(x, -15)) + St(-z - 18)) + 1.8f * St(x - 13) * (1 - St(-z - 8)),
                cliff = true, lad = new[] { new Vector3(-4, -8, 0), new Vector3(11, -8, 0), new Vector3(-13, -18, 0), new Vector3(4, -18, 0), new Vector3(13, 5, 1) },
                gr1 = new Color(.19f, .33f, .10f), gr2 = new Color(.37f, .46f, .16f), sn = new Color(.97f, .98f, 1), vb = 2,
                list = L("tree",5,.8f,"bush",6,.8f,"mini",5,1,"stump",5,.9f,"gift",6,1,"drift",12,1,"orn",10,1,"candy",10,1,"cone",16,1,"acorn",14,1) });
            MP.Add(new MapDef { n = "흔들다리 골짜기", d = "낭떠러지 위 출렁다리 두 개를 건너요", cm = 11, rare = 1.9f, wz = -7, mz = 1.3f, vd = 96, mile = ML(5000), iceR = .25f, iceL = 2, wind = .7f,
                sd = (x, z) => Mathf.Min(rbox(x, z - 4, 20, 11, 5), Mathf.Min(rbox(x, z + 24, 20, 6, 4), rbox(Mathf.Abs(x) - BRX, z + 12.5f, 1.25f, 6.6f, .2f))),
                h = (x, z) => OnBridge(x, z) ? -.6f * Mathf.Sin(Mathf.PI * (z - BRZ0) / (BRZ1 - BRZ0)) : 0,
                drop = new Vector2(1.2f, 15), gr1 = new Color(.30f, .28f, .20f), gr2 = new Color(.42f, .40f, .28f), sn = new Color(.95f, .98f, 1), vb = 3,
                list = L("sign",2,1,"mini",4,1,"gift",6,1,"drift",10,1,"glv",10,1,"candy",10,1,"cone",18,1,"acorn",14,1,"duck",6,1) });
            MP.Add(new MapDef { n = "수정 고드름 동굴", d = "어두운 동굴에서 가만히 서면 천장이 보여요", cm = 12, rare = 1.95f, wz = -8, mz = 1.28f, vd = 96, mile = ML(6500), iceR = .26f, iceL = 2,
                sd = (x, z) => Mathf.Min(rbox(x, z - 4, 18, 11, 6), Mathf.Min(Hyp(x - CAVE.x, z - CAVE.y) - CAVE.z, rbox(x - CAVE.x, z + 12, 2, 5.8f, .3f))),
                h = (x, z) => 0, gr1 = new Color(.17f, .20f, .33f), gr2 = new Color(.30f, .30f, .46f), sn = new Color(.94f, .94f, 1.06f), vb = 4,
                list = L("ice",16,.8f,"star",18,1,"orn",12,1,"mini",4,1,"gift",6,1,"drift",8,1,"cone",12,1) });
            MP.Add(new MapDef { n = "얼음 폭포", d = "맨 위에 가만히 서면 높은 폭포가 보여요", cm = 13, rare = 2, wz = -5, mz = 1.25f, vd = 96, mile = ML(8000), iceR = .5f, iceL = 3,
                sd = (x, z) => rbox(x, z + 5, 22, 21, 9), h = (x, z) => 1.6f * St(-z - 6, Rw(x, 12)) + 1.6f * St(-z - 15, Rw(x, -10)),
                cliff = true, lad = new[] { new Vector3(-6, -6, 0), new Vector3(2, -15, 0), new Vector3(14, -15, 0) },
                gr1 = new Color(.27f, .36f, .42f), gr2 = new Color(.40f, .50f, .56f), sn = new Color(.95f, .99f, 1.02f), vb = 4,
                list = L("ice",20,.9f,"rock",8,.7f,"mini",6,1,"gift",8,1,"shovel",6,1,"drift",12,1,"glv",10,1,"candy",10,1) });
            MP.Add(new MapDef { n = "눈보라 능선", d = "양쪽이 낭떠러지! 돌풍이 눈덩이를 밀어요", cm = 14, rare = 2.05f, wz = -12, mz = 1.2f, vd = 96, mile = ML(10000), iceR = .35f, iceL = 3, wind = 1.4f,
                sd = (x, z) => RoadS(x, z, RIDGE, 2), h = (x, z) => flat(x, z) * Mathf.Max(0, -z) * .09f,
                drop = new Vector2(5, 10), gr1 = new Color(.25f, .22f, .18f), gr2 = new Color(.38f, .35f, .30f), sn = new Color(.94f, .97f, 1), vb = 3,
                list = L("rock",10,.6f,"sign",3,1,"gift",8,1,"shovel",8,1,"drift",14,1,"glv",12,1,"cone",14,1,"star",10,1) });
        }

        // ───────── 맵 11~15 (정상에 올랐다가 산 반대편으로 내려간다) ─────────
        public static readonly Vector2 WISH = new Vector2(3.4f, -19.2f);          // 맵 11 소원 종
        public static readonly Vector3 LAKE = new Vector3(0, -14, 9);             // 맵 13 얼음판 가운데와 반지름
        public static readonly Vector2 HOLE = new Vector2(5, -11), SEAT = new Vector2(3.75f, -10.45f), FISHC = new Vector2(4.5f, -10.8f); // 낚시 구멍, 의자, 둘의 가운데
        public static readonly Vector2[] DEN = { new Vector2(-20.6f, -14), new Vector2(20.6f, -9), new Vector2(3, -24.7f) }; // 맵 15 곰 굴 (입구는 +z 쪽)
        static readonly Vector2[] SLW = { new Vector2(-4.5f, -36.5f), new Vector2(-2, -32.5f), new Vector2(8, -25), new Vector2(-6, -17), new Vector2(8, -9.5f), new Vector2(0, 0) };
        static readonly float[,] SLROAD = { { 0, 0, 8.6f }, { 8, -9.5f, 7.6f }, { -6, -17, 7.6f }, { 8, -25, 7.6f }, { -3, -33, 7.6f } };
        /// 울타리를 두를 때 쓰는, 모서리가 둥근 썰매길 모양
        public static float SlSoft(float x, float z) => RoadS(x, z, SLROAD, 1.6f);
        static List<Vector3> slp; static float slEnd;
        /// 썰매길 점들 (x, z, 출발점에서 잰 거리)
        static List<Vector3> SlPath()
        {
            if (slp != null) return slp;
            var L = new List<Vector3>(); float len = 0; int n = SLW.Length; Vector2 o = SLW[0];
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = SLW[Mathf.Max(0, i - 1)], p1 = SLW[i], p2 = SLW[i + 1], p3 = SLW[Mathf.Min(n - 1, i + 2)];
                for (int k = 0; k < 20; k++)
                {
                    float t = k / 20f, t2 = t * t, t3 = t2 * t;
                    var v = .5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3);
                    len += (v - o).magnitude; o = v; L.Add(new Vector3(v.x, v.y, len));
                }
            }
            slEnd = len; foreach (var q in L) if (Hyp(q.x, q.y) < B.CAMP + 1.8f) { slEnd = q.z; break; }
            return slp = L;
        }
        public static float SlEnd { get { SlPath(); return slEnd; } }
        /// 출발점에서 s미터 내려온 자리와 가는 방향
        public static void SlAt(float s, out Vector2 p, out Vector2 dir)
        {
            var L = SlPath(); int i = 1; while (i < L.Count - 1 && L[i].z < s) i++;
            Vector3 a = L[i - 1], b = L[i]; float u = Mathf.Clamp01((s - a.z) / Mathf.Max(1e-4f, b.z - a.z));
            p = new Vector2(Mathf.Lerp(a.x, b.x, u), Mathf.Lerp(a.y, b.y, u)); dir = new Vector2(b.x - a.x, b.y - a.y).normalized;
        }
        static Vector2 slHome; static bool slHomeOn;
        public static Vector2 SlHome { get { if (!slHomeOn) { SlAt(1.4f, out slHome, out _); slHomeOn = true; } return slHome; } }
        static bool NearSl(float x, float z, float r) { if (Hyp(x - SlHome.x, z - SlHome.y) < 3) return true; foreach (var q in SlPath()) if (Hyp(x - q.x, z - q.y) < r) return true; return false; }
        /// 굴 뒤쪽은 울타리까지 바위로 막혀 있다 (뒤로 돌아가는 좁은 틈에 눈덩이가 끼지 않게)
        static float DenW(float x, float z) => Mathf.Min(Hyp(Mathf.Max(0, DEN[0].x - x) > 0 ? 0 : x - DEN[0].x, z - DEN[0].y), Mathf.Min(Hyp(Mathf.Min(0, x - DEN[1].x), z - DEN[1].y), Hyp(x - DEN[2].x, Mathf.Max(0, z - DEN[2].y))));
        public static float DenD(float x, float z) { float d = 1e9f; foreach (var q in DEN) d = Mathf.Min(d, Hyp(x - q.x, z - q.y)); return d; }

        static void BuildElevenToFifteen()
        {
            MP.Add(new MapDef { n = "별빛 산 정상", d = "구름 위 꼭대기! 소원 종을 울려 보세요", cm = 15, rare = 2.1f, wz = -3, mz = 1.3f, vd = 96, mile = ML(12000), iceR = .45f, iceL = 4, wind = .5f,
                sd = (x, z) => Hyp(x, z + 3) - 20 - Mathf.Sin(Mathf.Atan2(x, z + 3) * 5) * 1.2f,
                h = (x, z) => 1.5f * St(-z - 7, Rw(x, 0)) + 1.5f * St(-z - 14, Rw(x, 7)),
                cliff = true, lad = new[] { new Vector3(-9, -7, 0), new Vector3(9, -7, 0), new Vector3(-6, -14, 0) }, drop = new Vector2(3, 14),
                noPlay = (x, z) => Hyp(x - WISH.x, z - WISH.y) < 1.25f, avoid = (x, z) => Hyp(x - WISH.x, z - WISH.y) < 3,
                gr1 = new Color(.22f, .25f, .31f), gr2 = new Color(.36f, .41f, .48f), sn = new Color(.97f, .94f, 1.06f), vb = 4,
                list = L("star",30,1,"ice",12,.9f,"bloom",6,.8f,"mini",8,1,"gift",10,1,"orn",14,1,"drift",10,1) });
            MP.Add(new MapDef { n = "산사태 비탈", d = "산사태가 나면 눈이 다시 쌓여요", cm = 16, rare = 2.15f, wz = -6, mz = 1.2f, vd = 98, mile = ML(14000), iceR = .35f, iceL = 3, down = true,
                sd = (x, z) => rbox(x, z + 6, 24, 22, 8), h = (x, z) => flat(x, z) * Mathf.Max(0, -z) * .08f + 1.6f * St(-z - 14, Rw(x, 0)),
                cliff = true, lad = new[] { new Vector3(-14, -14, 0), new Vector3(13, -14, 0) },
                gr1 = new Color(.27f, .27f, .19f), gr2 = new Color(.42f, .41f, .30f), sn = new Color(.96f, .98f, 1), vb = 3,
                list = L("tree",6,.8f,"rock",8,.7f,"stump",8,.9f,"sled",3,1,"gift",8,1,"shovel",8,1,"drift",18,1,"cone",16,1,"acorn",12,1) });
            MP.Add(new MapDef { n = "얼어붙은 호수", d = "미끄러운 얼음판! 의자에 앉아 낚시도 해요", cm = 17, rare = 2.2f, wz = -5, mz = 1.22f, vd = 98, mile = ML(16000), iceR = .3f, iceL = 3, down = true,
                sd = (x, z) => rbox(x, z + 5, 23, 22, 10),
                h = (x, z) => flat(x, z) * (hill(x, z, -18, -2, 2.4f, 4) + hill(x, z, 17, -20, 2.8f, 4.5f) + hill(x, z, -16, -24, 2, 4) + hill(x, z, 16, 6, 1.8f, 3.5f)) * smooth(LAKE.z - .5f, LAKE.z + 3, Hyp(x - LAKE.x, z - LAKE.y)),
                noPlay = (x, z) => Hyp(x - FISHC.x, z - FISHC.y) < 1.7f, avoid = (x, z) => Hyp(x - FISHC.x, z - FISHC.y) < 3.2f,
                gr1 = new Color(.20f, .31f, .17f), gr2 = new Color(.36f, .45f, .24f), sn = new Color(.94f, .99f, 1.03f), vb = 0,
                list = L("ice",10,.8f,"sled",4,1,"bench",3,1,"sign",3,1,"mini",8,1,"duck",12,1,"gift",8,1,"drift",10,1,"glv",10,1,"candy",10,1) });
            MP.Add(new MapDef { n = "썰매 내리막", d = "꼭대기에서 썰매를 타고 내려와요", cm = 18, rare = 2.25f, wz = -15, mz = 1.15f, vd = 98, mile = ML(18000), iceR = .35f, iceL = 3, down = true,
                sd = (x, z) => RoadS(x, z, SLROAD, .01f), h = (x, z) => flat(x, z) * Mathf.Max(0, -z) * .13f + 1.2f * St(-z - 13, 2.5f) + 1.2f * St(-z - 24, 2.5f),
                drop = new Vector2(6, 5), noPlay = (x, z) => Hyp(x - SlHome.x, z - SlHome.y) < 1.5f, avoid = (x, z) => NearSl(x, z, 1.5f),
                gr1 = new Color(.25f, .24f, .18f), gr2 = new Color(.40f, .38f, .29f), sn = new Color(.96f, .98f, 1), vb = 3,
                list = L("sled",6,1,"sign",5,1,"mini",6,1,"gift",8,1,"drift",12,1,"candy",14,1,"orn",12,1,"cone",12,1) });
            MP.Add(new MapDef { n = "북극곰 골짜기", d = "낮에는 엄마 곰 조심! 밤에는 살금살금 보물 찾기", cm = 19, rare = 2.3f, wz = -6, mz = 1.24f, vd = 98, mile = ML(20000), iceR = .4f, iceL = 3, down = true,
                sd = (x, z) => Mathf.Max(rbox(x, z + 6, 23, 21, 10), 2.2f - DenW(x, z)),
                h = (x, z) => flat(x, z) * (hill(x, z, -11, 2, 2, 4) + hill(x, z, 9, -20, 2.4f, 4.5f) + hill(x, z, -6, -18, 1.8f, 3.5f) + hill(x, z, 12, 6, 1.6f, 3.5f)),
                avoid = (x, z) => { foreach (var q in DEN) if (Hyp(x - q.x, z - q.y - 2.4f) < 3.2f) return true; return false; },
                gr1 = new Color(.17f, .29f, .14f), gr2 = new Color(.32f, .41f, .19f), sn = new Color(.95f, .99f, 1), vb = 1,
                list = L("rock",8,.7f,"tree",5,.8f,"stump",6,.9f,"gift",8,1,"shovel",6,1,"drift",12,1,"mush",20,1,"mush2",8,1,"acorn",14,1) });
        }
        // ───────── 맵 16~20 ─────────
        public static readonly Vector3[] SPR = { new Vector3(-12, -12, 3), new Vector3(11, -17, 3.4f), new Vector3(-1, -25, 2.6f) }; // 온천 (x, z, 반지름)
        public static readonly Vector2 OWL = new Vector2(9, 8.5f);               // 부엉이가 사는 큰 자작나무
        public const float RAIL = -13;                                          // 기찻길이 지나는 z
        public static readonly Vector2[] HOUSE = { new Vector2(-15, -8), new Vector2(15, -8), new Vector2(-7, -22), new Vector2(7, -22), new Vector2(-18, -22), new Vector2(18, -22) };
        public static readonly Vector2 TREE20 = new Vector2(-5.5f, -12);            // 마을 광장의 큰 트리
        public static Vector2 Door(int i) => new Vector2(HOUSE[i].x, HOUSE[i].y + 3);
        static float SprD(float x, float z) { float d = 1e9f; foreach (var q in SPR) d = Mathf.Min(d, Hyp(x - q.x, z - q.y) - q.z); return d; }
        static float TownHole(float x, float z) { float d = Hyp(x - TREE20.x, z - TREE20.y) - 1.3f; foreach (var q in HOUSE) d = Mathf.Min(d, rbox(x - q.x, z - q.y, 3.2f, 2.6f, .4f)); return Mathf.Min(d, rbox(Mathf.Abs(x) - 20.8f, z + 24.4f, 6, 5, .4f)); } // 구석 집 뒤 좁은 틈은 막는다 (큰 눈덩이가 끼지 않게)
        public static float TownRim(float x, float z) => rbox(x, z + 5, 24, 22, 8);

        static void BuildSixteenToTwenty()
        {
            MP.Add(new MapDef { n = "온천 계곡", d = "따뜻한 온천에 풍덩! 눈덩이는 녹으니 조심해요", cm = 20, rare = 2.35f, wz = -5, mz = 1.2f, vd = 98, mile = ML(23000), iceR = .4f, iceL = 3, down = true,
                sd = (x, z) => Smin(rbox(x, z + 5, 23, 21, 9), Hyp(x + 1, z + 25) - 4.6f, 1.6f), h = (x, z) => 1.5f * St(-z - 8, Rw(x, -19)) + 1.5f * St(-z - 21, Rw(x, 17)),
                cliff = true, lad = new[] { new Vector3(-6, -8, 0), new Vector3(15, -8, 0), new Vector3(3, -21, 0), new Vector3(-14, -21, 0) },
                noPlay = (x, z) => SprD(x, z) < 0, avoid = (x, z) => SprD(x, z) < 1.2f,
                gr1 = new Color(.30f, .32f, .22f), gr2 = new Color(.45f, .45f, .32f), sn = new Color(1, .98f, .97f), vb = 2,
                list = L("rock",10,.7f,"bush",6,.8f,"mini",6,1,"duck",14,1,"gift",8,1,"drift",10,1,"orn",10,1,"candy",10,1) });
            MP.Add(new MapDef { n = "자작나무 숲", d = "사슴과 다람쥐, 부엉이가 사는 하얀 숲이에요", cm = 21, rare = 2.4f, wz = -3, mz = 1.22f, vd = 98, mile = ML(26000), iceR = .45f, iceL = 4, down = true,
                sd = (x, z) => rbox(x, z + 3, 22, 22, 9),
                h = (x, z) => flat(x, z) * (hill(x, z, -13, -12, 2.5f, 4.5f) + hill(x, z, 12, -4, 2.2f, 4) + hill(x, z, 4, -20, 2.8f, 5) + hill(x, z, -15, 10, 1.6f, 3.5f)),
                noPlay = (x, z) => Hyp(x - OWL.x, z - OWL.y) < .6f, avoid = (x, z) => Hyp(x - OWL.x, z - OWL.y) < 2.6f,
                gr1 = new Color(.22f, .30f, .14f), gr2 = new Color(.38f, .44f, .20f), sn = new Color(.97f, .99f, .98f), vb = 1,
                list = L("birch",14,.85f,"stump",8,.9f,"bush",6,.8f,"mush",24,1,"mush2",10,1,"gift",6,1,"drift",10,1,"acorn",16,1,"cone",16,1) });
            MP.Add(new MapDef { n = "산기슭 목장", d = "양들이 메에~ 강아지에게 간식을 주면 친구가 돼요", cm = 22, rare = 2.45f, wz = -4, mz = 1.2f, vd = 98, mile = ML(29000), iceR = .45f, iceL = 4, down = true,
                sd = (x, z) => rbox(x, z + 4, 23, 21, 9), h = (x, z) => flat(x, z) * (hill(x, z, -12, 2, 1.8f, 4) + hill(x, z, 13, -6, 2, 4)) + 1.4f * St(-z - 16, Rw(x, -6)),
                cliff = true, lad = new[] { new Vector3(10, -16, 0), new Vector3(-18, -16, 0) },
                gr1 = new Color(.24f, .36f, .12f), gr2 = new Color(.40f, .50f, .18f), sn = new Color(.98f, .99f, 1), vb = 0,
                list = L("bench",3,1,"sled",3,1,"stump",6,.9f,"gift",8,1,"shovel",6,1,"drift",12,1,"glv",10,1,"acorn",12,1,"candy",10,1) });
            MP.Add(new MapDef { n = "기찻길 마을 어귀", d = "기찻길 눈을 치우면 기차가 다시 달려요", cm = 24, rare = 2.5f, wz = -4, mz = 1.22f, vd = 98, mile = ML(32000), iceR = .5f, iceL = 4, down = true,
                sd = (x, z) => rbox(x, z + 4, 23, 20, 9), h = (x, z) => 1.2f * St(-z - 19, Rw(x, 0)),
                cliff = true, lad = new[] { new Vector3(-14, -19, 0), new Vector3(14, -19, 0) }, avoid = (x, z) => Mathf.Abs(z - RAIL) < 2.8f,
                gr1 = new Color(.28f, .32f, .20f), gr2 = new Color(.44f, .46f, .28f), sn = new Color(.98f, .98f, 1), vb = 2,
                list = L("sign",4,1,"bench",4,1,"mini",6,1,"gift",8,1,"shovel",6,1,"drift",12,1,"candy",12,1,"orn",12,1,"duck",8,1) });
            MP.Add(new MapDef { n = "포근한 겨울마을", d = "마지막 마을이에요. 다 치우면 다 같이 사진을 찍어요", cm = 26, rare = 2.55f, wz = -5, mz = 1.18f, vd = 98, mile = ML(40000), iceR = .5f, iceL = 4, down = true,
                sd = (x, z) => Mathf.Max(rbox(x, z + 5, 24, 22, 8), -TownHole(x, z)), h = (x, z) => 1.4f * St(-z - 16, Rw(x, 0, 2.6f)),
                cliff = true, lad = new[] { new Vector3(-20, -16, 0), new Vector3(20, -16, 0), new Vector3(-11, -16, 0), new Vector3(11, -16, 0) },
                avoid = (x, z) => { foreach (var q in HOUSE) if (Hyp(x - q.x, z - q.y - 3.4f) < 1.8f) return true; return false; },
                gr1 = new Color(.36f, .33f, .30f), gr2 = new Color(.50f, .47f, .42f), sn = new Color(1, .99f, .98f), vb = 0,
                list = L("bench",6,1,"sled",4,1,"sign",4,1,"tree",4,.8f,"mini",10,1,"gift",12,1,"drift",12,1,"orn",16,1,"candy",14,1,"duck",8,1) });
        }
    }

    public static class Tut
    {
        public static readonly string[,] T = {
            {"모닥불 앞에서 출발!","W A S D나 방향키로 움직여 보세요"},
            {"눈덩이를 굴려요","눈밭에서 E를 한 번 누르고 움직이면 커져요. 다시 누르면 놓아요"},
            {"뭐든지 붙여 봐요","솔방울처럼 작은 것부터 5개! 큰 물건은 눈덩이가 커지면 붙어요"},
            {"이제 뻥! 차세요","오래 굴릴수록 수집품이 많이 나와요. 스페이스바로 차면 붙은 돈이 쏟아져요"},
            {"모닥불 광장으로 와요","눈덩이는 밖에 두고 들어와요. 모은 장식이 이 광장에 놓여요"},
            {"상점에서 첫 장비를 사요","장갑을 사면 눈덩이가 더 빨리 커져요"},
            {"눈을 100% 치워요","굴리고 붙이고 뻥! 다 치우고 남은 눈덩이까지 차면 끝이에요"}};
        public static string Mob(string s) => s.Replace("W A S D나 방향키로 움직여 보세요", "화면을 꾹 누른 채 끌면 걸어요. 두 번 톡 하고 끌면 달려요")
            .Replace("눈밭에서 E를 한 번 누르고 움직이면 커져요. 다시 누르면 놓아요", "눈 위를 걸으면 저절로 굴려요. 반대로 끌면 놓아요")
            .Replace("스페이스바로 차면", "KICK을 누르면");
    }
}
