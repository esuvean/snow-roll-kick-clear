// UI 아이콘. 게임 모델로 뽑은 아이콘 모음이 먼저고, 없으면 코드로 그린 그림을 써요
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public class Paint
    {
        public readonly int S; readonly Color[] px;
        public Paint(int size = 96) { S = size; px = new Color[S * S]; }
        float sc => S / 64f;
        void Blend(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= S || y >= S || a <= 0) return;
            int i = y * S + x; var d = px[i]; float oa = a * c.a, na = oa + d.a * (1 - oa);
            if (na <= 0) return;
            px[i] = new Color((c.r * oa + d.r * d.a * (1 - oa)) / na, (c.g * oa + d.g * d.a * (1 - oa)) / na, (c.b * oa + d.b * d.a * (1 - oa)) / na, na);
        }
        // 좌표는 64x64 기준, y는 위가 0 (그림 그리듯이)
        delegate float SDF(float x, float y);
        void Shape(SDF f, Color c, float x0, float y0, float x1, float y1, bool erase = false)
        {
            int a = Mathf.Max(0, Mathf.FloorToInt(x0 * sc) - 2), b = Mathf.Min(S - 1, Mathf.CeilToInt(x1 * sc) + 2);
            int cc = Mathf.Max(0, Mathf.FloorToInt(y0 * sc) - 2), dd = Mathf.Min(S - 1, Mathf.CeilToInt(y1 * sc) + 2);
            for (int py = cc; py <= dd; py++) for (int pxx = a; pxx <= b; pxx++)
                {
                    float d = f((pxx + .5f) / sc, (py + .5f) / sc) * sc, cov = Mathf.Clamp01(.5f - d);
                    int yy = S - 1 - py;
                    if (erase) { int i = yy * S + pxx; var o = px[i]; o.a *= 1 - cov; px[i] = o; }
                    else Blend(pxx, yy, c, cov);
                }
        }
        public Paint Circle(float x, float y, float r, Color c) { Shape((a, b) => Mathf.Sqrt((a - x) * (a - x) + (b - y) * (b - y)) - r, c, x - r, y - r, x + r, y + r); return this; }
        public Paint Erase(float x, float y, float r) { Shape((a, b) => Mathf.Sqrt((a - x) * (a - x) + (b - y) * (b - y)) - r, Color.clear, x - r, y - r, x + r, y + r, true); return this; }
        public Paint Ring(float x, float y, float r, float w, Color c) { Shape((a, b) => Mathf.Abs(Mathf.Sqrt((a - x) * (a - x) + (b - y) * (b - y)) - r) - w / 2, c, x - r - w, y - r - w, x + r + w, y + r + w); return this; }
        public Paint RRect(float x0, float y0, float x1, float y1, float r, Color c)
        {
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hx = (x1 - x0) / 2 - r, hy = (y1 - y0) / 2 - r;
            Shape((a, b) => { float qx = Mathf.Abs(a - cx) - hx, qy = Mathf.Abs(b - cy) - hy; return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r; }, c, x0, y0, x1, y1); return this;
        }
        public Paint Line(float ax, float ay, float bx, float by, float w, Color c)
        {
            Shape((x, y) => { float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)); float ex = x - ax - dx * t, ey = y - ay - dy * t; return Mathf.Sqrt(ex * ex + ey * ey) - w / 2; }, c, Mathf.Min(ax, bx) - w, Mathf.Min(ay, by) - w, Mathf.Max(ax, bx) + w, Mathf.Max(ay, by) + w); return this;
        }
        public Paint Poly(Color c, params Vector2[] p)
        {
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; foreach (var v in p) { x0 = Mathf.Min(x0, v.x); y0 = Mathf.Min(y0, v.y); x1 = Mathf.Max(x1, v.x); y1 = Mathf.Max(y1, v.y); }
            Shape((x, y) =>
            {
                float d = 1e9f; bool inside = false;
                for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                {
                    var a = p[j]; var b = p[i]; float dx = b.x - a.x, dy = b.y - a.y, t = Mathf.Clamp01(((x - a.x) * dx + (y - a.y) * dy) / (dx * dx + dy * dy));
                    float ex = x - a.x - dx * t, ey = y - a.y - dy * t; d = Mathf.Min(d, Mathf.Sqrt(ex * ex + ey * ey));
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                }
                return inside ? -d : d;
            }, c, x0, y0, x1, y1); return this;
        }
        public Paint Star(float x, float y, float R, Color c, float k = .48f)
        {
            var p = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5 - Mathf.PI / 2, q = i % 2 == 1 ? R * k : R; p[i] = new Vector2(x + Mathf.Cos(a) * q, y + Mathf.Sin(a) * q); }
            return Poly(c, p);
        }
        public Sprite Sprite()
        {
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply();
            return UnityEngine.Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(.5f, .5f), 100);
        }
    }

    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Color H(string h) => Pal.H(h);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        // 아이콘 모음 그림(Resources/SnowKickUI/icons)에 들어 있는 순서. 한 칸 128, 한 줄에 8개
        const string SHEET = "ball ball_0 ball_1 ball_2 ball_3 ball_4 ball_5 boot capsule check cloud clover coin duck fire flag glove lock magnet map menu moon o_acorn o_angel o_bell o_bow o_cane o_cone o_cookie o_crystal o_flake o_glitter o_heart o_sock o_star o_stripe q shoe shop snow sound storm sun tree v_alamp v_arch v_aurora v_bench v_birdh v_bulb v_crown v_family v_fence v_flags v_fly v_fountain v_garland v_gift v_h1 v_h2 v_h3 v_lamp v_mail v_man v_pots v_ribbon v_sign v_sled v_snowlan v_tglit v_tlit v_topper v_wood v_wreath x";
        static Dictionary<string, int> at; static Texture2D sheet; static bool sheetTried;
        static Sprite FromSheet(string k)
        {
            if (!sheetTried) { sheetTried = true; sheet = Resources.Load<Texture2D>("SnowKickUI/icons"); at = new Dictionary<string, int>(); var n = SHEET.Split(' '); for (int i = 0; i < n.Length; i++) at[n[i]] = i; }
            if (sheet == null || !at.TryGetValue(k, out var q)) return null;
            float c = sheet.width / 8f; return Sprite.Create(sheet, new Rect(q % 8 * c, sheet.height - (q / 8 + 1) * c, c, c), new Vector2(.5f, .5f), 100);
        }
        public static Sprite Get(string k)
        {
            if (cache.TryGetValue(k, out var s) && s) return s;
            s = FromSheet(k); if (s != null) { cache[k] = s; return s; } // 게임 모델로 뽑은 3D 아이콘이 있으면 그걸 쓴다
            var p = new Paint();
            switch (k)
            {
                case "menu": foreach (var y in new[] { 20f, 32, 44 }) p.Line(16, y, 48, y, 7, H("#8a6a48")); break;
                case "tree":
                    p.RRect(28.5f, 46, 35.5f, 58, 2, H("#8d5b3b"));
                    p.Poly(H("#3f8f6c"), V(32, 8), V(48, 30), V(16, 30)); p.Poly(H("#4ba07a"), V(32, 18), V(51, 42), V(13, 42)); p.Poly(H("#3f8f6c"), V(32, 28), V(54, 50), V(10, 50));
                    p.Circle(24, 36, 3, H("#ff6f61")).Circle(38, 30, 3, H("#6ad1ff")).Circle(40, 44, 3, H("#ffd23f")).Circle(25, 46, 2.6f, H("#ffd23f")).Star(32, 9, 6, H("#ffd23f")); break;
                case "map":
                    p.Poly(H("#5a7090"), V(8, 16), V(23, 10), V(41, 16), V(56, 10), V(56, 48), V(41, 54), V(23, 48), V(8, 54));
                    p.Poly(H("#e2ecf8"), V(11.5f, 18.5f), V(23, 14), V(41, 20), V(52.5f, 14.5f), V(52.5f, 45.5f), V(41, 50), V(23, 44), V(11.5f, 50.5f));
                    p.Line(23, 14, 23, 44, 3, H("#9db0c9")).Line(41, 20, 41, 50, 3, H("#9db0c9"));
                    p.Circle(33, 30, 6, H("#e2762b")).Circle(33, 30, 2.4f, Color.white); break;
                case "coin": p.Circle(32, 32, 26, H("#d9931c")).Circle(32, 31, 22, H("#ffcf45")).Star(32, 31, 11, H("#f0a82a")).Circle(23, 22, 4, new Color(1, 1, 1, .6f)); break;
                case "clock": p.Circle(32, 32, 25, H("#8a6a48")).Circle(32, 32, 20, Color.white).Line(32, 32, 32, 18, 4.5f, H("#8a6a48")).Line(32, 32, 41, 32, 4.5f, H("#e2762b")); break;
                case "sun": for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; p.Line(32 + Mathf.Cos(a) * 18, 32 + Mathf.Sin(a) * 18, 32 + Mathf.Cos(a) * 26, 32 + Mathf.Sin(a) * 26, 5, H("#f2a52c")); } p.Circle(32, 32, 13, H("#ffc845")); break;
                case "cloud": p.Circle(24, 36, 11, H("#aebcd0")).Circle(37, 29, 14, H("#bccadb")).RRect(12, 34, 52, 48, 7, H("#bccadb")); break;
                case "snow": for (int i = 0; i < 3; i++) { float a = i * Mathf.PI / 3 + Mathf.PI / 2; p.Line(32 - Mathf.Cos(a) * 22, 32 - Mathf.Sin(a) * 22, 32 + Mathf.Cos(a) * 22, 32 + Mathf.Sin(a) * 22, 5, H("#5fb0e4")); } p.Circle(32, 32, 5, H("#5fb0e4")); break;
                case "storm": p.Circle(24, 26, 10, H("#8fa1b8")).Circle(37, 21, 13, H("#9fb1c7")).RRect(12, 24, 52, 38, 6, H("#9fb1c7")); p.Line(20, 44, 16, 56, 4, H("#5fb0e4")).Line(32, 43, 28, 57, 4, H("#5fb0e4")).Line(44, 44, 40, 56, 4, H("#5fb0e4")); break;
                case "moon": p.Circle(32, 32, 20, H("#f3c65a")).Erase(42, 24, 17); break;
                case "x": p.Line(20, 20, 44, 44, 7, Color.white).Line(44, 20, 20, 44, 7, Color.white); break;
                case "orn": p.RRect(26, 6, 38, 16, 3, H("#e8c66a")).Circle(32, 37, 22, Color.white).Circle(24, 29, 6, new Color(1, 1, 1, 1)).Ring(32, 37, 21, 2.5f, new Color(.78f, .8f, .86f, 1)); break;
                case "house":
                    p.RRect(14, 30, 50, 56, 3, Color.white); p.Poly(new Color(.82f, .84f, .9f, 1), V(6, 32), V(32, 10), V(58, 32));
                    p.RRect(26, 40, 36, 56, 2, new Color(.7f, .72f, .78f, 1)).RRect(40, 37, 47, 44, 1, H("#ffe9b0")); break;
                case "star": p.Star(32, 33, 26, H("#ffd23f")).Star(32, 33, 14, H("#ffe58a")); break;
                default: p.Circle(32, 32, 20, Color.white); break;
            }
            s = p.Sprite(); cache[k] = s; return s;
        }
    }
}
