// UI 부품 상자: 색, 글자 크기, 둥근 판, 버튼, 게이지, 글자 테두리
// 규칙은 세 가지. 1) 폰트는 주아체 하나  2) 글자 크기는 아래 네 단계만  3) 둥근 모서리는 늘리지 않고 크기에 맞춰 새로 그린다
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowKick
{
    /// 글자 둘레에 부드럽고 둥근 테두리를 두른다 (여덟 방향). 유니티 기본 Outline은 네 방향이라 두꺼우면 뾰족해진다
    public class SKOutline : BaseMeshEffect
    {
        public Color color = Color.white; public float size = 3, drop;
        static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            src.Clear(); dst.Clear(); vh.GetUIVertexStream(src);
            for (int pass = drop > 0 ? 0 : 1; pass < 2; pass++)
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4; var o = new Vector3(Mathf.Cos(a) * size, Mathf.Sin(a) * size - (pass == 0 ? drop : 0), 0);
                    foreach (var q in src) { var v = q; v.position += o; Color c = color; c.a *= q.color.a / 255f; v.color = c; dst.Add(v); }
                }
            dst.AddRange(src); vh.Clear(); vh.AddUIVertexTriangleStream(dst);
        }
    }

    public partial class SKGame
    {
        // ── 글자 크기 네 단계 (휴대폰 화면 너비를 720으로 봤을 때) ──
        const int F_XL = 44, F_L = 32, F_M = 26, F_S = 22;
        // ── 색 ──
        static readonly Color INK = Pal.H("#2f4a78"), SUB = Pal.H("#6d86ad"), CARD = Color.white, SOFT = Pal.H("#eaf4fd"), PALE = Pal.H("#d3e6f8"), BLUE = Pal.H("#5aaaf0"), NAVY = Pal.H("#2b4a86"), GOLD = Pal.H("#a86a08"), CLR = new Color(0, 0, 0, 0);
        static readonly Color C_GO = Pal.H("#ff983a"), C_MINT = Pal.H("#3cc79c");
        const string T_SUB = "#6d86ad", T_INK = "#2f4a78", T_MINT = "#1fa57c", T_OR = "#e8751a";

        // ───────── 그림 (둥근 판) ─────────
        static readonly Dictionary<string, Sprite> spr = new Dictionary<string, Sprite>();
        const int PX = 2; // 한 단위를 두 픽셀로 그려서 휴대폰에서도 선명하게
        static float RR(float x, float y, float w, float h, float r) { float qx = Mathf.Abs(x - w / 2) - (w / 2 - r), qy = Mathf.Abs(y - h / 2) - (h / 2 - r); return Hyp(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r; }
        static Sprite Bake(string key, int w, int h, Vector4 border, Func<float, float, Color> f)
        {
            if (spr.TryGetValue(key, out var s) && s) return s;
            int W = w * PX, H = h * PX; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = key };
            var px = new Color32[W * H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = f((x + .5f) / PX, (y + .5f) / PX);
            t.SetPixels32(px); t.Apply(false);
            s = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(.5f, .5f), 100 * PX, 0, SpriteMeshType.FullRect, border * PX); spr[key] = s; return s;
        }
        static float Cov(float d) => Mathf.Clamp01(.5f - d * PX);
        /// 단색 둥근 판. r = 모서리 반지름 (알약 모양은 높이의 절반)
        static Sprite Round(int r) => Bake("round" + r, r * 2 + 2, r * 2 + 2, Vector4.one * r, (x, y) => new Color(1, 1, 1, Cov(RR(x, y, r * 2 + 2, r * 2 + 2, r))));
        /// 눈 벽돌처럼 아래에 도톰한 턱이 있는 판. 흰 카드는 턱이 하늘색, 색 버튼은 같은 색의 진한 턱
        const float RIM = 3; // 카드 둘레의 파란 테두리: 하얀 눈밭 위에서도 판이 또렷하게 보인다
        static Sprite Slab(int r, int lip, bool card)
        {
            int w = r * 2 + 2, h = r * 2 + 2 + lip;
            return Bake((card ? "card" : "slab") + r + "_" + lip, w, h, new Vector4(r, r + lip, r, r), (x, y) =>
            {
                float all = Cov(RR(x, y, w, h, r)), face = Cov(card ? RR(x, y - lip, w, h - lip, r) + RIM : RR(x, y - lip, w, h - lip, r));
                Color lo = card ? new Color(.42f, .63f, .88f) : new Color(.80f, .76f, .80f), hi = Color.white;
                if (!card) { float g = Mathf.Clamp01((h - y) / (r + 2f)); hi = Color.Lerp(Color.white, new Color(.95f, .945f, .95f), g); }
                var c = Color.Lerp(lo, hi, face); c.a = all; return c;
            });
        }
        /// 게이지 속: 위쪽에 하이라이트가 있는 알약
        static Sprite Gloss(int r) => Bake("gloss" + r, r * 2 + 2, r * 2, new Vector4(r, 0, r, 0), (x, y) =>
        {
            float v = Mathf.Lerp(.86f, 1, y / (r * 2)); var c = new Color(v, v, v, Cov(RR(x, y, r * 2 + 2, r * 2, r)));
            float g = Cov(RR(x - r * .55f, y - r * 1.25f, r * .9f + 2, r * .4f, r * .2f)); return Color.Lerp(c, new Color(1, 1, 1, c.a), Mathf.Max(g * .75f, 0));
        });
        static Sprite Fade() => Bake("fade", 4, 64, Vector4.zero, (x, y) => new Color(1, 1, 1, Mathf.Pow(1 - y / 64, 1.4f)));
        /// 카드 위에 소복이 쌓인 눈: 카드 너비에 맞춰 그린다
        static Sprite Snowy(int w, int h) => Bake("snowy" + w + "_" + h, w, h, Vector4.zero, (x, y) =>
        {
            float yy = h - y, e = Mathf.Min(x, w - x), top = 3 + 2.5f * Mathf.Sin(x * .035f + 1) + 1.5f * Mathf.Sin(x * .08f) + Mathf.Max(0, 20 - e) * Mathf.Max(0, 20 - e) * .035f;
            float bot = h * .52f + h * .13f * Mathf.Sin(x * .032f + 2) + h * .08f * Mathf.Sin(x * .075f) + h * .22f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(x * .021f + .6f)), 8) - Mathf.Max(0, 26 - e) * Mathf.Max(0, 26 - e) * .02f;
            float a = Mathf.Clamp01((yy - top) * PX) * Mathf.Clamp01((bot - yy) * PX), sh = Mathf.Clamp01(1 - (bot - yy) / 7);
            var c = Color.Lerp(Color.white, new Color(.76f, .87f, .97f), sh); c.a = a; return c;
        });

        // ───────── 만들기 도우미 ─────────
        RectTransform RT(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
        RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        void Fill(RectTransform r, float inset = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset); }
        void Pad(RectTransform r, float l, float b, float rr, float t) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); }
        Image Img(RectTransform r, Color c, Sprite s = null, bool ray = false)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; i.type = s != null && s.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple; i.raycastTarget = ray; return i;
        }
        RectTransform Card(string name, Transform parent, int r = 28, int lip = 7, bool ray = true) { var c = RT(name, parent); Img(c, CARD, Slab(r, lip, true), ray); return c; }
        Image Icon(Transform parent, string k, Vector2 pos, float size, Vector2? anchor = null)
        {
            var r = RT("아이콘 " + k, parent); Place(r, anchor ?? new Vector2(.5f, .5f), pos, new Vector2(size, size), new Vector2(.5f, .5f));
            var i = Img(r, Color.white, Icons.Get(k)); i.type = Image.Type.Simple; i.preserveAspect = true; return i;
        }
        Text Txt(Transform parent, string s, int size, Color c, TextAnchor al = TextAnchor.MiddleCenter, string name = "글씨")
        {
            var r = RT(name, parent); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.08f;
            return t;
        }
        Text Stroke(Text t, Color c, float d = 3, float drop = 0) { var o = t.gameObject.AddComponent<SKOutline>(); o.color = c; o.size = d; o.drop = drop; return t; }

        enum K { Plain, Go, Blue, Mint }
        static Color KC(K k) => k == K.Go ? C_GO : k == K.Blue ? BLUE : k == K.Mint ? C_MINT : PALE;
        /// 버튼: 도톰한 판 + (아이콘) + 글자. 높이는 큰 것 76, 보통 64, 작은 것 48
        Button Btn(Transform parent, string s, Action on, K k = K.Plain, float h = 64, float w = -1, int size = F_M, string icon = null, bool left = false)
        {
            var r = RT("버튼 " + s, parent); var img = Img(r, KC(k), Slab(Mathf.Min(24, Mathf.FloorToInt((h - 6) / 2)), h > 50 ? 6 : 4, false), true);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.disabledColor = new Color(.86f, .9f, .95f, .75f); cb.pressedColor = new Color(.88f, .88f, .9f, 1); cb.highlightedColor = Color.white; cb.selectedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(() => { on?.Invoke(); });
            var t = Txt(r, s, size, k == K.Plain ? INK : Color.white); if (k != K.Plain) Stroke(t, Color.Lerp(KC(k), NAVY, .38f), 1.6f);
            float lip = h > 50 ? 6 : 4; Pad(t.rectTransform, 8, lip, 8, 0);
            if (icon != null)
            {
                float isz = Mathf.Min(h * .66f, 50);
                if (left) { Icon(r, icon, new Vector2(22 + isz / 2, lip / 2), isz, new Vector2(0, .5f)); t.alignment = TextAnchor.MiddleLeft; Pad(t.rectTransform, 38 + isz, lip, 8, 0); }
                else { float tw = t.preferredWidth; Icon(r, icon, new Vector2(-tw / 2 - 5, lip / 2), isz); Pad(t.rectTransform, isz + 6, lip, 0, 0); }
            }
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = h; if (w > 0) le.preferredWidth = le.minWidth = w;
            r.sizeDelta = new Vector2(w > 0 ? w : 160, h);
            return b;
        }
        /// 둥근 아이콘 버튼
        Button IconBtn(Transform parent, string icon, Action on, float size, Color bg)
        {
            var r = RT("버튼 " + icon, parent); int d = Mathf.RoundToInt(size / 2) - 1; bool white = bg == CARD; var img = Img(r, bg, Slab(d, 6, white), true);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(() => on?.Invoke());
            Icon(r, icon, new Vector2(0, 3), size * (icon == "x" ? .42f : icon == "menu" ? .5f : .7f));
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = size + 6; le.preferredWidth = le.minWidth = size;
            r.sizeDelta = new Vector2(size, size + 6); return b;
        }
        void SetBtn(Button b, string s, bool interact = true) { b.GetComponentInChildren<Text>().text = s; b.interactable = interact; }
        void Tab(Button b, bool on) { b.GetComponent<Image>().color = on ? BLUE : PALE; var t = b.GetComponentInChildren<Text>(); t.color = on ? Color.white : SUB; var o = t.GetComponent<SKOutline>(); if (o) o.enabled = on; }
        RectTransform VList(Transform parent, float spacing = 10, int pad = 0)
        {
            var r = RT("목록", parent); var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childForceExpandHeight = false; v.childForceExpandWidth = true; v.childControlHeight = true; v.childControlWidth = true; v.padding = new RectOffset(pad, pad, pad, pad);
            return r;
        }
        RectTransform HList(Transform parent, float spacing = 10, TextAnchor al = TextAnchor.MiddleCenter, bool expand = false)
        {
            var r = RT("줄", parent); var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childForceExpandHeight = false; h.childForceExpandWidth = expand; h.childControlHeight = true; h.childControlWidth = true; h.childAlignment = al;
            return r;
        }
        LayoutElement LE(Component c, float h = -1, float w = -1, float flex = -1)
        {
            var le = c.GetComponent<LayoutElement>(); if (!le) le = c.gameObject.AddComponent<LayoutElement>();
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (flex >= 0) le.flexibleWidth = flex; return le;
        }
        RectTransform Scroll(Transform parent, out RectTransform content)
        {
            var r = RT("스크롤", parent); var sr = r.gameObject.AddComponent<ScrollRect>();
            var vp = RT("보이는 곳", r); Fill(vp); vp.gameObject.AddComponent<RectMask2D>(); Img(vp, CLR, null, true);
            content = VList(vp, 12); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var f = content.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content; sr.viewport = vp; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 30;
            return r;
        }
        void ClearKids(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.SetActive(false); Destroy(g); } }

        /// 게이지: 하얀 틀 + 하늘색 홈 + 반짝이는 속. 아무리 짧아도 동그란 끝이 찌그러지지 않는다
        class Bar
        {
            public RectTransform root, trk, fill; public float inner; float v = -1;
            public void Set(float p) { p = Mathf.Clamp01(p); if (Mathf.Abs(p - v) < .0005f) return; v = p; fill.gameObject.SetActive(p > 0); float h = trk.sizeDelta.y; fill.sizeDelta = new Vector2(h + (inner - h) * p, h); }
            public float V => Mathf.Max(0, v);
            public float X(float p) { float h = trk.sizeDelta.y; return h / 2 + (inner - h) * p; }
        }
        Bar MakeBar(Transform parent, float w, float h, Color c)
        {
            var b = new Bar { root = RT("게이지", parent), inner = w - 8 }; b.root.sizeDelta = new Vector2(w, h); Img(b.root, Color.white, Round(Mathf.RoundToInt(h / 2) - 1));
            int r = Mathf.RoundToInt((h - 8) / 2); b.trk = Place(RT("홈", b.root), new Vector2(0, .5f), new Vector2(4, 0), new Vector2(w - 8, r * 2)); Img(b.trk, Pal.H("#c3daf0"), Round(r - 1));
            b.fill = Place(RT("속", b.trk), new Vector2(0, .5f), Vector2.zero, new Vector2(r * 2, r * 2)); Img(b.fill, c, Gloss(r)); b.Set(0); return b;
        }

        /// 카드 윗변에 쌓인 눈
        void SnowCap(RectTransform card, float w, int h = 40) { var r = RT("쌓인 눈", card); Place(r, new Vector2(.5f, 1), new Vector2(0, 11), new Vector2(w + 8, h), new Vector2(.5f, 1)); Img(r, Color.white, Snowy(Mathf.RoundToInt(w) + 8, h)); }

        /// 창: 하늘색 머리띠 + 제목 + 닫기 버튼 + 쌓인 눈
        RectTransform Window(string key, string title, out RectTransform body, bool modal = true, float w = 672, float h = 900)
        {
            var root = RT("창 " + key, canvas.transform); Fill(root);
            if (modal) Img(root, new Color(.13f, .22f, .42f, .5f), null, true);
            var c = Card("카드", root, 40, 10); Place(c, new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
            var hd = RT("머리띠", c); hd.anchorMin = new Vector2(0, 1); hd.anchorMax = Vector2.one; hd.pivot = new Vector2(.5f, 1); hd.offsetMin = new Vector2(12, -106); hd.offsetMax = new Vector2(-12, -12); Img(hd, BLUE, Round(30));
            SnowCap(c, w);
            var head = Stroke(Txt(hd, title, F_XL, Color.white, TextAnchor.MiddleCenter, "제목"), Pal.H("#2f78c4"), 2.5f, 3); Pad(head.rectTransform, 80, 0, 80, 14);
            var x = IconBtn(c, "x", () => Show(null), 64, C_GO); Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(-24, -28), new Vector2(64, 70), new Vector2(1, 1));
            body = RT("내용", c); Pad(body, 24, 32, 24, 122);
            root.gameObject.SetActive(false); panels[key] = root.gameObject; heads[key] = head; return c;
        }
        readonly Dictionary<string, Text> heads = new Dictionary<string, Text>();

        /// 목록 한 줄: 아이콘 + 제목 + 설명 (오른쪽에 버튼을 더 붙일 수 있음)
        RectTransform Row(Transform parent, string title, string sub, string icon = null, float iconSize = 84)
        {
            var r = HList(parent, 14, TextAnchor.MiddleLeft); Img(r, SOFT, Round(24)); r.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(14, 14, 14, 14);
            if (icon != null) { var ib = RT("아이콘틀", r); Img(ib, Color.white, Round(22)); LE(ib, iconSize, iconSize); Icon(ib, icon, Vector2.zero, iconSize * .78f); }
            var tv = VList(r, 4); LE(tv, -1, -1, 1);
            Txt(tv, title, F_M, INK, TextAnchor.MiddleLeft, "제목"); if (!string.IsNullOrEmpty(sub)) Txt(tv, sub, F_S, SUB, TextAnchor.UpperLeft, "설명");
            return r;
        }
        /// 아이콘이 왼쪽 끝에 걸친 알약 (코인, 시계, 눈덩이 크기)
        Text Pill(Transform parent, string icon, float w, float h, out Image ic, Color c, int size = F_M)
        {
            var p = Card("알약 " + icon, parent, Mathf.RoundToInt(h / 2) - 1, 5, false); p.sizeDelta = new Vector2(w, h + 5);
            ic = Icon(p, icon, new Vector2(h * .46f, 2.5f), h * .86f, new Vector2(0, .5f)); var t = Txt(p, "", size, c); Pad(t.rectTransform, h * .86f, 5, 10, 0); return t;
        }
        static string Num(int v) => v >= 100000 ? (Mathf.Floor(v / 1000f) / 10).ToString("0.#") + "만" : v.ToString("N0");
    }
}
