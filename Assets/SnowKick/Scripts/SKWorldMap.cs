// 그림 월드맵 + UI 장식(카드 위에 소복이 쌓인 눈)
// 배경 그림: Resources/SnowKickUI/worldmap (지피티로 뽑은 클레이 일러스트). 없으면 하늘색 그라데이션.
// 그림 위에 점선 길과 맵 20개 동그라미를 코드로 그리고, 누르면 아래 카드에 정보와 '가기' 버튼이 뜬다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SnowKick
{
    public partial class SKGame
    {
        RectTransform wmContent, wmInfo; Text wmInfoT, wmInfoS; Button wmGo; Image wmFace; int wmSel = -1;
        readonly List<RectTransform> wmNodes = new List<RectTransform>();
        Sprite sSnowCap; ScrollRect wmScroll; int wmOpenMI = -1;

        /// 맵 동그라미 위치 (그림 아래쪽 0 → 위쪽 1). 지역 순서: 들판·숲·언덕·설산 입구·오로라 설산 → 계곡 → 동굴·폭포 → 정상 → 마을
        static Vector2 WMPos(int i)
        {
            float y = .055f + i * .0475f;
            float x = .5f + (.27f * Mathf.Sin(i * .95f + .3f) + .05f * Mathf.Sin(i * 2.3f)) * (1 - y * .4f); // 위로 갈수록 섬이 좁아짐
            return new Vector2(x, y);
        }

        /// 카드 윗변에 얹을 '쌓인 눈' 그림 (코드로 그림)
        Sprite SnowCapSprite()
        {
            if (sSnowCap) return sSnowCap;
            const int W = 512, H = 72;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H]; var r = new System.Random(11);
            // 아래 가장자리: 둥근 혹 여러 개 + 가끔 길게 흘러내린 방울
            var edge = new float[W]; float ph = (float)r.NextDouble() * 6;
            for (int x = 0; x < W; x++) edge[x] = 30 + 7 * Mathf.Sin(x * .045f + ph) + 4 * Mathf.Sin(x * .13f + 1.7f);
            for (int k = 0; k < 7; k++) { int cxp = 30 + r.Next(W - 60); float len = 10 + (float)r.NextDouble() * 16, w = 9 + (float)r.NextDouble() * 7; for (int x = 0; x < W; x++) { float d = (x - cxp) / w; if (Mathf.Abs(d) < 1) edge[x] -= len * Mathf.Sqrt(1 - d * d); } }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float yy = H - 1 - y; // 위쪽이 0
                    float top = 6 + 4 * Mathf.Sin(x * .03f + 2) + 2 * Mathf.Sin(x * .09f);
                    float a = Mathf.Clamp01(yy - top + .5f) * Mathf.Clamp01(edge[x] + 18 - yy + .5f);
                    float sh = Mathf.Clamp01((yy - (edge[x] + 12)) / 6); // 아래쪽 살짝 푸른 그늘
                    float hi = Mathf.Clamp01(1 - (yy - top) / 8);           // 위쪽 하이라이트
                    var c = Color.Lerp(new Color(.97f, .985f, 1), new Color(.80f, .87f, .97f), sh * .8f);
                    c = Color.Lerp(c, Color.white, hi * .6f);
                    px[y * W + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply();
            sSnowCap = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(.5f, 1), 100);
            return sSnowCap;
        }

        /// 카드 위에 눈을 얹는다
        void SnowCap(RectTransform card, float h = 34, float over = 10)
        {
            var r = RT("쌓인 눈", card); r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(.5f, 1);
            r.offsetMin = new Vector2(-6, -h + over); r.offsetMax = new Vector2(6, over);
            var i = Img(r, Color.white, SnowCapSprite()); i.raycastTarget = false;
        }

        // ───────── 월드맵 창 ─────────
        void BuildWM()
        {
            var root = RT("창 wm", canvas.transform); Fill(root);
            Img(root, new Color(.12f, .18f, .32f, .55f), null, true);
            var frame = Card("지도 틀", root, Pal.H("#fbfdff")); Place(frame, new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(700, 1180));
            SnowCap(frame, 40, 14);
            var title = Stroke(Txt(frame, "월드맵", 40, Color.white, TextAnchor.MiddleCenter, "제목", true), Pal.H("#4a6db0"), 3);
            Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(400, 60), new Vector2(.5f, 1));
            var x = IconBtn(frame, "x", () => Show(null), 60, Pal.orange); Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(-18, -26), new Vector2(60, 60), new Vector2(1, 1));

            // 지도(스크롤)
            var view = RT("지도 보기", frame); view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one; view.offsetMin = new Vector2(20, 210); view.offsetMax = new Vector2(-20, -104);
            Img(view, Pal.H("#cfe3f7"), sRound, true); view.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            wmContent = RT("지도", view); wmContent.anchorMin = new Vector2(0, 0); wmContent.anchorMax = new Vector2(1, 0); wmContent.pivot = new Vector2(.5f, 0);
            wmContent.sizeDelta = new Vector2(0, 660 * 1.5f); wmContent.anchoredPosition = Vector2.zero;
            sr.content = wmContent; sr.viewport = view; wmScroll = sr;

            var bgTex = Resources.Load<Texture2D>("SnowKickUI/worldmap");
            var bg = RT("배경 그림", wmContent); Fill(bg);
            if (bgTex != null) { var ri = bg.gameObject.AddComponent<RawImage>(); ri.texture = bgTex; ri.raycastTarget = false; }
            else { var gi = bg.gameObject.AddComponent<RawImage>(); gi.texture = Gradient(Pal.H("#eaf4ff"), Pal.H("#b9d6f2")); gi.raycastTarget = false; }

            // 점선 길
            for (int i = 0; i < 19; i++)
            {
                Vector2 a = WMPos(i), b = WMPos(i + 1);
                for (int k = 1; k < 6; k++)
                {
                    var p = Vector2.Lerp(a, b, k / 6f);
                    var d = RT("길", wmContent); d.anchorMin = d.anchorMax = p; d.pivot = new Vector2(.5f, .5f); d.sizeDelta = new Vector2(11, 11);
                    var im = Img(d, new Color(1, 1, 1, .92f), sCircle); Soft(im, 2, .25f);
                }
            }
            // 맵 동그라미
            wmNodes.Clear();
            for (int i = 0; i < Maps.MP.Count; i++)
            {
                int k = i; var p = WMPos(i);
                var n = RT("맵 " + (i + 1), wmContent); n.anchorMin = n.anchorMax = p; n.pivot = new Vector2(.5f, .5f); n.sizeDelta = new Vector2(66, 66);
                var img = Img(n, Color.white, sCircle, true); Soft(img, 4, .3f);
                var bt = n.gameObject.AddComponent<Button>(); bt.targetGraphic = img; bt.onClick.AddListener(() => { wmSel = k; Snd("tick"); WMUI(); });
                var ring = RT("테두리", n); Fill(ring, 6); Img(ring, Color.white, sCircle);
                var num = Txt(n, (i + 1).ToString(), 26, INK, TextAnchor.MiddleCenter, "번호", true); Fill(num.rectTransform);
                var st = Icon(n, "star", new Vector2(24, 24), 30); st.name = "별";
                var lk = Icon(n, "snow", Vector2.zero, 40); lk.name = "잠김";
                wmNodes.Add(n);
            }
            // 지금 있는 맵 위 캐릭터 표시
            var face = RT("나", wmContent); face.sizeDelta = new Vector2(54, 54); face.pivot = new Vector2(.5f, 0);
            wmFace = Img(face, Pal.orange, sCircle); Soft(wmFace, 3, .3f);
            Icon(face, "map", Vector2.zero, 32);

            // 아래 정보 카드
            wmInfo = Card("맵 정보", frame, Pal.H("#eef5ff")); wmInfo.anchorMin = new Vector2(0, 0); wmInfo.anchorMax = new Vector2(1, 0); wmInfo.pivot = new Vector2(.5f, 0);
            wmInfo.offsetMin = new Vector2(20, 20); wmInfo.offsetMax = new Vector2(-20, 190);
            wmInfoT = Txt(wmInfo, "", 30, INK, TextAnchor.UpperLeft, "이름", true); var tr = wmInfoT.rectTransform; tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(1, 1); tr.offsetMin = new Vector2(24, 70); tr.offsetMax = new Vector2(-24, -18);
            wmInfoS = Txt(wmInfo, "", 19, SUB, TextAnchor.UpperLeft, "설명"); var sr2 = wmInfoS.rectTransform; sr2.anchorMin = new Vector2(0, 0); sr2.anchorMax = new Vector2(1, 1); sr2.offsetMin = new Vector2(24, 14); sr2.offsetMax = new Vector2(-230, -64);
            wmGo = Btn(wmInfo, "가기", null, true, 24, 64, 190); Place((RectTransform)wmGo.transform, new Vector2(1, 0), new Vector2(-20, 20), new Vector2(190, 64), new Vector2(1, 0));
            root.gameObject.SetActive(false); panels["wm"] = root.gameObject;
        }

        static Texture2D Gradient(Color top, Color bottom)
        {
            var t = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[2 * 64]; for (int y = 0; y < 64; y++) { var c = Color.Lerp(bottom, top, y / 63f); px[y * 2] = px[y * 2 + 1] = c; }
            t.SetPixels32(px); t.Apply(); return t;
        }

        void WMUI()
        {
            if (wmContent == null) return;
            if (wmSel < 0 || wmSel >= Maps.MP.Count || wmOpenMI != MI) { wmSel = MI; wmOpenMI = MI; if (wmScroll) wmScroll.verticalNormalizedPosition = Mathf.Clamp01((WMPos(MI).y - .15f) / .7f); }
            for (int i = 0; i < wmNodes.Count; i++)
            {
                var m = Maps.MP[i]; bool on = i <= S.unl && m.ready; var o = S.store[i];
                var n = wmNodes[i]; var bg = n.GetComponent<Image>(); var ring = n.Find("테두리").GetComponent<Image>();
                var num = n.Find("번호").GetComponent<Text>();
                bool clr = o != null && o.cleared;
                bg.color = i == MI ? Pal.orange : clr ? Pal.H("#ffd23f") : on ? Pal.H("#7fd6c4") : Pal.H("#b8c3d3");
                ring.color = on ? Color.white : Pal.H("#e3e9f2");
                num.color = on ? INK : Pal.H("#8a96a8");
                n.Find("별").gameObject.SetActive(clr);
                n.Find("잠김").gameObject.SetActive(!on);
                num.gameObject.SetActive(on);
                n.localScale = Vector3.one * (i == wmSel ? 1.22f : 1);
            }
            var fr = (RectTransform)wmFace.transform; var fp = WMPos(MI); fr.anchorMin = fr.anchorMax = fp; fr.anchoredPosition = new Vector2(0, 30);

            var sm = Maps.MP[wmSel]; bool ok = wmSel <= S.unl && sm.ready; var so = S.store[wmSel];
            string pc = wmSel == MI ? Mathf.FloorToInt(CleanPct * 100) + "%" : so != null && so.cleared ? "클리어!" : so != null && so.has ? so.pc + "%" : "아직 안 가 봤어요";
            wmInfoT.text = $"{wmSel + 1}. {sm.n}";
            wmInfoS.text = !sm.ready ? "다음 업데이트에서 열려요" : !ok ? $"맵 {wmSel}을 60% 치우면 열려요" : $"{sm.d}\n청소 {pc}" + (wmSel == MI ? "  · 지금 여기" : "");
            wmGo.onClick.RemoveAllListeners();
            if (!ok) SetBtn(wmGo, "잠김", false);
            else if (wmSel == MI)
            {
                if (left <= 0 && balls.Count == 0) { int c = AgainCost(wmSel); SetBtn(wmGo, $"다시 {c:N0}"); wmGo.onClick.AddListener(() => { if (S.coin >= c) { S.coin -= c; ResetMap(); } else Warn($"다시 하려면 {c:N0}코인이 필요해요"); }); }
                else { SetBtn(wmGo, "돌아가기"); wmGo.onClick.AddListener(() => Show(null)); }
            }
            else { int k = wmSel; SetBtn(wmGo, "가기"); wmGo.onClick.AddListener(() => GoMap(k)); }
        }
    }
}
