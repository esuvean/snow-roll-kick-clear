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
        public Dictionary<string, Vector2> list;  // 붙일 물건 [개수, 크기]
        public bool ready = true;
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
        public static readonly Vector2 TOP = new Vector2(0, -44.5f);

        static Dictionary<string, Vector2> L(params object[] a)
        {
            var d = new Dictionary<string, Vector2>();
            for (int i = 0; i < a.Length; i += 3) d[(string)a[i]] = new Vector2(Convert.ToSingle(a[i + 1]), Convert.ToSingle(a[i + 2]));
            return d;
        }

        public static readonly List<MapDef> MP = new List<MapDef>();
        static readonly string[] LATER = { "사다리 언덕","흔들다리 골짜기","수정 고드름 동굴","얼음 폭포","눈보라 능선","별빛 산 정상","산사태 비탈","얼어붙은 호수","썰매 내리막","북극곰 골짜기","온천 계곡","자작나무 숲","산기슭 목장","기찻길 마을 어귀","포근한 겨울마을" };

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
                h = (x, z) => { float a = 0; foreach (var q in new[] { -8.5f, -17.5f, -26.5f, -34f }) a += 2.7f * smooth(0, 7.5f, q - z); return a; },
                gr1 = new Color(.22f, .25f, .31f), gr2 = new Color(.36f, .41f, .48f), sn = new Color(.96f, .95f, 1.02f), vb = 4,
                list = L("bloom",9,.8f,"ice",14,.9f,"mini",9,1,"gift",10,1,"drift",14,1,"star",26,1,"orn",14,1,"candy",8,1,"cone",10,1) });
            for (int i = 0; i < LATER.Length; i++)
                MP.Add(new MapDef { n = LATER[i], d = "다음 업데이트에서 열려요", ready = false, mile = new[] { 0, 0, 0, 0 }, sd = (x, z) => rbox(x, z, 18, 18, 8), h = (x, z) => 0, cm = 10, rare = 1.9f, vb = 1 });
        }
        public static int ReadyCount { get { int n = 0; foreach (var m in MP) if (m.ready) n++; return n; } }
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
