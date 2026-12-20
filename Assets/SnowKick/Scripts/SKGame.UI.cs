// 화면 UI: 위쪽 HUD, 미니맵, 알림, 상점, 마을 꾸미기, 메뉴, 월드맵, 클리어 화면, 타이틀
// 디자인: 아이보리 카드 + 부드러운 그림자, 둥근 글꼴(나눔스퀘어라운드), 그린 아이콘
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowKick
{
    public partial class SKGame
    {
        Canvas canvas; RectTransform cRect; CanvasScaler scaler; Font font, fontB;
        Sprite sRound, sPill, sCircle;
        RectTransform hud, toasts, popLayer, ring, ringDot, bubble, leftCol, topMid, rightCol, hintCard;
        Text tMapName, tClean, tClock, tCoin, tHint, tBanner, tBubble, tTutT, tTutP, tKeys;
        Image cleanFill, cleanMark, wxIcon; RectTransform cleanBar, tutCard, savingCard, keysCard, kickBtn;
        RawImage miniImg; Texture2D miniTex; Color32[] miniPx;
        readonly Dictionary<string, GameObject> panels = new Dictionary<string, GameObject>();
        RectTransform shopList, dexList, mapsList, gachaBox, u60Box;
        Text shopCoin, dexHead, dexInfo, clearH, clearP, clearS, menuInfo, sndBtnT, wipeBtnT, u60T;
        Button clearNext, shopTab0, shopTab1, dexTab0, dexTab1; GameObject titleGo;
        float hudT, miniT, hopT, kickPress;
        public float UIScale => canvas ? canvas.scaleFactor : 1;
        static readonly Color CLR = new Color(0, 0, 0, 0);
        static readonly Color INK = Pal.ink, SUB = Pal.sub, CARD = Pal.H("#fbfdff"), SOFT = Pal.H("#eef4fb"), BTN = Pal.H("#e6eef8");

        // ───────── 만들기 도우미 ─────────
        Sprite MakeRound(int size, int r)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float cxp = Mathf.Clamp(x + .5f, r, size - r), cyp = Mathf.Clamp(y + .5f, r, size - r);
                    float d = Hyp(x + .5f - cxp, y + .5f - cyp); byte a = (byte)(Mathf.Clamp01(r - d + .5f) * 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }
        RectTransform RT(string name, Transform parent) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform; }
        RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null) { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        void Fill(RectTransform r, float inset = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset); }
        Image Img(RectTransform r, Color c, Sprite s = null, bool ray = false)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; i.type = s == sRound || s == sPill ? Image.Type.Sliced : Image.Type.Simple; i.raycastTarget = ray; return i;
        }
        void Soft(Component c, float y = 5, float a = .16f) { var sh = c.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.18f, .24f, .42f, a); sh.effectDistance = new Vector2(0, -y); }
        RectTransform Card(string name, Transform parent, Color? c = null, Sprite s = null)
        {
            var r = RT(name, parent); Img(r, c ?? CARD, s ?? sRound, true); Soft(r, 6, .18f); return r;
        }
        Image Icon(Transform parent, string k, Vector2 pos, float size, Vector2? anchor = null)
        {
            var r = RT("아이콘 " + k, parent); Place(r, anchor ?? new Vector2(.5f, .5f), pos, new Vector2(size, size), new Vector2(.5f, .5f));
            var i = Img(r, Color.white, Icons.Get(k)); i.preserveAspect = true; return i;
        }
        Text Txt(Transform parent, string s, int size, Color c, TextAnchor al = TextAnchor.MiddleCenter, string name = "글씨", bool bold = false)
        {
            var r = RT(name, parent); var t = r.gameObject.AddComponent<Text>();
            t.font = bold ? fontB : font; t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.1f;
            return t;
        }
        Text Stroke(Text t, Color c, float d = 3)
        {
            foreach (var v in new[] { new Vector2(d, d), new Vector2(-d, d), new Vector2(d, -d), new Vector2(-d, -d) }) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = c; o.effectDistance = v; }
            return t;
        }
        Button Btn(Transform parent, string s, Action on, bool go = false, int size = 24, float h = 60, float w = -1)
        {
            var r = RT("버튼 " + s, parent); var img = Img(r, go ? Pal.orange : BTN, sPill, true);
            var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = go ? Pal.H("#c25e1e") : Pal.H("#c9d6e8"); sh.effectDistance = new Vector2(0, -4);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.disabledColor = new Color(.8f, .8f, .8f, .7f); cb.pressedColor = new Color(.86f, .86f, .86f, 1); cb.highlightedColor = new Color(1.03f, 1.03f, 1.03f, 1); b.colors = cb;
            b.onClick.AddListener(() => { on?.Invoke(); });
            var t = Txt(r, s, size, go ? Color.white : INK, TextAnchor.MiddleCenter, "글씨", true); Fill(t.rectTransform, 6);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h; if (w > 0) { le.preferredWidth = w; le.minWidth = w; }
            r.sizeDelta = new Vector2(w > 0 ? w : 160, h);
            return b;
        }
        Button IconBtn(Transform parent, string icon, Action on, float size, Color bg)
        {
            var r = RT("버튼 " + icon, parent); var img = Img(r, bg, sCircle, true); Soft(r, 5, .2f);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(() => on?.Invoke());
            Icon(r, icon, Vector2.zero, size * .62f);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = le.minHeight = size; le.preferredWidth = le.minWidth = size;
            r.sizeDelta = new Vector2(size, size); return b;
        }
        void SetBtn(Button b, string s, bool interact = true) { b.GetComponentInChildren<Text>().text = s; b.interactable = interact; }
        void Tab(Button b, bool on) { b.GetComponent<Image>().color = on ? INK : BTN; b.GetComponentInChildren<Text>().color = on ? Color.white : INK; }
        RectTransform VList(Transform parent, float spacing = 10, int pad = 0)
        {
            var r = RT("목록", parent); var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childForceExpandHeight = false; v.childForceExpandWidth = true; v.childControlHeight = true; v.childControlWidth = true; v.padding = new RectOffset(pad, pad, pad, pad);
            return r;
        }
        RectTransform HList(Transform parent, float spacing = 10)
        {
            var r = RT("줄", parent); var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childForceExpandHeight = false; h.childForceExpandWidth = false; h.childControlHeight = true; h.childControlWidth = true; h.childAlignment = TextAnchor.MiddleCenter;
            return r;
        }
        LayoutElement LE(Component c, float h = -1, float w = -1, float flex = -1)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (flex >= 0) le.flexibleWidth = flex; return le;
        }
        RectTransform Scroll(Transform parent, out RectTransform content)
        {
            var r = RT("스크롤", parent); var sr = r.gameObject.AddComponent<ScrollRect>(); Img(r, CLR, null, true);
            var vp = RT("보이는 곳", r); Fill(vp); vp.gameObject.AddComponent<RectMask2D>(); Img(vp, CLR, null, true);
            content = VList(vp, 10, 4); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var f = content.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content; sr.viewport = vp; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30;
            return r;
        }
        void ClearKids(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }
        GameObject Window(string key, string title, out RectTransform body, bool modal = true, float w = 640, float h = 900)
        {
            var root = RT("창 " + key, canvas.transform); Fill(root);
            if (modal) Img(root, new Color(.16f, .2f, .36f, .42f), null, true);
            var c = Card("카드", root); Place(c, new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
            var head = Txt(c, title, 34, INK, TextAnchor.MiddleLeft, "제목", true); var hr = head.rectTransform;
            hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1); hr.pivot = new Vector2(0, 1); hr.offsetMin = new Vector2(30, -86); hr.offsetMax = new Vector2(-100, -20);
            var x = IconBtn(c, "x", () => Show(null), 60, Pal.orange); Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(-20, -20), new Vector2(60, 60), new Vector2(1, 1));
            var line = RT("구분선", c); line.anchorMin = new Vector2(0, 1); line.anchorMax = new Vector2(1, 1); line.offsetMin = new Vector2(28, -98); line.offsetMax = new Vector2(-28, -95); Img(line, Pal.H("#e4ebf5"));
            body = RT("내용", c); body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one; body.offsetMin = new Vector2(24, 24); body.offsetMax = new Vector2(-24, -110);
            root.gameObject.SetActive(false); panels[key] = root.gameObject; return root.gameObject;
        }
        Font LoadFont(string res, params string[] os)
        {
            var f = Resources.Load<Font>("SnowKickFonts/" + res);
            if (f == null) f = Font.CreateDynamicFontFromOSFont(os, 32);
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f;
        }

        // ───────── UI 만들기 ─────────
        void SetupUI()
        {
            font = LoadFont("NanumSquareRoundB", "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial");
            fontB = LoadFont("NanumSquareRoundEB", "Malgun Gothic Bold", "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial");
            sRound = MakeRound(96, 30); sPill = MakeRound(64, 30); sCircle = MakeRound(128, 64);
            var cg = new GameObject("화면 UI"); canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            scaler = cg.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(720, 1280);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cg.AddComponent<GraphicRaycaster>(); cRect = (RectTransform)cg.transform;

            hud = RT("HUD", canvas.transform); Fill(hud);
            // 왼쪽 위: 메뉴, 마을 꾸미기, 월드맵 (둥근 아이콘 버튼)
            leftCol = VList(hud, 12); Place(leftCol, new Vector2(0, 1), new Vector2(18, -18), new Vector2(76, 252), new Vector2(0, 1));
            leftCol.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            IconBtn(leftCol, "menu", () => Show("menu"), 76, CARD); IconBtn(leftCol, "tree", () => Show("dex"), 76, CARD); IconBtn(leftCol, "map", () => Show("wm"), 76, CARD);
            // 가운데 위: 맵 이름과 청소 게이지
            topMid = RT("맵 이름", hud); Place(topMid, new Vector2(.5f, 1), new Vector2(0, -20), new Vector2(340, 96), new Vector2(.5f, 1));
            tMapName = Stroke(Txt(topMid, "", 22, INK, TextAnchor.MiddleCenter, "이름", true), new Color(1, 1, 1, .9f), 2); Place(tMapName.rectTransform, new Vector2(.5f, 1), Vector2.zero, new Vector2(340, 32), new Vector2(.5f, 1));
            cleanBar = RT("청소 게이지", topMid); Place(cleanBar, new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(300, 20), new Vector2(.5f, 1));
            Img(cleanBar, Color.white, sPill); Soft(cleanBar, 3, .22f);
            var trk = RT("바탕", cleanBar); Fill(trk, 4); Img(trk, Pal.H("#dfe8f4"), sPill);
            var fr = RT("채움", trk); fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, .5f); fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero; cleanFill = Img(fr, Pal.H("#4fc29a"), sPill);
            var mk = RT("60%", cleanBar); mk.anchorMin = new Vector2(.6f, 0); mk.anchorMax = new Vector2(.6f, 1); mk.sizeDelta = new Vector2(4, 8); cleanMark = Img(mk, Pal.H("#8fa6c8"));
            tClean = Stroke(Txt(topMid, "", 19, Pal.mint, TextAnchor.MiddleCenter, "청소", true), new Color(1, 1, 1, .9f), 2); Place(tClean.rectTransform, new Vector2(.5f, 1), new Vector2(0, -62), new Vector2(340, 28), new Vector2(.5f, 1));
            // 오른쪽 위: 미니맵, 시계·날씨, 코인
            rightCol = RT("오른쪽", hud); Place(rightCol, new Vector2(1, 1), new Vector2(-18, -18), new Vector2(136, 260), new Vector2(1, 1));
            var mm = RT("미니맵", rightCol); Place(mm, new Vector2(.5f, 1), Vector2.zero, new Vector2(136, 136), new Vector2(.5f, 1)); Img(mm, Color.white, sCircle); Soft(mm, 5, .22f);
            var mmMask = RT("가림", mm); Fill(mmMask, 6); Img(mmMask, Color.white, sCircle); mmMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var mmImg = RT("지도 그림", mmMask); Fill(mmImg); miniImg = mmImg.gameObject.AddComponent<RawImage>(); miniImg.raycastTarget = false;
            miniTex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; miniPx = new Color32[128 * 128]; miniImg.texture = miniTex;
            var ck = Card("시계", rightCol, null, sPill); Place(ck, new Vector2(.5f, 1), new Vector2(0, -148), new Vector2(136, 42), new Vector2(.5f, 1));
            wxIcon = Icon(ck, "sun", new Vector2(24, 0), 30, new Vector2(0, .5f)); tClock = Txt(ck, "", 20, INK, TextAnchor.MiddleCenter, "시간", true); Fill(tClock.rectTransform); tClock.rectTransform.offsetMin = new Vector2(40, 0);
            var cc = Card("코인", rightCol, null, sPill); Place(cc, new Vector2(.5f, 1), new Vector2(0, -198), new Vector2(136, 42), new Vector2(.5f, 1));
            Icon(cc, "coin", new Vector2(24, 0), 30, new Vector2(0, .5f)); tCoin = Txt(cc, "", 21, Pal.H("#a86a08"), TextAnchor.MiddleCenter, "코인", true); Fill(tCoin.rectTransform); tCoin.rectTransform.offsetMin = new Vector2(40, 0);
            // 알림, 튜토리얼, 힌트
            toasts = VList(hud, 8); Place(toasts, new Vector2(.5f, 1), new Vector2(0, -128), new Vector2(560, 300), new Vector2(.5f, 1));
            var tl = toasts.GetComponent<VerticalLayoutGroup>(); tl.childAlignment = TextAnchor.UpperCenter; tl.childForceExpandWidth = false;
            tutCard = Card("안내", hud); Place(tutCard, new Vector2(.5f, 1), new Vector2(0, -128), new Vector2(520, 130), new Vector2(.5f, 1));
            var acc = RT("색띠", tutCard); acc.anchorMin = new Vector2(0, 0); acc.anchorMax = new Vector2(0, 1); acc.pivot = new Vector2(0, .5f); acc.offsetMin = new Vector2(12, 16); acc.offsetMax = new Vector2(20, -16); Img(acc, Pal.orange, sPill);
            tTutT = Txt(tutCard, "", 23, INK, TextAnchor.UpperLeft, "제목", true); Place(tTutT.rectTransform, new Vector2(0, 1), new Vector2(34, -14), new Vector2(470, 32), new Vector2(0, 1));
            tTutP = Txt(tutCard, "", 18, SUB, TextAnchor.UpperLeft); Place(tTutP.rectTransform, new Vector2(0, 1), new Vector2(34, -50), new Vector2(470, 60), new Vector2(0, 1));
            var tx = Txt(tutCard, "<color=#8fa0bb>안내 그만 보기 ›</color>", 15, SUB, TextAnchor.LowerRight); Place(tx.rectTransform, new Vector2(1, 0), new Vector2(-18, 10), new Vector2(200, 24), new Vector2(1, 0));
            tx.raycastTarget = true; var txb = tx.gameObject.AddComponent<Button>(); txb.targetGraphic = tx; txb.onClick.AddListener(() => { S.tut = 7; TutUI(); });
            hintCard = RT("힌트", hud); Place(hintCard, new Vector2(.5f, 0), new Vector2(0, 32), new Vector2(560, 50), new Vector2(.5f, 0)); Img(hintCard, new Color(.18f, .24f, .36f, .72f), sPill);
            tHint = Txt(hintCard, "", 20, Color.white, TextAnchor.MiddleCenter, "힌트", true); Fill(tHint.rectTransform, 4);
            savingCard = Card("저장", hud, null, sPill); Place(savingCard, new Vector2(.5f, 0), new Vector2(0, 92), new Vector2(150, 38), new Vector2(.5f, 0));
            Icon(savingCard, "snow", new Vector2(22, 0), 24, new Vector2(0, .5f)); var st = Txt(savingCard, "저장했어요", 17, SUB); Fill(st.rectTransform); st.rectTransform.offsetMin = new Vector2(30, 0); savingCard.gameObject.SetActive(false);
            keysCard = Card("키", hud); Place(keysCard, new Vector2(0, 0), new Vector2(18, 18), new Vector2(300, 128), new Vector2(0, 0));
            tKeys = Txt(keysCard, "<b>WASD</b> 이동  <b>Shift</b> 빨리\n<b>E</b> · 왼쪽 클릭  굴리기/놓기\n<b>Space</b> · 오른쪽 클릭  뻥 차기\n<b>B</b> 꾸미기   <b>Esc</b> 메뉴", 17, INK, TextAnchor.MiddleLeft); Fill(tKeys.rectTransform, 16);
            // KICK 버튼 (휴대폰)
            var kr = RT("KICK", hud); kickBtn = kr; Place(kr, new Vector2(1, 0), new Vector2(-30, 44), new Vector2(178, 178), new Vector2(1, 0));
            var kimg = Img(kr, Pal.H("#f5a14a"), sCircle, true); Soft(kr, 7, .28f);
            var kin = RT("안", kr); Fill(kin, 10); Img(kin, Pal.orange, sCircle);
            var kt = Stroke(Txt(kin, "KICK", 38, Color.white, TextAnchor.MiddleCenter, "글씨", true), Pal.H("#b4551a"), 2); Fill(kt.rectTransform);
            var kb = kr.gameObject.AddComponent<Button>(); kb.targetGraphic = kimg; kb.transition = Selectable.Transition.None;
            kb.onClick.AddListener(() => { if (panel == null || panel == "shop") { Kick(); kickPress = .15f; } });
            // 끌기 표시
            ring = RT("끌기", hud); ring.sizeDelta = new Vector2(190, 190); Img(ring, new Color(1, 1, 1, .18f), sCircle);
            var rin = RT("테두리", ring); Fill(rin, -3); Img(rin, new Color(1, 1, 1, .5f), Icons.Get("x") == null ? sCircle : sCircle); rin.SetAsFirstSibling(); rin.GetComponent<Image>().color = new Color(1, 1, 1, .35f);
            ringDot = RT("점", ring); ringDot.sizeDelta = new Vector2(76, 76); Img(ringDot, new Color(1, 1, 1, .9f), sCircle); Soft(ringDot, 3, .2f); ring.gameObject.SetActive(false);
            popLayer = RT("떠오르는 글씨", hud); Fill(popLayer);
            bubble = Card("말풍선", hud, Color.white, sPill); bubble.sizeDelta = new Vector2(320, 48); bubble.pivot = new Vector2(.5f, 0); tBubble = Txt(bubble, "", 20, INK, TextAnchor.MiddleCenter, "말", true); Fill(tBubble.rectTransform, 8); bubble.GetComponent<Image>().raycastTarget = false;
            tBanner = Stroke(Txt(canvas.transform, "", 62, Color.white, TextAnchor.MiddleCenter, "배너", true), Pal.H("#4a6db0"), 4); Place(tBanner.rectTransform, new Vector2(.5f, .72f), Vector2.zero, new Vector2(700, 120));

            BuildShop(); BuildDex(); BuildMenu(); BuildWM(); BuildClear(); BuildGacha(); Build60(); BuildTitle();
            hud.gameObject.SetActive(false);
        }

        void BuildTitle()
        {
            var r = RT("타이틀", canvas.transform); Fill(r); titleGo = r.gameObject;
            var bg = RT("아래 그늘", r); bg.anchorMin = Vector2.zero; bg.anchorMax = new Vector2(1, .55f); bg.offsetMin = bg.offsetMax = Vector2.zero; Img(bg, new Color(.2f, .28f, .52f, .32f));
            var t = Stroke(Txt(r, "눈 굴리고!\n차고! 치우고!", 96, Color.white, TextAnchor.MiddleCenter, "제목", true), Pal.H("#4a6db0"), 6); Place(t.rectTransform, new Vector2(.5f, .36f), new Vector2(0, 140), new Vector2(720, 270)); t.lineSpacing = .95f;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = Pal.H("#2f4a84"); sh.effectDistance = new Vector2(0, -10);
            var p = Stroke(Txt(r, "눈덩이와 함께하는 겨울 대청소", 28, Color.white, TextAnchor.MiddleCenter, "부제", true), Pal.H("#2f4a84"), 2); Place(p.rectTransform, new Vector2(.5f, .36f), new Vector2(0, -16), new Vector2(700, 44));
            var b = Btn(r, "시작하기", StartGame, true, 34, 92, 320); Place((RectTransform)b.transform, new Vector2(.5f, .36f), new Vector2(0, -122), new Vector2(320, 92));
            var q = Txt(r, "화면 아무 데나 눌러도 시작해요", 18, new Color(1, 1, 1, .9f)); Place(q.rectTransform, new Vector2(.5f, .36f), new Vector2(0, -196), new Vector2(600, 36));
        }
        void ShowTitle(bool on) { titleGo.SetActive(on); hud.gameObject.SetActive(!on); if (on) panel = "title"; }
        public void StartGame()
        {
            if (started) return;
            started = true; panel = null; ShowTitle(false); Show(null);
            if (!S.mute && musicSrc && !musicSrc.isPlaying) musicSrc.Play();
            TutUI(); Toast($"맵 {MI + 1}. {MD.n}", 2.5f);
        }

        // ───────── 상점 ─────────
        int shopTab;
        void BuildShop()
        {
            var g = Window("shop", "모닥불 상점", out var body, false, 580, 760);
            var card = g.transform.GetChild(0) as RectTransform; Place(card, new Vector2(1, .5f), new Vector2(-24, -30), new Vector2(580, 760));
            var v = VList(body, 10); Fill(v);
            var tabs = HList(v, 8); LE(tabs, 58); tabs.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            shopTab0 = Btn(tabs, "장비", () => { shopTab = 0; ShopUI(); }, false, 22, 52, 150); shopTab1 = Btn(tabs, "뽑기", () => { shopTab = 1; ShopUI(); }, false, 22, 52, 150);
            shopCoin = Txt(v, "", 20, SUB, TextAnchor.MiddleLeft, "코인", true); LE(shopCoin, 30);
            var sc = Scroll(v, out shopList); LE(sc, 520); sc.GetComponent<LayoutElement>().flexibleHeight = 1;
        }
        public void ShopUI()
        {
            if (shopList == null || !panels["shop"].activeSelf) return;
            ClearKids(shopList); shopCoin.text = $"가진 코인  <color=#a86a08>{S.coin:N0}</color>";
            Tab(shopTab0, shopTab == 0); Tab(shopTab1, shopTab == 1);
            if (shopTab == 0)
            {
                int gm = GMaxL;
                string[] ic = { "tree", "coin", "orn", "snow" };
                for (int n = 0; n < GearData.Keys.Length; n++)
                {
                    var k = GearData.Keys[n]; var g = GearData.G[k]; int v = S.Gear(k), nx = Mathf.Min(10, v + 1);
                    var row = Row(shopList, g.lv[nx], $"{g.n} Lv.{v}{(v < 10 ? $" → {nx}" : " 최고 단계")} · {g.d(g.v[nx], nx)}", ic[n]);
                    if (v >= 10) Btn(row, "완료", null, false, 20, 56, 140).interactable = false;
                    else if (v >= gm) Btn(row, "맵 6부터", null, false, 18, 56, 140).interactable = false;
                    else { int c = g.cost[v]; var b = Btn(row, $"{c:N0}", () => BuyGear(k), true, 21, 56, 140); b.interactable = S.coin >= c; }
                }
            }
            else
            {
                var row = Row(shopList, "눈꽃 캡슐 뽑기", "트리 장식이나 마을 장식이 하나 나와요\n전설 1.5% · 영웅 5.5% · 희귀 13% · 고급 28% · 일반 52%", "orn");
                var bs = VList(row, 6); LE(bs, -1, 150);
                var b1 = Btn(bs, $"{GachaC:N0}", () => Gacha(1), true, 20, 52, 150); b1.interactable = S.coin >= GachaC;
                int c5 = GachaC * 5 - GachaC / 2; var b5 = Btn(bs, $"5번 {c5:N0}", () => Gacha(5), true, 18, 52, 150); b5.interactable = S.coin >= c5;
            }
        }
        RectTransform Row(Transform parent, string title, string sub, string icon = null, Color? tint = null)
        {
            var r = HList(parent, 14); Img(r, SOFT, sRound); r.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 14, 12, 12);
            if (icon != null)
            {
                var ib = RT("아이콘틀", r); Img(ib, Color.white, sCircle); LE(ib, 58, 58);
                var ic = Icon(ib, icon, Vector2.zero, 40); if (tint.HasValue) ic.color = tint.Value;
            }
            var tv = VList(r, 2); LE(tv, -1, -1, 1);
            var t1 = Txt(tv, title, 22, INK, TextAnchor.MiddleLeft, "제목", true); LE(t1, 30);
            Txt(tv, sub, 17, SUB, TextAnchor.UpperLeft);
            return r;
        }

        // ───────── 마을 꾸미기 (도감) ─────────
        string dexTab = "o";
        void BuildDex()
        {
            Window("dex", "마을 꾸미기", out var body, true, 660, 1020);
            var v = VList(body, 10); Fill(v);
            var tabs = HList(v, 8); LE(tabs, 56); tabs.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            dexTab0 = Btn(tabs, "트리 장식", () => { dexTab = "o"; DexUI(); }, false, 20, 52, 170); dexTab1 = Btn(tabs, "마을", () => { dexTab = "v"; DexUI(); }, false, 20, 52, 130);
            var spacer = RT("빈칸", tabs); LE(spacer, 10, -1, 1);
            Btn(tabs, "겹친 것 팔기", SellDups, false, 18, 52, 170);
            dexInfo = Txt(v, "", 18, SUB, TextAnchor.UpperLeft); LE(dexInfo, 74);
            var sc = Scroll(v, out dexList); LE(sc, 700); sc.GetComponent<LayoutElement>().flexibleHeight = 1;
            dexHead = panels["dex"].transform.GetChild(0).Find("제목").GetComponent<Text>();
        }
        public void DexUI()
        {
            if (!panels["dex"].activeSelf) return;
            ClearKids(dexList); Tab(dexTab0, dexTab == "o"); Tab(dexTab1, dexTab == "v");
            dexHead.text = $"마을 꾸미기  <color=#66779a>{DexN}/50</color>";
            int dn = 0, dc = 0; for (int i = 0; i < 50; i++) if (S.dex[i] > 1) { dn += S.dex[i] - 1; dc += (S.dex[i] - 1) * B.RSELL[Dex.All[i].r]; }
            dexInfo.text = $"지금 마을: <color=#2e3c55><b>{VillageLevel}</b></color>\n눈덩이를 차거나 뽑기에서 나온 장식은 바로 {(dexTab == "o" ? "광장 트리에 달려요" : "마을에 놓여요")}." + (dn > 0 ? $"  겹친 장식 {dn}개 · 팔면 +{dc:N0}" : "");
            RectTransform grid = null; int col = 0;
            for (int r = 0; r < 5; r++) foreach (var d in Dex.R[r])
                {
                    if (d.t != dexTab) continue;
                    if (grid == null || col == 3) { grid = HList(dexList, 10); grid.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true; LE(grid, 186); col = 0; }
                    col++;
                    int ix = Dex.Index(d.r, d.i); int q = S.dex[ix]; bool hid = S.hid[ix];
                    var it = RT("장식", grid); Img(it, q > 0 ? Color.white : Pal.H("#eef2f8"), sRound, true); LE(it, 186, 186); if (q > 0) Soft(it, 4, .14f);
                    var ib = RT("동그라미", it); Place(ib, new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(72, 72), new Vector2(.5f, 1)); Img(ib, q > 0 ? Pal.H("#f2f6fb") : Pal.H("#e3e9f2"), sCircle);
                    var ic = Icon(ib, d.t == "o" ? "orn" : "house", Vector2.zero, 54); ic.color = q > 0 ? d.c : new Color(.76f, .8f, .86f, 1);
                    var nm = Txt(it, q > 0 ? d.n + (q > 1 ? $" <color=#8fa0bb>×{q}</color>" : "") : "???", 17, q > 0 ? INK : SUB, TextAnchor.MiddleCenter, "이름", true); Place(nm.rectTransform, new Vector2(.5f, 1), new Vector2(0, -90), new Vector2(176, 40), new Vector2(.5f, 1));
                    var rn = Txt(it, Pal.RN[d.r], 14, Pal.RC[d.r], TextAnchor.MiddleCenter, "등급", true); Place(rn.rectTransform, new Vector2(.5f, 1), new Vector2(0, -126), new Vector2(176, 20), new Vector2(.5f, 1));
                    if (q > 0) { var b = Btn(it, hid ? "꺼내기" : "숨기기", () => { S.hid[ix] = !S.hid[ix]; Snd("item"); RefreshVillage(); DexUI(); Save(); }, !hid, 15, 32, 100); Place((RectTransform)b.transform, new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(100, 32), new Vector2(.5f, 0)); }
                }
        }
        void SellDups()
        {
            int n = 0, c = 0; for (int i = 0; i < 50; i++) if (S.dex[i] > 1) { n += S.dex[i] - 1; c += (S.dex[i] - 1) * B.RSELL[Dex.All[i].r]; S.dex[i] = 1; }
            if (n == 0) { Warn("겹친 장식이 없어요"); return; }
            S.coin += c; Snd("fan"); Toast($"겹친 장식 {n}개를 팔았어요 · 코인 +{c:N0}"); DexUI(); Save();
        }

        // ───────── 메뉴 ─────────
        bool wipeSure;
        void BuildMenu()
        {
            Window("menu", "메뉴", out var body, true, 580, 1000);
            var sc = Scroll(body, out var v); Fill(sc);
            menuInfo = Txt(v, "", 20, SUB, TextAnchor.MiddleLeft, "정보", true); LE(menuInfo, 36);
            Btn(v, "계속하기", () => Show(null), true, 26, 72);
            Btn(v, "월드맵 · 맵 고르기", () => Show("wm"), false, 22, 62);
            Btn(v, "마을 꾸미기", () => Show("dex"), false, 22, 62);
            sndBtnT = Btn(v, "", () => { S.mute = !S.mute; MenuUI(); Save(); }, false, 22, 62).GetComponentInChildren<Text>();
            wipeBtnT = Btn(v, "", () =>
            {
                if (!wipeSure) { wipeSure = true; MenuUI(); return; }
                bool m = S.mute; S = new SaveState(); S.mute = m; S.Fix(); Enter(0); P.x = B.FIRE.x; P.z = 1.9f; P.a = 0; P.moved = 0; Show(null); Save(); Toast("처음부터 다시 시작해요");
            }, false, 20, 62).GetComponentInChildren<Text>();
            var n = Txt(v, "따로 저장할 필요 없어요. 맵마다 치운 눈과 눈덩이가 자동으로 남아요.", 16, SUB, TextAnchor.MiddleLeft); LE(n, 50);
            var tt2 = Txt(v, "발표·테스트용 도구", 20, INK, TextAnchor.MiddleLeft, "도구", true); LE(tt2, 36);
            var grid = (RectTransform)null; int col = 0;
            void tool(string s, Action a)
            {
                if (grid == null || col == 2) { grid = HList(v, 8); grid.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true; LE(grid, 52); col = 0; }
                col++; var b = Btn(grid, s, () => { a(); Show(null); Toast("테스트 도구를 썼어요"); Save(); }, false, 16, 50); LE(b, 50, 250, 1);
            }
            tool("코인 +500", () => S.coin += 500);
            tool("코인 +100,000", () => S.coin += 100000);
            tool("낮 ↔ 밤", () => S.t = S.t < B.noon ? B.dusk + 40 : 120);
            tool("날씨 바꾸기", () => S.wx = (S.wx + 1) % 4);
            tool("맵 1~5 모두 열기", () => S.unl = Maps.ReadyCount - 1);
            tool("눈덩이 +2m", () => { var b = ball; if (b != null && !b.head) { setD(b, dia(b) + 2); b.n = Mathf.Max(b.n, 400); FixBall(b); } });
            tool("장식 5개 더", () => { var L = new List<int>(); for (int i = 0; i < 50; i++) if (S.dex[i] == 0) L.Add(i); for (int k = 0; k < 5 && L.Count > 0; k++) { int j = UnityEngine.Random.Range(0, L.Count); var d = Dex.All[L[j]]; L.RemoveAt(j); Give(d.r, d.i, true); } });
            tool("장식 50개 모두", () => { foreach (var d in Dex.All) if (S.dex[Dex.Index(d.r, d.i)] == 0) Give(d.r, d.i, true); });
            tool("장식·마을 처음으로", () => { S.dex = new int[50]; S.hid = new bool[50]; S.dexDone = new bool[6]; RefreshVillage(); });
            tool("눈 96%까지 치우기", () => { for (int q = 0; q < N * N; q++) if (snow[q] == 1 && left > TOTAL * .04f) { snow[q] = 0; disp[q] = 0; left--; cleaned++; } maskDirty = true; });
            tool("이 맵 처음부터", () => { S.cleared = false; S.miles = 0; ResetMap(); });
        }
        void MenuUI()
        {
            menuInfo.text = $"지금 맵 {MI + 1}. {MD.n} · 청소 {Mathf.FloorToInt(CleanPct * 100)}%";
            sndBtnT.text = S.mute ? "소리 켜기" : "소리 끄기";
            wipeBtnT.text = wipeSure ? "정말요? 한 번 더 누르면 모두 지워져요" : "처음부터 다시";
        }

        // ───────── 월드맵 ─────────
        void BuildWM() { Window("wm", "월드맵", out var body, true, 640, 1080); var sc = Scroll(body, out mapsList); Fill(sc); }
        void WMUI()
        {
            ClearKids(mapsList);
            string[] J = { "첫 번째 여정 · 평지에서 오로라 설산까지", "두 번째 여정 · 별빛 산 정상으로", "마지막 여정 · 포근한 겨울마을로" };
            for (int i = 0; i < Maps.MP.Count; i++)
            {
                if (i == 0 || i == 5 || i == 11) { var h = Txt(mapsList, J[i == 0 ? 0 : i == 5 ? 1 : 2], 18, SUB, TextAnchor.MiddleLeft, "여정", true); LE(h, 36); }
                var m = Maps.MP[i]; bool on = i <= S.unl && m.ready; var o = S.store[i];
                string pc = i == MI ? Mathf.FloorToInt(CleanPct * 100) + "%" : o.cleared ? "클리어" : o.has ? o.pc + "%" : "새 맵";
                string sub = !m.ready ? "다음 업데이트에서 열려요" : on ? m.d : $"맵 {i}을 60% 치우면 열려요";
                var row = Row(mapsList, $"{i + 1:00}  {m.n}", sub, on ? (o.cleared ? "star" : "map") : "snow", on ? (Color?)null : new Color(.7f, .74f, .8f, 1));
                if (i == MI) row.GetComponent<Image>().color = Pal.H("#dcefff");
                if (!on) Btn(row, "잠김", null, false, 18, 52, 130).interactable = false;
                else if (i == MI)
                {
                    if (left <= 0 && balls.Count == 0) { int c = AgainCost(i); Btn(row, $"다시 {c:N0}", () => { if (S.coin >= c) { S.coin -= c; ResetMap(); } else Warn($"다시 하려면 {c:N0}코인이 필요해요"); }, false, 17, 52, 130); }
                    else Btn(row, "여기 " + pc, () => Show(null), false, 18, 52, 130);
                }
                else { int k = i; Btn(row, pc + " · 가기", () => GoMap(k), true, 17, 52, 130); }
            }
        }
        int AgainCost(int i) { int s = 0; foreach (var v in Maps.MP[i].mile) s += v; return Mathf.Max(50, Mathf.RoundToInt(s * 4 * .1f / 10) * 10); }

        // ───────── 클리어, 60%, 뽑기 결과 ─────────
        void BuildClear()
        {
            Window("clear", "", out var body, true, 620, 740);
            var v = VList(body, 12); Fill(v);
            clearH = Txt(v, "", 40, Pal.orange, TextAnchor.MiddleCenter, "제목", true); LE(clearH, 64);
            clearP = Txt(v, "", 20, INK); LE(clearP, 84);
            clearS = Txt(v, "", 19, SUB); LE(clearS, 110);
            clearNext = Btn(v, "", () => GoMap(MI + 1), true, 24, 70);
            Btn(v, "눈을 다시 쌓고 또 치우기", ResetMap, false, 20, 58);
            var row = HList(v, 10); row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true; LE(row, 58);
            LE(Btn(row, "월드맵으로", () => Show("wm"), false, 20, 58), 58, 260, 1);
            LE(Btn(row, "둘러보기", () => { cine = null; Show(null); }, false, 20, 58), 58, 260, 1);
        }
        void ClearUI()
        {
            int t = Mathf.FloorToInt(S.time); bool nx = MI + 1 < Maps.ReadyCount; var n = nx ? Maps.MP[MI + 1] : null;
            clearH.text = $"{MD.n} 청소 끝!";
            clearP.text = nx ? (cine != null && cine.first ? $"맵 {MI + 2}. {n.n}이 열렸어요\n{n.d}" : "이번에도 반짝반짝하게 치웠어요\n청소 보상은 처음 한 번만 받아요") : "맵 1~5를 모두 치웠어요!\n다음 맵은 업데이트에서 열려요";
            clearS.text = $"플레이 {t / 60}분 {t % 60}초 · 마지막 눈덩이 {(finD > 0 ? mt(finD) : "-")}\n붙인 물건 {S.stk}개 · 장식 {DexN} / 50";
            clearNext.gameObject.SetActive(nx); if (nx) SetBtn(clearNext, $"맵 {MI + 2} {n.n}으로");
        }
        void BuildGacha() { Window("gacha", "뽑기 결과", out var body, true, 580, 700); var sc = Scroll(body, out gachaBox); Fill(sc); }
        void GachaResult(List<(int, int, bool)> got)
        {
            Show("gacha"); ClearKids(gachaBox);
            foreach (var (ra, id, nw) in got)
            {
                var d = Dex.R[ra][id];
                Row(gachaBox, d.n + (nw ? "  <color=#e2762b>NEW!</color>" : ""), $"<color=#{ColorUtility.ToHtmlStringRGB(Pal.RC[ra])}>{Pal.RN[ra]}</color> · {(d.t == "o" ? "트리 장식" : "마을 장식")}", d.t == "o" ? "orn" : "house", d.c);
            }
            var n = Txt(gachaBox, $"모은 장식 {DexN} / 50 · 장식은 바로 마을에 놓여요", 17, SUB); LE(n, 40);
            Btn(gachaBox, "좋아요", () => Show("shop"), true, 24, 64);
            Later(.3f, () => Snd(got.Exists(g => g.Item1 > 2) ? "fan" : "coin"));
        }
        void Build60()
        {
            var r = Card("60% 알림", canvas.transform); Place(r, new Vector2(.5f, 1), new Vector2(0, -130), new Vector2(520, 230), new Vector2(.5f, 1)); u60Box = r;
            var v = VList(r, 6, 18); Fill(v);
            var h = Txt(v, "60% 치웠어요!", 32, Pal.mint, TextAnchor.MiddleCenter, "제목", true); LE(h, 44);
            u60T = Txt(v, "", 20, INK); LE(u60T, 32);
            var row = HList(v, 10); LE(row, 64);
            Btn(row, "다음 맵으로", () => { u60Box.gameObject.SetActive(false); GoMap(MI + 1); }, true, 21, 58, 210);
            Btn(row, "더 치울래요", () => u60Box.gameObject.SetActive(false), false, 21, 58, 190);
            var s = Txt(v, "100% 치우면 클리어 보상을 받아요", 15, SUB); LE(s, 24);
            r.gameObject.SetActive(false);
        }
        void Show60()
        {
            if (S.seen60[MI]) return; S.seen60[MI] = true;
            var nx = Maps.MP[MI + 1]; u60T.text = $"맵 {MI + 2}. {nx.n}이 열렸어요"; u60Box.gameObject.SetActive(true);
            Later(12, () => { if (u60Box) u60Box.gameObject.SetActive(false); });
        }

        // ───────── 창 열고 닫기 ─────────
        public void Show(string k)
        {
            if (panel == "shop" && k != "shop") shopSnooze = true;
            if (panel == "clear" && k != "clear") cine = null;
            if (panel == "title" && k == null && !started) return;
            panel = k;
            foreach (var kv in panels) kv.Value.SetActive(kv.Key == k);
            if (k != null && k != "shop") { P.rolling = false; Kroll = false; DragEnd(dragId); }
            if (k == "shop") ShopUI(); if (k == "dex") DexUI(); if (k == "menu") { wipeSure = false; MenuUI(); } if (k == "wm") WMUI();
            TutUI();
        }

        // ───────── 알림과 떠오르는 글씨 ─────────
        public void Toast(string s, float sec = 3, Color? dot = null)
        {
            if (toasts == null) return;
            var c = Card("알림", toasts, null, sPill); c.GetComponent<Image>().raycastTarget = false;
            float maxW = toasts.sizeDelta.x;
            var t = Txt(c, s, 20, INK, TextAnchor.MiddleCenter, "글씨", true); var tr = t.rectTransform; Fill(tr); tr.offsetMin = new Vector2(dot.HasValue ? 46 : 24, 8); tr.offsetMax = new Vector2(-24, -8);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; float pw = t.preferredWidth; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            float w = Mathf.Min(maxW, pw + (dot.HasValue ? 72 : 50)); int lines = Mathf.Max(1, Mathf.CeilToInt(pw / Mathf.Max(1, w - 50))) + s.Split('\n').Length - 1;
            if (lines > 1) c.GetComponent<Image>().sprite = sRound;
            LE(c, 22 + lines * 27, w);
            if (dot.HasValue) { var d = RT("점", c); Place(d, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(16, 16)); Img(d, dot.Value, sCircle); }
            while (toasts.childCount > 3) DestroyImmediate(toasts.GetChild(0).gameObject);
            Destroy(c.gameObject, sec);
        }
        string lastWarn = ""; float warnT;
        public void Warn(string s) { if (s == lastWarn && Time.time - warnT < 2.5f) return; lastWarn = s; warnT = Time.time; Snd("no"); Toast(s, 2.6f, Pal.H("#e8a03a")); }
        void ItemToast(DexDef d, bool nw, int n)
        {
            Toast($"<color=#{ColorUtility.ToHtmlStringRGB(Pal.RC[d.r])}>{Pal.RN[d.r]}</color>  {d.n}  <color=#8fa0bb>{(nw ? (d.t == "o" ? "새 장식! 트리에 달렸어요" : "새 장식! 마을에 놓였어요") : $"{n}개째")}</color>", 3.8f, d.c);
        }
        class PopT { public RectTransform r; public Text t; public float age; public Vector3 w; public float off; }
        readonly List<PopT> pops = new List<PopT>(); float popLast; int popN;
        public void Pop(string s, string kind, float x, float y, float z)
        {
            if (popLayer == null) return;
            if (kind == "coin" && s.StartsWith("+") && !s.Contains("코인")) s += " 코인";
            popN = Time.time - popLast < .45f ? (popN + 1) % 4 : 0; popLast = Time.time;
            Color c = kind == "coin" ? Pal.H("#ffd84f") : kind == "green" ? Pal.H("#b8f5a4") : kind == "hurt" ? Pal.H("#ff8d7d") : Color.white;
            var t = Stroke(Txt(popLayer, s, kind == "coin" ? 34 : kind == "name" ? 26 : 30, c, TextAnchor.MiddleCenter, "팝", true), kind == "item" ? Pal.H("#7a5a3c") : Pal.H("#4b3a2c"), 2.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.rectTransform.sizeDelta = new Vector2(400, 50);
            pops.Add(new PopT { r = t.rectTransform, t = t, w = new Vector3(x, y + outH(x, z), z), off = -popN * 32 + (kind == "green" ? 34 : 0) });
        }
        public void Banner(string s) { if (tBanner && tBanner.text != s) tBanner.text = s; }
        void CleanHop() { hopT = .35f; }
        void SavedUI() { if (!savingCard) return; savingCard.gameObject.SetActive(true); CancelInvoke(nameof(HideSaving)); Invoke(nameof(HideSaving), 1.4f); }
        void HideSaving() { if (savingCard) savingCard.gameObject.SetActive(false); }
        void RingShow(bool on, Vector2 screen, Vector2 d)
        {
            if (!ring) return; ring.gameObject.SetActive(on); if (!on) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, null, out var lp);
            ring.anchorMin = ring.anchorMax = new Vector2(.5f, .5f); ring.anchoredPosition = lp; ringDot.anchoredPosition = d / UIScale;
        }
        public void TutNext() { S.tut++; tutT = 0; Snd("item"); TutUI(); }
        public void TutUI()
        {
            if (!tutCard) return; bool on = S.tut < Tut.T.GetLength(0) && started && cine == null && toasts.childCount == 0 && panel == null;
            tutCard.gameObject.SetActive(on);
            if (on) { tTutT.text = Tut.T[S.tut, 0]; tTutP.text = IsMob ? Tut.Mob(Tut.T[S.tut, 1]) : Tut.T[S.tut, 1]; }
        }

        bool WorldToCanvas(Vector3 jsPos, out Vector2 lp)
        {
            lp = Vector2.zero; var sp = camU.WorldToScreenPoint(J2U(jsPos)); if (sp.z < 0) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(popLayer, sp, null, out lp);
        }

        // ───────── 매 프레임 UI ─────────
        void UIUpdate(float dt)
        {
            if (!canvas) return;
            float asp = (float)Screen.width / Mathf.Max(1, Screen.height); bool port = asp < 1;
            scaler.matchWidthOrHeight = port ? 0 : 1;
            float tw = port ? 400 : 560; toasts.sizeDelta = new Vector2(tw, 300); tutCard.sizeDelta = new Vector2(tw, IsMob ? 140 : 124);
            tTutT.rectTransform.sizeDelta = new Vector2(tw - 56, 32); tTutP.rectTransform.sizeDelta = new Vector2(tw - 56, 64);
            toasts.anchoredPosition = tutCard.anchoredPosition = new Vector2(0, -126);
            hintCard.anchoredPosition = new Vector2(0, IsMob ? 248 : 30);
            AudioUpdate();
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.age += dt;
                if (p.age > 1.5f || !p.r) { if (p.r) Destroy(p.r.gameObject); pops.RemoveAt(i); continue; }
                if (WorldToCanvas(p.w, out var lp)) p.r.anchoredPosition = lp + new Vector2(0, p.off + Mathf.Lerp(10, 70, Sm(0, 1.5f, p.age)));
                float sc = p.age < .15f ? Mix(.6f, 1.1f, p.age / .15f) : p.age < .3f ? Mix(1.1f, 1, (p.age - .15f) / .15f) : 1; p.r.localScale = Vector3.one * sc;
                var c = p.t.color; c.a = p.age > 1f ? 1 - (p.age - 1) / .5f : 1; p.t.color = c;
            }
            if (!started) return;
            bool live = cine == null && (panel == null || panel == "shop");
            string say = live ? EG.say : "";
            bubble.gameObject.SetActive(!string.IsNullOrEmpty(say));
            if (!string.IsNullOrEmpty(say)) { tBubble.text = say; tBubble.horizontalOverflow = HorizontalWrapMode.Overflow; bubble.sizeDelta = new Vector2(Mathf.Min(520, tBubble.preferredWidth + 40), 48); if (WorldToCanvas(EggSayPos(), out var lp)) bubble.anchoredPosition = lp; }
            hudT -= dt; if (hudT <= 0) { hudT = .1f; HudTick(); }
            miniT -= dt; if (miniT <= 0) { miniT = .25f; MiniMap(); }
            if (hopT > 0) { hopT -= dt; cleanBar.localScale = Vector3.one * (1 + Mathf.Sin(Mathf.Max(0, hopT) / .35f * Mathf.PI) * .07f); }
            cleanFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(cleanFill.rectTransform.anchorMax.x, Mathf.Clamp01(CleanPct), Mathf.Min(1, dt * 8)), 1);
            if (kickPress > 0) kickPress -= dt; kickBtn.localScale = Vector3.one * (kickPress > 0 ? .92f : 1);
            if (tBanner) tBanner.enabled = cine != null;
        }
        void HudTick()
        {
            float hr = (6 + S.t / B.day * 24) % 24; int h = Mathf.FloorToInt(hr), mi = Mathf.FloorToInt(hr % 1 * 6) * 10;
            tClock.text = $"{h:00}:{mi:00}";
            wxIcon.sprite = Icons.Get(isNight && S.wx == 0 ? "moon" : new[] { "sun", "cloud", "snow", "storm" }[S.wx]);
            tCoin.text = $"{S.coin:N0}";
            tMapName.text = $"MAP {MI + 1:00} · {MD.n}";
            float a = CleanPct * 100; bool ok60 = a >= 60;
            tClean.text = "청소 " + (a >= 100 ? "100" : (Mathf.Floor(a * 10) / 10).ToString("0.0")) + "%" + (ok60 && MI < Maps.ReadyCount - 1 ? " · 다음 맵 열림!" : "");
            cleanMark.color = ok60 ? Pal.H("#3fbf9a") : Pal.H("#8fa6c8");
            kickBtn.gameObject.SetActive(IsMob); keysCard.gameObject.SetActive(!IsMob && S.tut < 7 && panel == null);
            string s = "";
            if (panel == null && cine == null)
            {
                float d = ball != null ? Hyp(ball.x - P.x, ball.z - P.z) - rad(ball.g) : 9; string last = $"다 치웠어요! 남은 눈덩이 {balls.Count}개를 뻥 차요!";
                if (P.rolling && ball != null) s = left <= 0 ? last : ball.head ? "" : $"눈덩이 {mt(dia(ball))}";
                else if (ball != null && d < 1.3f) s = left <= 0 ? last : IsMob ? (Facing(ball) ? "눈덩이 쪽으로 끌면 이어서 굴려요  ·  KICK 뻥!" : "KICK으로 뻥 차기") : (Facing(ball) ? "E 이어서 굴리기  ·  Space 뻥 차기" : "E 새 눈덩이  ·  Space 뻥 차기");
                else if (left <= 0 && ball != null) s = last;
                if (P.rolling && ball != null && ball.bank > 0) s = (s.Length > 0 ? s + "  ·  " : "") + $"붙은 코인 {ball.bank:N0}";
            }
            tHint.text = s; hintCard.gameObject.SetActive(s.Length > 0);
            if (s.Length > 0) { tHint.horizontalOverflow = HorizontalWrapMode.Overflow; hintCard.sizeDelta = new Vector2(Mathf.Min(620, tHint.preferredWidth + 48), 48); }
            TutUI();
        }
        static readonly Color32 MC_SNOW = new Color32(247, 250, 255, 255), MC_HOT = new Color32(255, 140, 60, 255), MC_ICE = new Color32(168, 214, 246, 255), MC_OUT = new Color32(196, 214, 234, 255), MC_CAMP = new Color32(214, 182, 140, 255);
        static readonly Color32[] MCOL = { new Color32(150, 192, 122, 255), new Color32(124, 168, 112, 255), new Color32(160, 198, 120, 255), new Color32(170, 160, 146, 255), new Color32(156, 170, 190, 255) };
        int miniBlink;
        void MiniMap()
        {
            if (!miniTex) return; miniBlink++;
            bool hot = left <= TOTAL * .05f && miniBlink % 2 == 0;
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    int i = x * 2, j = (127 - y) * 2, q = j * N + i;
                    miniPx[y * 128 + x] = snow[q] == 1 ? (hot ? MC_HOT : hard[q] > 0 ? MC_ICE : MC_SNOW) : play[q] == 1 ? MCOL[Mathf.Clamp(MD.vb, 0, 4)] : outA[q] == 1 ? MC_OUT : MC_CAMP;
                }
            void dot(float wx, float wz, int r, Color32 c, bool rim = true)
            {
                int px = ci(wx) / 2, py = 127 - ciz(wz) / 2;
                for (int b = -r - 1; b <= r + 1; b++) for (int a = -r - 1; a <= r + 1; a++)
                    {
                        int dd = a * a + b * b; if (dd > (r + 1) * (r + 1)) continue; int X = px + a, Y = py + b;
                        if (X >= 0 && Y >= 0 && X < 128 && Y < 128) miniPx[Y * 128 + X] = dd > r * r ? (rim ? new Color32(255, 255, 255, 255) : miniPx[Y * 128 + X]) : c;
                    }
            }
            dot(B.FIRE.x, B.FIRE.y, 2, new Color32(255, 138, 43, 255));
            dot(B.SHOP.x, B.SHOP.y, 2, new Color32(95, 151, 212, 255));
            if (!NoMan) { var e = EggAt(); dot(e.x, e.y, 2, EggOff ? new Color32(255, 210, 63, 255) : new Color32(224, 72, 62, 255)); }
            foreach (var b in balls) dot(b.x, b.z, Mathf.Max(2, Mathf.RoundToInt(rad(b.g) / B.cell / 2)), new Color32(120, 150, 200, 255), false);
            dot(P.x, P.z, 3, new Color32(226, 70, 43, 255));
            miniTex.SetPixels32(miniPx); miniTex.Apply(false);
            float zk = MD.mz <= 0 ? 1 : MD.mz;
            miniImg.uvRect = new Rect(.5f - .5f / zk, .5f - .5f / zk + .05f, 1 / zk, 1 / zk);
        }
    }
}
