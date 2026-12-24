// 화면 UI: 위쪽 HUD, 미니맵, 알림, 상점, 마을 꾸미기, 메뉴, 클리어 화면, 타이틀
// 부품(색, 글자 크기, 버튼, 게이지)은 SKUIKit.cs, 월드맵은 SKWorldMap.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowKick
{
    public partial class SKGame
    {
        Canvas canvas; RectTransform cRect; CanvasScaler scaler; Font font;
        RectTransform hud, toasts, popLayer, ring, ringDot, bubble, leftCol, topMid, rightCol, hintCard, ballCard;
        Text tMapName, tClean, tClock, tCoin, tHint, tKick, tBanner, tBubble, tTutT, tTutP, tSize, tBank;
        Bar cleanBar, dexBar; RectTransform cleanBall, tutCard, savingCard, keysCard, kickBtn, shopCard; Image wxIcon, flagIcon, coinIcon;
        RawImage miniImg; Texture2D miniTex; Color32[] miniPx;
        readonly Dictionary<string, GameObject> panels = new Dictionary<string, GameObject>();
        RectTransform shopList, dexList, gachaBox, u60Box, titleLogo, titleBtn, toolBox;
        Text shopCoin, dexInfo, clearH, clearP, clearT, clearD, clearN, clearDx, menuInfo, sndBtnT, wipeBtnT, u60T;
        Button clearNext, shopTab0, shopTab1, dexTab0, dexTab1, dexTab2, dexSell; GameObject titleGo;
        float hudT, miniT, hopT, kickPress, coinHop; int coinWas = -1;
        public float UIScale => canvas ? canvas.scaleFactor : 1;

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
            font = LoadFont("Jua", "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial");
            var cg = new GameObject("화면 UI"); canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            scaler = cg.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(720, 1280);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cg.AddComponent<GraphicRaycaster>(); cRect = (RectTransform)cg.transform;

            hud = RT("HUD", canvas.transform); Fill(hud);
            // 왼쪽 위: 메뉴, 마을 꾸미기, 월드맵
            leftCol = VList(hud, 12); Place(leftCol, new Vector2(0, 1), new Vector2(18, -18), new Vector2(84, 294), new Vector2(0, 1));
            leftCol.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            IconBtn(leftCol, "menu", () => Show("menu"), 84, CARD); IconBtn(leftCol, "tree", () => Show("dex"), 84, CARD); IconBtn(leftCol, "map", () => Show("wm"), 84, CARD);
            // 가운데 위: 맵 이름, 청소율, 눈덩이가 굴러가는 청소 게이지
            topMid = Card("청소 판", hud, 28, 7, false); Place(topMid, new Vector2(.5f, 1), new Vector2(0, -18), new Vector2(380, 116), new Vector2(.5f, 1));
            tMapName = Txt(topMid, "", F_M, INK, TextAnchor.MiddleLeft, "이름"); Place(tMapName.rectTransform, new Vector2(0, 1), new Vector2(24, -12), new Vector2(250, 38), new Vector2(0, 1));
            tClean = Txt(topMid, "", F_L, C_MINT, TextAnchor.MiddleRight, "청소"); Place(tClean.rectTransform, new Vector2(1, 1), new Vector2(-24, -11), new Vector2(130, 40), new Vector2(1, 1));
            cleanBar = MakeBar(topMid, 332, 32, C_MINT); Place(cleanBar.root, new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(332, 32), new Vector2(.5f, 0)); cleanBar.root.GetComponent<Image>().color = Pal.H("#a9c8e6");
            flagIcon = Icon(cleanBar.trk, "flag", new Vector2(cleanBar.X(.6f) + 8, 9), 42, new Vector2(0, .5f)); // 60%: 다음 맵 깃발
            Icon(cleanBar.trk, "v_gift", new Vector2(cleanBar.X(1), 3), 40, new Vector2(0, .5f));                  // 100%: 선물
            cleanBall = Icon(cleanBar.trk, "ball", new Vector2(cleanBar.X(0), 0), 42, new Vector2(0, .5f)).rectTransform;
            // 오른쪽 위: 미니맵, 코인, 시계·날씨
            rightCol = RT("오른쪽", hud); Place(rightCol, new Vector2(1, 1), new Vector2(-18, -18), new Vector2(136, 270), new Vector2(1, 1));
            var mm = RT("미니맵", rightCol); Place(mm, new Vector2(.5f, 1), Vector2.zero, new Vector2(136, 143), new Vector2(.5f, 1)); Img(mm, CARD, Slab(67, 7, true));
            var mmMask = RT("가림", mm); Place(mmMask, new Vector2(.5f, 1), new Vector2(0, -7), new Vector2(122, 122), new Vector2(.5f, 1)); Img(mmMask, Color.white, Round(60)); mmMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var mmImg = RT("지도 그림", mmMask); Fill(mmImg); miniImg = mmImg.gameObject.AddComponent<RawImage>(); miniImg.raycastTarget = false;
            miniTex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; miniPx = new Color32[128 * 128]; miniImg.texture = miniTex;
            tCoin = Pill(rightCol, "coin", 136, 46, out coinIcon, GOLD); Place((RectTransform)tCoin.transform.parent, new Vector2(.5f, 1), new Vector2(0, -153), new Vector2(136, 51), new Vector2(.5f, 1));
            tClock = Pill(rightCol, "sun", 136, 46, out wxIcon, INK); Place((RectTransform)tClock.transform.parent, new Vector2(.5f, 1), new Vector2(0, -212), new Vector2(136, 51), new Vector2(.5f, 1));
            // 알림, 튜토리얼
            toasts = VList(hud, 8); Place(toasts, new Vector2(.5f, 1), new Vector2(0, -146), new Vector2(400, 300), new Vector2(.5f, 1));
            var tl = toasts.GetComponent<VerticalLayoutGroup>(); tl.childAlignment = TextAnchor.UpperCenter; tl.childForceExpandWidth = false;
            tutCard = VList(hud, 4, 22); Img(tutCard, CARD, Slab(28, 7, true), true); Place(tutCard, new Vector2(.5f, 1), new Vector2(0, -146), new Vector2(400, 150), new Vector2(.5f, 1));
            tutCard.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 18, 26); tutCard.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            tTutT = Txt(tutCard, "", F_M, Pal.H(T_OR), TextAnchor.UpperLeft, "제목"); tTutP = Txt(tutCard, "", F_S, INK, TextAnchor.UpperLeft);
            var tx = RT("그만 보기", tutCard); tx.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Place(tx, new Vector2(1, 1), new Vector2(-6, -6), new Vector2(56, 56), new Vector2(1, 1)); var txi = Img(tx, CLR, null, true);
            var xi = Icon(tx, "x", Vector2.zero, 24); xi.color = Pal.H("#9fb8d6"); var txb = tx.gameObject.AddComponent<Button>(); txb.targetGraphic = txi; txb.onClick.AddListener(() => { S.tut = 7; TutUI(); });
            // 아래: 눈덩이 크기와 붙은 코인
            ballCard = Card("눈덩이 정보", hud, 35, 6, false); Place(ballCard, new Vector2(0, 0), new Vector2(24, 52), new Vector2(286, 78), new Vector2(0, 0));
            Icon(ballCard, "ball", new Vector2(42, 3), 60, new Vector2(0, .5f)); tSize = Txt(ballCard, "", F_L, INK, TextAnchor.MiddleLeft, "크기"); Place(tSize.rectTransform, new Vector2(0, .5f), new Vector2(80, 3), new Vector2(84, 60), new Vector2(0, .5f));
            Icon(ballCard, "coin", new Vector2(182, 3), 42, new Vector2(0, .5f)); tBank = Txt(ballCard, "", F_M, GOLD, TextAnchor.MiddleLeft, "붙은 코인"); Place(tBank.rectTransform, new Vector2(0, .5f), new Vector2(208, 3), new Vector2(76, 60), new Vector2(0, .5f)); ballCard.gameObject.SetActive(false);
            hintCard = RT("힌트", hud); Place(hintCard, new Vector2(.5f, 0), new Vector2(0, 262), new Vector2(560, 54), new Vector2(.5f, 0)); Img(hintCard, new Color(.14f, .25f, .46f, .78f), Round(26));
            tHint = Txt(hintCard, "", F_S, Color.white, TextAnchor.MiddleCenter, "힌트"); Fill(tHint.rectTransform); hintCard.gameObject.SetActive(false);
            Image si; var st = Pill(hud, "snow", 164, 46, out si, SUB, F_S); st.text = "저장했어요"; savingCard = (RectTransform)st.transform.parent; Place(savingCard, new Vector2(0, 0), new Vector2(24, 142), new Vector2(176, 51), new Vector2(0, 0)); savingCard.gameObject.SetActive(false);
            keysCard = Card("키", hud, 28, 7, false); Place(keysCard, new Vector2(0, 0), new Vector2(18, 18), new Vector2(372, 160), new Vector2(0, 0));
            var ky = Txt(keysCard, $"{Hi("WASD")} 이동   {Hi("Shift")} 달리기\n{Hi("E")} 굴리기 / 놓기   {Hi("Space")} 뻥 차기\n{Hi("B")} 꾸미기   {Hi("Esc")} 메뉴", F_S, INK, TextAnchor.MiddleLeft); Pad(ky.rectTransform, 24, 8, 12, 0); ky.lineSpacing = 1.35f;
            // KICK 버튼 (휴대폰)
            var kr = RT("KICK", hud); kickBtn = kr; Place(kr, new Vector2(1, 0), new Vector2(-26, 44), new Vector2(184, 194), new Vector2(1, 0));
            var kimg = Img(kr, C_GO, Slab(91, 10, false), true);
            var krim = RT("테", kr); Pad(krim, 9, 19, 9, 9); Img(krim, new Color(1, 1, 1, .22f), Round(82));
            var kic = Icon(kr, "shoe", new Vector2(0, 22), 112); kic.rectTransform.localRotation = Quaternion.Euler(0, 0, 14);
            var kt = tKick = Stroke(Txt(kr, "KICK", F_XL, Color.white, TextAnchor.MiddleCenter, "글씨"), Pal.H("#b8500f"), 3.5f, 2); Place(kt.rectTransform, new Vector2(.5f, 0), new Vector2(0, 16), new Vector2(180, 56), new Vector2(.5f, 0));
            var kb = kr.gameObject.AddComponent<Button>(); kb.targetGraphic = kimg; kb.transition = Selectable.Transition.None;
            kb.onClick.AddListener(() => { if (panel == null || panel == "shop") { Kick(); kickPress = .15f; } });
            // 끌기 표시
            ring = RT("끌기", hud); ring.sizeDelta = new Vector2(180, 180); Img(ring, new Color(1, 1, 1, .28f), Round(89)); ring.gameObject.AddComponent<Canvas>();
            ringDot = RT("점", ring); ringDot.sizeDelta = new Vector2(78, 78); Img(ringDot, Color.white, Icons.Get("ball")).type = Image.Type.Simple; ring.gameObject.SetActive(false);
            popLayer = RT("떠오르는 글씨", hud); Fill(popLayer); popLayer.gameObject.AddComponent<Canvas>(); // 글씨가 움직일 때 화면 UI 전체를 다시 그리지 않게 따로 나눈다
            bubble = Card("말풍선", hud, 27, 5, false); bubble.sizeDelta = new Vector2(320, 60); bubble.pivot = new Vector2(.5f, 0); tBubble = Txt(bubble, "", F_S, INK, TextAnchor.MiddleCenter, "말"); Pad(tBubble.rectTransform, 8, 5, 8, 0);
            tBanner = Stroke(Txt(canvas.transform, "", 64, Color.white, TextAnchor.MiddleCenter, "배너"), NAVY, 5, 4); Place(tBanner.rectTransform, new Vector2(.5f, .72f), Vector2.zero, new Vector2(700, 180));

            BuildShop(); BuildDex(); BuildMenu(); BuildWM(); BuildClear(); BuildGacha(); BuildPhoto(); Build60(); BuildTitle();
            hud.gameObject.SetActive(false);
        }
        static string Hi(string s) => $"<color={T_OR}>{s}</color>";

        void BuildTitle()
        {
            var r = RT("타이틀", canvas.transform); Fill(r); titleGo = r.gameObject;
            var bg = RT("아래 그늘", r); bg.anchorMin = Vector2.zero; bg.anchorMax = new Vector2(1, .62f); bg.offsetMin = bg.offsetMax = Vector2.zero; Img(bg, new Color(.12f, .24f, .5f, .62f), Fade());
            var tex = Resources.Load<Texture2D>("SnowKickUI/title"); // 글자를 그림으로 만든 로고
            titleLogo = RT("로고", r); Place(titleLogo, new Vector2(.5f, .67f), Vector2.zero, new Vector2(480, 480 * (tex != null ? (float)tex.height / tex.width : .77f)));
            if (tex != null) { var ri = titleLogo.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
            else { var t = Stroke(Txt(titleLogo, "눈 굴리고!\n차고! 치우고!", 96, Color.white), NAVY, 6, 6); Fill(t.rectTransform); }
            var p = Stroke(Txt(r, "눈덩이와 함께하는 겨울 대청소", F_L, Color.white, TextAnchor.MiddleCenter, "부제"), NAVY, 3, 2); Place(p.rectTransform, new Vector2(.5f, .21f), new Vector2(0, 96), new Vector2(700, 48), new Vector2(.5f, .5f));
            var b = Btn(r, "시작하기", StartGame, K.Go, 108, 340, F_XL); titleBtn = Place((RectTransform)b.transform, new Vector2(.5f, .21f), Vector2.zero, new Vector2(340, 108), new Vector2(.5f, .5f));
            var q = Txt(r, "화면 아무 데나 눌러도 시작해요", F_S, Color.white); Place(q.rectTransform, new Vector2(.5f, .21f), new Vector2(0, -88), new Vector2(600, 36), new Vector2(.5f, .5f));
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
            shopCard = Window("shop", "모닥불 상점", out var body, false, 672, 760);
            var v = VList(body, 14); Fill(v);
            var tabs = HList(v, 10, TextAnchor.MiddleLeft); LE(tabs, 60);
            shopTab0 = Btn(tabs, "장비", () => { shopTab = 0; ShopUI(); }, K.Blue, 60, 140); shopTab1 = Btn(tabs, "뽑기", () => { shopTab = 1; ShopUI(); }, K.Blue, 60, 140);
            LE(RT("빈칸", tabs), 10, -1, 1);
            shopCoin = Pill(tabs, "coin", 190, 50, out _, GOLD); LE(shopCoin.transform.parent.GetComponent<RectTransform>(), 55, 190);
            var sc = Scroll(v, out shopList); LE(sc, 200).flexibleHeight = 1;
        }
        static readonly string[] GICON = { "clover", "magnet", "glove", "shoe" };
        public void ShopUI()
        {
            if (shopList == null || !panels["shop"].activeSelf) return;
            ClearKids(shopList); shopCoin.text = Num(S.coin);
            Tab(shopTab0, shopTab == 0); Tab(shopTab1, shopTab == 1);
            if (shopTab == 0)
            {
                int gm = GMaxL;
                if (MI == 14) { var row = Row(shopList, "생선 통조림", "1분 동안 엄마 곰이 얌전해져요\n그동안 보물상자를 열 수 있어요", "o_heart", 96); if (fedT > 0) Btn(row, "먹는 중", null, K.Plain, 64, 150).interactable = false; else { var b = Btn(row, Num(FISHC), BuyFish, K.Go, 64, 150, F_M, "coin"); b.interactable = S.coin >= FISHC; } }
                if (MI == 17) { var row = Row(shopList, "강아지 간식", S.dog == 2 ? "강아지가 떠나 버렸어요…" : "목장 강아지가 친구가 돼서\n내 뒤를 졸졸 따라와요", "o_heart", 96); if (S.dog != 0) Btn(row, S.dog == 1 ? "친구!" : "없어요", null, K.Plain, 64, 150).interactable = false; else { var b = Btn(row, Num(TREATC), BuyTreat, K.Go, 64, 150, F_M, "coin"); b.interactable = S.coin >= TREATC; } }
                if (MI == 19) { var row = Row(shopList, "집합! 호루라기", isNight ? "밤에는 다들 집에서 쉬어요\n낮에 다시 불어 봐요" : "1분 동안 마을 사람들이\n트리 앞에 모여요", "bell", 96); if (gatherT > 0) Btn(row, "모이는 중", null, K.Plain, 64, 150).interactable = false; else { var b = Btn(row, Num(GATHERC), BuyGather, K.Go, 64, 150, F_M, "coin"); b.interactable = S.coin >= GATHERC && !isNight; } }
                for (int n = 0; n < GearData.Keys.Length; n++)
                {
                    var k = GearData.Keys[n]; var g = GearData.G[k]; int v = S.Gear(k), nx = Mathf.Min(10, v + 1);
                    var row = Row(shopList, g.lv[nx], (v < 10 ? $"<color={T_OR}>Lv.{v} > Lv.{nx}</color>" : $"<color={T_MINT}>Lv.10 최고 단계</color>") + "\n" + g.d(g.v[nx], nx), GICON[n], 96);
                    if (v >= 10) Btn(row, "완료", null, K.Plain, 64, 150).interactable = false;
                    else if (v >= gm) Btn(row, gm < 7 ? "맵 6부터" : gm < 9 ? "맵 12부터" : "맵 16부터", null, K.Plain, 64, 150).interactable = false;
                    else { int c = g.cost[v]; var b = Btn(row, Num(c), () => BuyGear(k), K.Go, 64, 150, F_M, "coin"); b.interactable = S.coin >= c; }
                }
            }
            else
            {
                var box = VList(shopList, 12, 22); Img(box, SOFT, Round(24)); box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
                var ib = RT("캡슐", box); LE(ib, 150); Icon(ib, "capsule", Vector2.zero, 150);
                Txt(box, "눈꽃 캡슐 뽑기", F_L, INK); Txt(box, "트리 장식이나 마을 장식이 하나 나와요", F_S, SUB);
                var ch = HList(box, 8); LE(ch, 66); string[] pc = { "52%", "28%", "13%", "5.5%", "1.5%" };
                for (int i = 0; i < 5; i++) { var q = RT("확률", ch); Img(q, Color.white, Round(16)); LE(q, 66, 104); var t = Txt(q, $"<color=#{ColorUtility.ToHtmlStringRGB(Pal.RC[i])}>{Pal.RN[i]}</color>\n{pc[i]}", F_S, INK); Fill(t.rectTransform); t.lineSpacing = .95f; }
                var bs = HList(box, 14); LE(bs, 76); int c5 = GachaC * 5 - GachaC / 2;
                var b1 = Btn(bs, $"1번 {Num(GachaC)}", () => Gacha(1), K.Blue, 76, 260, F_M, "coin"); b1.interactable = S.coin >= GachaC;
                var b5 = Btn(bs, $"5번 {Num(c5)}", () => Gacha(5), K.Go, 76, 260, F_M, "coin"); b5.interactable = S.coin >= c5;
            }
        }

        // ───────── 마을 꾸미기 (도감) ─────────
        string dexTab = "o";
        static string DIcon(DexDef d) => d.t == "v" ? "v_" + d.k : d.k == "ball" ? "ball_" + d.i : "o_" + d.k;
        void BuildDex()
        {
            Window("dex", "마을 꾸미기", out var body, true, 672, 1130);
            var v = VList(body, 14); Fill(v);
            var top = HList(v, 14, TextAnchor.MiddleLeft); LE(top, 76); var ib = RT("집", top); LE(ib, 76, 76); Icon(ib, "v_h1", Vector2.zero, 80);
            var tv = VList(top, 6); LE(tv, -1, -1, 1); dexInfo = Txt(tv, "", F_M, INK, TextAnchor.MiddleLeft); LE(dexInfo, 34); dexBar = MakeBar(tv, 356, 28, C_MINT); LE(dexBar.root, 28, 356); tv.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            dexSell = Btn(top, "겹친 것 팔기", SellDups, K.Go, 64, 164, F_S);
            var tabs = HList(v, 10, TextAnchor.MiddleLeft, true); LE(tabs, 60);
            dexTab0 = Btn(tabs, "트리 장식", () => { dexTab = "o"; DexUI(); }, K.Blue, 60, 190); dexTab1 = Btn(tabs, "마을 장식", () => { dexTab = "v"; DexUI(); }, K.Blue, 60, 190); dexTab2 = Btn(tabs, "이벤트", () => { dexTab = "e"; DexUI(); }, K.Blue, 60, 190);
            var sc = Scroll(v, out dexList); LE(sc, 200).flexibleHeight = 1;
        }
        public void DexUI()
        {
            if (!panels["dex"].activeSelf) return;
            ClearKids(dexList); Tab(dexTab0, dexTab == "o"); Tab(dexTab1, dexTab == "v"); Tab(dexTab2, dexTab == "e");
            int dn = 0, dc = 0; for (int i = 0; i < 50; i++) if (S.dex[i] > 1) { dn += S.dex[i] - 1; dc += (S.dex[i] - 1) * B.RSELL[Dex.All[i].r]; }
            dexSell.gameObject.SetActive(dn > 0 && dexTab != "e"); if (dn > 0) SetBtn(dexSell, $"겹친 것 팔기\n+{Num(dc)}"); dexSell.GetComponentInChildren<Text>().lineSpacing = .9f;
            if (dexTab == "e") { EventDexUI(); return; }
            dexInfo.text = $"{VillageLevel}  <color={T_SUB}>{DexN}/50</color>"; dexBar.Set(DexN / 50f);
            RectTransform grid = null; int col = 0;
            for (int r = 0; r < 5; r++) foreach (var d in Dex.R[r])
                {
                    if (d.t != dexTab) continue;
                    if (grid == null || col == 3) { grid = HList(dexList, 12, TextAnchor.MiddleLeft); LE(grid, 252); col = 0; }
                    col++;
                    int ix = Dex.Index(d.r, d.i); int q = S.dex[ix]; bool hid = S.hid[ix];
                    var it = RT("장식", grid); Img(it, q > 0 ? SOFT : Pal.H("#f3f7fb"), Round(24)); LE(it, 252, 200);
                    var ic = Icon(it, q > 0 ? DIcon(d) : "q", new Vector2(0, -62), q > 0 ? 104 : 76, new Vector2(.5f, 1)); if (q == 0) ic.color = new Color(1, 1, 1, .7f); else if (hid) ic.color = new Color(1, 1, 1, .4f);
                    if (q > 1) { var n = Stroke(Txt(it, "x" + q, F_M, Color.white), C_GO, 3); Place(n.rectTransform, new Vector2(1, 1), new Vector2(-12, -8), new Vector2(70, 34), new Vector2(1, 1)); n.alignment = TextAnchor.MiddleRight; }
                    var nm = Txt(it, q > 0 ? d.n : "???", F_S, q > 0 ? INK : SUB, TextAnchor.MiddleCenter, "이름"); Place(nm.rectTransform, new Vector2(.5f, 1), new Vector2(0, -120), new Vector2(188, 30), new Vector2(.5f, 1));
                    var rn = Txt(it, Pal.RN[d.r], F_S, Pal.RC[d.r], TextAnchor.MiddleCenter, "등급"); Place(rn.rectTransform, new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(180, 28), new Vector2(.5f, 1));
                    if (q > 0) { var b = Btn(it, hid ? "꺼내기" : "숨기기", () => { S.hid[ix] = !S.hid[ix]; Snd("item"); RefreshVillage(); DexUI(); Save(); }, hid ? K.Go : K.Plain, 48, 132, F_S); Place((RectTransform)b.transform, new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(132, 48), new Vector2(.5f, 0)); }
                }
        }
        static readonly int[] EVMAP = { 1, 2, 2, 3, 3, 4, 4, 4, 5, 5, 5, 6, 7, 8, 9, 10, 11, 11, 12, 13, 13, 14, 14, 15, 15, 15, 16, 16, 16, 16, 17, 17, 17, 17, 18, 19, 20, 20, 20 };
        static readonly string[] EVHINT = { "머리 없는 눈사람에게 머리를 만들어 줘요", "눈이 잔뜩 쌓인 나무가 있대요", "그루터기 다섯 개가 나란히…", "언덕 꼭대기에서 큰 걸 굴려 볼까요", "왼쪽 아래 언덕의 눈을 모두 치워요", "산길 어딘가 얼어붙은 종", "밤에 켜지는 등불을 따라가요", "길이가 다른 고드름 다섯 개", "밤하늘을 잘 봐요", "오로라가 뜬 밤, 아주 큰 눈덩이로", "맵 1~5 이벤트를 모두 찾고 정상에 올라요", "윗층 가장자리를 걸어 봐요", "바람 부는 날 출렁다리를 건너요", "동굴 천장을 조심해요", "폭포 근처에서 기다려 봐요", "바람 부는 능선에서 눈덩이를 굴려요", "구름 위에서 하늘을 봐요", "꼭대기에 있는 종을 울려 봐요", "비탈에서 우르르 소리가 나면…", "얼음 위에 아주 큰 눈덩이를 올리면?", "호수에 의자가 하나 있어요", "꼭대기에 썰매가 기다려요", "위에서 뭔가 굴러와요", "밤에 살금살금 곰 굴로", "빨간 줄 공을 차 봐요", "낮에 곰 굴 앞은 조심해요", "따뜻한 물에 몸을 담가 봐요", "온천에 눈덩이를 넣으면?", "온천에 오래 있어 봐요", "온천에 누가 놀러 와요", "숲에서 기다리면 두두두…", "사슴이 지나간 자리를 봐요", "찍찍 소리를 따라가요", "큰 자작나무를 뻥 차 봐요", "강아지에게 간식을 사 줘요", "기찻길의 눈을 치워요", "문 앞에서 똑똑똑", "아이들이 노는 곳으로 가요", "마지막 마을을 다 치워요" };
        void EventDexUI()
        {
            dexInfo.text = $"찾은 이벤트  <color={T_SUB}>{EvCount()}/{EVS.Length}</color>"; dexBar.Set((float)EvCount() / EVS.Length);
            for (int i = 0; i < EVS.Length; i++)
            {
                bool f = EvHas(EVS[i]);
                var row = Row(dexList, f ? EVN[i] : "???", $"<color={T_OR}>맵 {EVMAP[i]}</color>  " + (f ? "찾았어요!" : EVHINT[i]), f ? "o_star" : "q", 76);
                if (f) row.GetComponent<Image>().color = Pal.H("#fff3cc");
            }
        }
        void SellDups()
        {
            int n = 0, c = 0; for (int i = 0; i < 50; i++) if (S.dex[i] > 1) { n += S.dex[i] - 1; c += (S.dex[i] - 1) * B.RSELL[Dex.All[i].r]; S.dex[i] = 1; }
            if (n == 0) { Warn("겹친 장식이 없어요"); return; }
            S.coin += c; Snd("fan"); Toast($"겹친 장식 {n}개를 팔았어요\n코인 +{c:N0}", 3, "coin"); DexUI(); Save();
        }

        // ───────── 메뉴 ─────────
        bool wipeSure;
        void BuildMenu()
        {
            Window("menu", "잠깐 쉬기", out var body, true, 600, 800);
            var sc = Scroll(body, out var v); Fill(sc);
            menuInfo = Txt(v, "", F_M, INK); LE(menuInfo, 44);
            Btn(v, "계속하기", () => Show(null), K.Go, 84, -1, F_L);
            Btn(v, "월드맵", () => Show("wm"), K.Blue, 76, -1, F_M, "map", true);
            Btn(v, "마을 꾸미기", () => Show("dex"), K.Blue, 76, -1, F_M, "tree", true);
            sndBtnT = Btn(v, "", () => { S.mute = !S.mute; MenuUI(); Save(); }, K.Plain, 76, -1, F_M, "sound", true).GetComponentInChildren<Text>();
            wipeBtnT = Btn(v, "", () =>
            {
                if (!wipeSure) { wipeSure = true; MenuUI(); return; }
                bool m = S.mute; WipeMaps(); S = new SaveState(); S.mute = m; S.Fix(); Enter(0); P.x = B.FIRE.x; P.z = 1.9f; P.a = 0; P.moved = 0; Show(null); Save(); Toast("처음부터 다시 시작해요");
            }, K.Plain, 76, -1, F_M, "snow", true).GetComponentInChildren<Text>();
            var n = Txt(v, "치운 눈과 눈덩이는 저절로 저장돼요", F_S, SUB); LE(n, 40);
            Btn(v, "발표용 테스트 도구", () => { toolBox.gameObject.SetActive(!toolBox.gameObject.activeSelf); }, K.Plain, 60, -1, F_S);
            toolBox = VList(v, 10); toolBox.gameObject.SetActive(false);
            var grid = (RectTransform)null; int col = 0;
            void tool(string s, Action a)
            {
                if (grid == null || col == 2) { grid = HList(toolBox, 10, TextAnchor.MiddleCenter, true); LE(grid, 60); col = 0; }
                col++; var b = Btn(grid, s, () => { a(); Show(null); Toast("테스트 도구를 썼어요"); Save(); }, K.Plain, 60, 260, F_S);
            }
            tool("코인 +500", () => S.coin += 500);
            tool("코인 +100,000", () => S.coin += 100000);
            tool("낮 / 밤", () => S.t = S.t < B.noon ? B.dusk + 40 : 120);
            tool("날씨 바꾸기", () => S.wx = (S.wx + 1) % 4);
            tool($"맵 1~{Maps.ReadyCount} 모두 열기", () => S.unl = Maps.ReadyCount - 1);
            tool("눈덩이 +2m", () => { var b = ball; if (b != null && !b.head) { setD(b, dia(b) + 2); b.n = Mathf.Max(b.n, 400); FixBall(b); } });
            tool("장식 5개 더", () => { var L = new List<int>(); for (int i = 0; i < 50; i++) if (S.dex[i] == 0) L.Add(i); for (int k = 0; k < 5 && L.Count > 0; k++) { int j = UnityEngine.Random.Range(0, L.Count); var d = Dex.All[L[j]]; L.RemoveAt(j); Give(d.r, d.i, true); } });
            tool("장식 50개 모두", () => { foreach (var d in Dex.All) if (S.dex[Dex.Index(d.r, d.i)] == 0) Give(d.r, d.i, true); });
            tool("장식 처음으로", () => { S.dex = new int[50]; S.hid = new bool[50]; S.dexDone = new bool[6]; RefreshVillage(); });
            tool("맵 이벤트 처음으로", () => { S.evs = ""; S.chest = ""; S.dog = 0; GoMap(MI); });
            tool("눈 96%까지 치우기", () => { for (int q = 0; q < N * N; q++) if (snow[q] == 1 && left > TOTAL * .04f) { snow[q] = 0; disp[q] = 0; left--; cleaned++; } maskDirty = true; });
            tool("이 맵 처음부터", () => { S.cleared = false; S.miles = 0; ResetMap(); });
        }
        void MenuUI()
        {
            menuInfo.text = $"맵 {MI + 1}. {MD.n}  <color={T_MINT}>{Mathf.FloorToInt(CleanPct * 100)}%</color>";
            sndBtnT.text = S.mute ? "소리 켜기" : "소리 끄기";
            wipeBtnT.text = wipeSure ? "정말요? 한 번 더 누르면 지워져요" : "처음부터 다시"; wipeBtnT.color = wipeSure ? Pal.H("#e0483e") : INK;
        }

        // ───────── 월드맵 ─────────
        int AgainCost(int i) { int s = 0; foreach (var v in Maps.MP[i].mile) s += v; return Mathf.Max(50, Mathf.RoundToInt(s * 4 * .1f / 10) * 10); }

        // ───────── 클리어, 60%, 뽑기 결과 ─────────
        void BuildClear()
        {
            Window("clear", "반짝반짝!", out var body, true, 640, 850);
            var v = VList(body, 14); Fill(v);
            var art = RT("그림", v); LE(art, 130); Icon(art, "o_star", new Vector2(-124, -10), 88); Icon(art, "v_man", new Vector2(0, 0), 134); Icon(art, "o_star", new Vector2(124, -10), 88);
            clearH = Txt(v, "", F_XL, Pal.H(T_OR)); clearP = Txt(v, "", F_M, INK);
            Text stat(Transform p, string ic, string label) { var r = HList(p, 10, TextAnchor.MiddleLeft); Img(r, SOFT, Round(20)); r.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(12, 10, 8, 8); LE(r, 76, 280); var ib = RT("아이콘틀", r); LE(ib, 56, 56); Icon(ib, ic, Vector2.zero, 56); var tv = VList(r, 0); LE(tv, -1, -1, 1); Txt(tv, label, F_S, SUB, TextAnchor.MiddleLeft); return Txt(tv, "", F_M, INK, TextAnchor.MiddleLeft); }
            var r1 = HList(v, 12, TextAnchor.MiddleCenter, true); LE(r1, 76); clearT = stat(r1, "sun", "걸린 시간"); clearD = stat(r1, "ball", "마지막 눈덩이");
            var r2 = HList(v, 12, TextAnchor.MiddleCenter, true); LE(r2, 76); clearN = stat(r2, "o_cone", "붙인 물건"); clearDx = stat(r2, "v_h1", "모은 장식");
            clearNext = Btn(v, "", () => { if (MI == 19) PhotoStart(); else GoMap(MI + 1); }, K.Go, 84, -1, F_L);
            Btn(v, "눈을 다시 쌓고 또 치우기", ResetMap, K.Plain, 64);
            var row = HList(v, 12, TextAnchor.MiddleCenter, true); LE(row, 64);
            Btn(row, "월드맵", () => Show("wm"), K.Blue, 64, 270); Btn(row, "둘러보기", () => { cine = null; Show(null); }, K.Blue, 64, 270);
        }
        void ClearUI()
        {
            int t = Mathf.FloorToInt(S.time); bool nx = MI + 1 < Maps.ReadyCount; var n = nx ? Maps.MP[MI + 1] : null;
            clearH.text = $"{MD.n} 청소 끝!";
            clearP.text = MI == 10 && cine != null && cine.first ? "별빛 산 정상에서 해가 떠올라요!\n이제 산 반대편으로 내려가요" : nx ? (cine != null && cine.first ? $"맵 {MI + 2}. {n.n} 맵이 열렸어요" : "이번에도 반짝반짝하게 치웠어요") : $"맵 {Maps.ReadyCount}개를 모두 치웠어요! 정말 대단해요\n마을 사람들과 다 같이 사진을 찍어요";
            clearT.text = $"{t / 60}분 {t % 60}초"; clearD.text = finD > 0 ? mt(finD) : "-"; clearN.text = $"{S.stk}개"; clearDx.text = $"{DexN}/50";
            clearNext.gameObject.SetActive(nx || MI == 19); SetBtn(clearNext, nx ? "다음 맵으로" : "마을 사람들과 마지막 사진 찍기");
        }
        /// 엔딩 사진: 하얀 사진 틀을 화면에 씌운다 (안쪽은 진짜 게임 화면이 그대로 보인다)
        void BuildPhoto()
        {
            var root = RT("창 photo", canvas.transform); Fill(root); Color paper = Pal.H("#fffaf0"), dim = new Color(.13f, .16f, .28f, .55f);
            var hole = RT("사진", root); hole.anchorMin = new Vector2(.5f, .5f); hole.anchorMax = new Vector2(.5f, .5f); hole.sizeDelta = new Vector2(640, 660); hole.anchoredPosition = new Vector2(0, 60);
            void bar(string n, float x, float y, float w, float h, Color c) { var b = RT(n, hole); Place(b, new Vector2(.5f, .5f), new Vector2(x, y), new Vector2(w, h)); Img(b, c, null, true); }
            const float D = 2200, W = 640, H = 660, E = 26, F = 150; // 바깥은 어둡게, 안쪽 테두리는 사진 종이
            bar("위 어둠", 0, H / 2 + E + D / 2, D * 2, D, dim); bar("아래 어둠", 0, -H / 2 - F - D / 2, D * 2, D, dim); bar("왼쪽 어둠", -W / 2 - E - D / 2, (E - F) / 2, D, H + E + F, dim); bar("오른쪽 어둠", W / 2 + E + D / 2, (E - F) / 2, D, H + E + F, dim);
            bar("위", 0, H / 2 + E / 2, W + E * 2, E, paper); bar("아래", 0, -H / 2 - F / 2, W + E * 2, F, paper); bar("왼쪽", -W / 2 - E / 2, 0, E, H, paper); bar("오른쪽", W / 2 + E / 2, 0, E, H, paper);
            var t = Txt(hole, "포근한 겨울마을, 마지막 사진", F_L, INK); Place(t.rectTransform, new Vector2(.5f, 0), new Vector2(0, -52), new Vector2(640, 48), new Vector2(.5f, .5f));
            var s = Txt(hole, "끝까지 함께 치워 줘서 고마워요!", F_S, SUB); Place(s.rectTransform, new Vector2(.5f, 0), new Vector2(0, -100), new Vector2(640, 36), new Vector2(.5f, .5f));
            var ok = Btn(root, "좋아요!", PhotoEnd, K.Go, 84, 260, F_L); Place((RectTransform)ok.transform, new Vector2(.5f, .5f), new Vector2(0, -H / 2 - F - 10), new Vector2(260, 84), new Vector2(.5f, .5f));
            root.gameObject.SetActive(false); panels["photo"] = root.gameObject;
        }
        void BuildGacha() { Window("gacha", "뽑기 결과", out var body, true, 620, 800); var sc = Scroll(body, out gachaBox); Fill(sc); }
        void GachaResult(List<(int, int, bool)> got)
        {
            Show("gacha"); ClearKids(gachaBox);
            foreach (var (ra, id, nw) in got)
            {
                var d = Dex.R[ra][id];
                Row(gachaBox, d.n + (nw ? $"  <color={T_OR}>NEW!</color>" : ""), $"<color=#{ColorUtility.ToHtmlStringRGB(Pal.RC[ra])}>{Pal.RN[ra]}</color>  {(d.t == "o" ? "트리 장식" : "마을 장식")}", DIcon(d), got.Count == 1 ? 150 : 84);
            }
            var n = Txt(gachaBox, $"모은 장식 {DexN}/50\n장식은 바로 마을에 놓여요", F_S, SUB); LE(n, 64);
            Btn(gachaBox, "좋아요!", () => Show("shop"), K.Go, 76, -1, F_L);
            Later(.3f, () => Snd(got.Exists(g => g.Item1 > 2) ? "fan" : "coin"));
        }
        void Build60()
        {
            var r = Card("60% 알림", canvas.transform, 36, 9); Place(r, new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(560, 330), new Vector2(.5f, .5f)); u60Box = r; SnowCap(r, 560);
            Icon(r, "flag", new Vector2(0, -78), 104, new Vector2(.5f, 1));
            var h = Txt(r, "다음 맵이 열렸어요!", F_XL, C_MINT); Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -138), new Vector2(520, 52), new Vector2(.5f, 1));
            u60T = Txt(r, "", F_S, SUB); Place(u60T.rectTransform, new Vector2(.5f, 1), new Vector2(0, -190), new Vector2(520, 32), new Vector2(.5f, 1));
            var row = HList(r, 14); Place(row, new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(510, 72), new Vector2(.5f, 0));
            Btn(row, "더 치울래요", () => u60Box.gameObject.SetActive(false), K.Plain, 72, 246); Btn(row, "다음 맵으로", () => { u60Box.gameObject.SetActive(false); GoMap(MI + 1); }, K.Go, 72, 246);
            r.gameObject.SetActive(false);
        }
        void Show60()
        {
            if (S.seen60[MI]) return; S.seen60[MI] = true;
            u60T.text = $"맵 {MI + 2}. {Maps.MP[MI + 1].n}   100% 치우면 보상도 받아요"; u60Box.gameObject.SetActive(true);
            Later(12, () => { if (u60Box) u60Box.gameObject.SetActive(false); });
        }

        // ───────── 창 열고 닫기 ─────────
        public void Show(string k)
        {
            if (panel == "shop" && k != "shop") shopSnooze = true;
            if (panel == "clear" && k != "clear") cine = null;
            if (panel == "photo" && k != "photo") photoOn = false;
            if (panel == "title" && k == null && !started) return;
            panel = k;
            foreach (var kv in panels) kv.Value.SetActive(kv.Key == k);
            if (k != null && k != "shop") { P.rolling = false; Kroll = false; DragEnd(dragId); }
            if (k == "shop") ShopUI(); if (k == "dex") DexUI(); if (k == "menu") { wipeSure = false; toolBox.gameObject.SetActive(false); MenuUI(); } if (k == "wm") WMUI();
            TutUI();
        }

        // ───────── 알림과 떠오르는 글씨 ─────────
        /// 알림: 아이콘(없으면 생략) + 글자. 글자 길이에 맞춰 판 크기가 정해진다
        public void Toast(string s, float sec = 3, string icon = null)
        {
            if (toasts == null) return;
            float maxW = toasts.sizeDelta.x, ix = icon != null ? 48 : 0;
            var c = Card("알림", toasts, 26, 6, false);
            var t = Txt(c, s, F_S, INK); Pad(t.rectTransform, 22 + ix, 14, 22, 8);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; float pw = 0; int lines = 0; string all = s;
            foreach (var ln in all.Split('\n')) { t.text = ln; float w1 = t.preferredWidth; pw = Mathf.Max(pw, w1); lines += Mathf.Max(1, Mathf.CeilToInt(w1 / (maxW - 46 - ix))); }
            t.text = all; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            LE(c, 32 + lines * 28, Mathf.Min(maxW, pw + 50 + ix));
            if (icon != null) Icon(c, icon, new Vector2(40, 3), 44, new Vector2(0, .5f));
            while (toasts.childCount > 3) DestroyImmediate(toasts.GetChild(0).gameObject);
            Destroy(c.gameObject, sec);
        }
        public void Toast(string s, float sec, Color dot) => Toast(s, sec, "o_star");
        string lastWarn = ""; float warnT;
        public void Warn(string s) { if (s == lastWarn && Time.time - warnT < 2.5f) return; lastWarn = s; warnT = Time.time; Snd("no"); Toast(s, 2.6f, "ball"); }
        void ItemToast(DexDef d, bool nw, int n)
        {
            Toast($"<color=#{ColorUtility.ToHtmlStringRGB(Pal.RC[d.r])}>{Pal.RN[d.r]}</color>  {d.n}\n<color={T_SUB}>{(nw ? (d.t == "o" ? "새 장식! 트리에 달렸어요" : "새 장식! 마을에 놓였어요") : $"{n}개째 모았어요")}</color>", 3.8f, DIcon(d));
        }
        class PopT { public RectTransform r; public Text t; public float age; public Vector3 w; public float off; }
        readonly List<PopT> pops = new List<PopT>(); float popLast; int popN;
        public void Pop(string s, string kind, float x, float y, float z)
        {
            if (popLayer == null) return;
            if (kind == "coin" && s.StartsWith("+") && !s.Contains("코인")) s += " 코인";
            popN = Time.time - popLast < .45f ? (popN + 1) % 4 : 0; popLast = Time.time;
            Color c = kind == "coin" ? Pal.H("#ffdc55") : kind == "green" ? Pal.H("#a8f5d8") : kind == "hurt" ? Pal.H("#ff9d8d") : Color.white;
            var t = Stroke(Txt(popLayer, s, F_L, c, TextAnchor.MiddleCenter, "팝"), kind == "coin" ? Pal.H("#8a4f12") : NAVY, 3, 1.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.rectTransform.sizeDelta = new Vector2(400, 50);
            pops.Add(new PopT { r = t.rectTransform, t = t, w = new Vector3(x, y + outH(x, z), z), off = -popN * 36 + (kind == "green" ? 38 : 0) });
        }
        public void Banner(string s) { if (tBanner && tBanner.text != s) tBanner.text = s; }
        void CleanHop() { hopT = .35f; }
        void SavedUI() { if (!savingCard) return; savingCard.gameObject.SetActive(panel == null && !(keysCard && keysCard.gameObject.activeSelf)); CancelInvoke(nameof(HideSaving)); Invoke(nameof(HideSaving), 1.4f); }
        void HideSaving() { if (savingCard) savingCard.gameObject.SetActive(false); }
        void RingShow(bool on, Vector2 screen, Vector2 d)
        {
            if (!ring) return; ring.gameObject.SetActive(on); if (!on) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, null, out var lp);
            ring.anchorMin = ring.anchorMax = new Vector2(.5f, .5f); ring.anchoredPosition = lp - hud.rect.center; ringDot.anchoredPosition = d / UIScale; ringDot.localRotation = Quaternion.Euler(0, 0, -d.x * 1.5f);
        }
        public void TutNext() { S.tut++; tutT = 0; Snd("item"); TutUI(); }
        public void TutUI()
        {
            if (!tutCard) return; bool on = S.tut < Tut.T.GetLength(0) && started && cine == null && toasts.childCount == 0 && panel == null;
            if (tutCard.gameObject.activeSelf != on) tutCard.gameObject.SetActive(on);
            if (on) { tTutT.text = Tut.T[S.tut, 0]; tTutP.text = IsMob ? Tut.Mob(Tut.T[S.tut, 1]) : Tut.T[S.tut, 1]; }
        }

        bool WorldToCanvas(Vector3 jsPos, out Vector2 lp)
        {
            lp = Vector2.zero; var sp = camU.WorldToScreenPoint(J2U(jsPos)); if (sp.z < 0) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(popLayer, sp, null, out lp)) return false;
            lp -= popLayer.rect.center; return true;
        }

        // ───────── 화면 크기에 맞춘 배치 (휴대폰 세로 / 가로·PC) ─────────
        int layW, layH; bool layMob; Rect laySafe;
        void Layout()
        {
            var sa = Screen.safeArea; bool mob = IsMob;
            if (layW == Screen.width && layH == Screen.height && layMob == mob && laySafe == sa) return;
            layW = Screen.width; layH = Screen.height; layMob = mob; laySafe = sa;
            bool port = layW < layH; scaler.matchWidthOrHeight = port ? 0 : 1;
            float k = port ? 720f / Mathf.Max(1, layW) : 1280f / Mathf.Max(1, layH); // 화면 픽셀 → UI 단위
            // 노치와 아래쪽 홈 막대를 피한다
            hud.offsetMin = new Vector2(sa.xMin * k, sa.yMin * k); hud.offsetMax = new Vector2(-(layW - sa.xMax) * k, -(layH - sa.yMax) * k);
            float H = layH * k, tw = port ? 400 : 560; toasts.sizeDelta = new Vector2(tw, 300); tutCard.sizeDelta = new Vector2(tw, tutCard.sizeDelta.y);
            hintCard.anchoredPosition = new Vector2(0, mob ? 262 : 118);
            Place(ballCard, mob ? new Vector2(0, 0) : new Vector2(.5f, 0), mob ? new Vector2(24, 52) : new Vector2(0, 26), new Vector2(286, 78));
            // 상점: 세로 화면에서는 아래에서 올라온 판, 가로 화면에서는 오른쪽 판 (캐릭터가 보이게)
            if (port) Place(shopCard, new Vector2(.5f, 0), new Vector2(0, 24 + sa.yMin * k), new Vector2(672, Mathf.Min(760, H * .6f)));
            else Place(shopCard, new Vector2(1, .5f), new Vector2(-28, -60), new Vector2(672, 800));
            titleLogo.localScale = Vector3.one * (port ? Mathf.Min(1, H * .46f / titleLogo.sizeDelta.y) : Mathf.Min(1, H * .46f / titleLogo.sizeDelta.y)); // 화면 위로 잘리지 않게
        }

        // ───────── 매 프레임 UI ─────────
        void UIUpdate(float dt)
        {
            if (!canvas) return;
            Layout(); AudioUpdate();
            if (!started)
            {
                float tt3 = Time.time; titleLogo.anchoredPosition = new Vector2(0, Mathf.Sin(tt3 * 1.6f) * 8); titleLogo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tt3 * 1.1f) * .8f);
                titleBtn.localScale = Vector3.one * (1 + Mathf.Sin(tt3 * 3.2f) * .025f); return;
            }
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.age += dt;
                if (p.age > 1.5f || !p.r) { if (p.r) Destroy(p.r.gameObject); pops.RemoveAt(i); continue; }
                if (WorldToCanvas(p.w, out var lp)) p.r.anchoredPosition = lp + new Vector2(0, p.off + Mathf.Lerp(10, 70, Sm(0, 1.5f, p.age)));
                float sc = p.age < .15f ? Mix(.6f, 1.1f, p.age / .15f) : p.age < .3f ? Mix(1.1f, 1, (p.age - .15f) / .15f) : 1; p.r.localScale = Vector3.one * sc;
                if (p.age > 1f) { var c = p.t.color; c.a = 1 - (p.age - 1) / .5f; p.t.color = c; }
            }
            bool live = cine == null && !photoOn && (panel == null || panel == "shop");
            string say = live ? EG.say : "";
            bubble.gameObject.SetActive(!string.IsNullOrEmpty(say));
            if (!string.IsNullOrEmpty(say)) { if (tBubble.text != say) { tBubble.text = say; tBubble.horizontalOverflow = HorizontalWrapMode.Overflow; bubble.sizeDelta = new Vector2(Mathf.Min(520, tBubble.preferredWidth + 48), 60); } if (WorldToCanvas(EggSayPos(), out var lp)) bubble.anchoredPosition = lp; }
            hudT -= dt; if (hudT <= 0) { hudT = .1f; HudTick(); }
            miniT -= dt; if (miniT <= 0) { miniT = Mob ? .5f : .25f; MiniMap(); }
            // 청소 게이지: 눈덩이가 길을 따라 굴러가면서 조금씩 커진다
            float v0 = cleanBar.V, v1 = Mathf.Clamp01(CleanPct); if (hopT > 0) hopT -= dt;
            if (Mathf.Abs(v0 - v1) > .0002f || hopT > -.1f)
            {
                float v = Mathf.Abs(v0 - v1) < .001f ? v1 : Mathf.Lerp(v0, v1, Mathf.Min(1, dt * 8)); cleanBar.Set(v);
                float hop = hopT > 0 ? Mathf.Sin(hopT / .35f * Mathf.PI) : 0;
                cleanBall.anchoredPosition = new Vector2(cleanBar.X(v), hop * 8); cleanBall.localRotation = Quaternion.Euler(0, 0, -v * 1440); cleanBall.localScale = Vector3.one * (.92f + v * .3f + hop * .08f);
            }
            if (S.coin != coinWas) { if (coinWas >= 0 && S.coin > coinWas) coinHop = .3f; coinWas = S.coin; tCoin.text = Num(S.coin); if (panel == "shop") shopCoin.text = tCoin.text; }
            if (coinHop > -.1f) { coinHop -= dt; coinIcon.rectTransform.localScale = Vector3.one * (1 + (coinHop > 0 ? Mathf.Sin(coinHop / .3f * Mathf.PI) * .25f : 0)); }
            if (kickPress > -.1f) { kickPress -= dt; kickBtn.localScale = Vector3.one * (kickPress > 0 ? .92f : 1); }
            if (tBanner) tBanner.enabled = cine != null;
        }
        void HudTick()
        {
            float hr = (6 + S.t / B.day * 24) % 24; int h = Mathf.FloorToInt(hr), mi = Mathf.FloorToInt(hr % 1 * 6) * 10;
            tClock.text = $"{h:00}:{mi:00}";
            wxIcon.sprite = Icons.Get(isNight && S.wx == 0 ? "moon" : S.wx == 0 ? "sun" : S.wx == 1 ? "cloud" : S.wx == 2 ? "snow" : "storm");
            tMapName.text = $"<color={T_SUB}>{MI + 1}.</color> {MD.n}";
            float a = CleanPct * 100; tClean.text = (a >= 100 ? "100" : a >= 10 ? Mathf.Floor(a).ToString("0") : (Mathf.Floor(a * 10) / 10).ToString("0.0")) + "%";
            flagIcon.color = a >= 60 ? Color.white : new Color(.8f, .87f, .95f, .95f);
            kickBtn.gameObject.SetActive(IsMob && !photoOn); keysCard.gameObject.SetActive(!IsMob && S.tut < 7 && panel == null);
            string s = ""; bool live = panel == null && cine == null && !photoOn, roll = live && P.rolling && ball != null && !ball.head;
            if (live)
            {
                float d = ball != null ? Hyp(ball.x - P.x, ball.z - P.z) - rad(ball.g) : 9;
                if (left <= 0 && ball != null) s = $"다 치웠어요! 남은 눈덩이 {balls.Count}개를 뻥 차요!";
                else if (!P.rolling && ball != null && d < 1.3f) s = IsMob ? (Facing(ball) ? "눈덩이 쪽으로 끌면 이어서 굴려요" : "KICK을 누르면 뻥!") : (Facing(ball) ? "E 이어서 굴리기    Space 뻥 차기" : "E 새 눈덩이    Space 뻥 차기");
            }
            if (live) { string rh = RideHint(); if (rh != null) s = rh; }
            if (tKick.text != KickWord) { tKick.text = KickWord; tKick.fontSize = KickWord == "KICK" ? F_XL : F_L + 4; }
            if (ballCard.gameObject.activeSelf != roll) ballCard.gameObject.SetActive(roll);
            if (roll) { tSize.text = mt(dia(ball)); tBank.text = Num(ball.bank); }
            if (tHint.text != s) { tHint.text = s; tHint.horizontalOverflow = HorizontalWrapMode.Overflow; if (s.Length > 0) hintCard.sizeDelta = new Vector2(Mathf.Min(660, tHint.preferredWidth + 56), 54); }
            if (hintCard.gameObject.activeSelf != s.Length > 0) hintCard.gameObject.SetActive(s.Length > 0);
            TutUI();
        }
        static readonly Color32 MC_SNOW = new Color32(247, 250, 255, 255), MC_HOT = new Color32(255, 140, 60, 255), MC_ICE = new Color32(168, 214, 246, 255), MC_OUT = new Color32(196, 214, 234, 255), MC_CAMP = new Color32(214, 182, 140, 255), MC_LAKE = new Color32(134, 206, 232, 255);
        static readonly Color32[] MCOL = { new Color32(150, 192, 122, 255), new Color32(124, 168, 112, 255), new Color32(160, 198, 120, 255), new Color32(170, 160, 146, 255), new Color32(156, 170, 190, 255) };
        int miniBlink;
        void MiniMap()
        {
            if (!miniTex) return; miniBlink++;
            bool hot = left <= TOTAL * .05f && miniBlink % 2 == 0;
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    int i = x * 2, j = (127 - y) * 2, q = j * N + i;
                    miniPx[y * 128 + x] = snow[q] == 1 ? (hot ? MC_HOT : hard[q] > 0 ? MC_ICE : MC_SNOW) : play[q] == 1 ? MI == 12 && OnIce(cx(q % N), cz(q / N)) ? MC_LAKE : MCOL[Mathf.Clamp(MD.vb, 0, 4)] : outA[q] != 0 ? MC_OUT : MC_CAMP;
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
            if (MI >= 10) Mini3((a, b, r, c) => dot(a, b, r, c));
            dot(P.x, P.z, 3, new Color32(226, 70, 43, 255));
            miniTex.SetPixels32(miniPx); miniTex.Apply(false);
            float zk = MD.mz <= 0 ? 1 : MD.mz;
            miniImg.uvRect = new Rect(.5f - .5f / zk, .5f - .5f / zk + .05f, 1 / zk, 1 / zk);
        }
    }
}
