// 그림 월드맵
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
        ScrollRect wmScroll; int wmOpenMI = -1;

        /// 맵 동그라미 위치 (그림 아래쪽 0 → 위쪽 1). 지역 순서: 들판·숲·언덕·설산 입구·오로라 설산 → 계곡 → 동굴·폭포 → 정상 → 마을
        static Vector2 WMPos(int i)
        {
            float y = .055f + i * .0475f;
            float x = .5f + (.27f * Mathf.Sin(i * .95f + .3f) + .05f * Mathf.Sin(i * 2.3f)) * (1 - y * .4f); // 위로 갈수록 섬이 좁아짐
            return new Vector2(x, y);
        }

        // ───────── 월드맵 창 ─────────
        void BuildWM()
        {
            var frame = Window("wm", "월드맵", out var body, true, 692, 1190);
            // 지도(스크롤)
            var view = RT("지도 보기", body); Pad(view, 0, 182, 0, 0);
            Img(view, Pal.H("#cfe3f7"), Round(28), true); view.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40;
            wmContent = RT("지도", view); wmContent.anchorMin = new Vector2(0, 0); wmContent.anchorMax = new Vector2(1, 0); wmContent.pivot = new Vector2(.5f, 0);
            wmContent.sizeDelta = new Vector2(0, 644 * 1.5f); wmContent.anchoredPosition = Vector2.zero;
            sr.content = wmContent; sr.viewport = view; wmScroll = sr;

            var bgTex = Resources.Load<Texture2D>("SnowKickUI/worldmap");
            var bg = RT("배경 그림", wmContent); Fill(bg); var ri = bg.gameObject.AddComponent<RawImage>(); ri.raycastTarget = false;
            ri.texture = bgTex != null ? bgTex : Gradient(Pal.H("#eaf4ff"), Pal.H("#b9d6f2"));

            // 눈길 발자국 점
            for (int i = 0; i < 19; i++)
            {
                Vector2 a = WMPos(i), b = WMPos(i + 1);
                for (int k = 1; k < 5; k++) { var p = Vector2.Lerp(a, b, k / 5f); var d = RT("길", wmContent); d.anchorMin = d.anchorMax = p; d.pivot = new Vector2(.5f, .5f); d.sizeDelta = new Vector2(16, 16); Img(d, Pal.H("#7fa8d6"), Round(7)); var d2 = RT("눈", d); Pad(d2, 2, 4, 2, 0); Img(d2, Color.white, Round(5)); }
            }
            // 맵 동그라미
            wmNodes.Clear();
            for (int i = 0; i < Maps.MP.Count; i++)
            {
                int k = i; var p = WMPos(i);
                var n = RT("맵 " + (i + 1), wmContent); n.anchorMin = n.anchorMax = p; n.pivot = new Vector2(.5f, .5f); n.sizeDelta = new Vector2(64, 70);
                var img = Img(n, Color.white, Slab(31, 6, false), true);
                var bt = n.gameObject.AddComponent<Button>(); bt.targetGraphic = img; bt.onClick.AddListener(() => { wmSel = k; Snd("tick"); WMUI(); });
                var ring = RT("테두리", n); Pad(ring, 6, 12, 6, 6); Img(ring, Color.white, Round(25));
                var num = Txt(n, (i + 1).ToString(), F_M, INK, TextAnchor.MiddleCenter, "번호"); Pad(num.rectTransform, 0, 6, 0, 0);
                var st = Icon(n, "o_star", new Vector2(25, 26), 34); st.name = "별";
                var lk = Icon(n, "lock", new Vector2(0, 3), 34); lk.name = "잠김";
                wmNodes.Add(n);
            }
            // 지금 있는 맵 위에 눈사람 표시
            var face = RT("나", wmContent); face.sizeDelta = new Vector2(76, 76); face.pivot = new Vector2(.5f, 0); wmFace = Img(face, Color.white, Icons.Get("v_man")); wmFace.type = Image.Type.Simple; wmFace.preserveAspect = true;

            // 아래 정보 카드
            wmInfo = RT("맵 정보", body); Place(wmInfo, new Vector2(.5f, 0), Vector2.zero, new Vector2(644, 166), new Vector2(.5f, 0)); Img(wmInfo, SOFT, Round(28));
            wmInfoT = Txt(wmInfo, "", F_L, INK, TextAnchor.UpperLeft, "이름"); Pad(wmInfoT.rectTransform, 24, 100, 24, 20);
            wmInfoS = Txt(wmInfo, "", F_S, SUB, TextAnchor.UpperLeft, "설명"); Pad(wmInfoS.rectTransform, 24, 14, 236, 72);
            wmGo = Btn(wmInfo, "가기", null, K.Go, 80, 196, F_L); Place((RectTransform)wmGo.transform, new Vector2(1, .5f), new Vector2(-20, 0), new Vector2(196, 80), new Vector2(1, .5f));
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
                bg.color = i == MI ? C_GO : clr ? Pal.H("#ffcf45") : on ? C_MINT : Pal.H("#a9bfdb");
                ring.color = on ? Color.white : Pal.H("#dbe7f4");
                num.color = on ? INK : Pal.H("#8a96a8");
                n.Find("별").gameObject.SetActive(clr);
                n.Find("잠김").gameObject.SetActive(!on);
                num.gameObject.SetActive(on);
                n.localScale = Vector3.one * (i == wmSel ? 1.22f : 1);
            }
            var fr = (RectTransform)wmFace.transform; var fp = WMPos(MI); fr.anchorMin = fr.anchorMax = fp; fr.anchoredPosition = new Vector2(0, 26);

            var sm = Maps.MP[wmSel]; bool ok = wmSel <= S.unl && sm.ready; var so = S.store[wmSel];
            string pc = wmSel == MI ? Mathf.FloorToInt(CleanPct * 100) + "%" : so != null && so.cleared ? "클리어!" : so != null && so.has ? so.pc + "%" : "아직 안 가 봤어요";
            wmInfoT.text = $"<color={T_SUB}>{wmSel + 1}.</color> {sm.n}";
            wmInfoS.text = !sm.ready ? "다음 업데이트에서 열려요" : !ok ? $"맵 {wmSel}을 60% 치우면 열려요" : $"{sm.d}\n<color={T_MINT}>{(wmSel == MI ? "지금 여기  " : "")}{pc}</color>";
            wmGo.onClick.RemoveAllListeners();
            if (!ok) SetBtn(wmGo, "잠김", false);
            else if (wmSel == MI)
            {
                if (left <= 0 && NoBalls) { int c = AgainCost(wmSel); SetBtn(wmGo, $"다시 {Num(c)}"); wmGo.onClick.AddListener(() => { if (S.coin >= c) { S.coin -= c; ResetMap(); } else Warn($"다시 하려면 {c:N0}코인이 필요해요"); }); }
                else { SetBtn(wmGo, "돌아가기"); wmGo.onClick.AddListener(() => Show(null)); }
            }
            else { int k = wmSel; SetBtn(wmGo, "가기"); wmGo.onClick.AddListener(() => GoMap(k)); }
        }
    }
}
