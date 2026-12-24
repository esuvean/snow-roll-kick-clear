// 맵 16~20에 나오는 동물과 마을 사람, 기차의 모양
//  - 색을 그림 한 장(팔레트)에 모아서, 한 몸이 여러 색이어도 한 번에 그린다 (휴대폰에서도 가볍게)
//  - 같은 모양은 한 번만 만들어서 같이 쓴다. 다리와 팔만 따로 움직인다
//  - 트리포 모델이 있으면(Rigged) 그걸 쓰고, 없을 때만 여기서 코드로 만든 모양을 쓴다
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        // ───────── 팔레트: 색 256칸짜리 그림 한 장 ─────────
        static Texture2D palTex; static Material palMat; static Color32[] palPx; static readonly Dictionary<Color, int> palIx = new Dictionary<Color, int>(); static bool palDirty;
        static readonly Dictionary<string, Mesh> castMesh = new Dictionary<string, Mesh>();
        static Vector2 PalUV(Color c)
        {
            if (!palTex) { palTex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; palPx = new Color32[256]; palIx.Clear(); }
            if (!palIx.TryGetValue(c, out int i)) { i = Mathf.Min(255, palIx.Count); palIx[c] = i; palPx[i] = c; palDirty = true; }
            return new Vector2((i % 16 + .5f) / 16, (i / 16 + .5f) / 16);
        }
        static Material PalMat()
        {
            if (!palMat) { PalUV(Color.white); palMat = new Material(Mats.Base) { color = Color.white }; palMat.SetColor("_BaseColor", Color.white); palMat.SetTexture("_BaseMap", palTex); palMat.mainTexture = palTex; palMat.SetFloat("_Smoothness", .12f); }
            if (palDirty) { palTex.SetPixels32(palPx); palTex.Apply(false); palDirty = false; }
            return palMat;
        }
        /// key 모양이 없으면 draw로 만들어 두고, parent 아래에 붙인다
        Transform Cast(string key, Transform parent, Vector3 pos, Action<Baker> draw, bool shadow = true)
        {
            if (!palTex) castMesh.Clear();
            if (!castMesh.TryGetValue(key, out var me) || !me) { var q = new Baker(); draw(q); me = q.BuildPal(PalUV); me.name = "cast:" + key; castMesh[key] = me; }
            var go = new GameObject(key); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.AddComponent<MeshFilter>().sharedMesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = PalMat(); if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go.transform;
        }

        // ───────── 움직이는 친구 하나 ─────────
        class Act : Beast
        {
            public string kind; public Transform armL, armR, tail, mark, extra; public float down, fa, kx, kz, sp = 1, r = .35f, stuck, dy, arm, hopK = 1, vx, vz, off; public bool kid, tmp, wet; public int home = -1; public Vector2 pose; public bool posed; public Rig rig; public float mad, jolt, fear, hi, seed; public bool cheer, slip, seen; public readonly float[] q = new float[11];
        }
        const string EYE = "#2c2630", PINK = "#f4a3a0", SKIN = "#ffd9bd", CREAM = "#fff6e6";

        Act NewAct(string kind, float x, float z, float k)
        {
            var o = new Act { kind = kind, x = x, z = z, tx = x, tz = z, k = k, a = Rnd * 6.28f, ph = Rnd * 6, w = Rnd * 3, t = Part.Pivot(mapRoot, kind, new Vector3(x, TopY(x, z), z)) };
            o.t.localScale = Vector3.one * k; o.body = Part.Pivot(o.t, "몸", Vector3.zero); o.seed = o.ph; o.hi = 2 + o.ph; return o;
        }
        void Legs(Act o, string key, float x, float y, float zf, float zb, Action<Baker> draw)
        {
            for (int i = 0; i < (zf == zb ? 2 : 4); i++) o.leg[i] = Cast(key, o.t, new Vector3(i % 2 == 0 ? -x : x, y, i < 2 ? zf : zb), draw);
        }
        static void Face(Baker q, float x, float y, float z, float s, float gap)
        {
            foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(x + gap * e, y, z), Sc(s, s * 1.3f, s * .6f)), EYE); q.Put("tiny", M(T(x + gap * e + s * .3f, y + s * .5f, z + s * .5f), Sc(s * .36f)), "#ffffff"); }
        }

        // ── 마을 사람 ── 0 털모자, 1 긴 머리 언니, 2 할아버지, 3 할머니
        static readonly string[] COAT = { "#e0584e", "#5b8fd6", "#57ab6c", "#f2b340", "#a77fe0", "#e98448", "#4bb0c8", "#e27d9c" };
        Act MakeMan(float x, float z, int i, bool kid)
        {
            string c = COAT[i % 8], hat = COAT[(i * 3 + 1) % 8 == i % 8 ? (i + 3) % 8 : (i * 3 + 1) % 8]; int v = kid ? 0 : i % 4; string hair = new[] { "#5a3b2a", "#7a4a2c", "#efeae4", "#e8e2da" }[v]; var o = NewAct("마을 사람", x, z, kid ? .70f : .88f + (i % 3) * .04f); o.kid = kid;
            // 언니(옷 4가지)와 할아버지·아저씨(4가지)를 번갈아, 아이는 셋 다 다른 옷
            bool rg = kid ? Rigged(o, "kid", "kid" + (i == 3 ? 2 : i % 3), 1.62f, true, 22) : i % 2 == 0 ? Rigged(o, "sister", "sister" + i / 2 % 4, 1.62f, true, 22) : Rigged(o, "grandpa", "grandpa" + i / 2 % 4, 1.6f, true, 20);
            if (!rg) Cast($"man{i % 8}_{v}_{(kid ? 1 : 0)}", o.body, Vector3.zero, q =>
            {
                float L = v == 1 || v == 3 ? .24f : .30f; // 치마처럼 긴 코트
                q.Put("tap", M(T(0, L, 0), Sc(v == 1 || v == 3 ? .34f : .30f, .84f - L, v == 1 || v == 3 ? .31f : .27f)), c);
                q.Put("mid", M(T(0, L + .03f, 0), Sc(v == 1 || v == 3 ? .345f : .305f, .075f, v == 1 || v == 3 ? .315f : .275f)), CREAM);
                for (int k = 0; k < 2; k++) q.Put("tiny", M(T(0, .50f + k * .13f, .262f - k * .022f), Sc(.028f)), CREAM);
                q.Put("mid", M(T(0, .81f, .01f), Sc(.245f, .085f, .235f)), hat); q.Put("box", M(T(.12f, .66f, .235f), RX(-.12f), Sc(.10f, .25f, .05f)), hat); // 목도리
                q.Put("sph", M(T(0, 1.08f, .01f), Sc(.30f, .275f, .275f)), SKIN);
                foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.185f * e, 1.01f, .20f), Sc(.05f, .035f, .03f)), PINK); }
                Face(q, 0, 1.085f, .272f, .03f, .1f); q.Put("tiny", M(T(0, 1.035f, .29f), Sc(.026f)), "#f0b894");
                if (v == 2) { q.Put("low", M(T(0, .93f, .20f), Sc(.17f, .13f, .10f)), hair); foreach (var e in new[] { -1f, 1f }) q.Put("low", M(T(.055f * e, .995f, .285f), RZ(-.35f * e), Sc(.065f, .03f, .03f)), "#ffffff"); }
                q.Put("mid", M(T(0, 1.10f, -.05f), Sc(.315f, .285f, .275f)), hair);
                if (v == 1) { q.Put("mid", M(T(0, .93f, -.16f), Sc(.26f, .25f, .14f)), hair); }
                if (v == 3) q.Put("low", M(T(0, 1.13f, -.33f), Sc(.12f)), hair);
                q.Put("dome", M(T(0, 1.17f, -.01f), Sc(.325f, .26f, .31f)), hat); q.Put("cyl", M(T(0, 1.14f, -.01f), Sc(.338f, .085f, .325f)), CREAM); q.Put("low", M(T(0, 1.46f, -.01f), Sc(.085f)), CREAM);
            });
            if (!rg) Legs(o, "manleg", .11f, .36f, 0, 0, q => { q.Put("cyl", M(T(0, -.30f, 0), Sc(.082f, .32f, .085f)), "#4a5478"); q.Put("low", M(T(0, -.31f, .03f), Sc(.105f, .075f, .135f)), "#7a4e34"); });
            Transform arm(float e) => Cast($"manarm{i % 8}", o.body, new Vector3(.27f * e, .74f, 0), q => { q.Put("mid", M(T(0, -.12f, 0), Sc(.082f, .175f, .09f)), c); q.Put("low", M(T(0, -.29f, .01f), Sc(.075f, .08f, .075f)), hat); });
            if (!rg) { o.armL = arm(-1); o.armR = arm(1); }
            o.mark = Cast("mark", o.t, new Vector3(0, 1.85f, 0), q => { q.Put("tap", M(T(0, .52f, 0), RX(Mathf.PI), Sc(.095f, .36f, .095f)), "#e8483e"); q.Put("low", M(T(0, .06f, 0), Sc(.075f)), "#e8483e"); }, false); o.mark.gameObject.SetActive(false);
            return o;
        }

        // ── 눈원숭이 ──
        Act MakeMonkey(float x, float z, float k)
        {
            const string F = "#c7b299", F2 = "#ded0bb", R = "#ea8c82"; var o = NewAct("눈원숭이", x, z, k); o.r = .3f; bool rg = Rigged(o, "monkey", "monkey", 1.3f, true, 12);
            if (!rg) Cast("monkey", o.body, Vector3.zero, q =>
            {
                q.Put("sph", M(T(0, .44f, 0), Sc(.29f, .33f, .26f)), F); q.Put("mid", M(T(0, .42f, .10f), Sc(.20f, .24f, .18f)), F2);
                q.Put("sph", M(T(0, .92f, .02f), Sc(.32f, .29f, .28f)), F); foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.27f * e, .84f, .06f), Sc(.12f, .15f, .11f)), F2); q.Put("low", M(T(.31f * e, .98f, 0), Sc(.075f, .09f, .05f)), F); q.Put("low", M(T(.325f * e, .98f, .03f), Sc(.045f, .055f, .03f)), R); }
                q.Put("mid", M(T(0, .88f, .17f), Sc(.215f, .19f, .14f)), R); q.Put("low", M(T(0, .81f, .275f), Sc(.105f, .07f, .06f)), "#f3aaa0"); q.Put("tiny", M(T(0, .845f, .33f), Sc(.03f, .02f, .02f)), "#a8524c");
                Face(q, 0, .93f, .30f, .032f, .085f); q.Put("low", M(T(0, 1.18f, .03f), Sc(.16f, .07f, .14f)), F2);
                q.Put("low", M(T(0, .32f, -.27f), Sc(.08f)), F2);
            });
            if (!rg) Legs(o, "monkeyleg", .14f, .28f, .02f, .02f, q => { q.Put("cyl", M(T(0, -.24f, 0), Sc(.085f, .27f, .09f)), F); q.Put("low", M(T(0, -.24f, .04f), Sc(.09f, .05f, .13f)), R); });
            Transform arm(float e) => Cast("monkeyarm", o.body, new Vector3(.25f * e, .64f, .03f), q => { q.Put("mid", M(T(0, -.15f, 0), Sc(.078f, .2f, .085f)), F); q.Put("low", M(T(0, -.35f, .01f), Sc(.07f)), R); });
            if (!rg) { o.armL = arm(-1); o.armR = arm(1); }
            o.extra = Cast("towel", o.body, new Vector3(0, rg ? 1.25f : 1.2f, rg ? -.03f : .03f), q => { q.Put("box", M(T(0, .035f, 0), Sc(.27f, .07f, .20f)), "#fbfbff"); q.Put("box", M(T(0, .095f, 0), RY(.12f), Sc(.25f, .06f, .18f)), "#eef3ff"); q.Put("box", M(T(.07f, .05f, 0), Sc(.035f, .09f, .206f)), "#6cb2e8"); }); o.extra.gameObject.SetActive(false);
            return o;
        }

        // ── 사슴 ──
        Act MakeDeer(float x, float z, float k, bool horn)
        {
            const string C = "#bd7f4e", D = "#8f5a36", W = "#fbeedb"; var o = NewAct("사슴", x, z, k); o.r = .55f; if (Rigged(o, horn ? "deer" : "fawn", "deer", 2.3f, false)) return o;
            Cast(horn ? "deer1" : "deer0", o.body, Vector3.zero, q =>
            {
                q.Put("sph", M(T(0, 1.0f, -.02f), Sc(.31f, .31f, .60f)), C); q.Put("mid", M(T(0, .90f, .02f), Sc(.25f, .24f, .5f)), W);
                for (int i = 0; i < 7; i++) { float s = i % 2 == 0 ? 1 : -1; q.Put("tiny", M(T(.2f * s, 1.2f - (i % 3) * .05f, -.38f + i * .1f), Sc(.045f, .035f, .045f)), W); }
                q.Put("low", M(T(0, 1.13f, -.6f), RX(-.5f), Sc(.09f, .15f, .08f)), W);
                q.Put("tap", M(T(0, 1.02f, .36f), RX(.45f), Sc(.17f, .56f, .17f)), C); q.Put("low", M(T(0, 1.17f, .52f), Sc(.125f, .2f, .12f)), W);
                q.Put("sph", M(T(0, 1.63f, .68f), Sc(.215f, .2f, .235f)), C); q.Put("mid", M(T(0, 1.565f, .87f), Sc(.125f, .105f, .15f)), W); q.Put("low", M(T(0, 1.605f, 1.0f), Sc(.05f, .04f, .035f)), EYE);
                foreach (var e in new[] { -1f, 1f })
                {
                    q.Put("low", M(T(.165f * e, 1.66f, .82f), Sc(.036f, .048f, .03f)), EYE); q.Put("tiny", M(T(.17f * e, 1.685f, .845f), Sc(.014f)), "#ffffff"); q.Put("low", M(T(.17f * e, 1.585f, .82f), Sc(.04f, .028f, .03f)), PINK);
                    q.Put("low", M(T(.27f * e, 1.74f, .62f), RZ(-1.05f * e), Sc(.065f, .15f, .04f)), C); q.Put("low", M(T(.275f * e, 1.742f, .64f), RZ(-1.05f * e), Sc(.038f, .1f, .03f)), PINK);
                    if (!horn) continue; const string H = "#ecd7b0";
                    q.Put("tap", M(T(.09f * e, 1.78f, .64f), RZ(-.42f * e), Sc(.036f, .5f, .036f)), H); q.Put("tap", M(T(.19f * e, 2.0f, .64f), RZ(.35f * e), Sc(.028f, .25f, .028f)), H); q.Put("tap", M(T(.26f * e, 2.16f, .64f), RZ(-1.15f * e), Sc(.026f, .2f, .026f)), H);
                }
            });
            Legs(o, "deerleg", .16f, .92f, .38f, -.42f, q => { q.Put("tap", M(T(0, -.86f, 0), Sc(.052f, .88f, .055f)), D); q.Put("low", M(T(0, -.02f, 0), Sc(.095f, .17f, .12f)), C); q.Put("cyl", M(T(0, -.92f, .01f), Sc(.062f, .1f, .07f)), "#4b3527"); });
            return o;
        }

        // ── 다람쥐 ──
        Act MakeSquirrel(float x, float z)
        {
            const string C = "#c6804a", W = "#fbe9d0", D = "#8a5230"; var o = NewAct("다람쥐", x, z, 1.35f); o.r = .25f;
            Cast("squirrel", o.body, Vector3.zero, q =>
            {
                q.Put("mid", M(T(0, .20f, 0), Sc(.13f, .16f, .14f)), C); q.Put("low", M(T(0, .19f, .06f), Sc(.09f, .125f, .09f)), W);
                q.Put("mid", M(T(0, .42f, .05f), Sc(.15f, .135f, .14f)), C); q.Put("low", M(T(0, .38f, .15f), Sc(.085f, .06f, .055f)), W); q.Put("tiny", M(T(0, .405f, .205f), Sc(.022f, .017f, .017f)), EYE); Face(q, 0, .44f, .17f, .02f, .065f);
                foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.09f * e, .555f, .03f), RZ(-.2f * e), Sc(.038f, .075f, .028f)), C); q.Put("low", M(T(.05f * e, .035f, .07f), Sc(.05f, .035f, .08f)), D); q.Put("low", M(T(.075f * e, .27f, .12f), RX(.9f), Sc(.03f, .07f, .03f)), D); }
                q.Put("low", M(T(0, .27f, .17f), Sc(.05f, .055f, .05f)), "#a9652f"); q.Put("low", M(T(0, .315f, .17f), Sc(.055f, .028f, .055f)), "#6b4426"); // 안고 있는 도토리
                q.Put("mid", M(T(0, .20f, -.18f), RX(-.5f), Sc(.075f, .15f, .08f)), D); q.Put("mid", M(T(0, .40f, -.235f), Sc(.10f, .17f, .095f)), C); q.Put("mid", M(T(0, .57f, -.17f), RX(.9f), Sc(.085f, .12f, .08f)), C); q.Put("low", M(T(0, .43f, -.30f), Sc(.045f, .12f, .04f)), W);
            });
            return o;
        }

        // ── 부엉이 ──
        Act MakeOwl(float x, float z)
        {
            const string C = "#96714f", C2 = "#7a5a3e", W = "#f4e6cc"; var o = NewAct("부엉이", x, z, 1.7f); o.a = 0;
            Cast("owl", o.body, Vector3.zero, q =>
            {
                q.Put("sph", M(T(0, .29f, 0), Sc(.225f, .29f, .205f)), C); q.Put("mid", M(T(0, .22f, .085f), Sc(.16f, .18f, .135f)), W);
                for (int i = 0; i < 5; i++) q.Put("tiny", M(T(-.08f + (i % 3) * .08f, .25f - i / 3 * .07f, .215f), Sc(.022f, .016f, .012f)), C2);
                foreach (var e in new[] { -1f, 1f })
                {
                    q.Put("mid", M(T(.082f * e, .42f, .13f), Sc(.105f, .105f, .06f)), W); q.Put("low", M(T(.082f * e, .42f, .175f), Sc(.062f, .062f, .03f)), "#ffce3a"); q.Put("low", M(T(.078f * e, .42f, .195f), Sc(.036f, .038f, .02f)), EYE); q.Put("tiny", M(T(.09f * e, .435f, .212f), Sc(.012f)), "#ffffff");
                    q.Put("cone", M(T(.13f * e, .50f, .03f), RZ(-.35f * e), Sc(.05f, .15f, .045f)), C2); q.Put("low", M(T(.07f * e, .02f, .1f), Sc(.045f, .025f, .06f)), "#e8a33a");
                }
                q.Put("cone", M(T(0, .385f, .185f), RX(1.9f), Sc(.035f, .08f, .03f)), "#e8a33a");
            });
            Transform wing(float e) => Cast(e < 0 ? "owlwingL" : "owlwingR", o.body, new Vector3(.2f * e, .40f, 0), q => { q.Put("mid", M(T(.02f * e, -.14f, 0), RZ(.12f * e), Sc(.055f, .19f, .14f)), C2); });
            o.armL = wing(-1); o.armR = wing(1); return o;
        }

        // ── 양 ──
        Act MakeSheep(float x, float z, int i)
        {
            string W = "#fff4df", W2 = "#f3e2c6", F = i % 4 == 3 ? "#f1cfae" : "#6a5652"; var o = NewAct("양", x, z, .95f + (i % 3) * .1f); o.sp = .7f; o.r = .55f; if (Rigged(o, "sheep", "sheep", 1.25f, false)) return o;
            Cast(i % 4 == 3 ? "sheep1" : "sheep0", o.body, Vector3.zero, q =>
            {
                q.Put("sph", M(T(0, .60f, -.02f), Sc(.42f, .36f, .52f)), W);
                for (int k = 0; k < 14; k++) { float a = k * 2.399f, u = -.35f + k / 13f * 1.25f, r = Mathf.Sqrt(Mathf.Max(0, 1 - u * u)); q.Put("low", M(T(Mathf.Sin(a) * r * .37f, .60f + u * .33f, -.02f + Mathf.Cos(a) * r * .47f), Sc(.2f, .175f, .2f)), k % 3 == 1 ? W2 : W); }
                q.Put("mid", M(T(0, .78f, .58f), Sc(.2f, .215f, .19f)), F); q.Put("low", M(T(0, .72f, .74f), Sc(.115f, .09f, .07f)), i % 4 == 3 ? W : "#8a736d"); q.Put("tiny", M(T(0, .75f, .80f), Sc(.035f, .024f, .02f)), PINK);
                foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.09f * e, .83f, .745f), Sc(.042f, .05f, .03f)), "#ffffff"); q.Put("tiny", M(T(.088f * e, .83f, .772f), Sc(.026f, .034f, .016f)), EYE); q.Put("low", M(T(.235f * e, .84f, .54f), RZ(-1.25f * e), Sc(.05f, .12f, .05f)), F); }
                for (int k = 0; k < 4; k++) q.Put("low", M(T(-.12f + k * .08f, .98f + (k % 2) * .03f, .53f), Sc(.1f)), W);
                q.Put("cyl2", M(T(0, .58f, .5f), RX(-.5f), Sc(.2f, .06f, .19f)), "#e0584e"); q.Put("low", M(T(0, .55f, .70f), Sc(.06f, .065f, .055f)), "#f5c542"); // 목줄과 방울
            });
            Legs(o, F == "#f1cfae" ? "sheepleg1" : "sheepleg0", .2f, .36f, .27f, -.3f, q => { q.Put("cyl", M(T(0, -.32f, 0), Sc(.068f, .36f, .07f)), F); q.Put("cyl", M(T(0, -.35f, 0), Sc(.078f, .08f, .08f)), "#453a3a"); });
            return o;
        }

        // ── 목장 강아지 ──
        Act MakeDog(float x, float z)
        {
            const string C = "#e2a05a", W = "#fff3de", D = "#b8743a"; var o = NewAct("목장 강아지", x, z, 1.15f); o.sp = 2.4f; bool rg = Rigged(o, "dog", "dog", 1.05f, false);
            if (!rg) Cast("dog", o.body, Vector3.zero, q =>
            {
                q.Put("sph", M(T(0, .40f, -.02f), Sc(.20f, .19f, .33f)), C); q.Put("mid", M(T(0, .35f, .10f), Sc(.165f, .17f, .2f)), W);
                q.Put("sph", M(T(0, .70f, .32f), Sc(.225f, .205f, .205f)), C); q.Put("mid", M(T(0, .64f, .46f), Sc(.13f, .095f, .11f)), W); q.Put("low", M(T(0, .685f, .565f), Sc(.042f, .032f, .028f)), EYE); q.Put("low", M(T(0, .575f, .53f), Sc(.04f, .045f, .02f)), "#f0787a");
                Face(q, 0, .735f, .50f, .029f, .09f); q.Put("low", M(T(0, .80f, .45f), Sc(.05f, .09f, .05f)), W);
                foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.205f * e, .72f, .29f), RZ(.22f * e), Sc(.05f, .145f, .085f)), D); q.Put("tiny", M(T(.15f * e, .66f, .47f), Sc(.035f, .022f, .02f)), PINK); }
                q.Put("cyl2", M(T(0, .50f, .24f), RX(.35f), Sc(.165f, .06f, .165f)), "#e0483e"); q.Put("low", M(T(0, .47f, .42f), Sc(.045f)), "#f5c542");
            });
            if (!rg) Legs(o, "dogleg", .115f, .28f, .17f, -.2f, q => { q.Put("cyl", M(T(0, -.26f, 0), Sc(.058f, .28f, .06f)), C); q.Put("low", M(T(0, -.255f, .02f), Sc(.065f, .04f, .08f)), W); });
            if (!rg) o.tail = Cast("dogtail", o.body, new Vector3(0, .48f, -.3f), q => { q.Put("mid", M(T(0, .12f, -.05f), RX(-.35f), Sc(.055f, .155f, .06f)), C); q.Put("low", M(T(0, .25f, -.09f), Sc(.05f, .07f, .05f)), W); });
            o.extra = Cast("angry", o.t, new Vector3(0, 1.15f, .2f), q => { foreach (var a in new[] { .6f, -.6f }) q.Put("box", M(T(0, 0, 0), RZ(a), Sc(.05f, .24f, .05f)), "#e8483e"); }, false); o.extra.gameObject.SetActive(false);
            return o;
        }

        /// 걷는 모습 그리기. y = 높이를 더하거나 뺄 때 (온천 안, 뛰어넘기)
        void DrawAct(Act o, float dt)
        {
            bool show = !o.hide; if (o.t.gameObject.activeSelf != show) o.t.gameObject.SetActive(show); if (!show) return;
            // 멀리 있어 안 보이면 자세 계산을 쉰다
            float moved = Hyp(o.x - o.t.localPosition.x, o.z - o.t.localPosition.z), go = o.down > 0 ? 0 : Mathf.Clamp01(moved / Mathf.Max(1e-4f, dt) / 1.2f); o.arm = Mathf.Max(0, o.arm - dt * 3); o.rage = Mix(o.rage, go, Mathf.Min(1, dt * 9));
            float wk = Mathf.Sin(o.ph), hop = Mathf.Abs(wk) * .06f * o.rage * o.hopK, lie = o.down > 0 && o.rig != null ? Lying(o.down) : 0, y = Mix(o.t.localPosition.y, TopY(o.x, o.z) + o.dy + lie * .22f * o.k, Mathf.Min(1, dt * 10)); o.t.localPosition = new Vector3(o.x, y, o.z);
            if (o.down > 0) { float f = o.rig != null ? lie : Mathf.Min(1, Mathf.Min((2.6f - o.down) * 6, o.down * 3)); o.t.localRotation = Quaternion.Euler(0, o.fa * Mathf.Rad2Deg, 0) * Quaternion.Euler(83 * f, 0, 0) * Quaternion.Euler(0, (o.a - o.fa) * Mathf.Rad2Deg, 0); }
            else o.t.localRotation = Quaternion.Euler(0, o.a * Mathf.Rad2Deg, 0);
            bool two = !o.leg[2]; if (o.jolt > 0) o.jolt -= dt; if (o.rig != null && two) { ManPose(o, dt, wk, hop); RigPose(o); return; }
            float down = o.sit * (two ? .2f : .08f);
            o.body.localPosition = new Vector3(0, hop - down, 0); o.body.localRotation = Quaternion.Euler(o.kind == "사슴" ? wk * 4 * o.rage : -8 * o.sit, 0, (two ? 4 : 1.5f) * wk * o.rage);
            for (int i = 0; i < 4; i++) if (o.leg[i]) o.leg[i].localRotation = Quaternion.Euler(Mathf.Sin(o.ph + (two ? i * Mathf.PI : i == 0 || i == 3 ? 0 : Mathf.PI)) * 32 * o.rage * (1 - o.sit) - (two ? 78 * o.sit : 0), 0, 0);
            if (o.armL && o.kind != "부엉이") { float up = o.wet ? 0 : o.off; o.armL.localRotation = Quaternion.Euler(wk * 30 * o.rage - (o.wet ? 50 : 0), 0, -14 - up * 140 - o.sit * 40); o.armR.localRotation = Quaternion.Euler(-wk * 30 * o.rage - o.arm * 150 - (o.wet ? 50 : 0), 0, 14 + up * 140 + o.sit * 40); }
            if (o.down > 0) for (int i = 0; i < 4; i++) if (o.leg[i]) o.leg[i].localRotation = Quaternion.Euler(Mathf.Sin(tt * 19 + i * 1.7f) * 34 * lie, 0, 0); // 넘어지면 다리를 버둥버둥
            if (o.tail) o.tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tt * 15) * 30);
            if (o.rig != null) RigPose(o);
        }

        // ───────── 기차 ─────────  앞(+z)으로 달리는 모양. 돌려서 쓴다
        const float CARL = 5.5f;
        static readonly string[] CARC = { "#e0584e", "#4f8fd8", "#f2b340", "#57ab6c", "#a77fe0" };
        Transform MakeTrain(Transform root)
        {
            Matrix4x4 Cz(float x, float y, float z, float r, float len) => M(T(x, y, z), RX(Mathf.PI / 2), Sc(r, len, r)); // z 쪽으로 누운 통
            Matrix4x4 Cx(float x, float y, float z, float r, float len) => M(T(x, y, z), RZ(-Mathf.PI / 2), Sc(r, len, r)); // x 쪽으로 누운 바퀴
            void wheels(Baker q, float r, params float[] zs) { foreach (var z in zs) foreach (var e in new[] { -1f, 1f }) { q.Put("cyl2", Cx(e < 0 ? -.86f : .70f, r + .1f, z, r, .16f), "#4a4f63"); q.Put("cyl2", Cx(e < 0 ? -.89f : .72f, r + .1f, z, r * .62f, .17f), "#f2c14e"); q.Put("cyl", Cx(e < 0 ? -.92f : .74f, r + .1f, z, r * .22f, .18f), "#e0584e"); } }
            for (int i = 0; i < 5; i++)
            {
                int k = i; var car = Part.Pivot(root, i == 0 ? "기관차" : "객차 " + i, new Vector3(0, 0, -i * CARL));
                if (i == 0 ? LowPart(car, "engine", ModelMat("engine"), new Vector3(0, .06f, 0), 5.3f) : LowPart(car, "coach", ModelMat("coach" + (i - 1)), new Vector3(0, .06f, 0), 5.5f)) continue;
                if (i == 0) Cast("train0", car, Vector3.zero, q =>
                {
                    const string R = "#e0584e", D = "#3f4660", G = "#f2c14e";
                    q.Put("box", M(T(0, .72f, -.1f), Sc(1.75f, .3f, 5f)), D); wheels(q, .42f, 1.5f, .45f, -.6f); wheels(q, .52f, -1.75f);
                    q.Put("cyl2", Cz(0, 1.55f, -.7f, .78f, 2.6f), R); q.Put("cyl2", Cz(0, 1.55f, 1.88f, .84f, .34f), D); foreach (var z in new[] { -.2f, .7f, 1.45f }) q.Put("cyl2", Cz(0, 1.55f, z, .80f, .1f), G);
                    q.Put("sph", M(T(0, 1.55f, 2.2f), Sc(.72f, .72f, .16f)), "#59617f"); q.Put("cyl2", Cz(0, 1.72f, 2.26f, .27f, .16f), G); q.Put("mid", M(T(0, 1.72f, 2.42f), Sc(.22f, .22f, .08f)), "#fff3b8");
                    foreach (var e in new[] { -1f, 1f }) { q.Put("low", M(T(.32f * e, 1.42f, 2.33f), Sc(.07f, .1f, .05f)), "#ffffff"); q.Put("tiny", M(T(.32f * e, 1.42f, 2.375f), Sc(.045f, .065f, .03f)), EYE); q.Put("low", M(T(.47f * e, 1.2f, 2.26f), Sc(.09f, .055f, .05f)), PINK); }
                    q.Put("box", M(T(0, 1.13f, 2.36f), Sc(.28f, .05f, .04f)), EYE); // 웃는 얼굴 기관차
                    q.Put("tap", M(T(0, 2.9f, 1.35f), RX(Mathf.PI), Sc(.38f, .75f, .38f)), D); q.Put("cyl2", M(T(0, 2.8f, 1.35f), Sc(.42f, .14f, .42f)), G); q.Put("dome", M(T(0, 2.2f, .3f), Sc(.32f, .42f, .32f)), G);
                    q.Put("box", M(T(0, 1.85f, -1.7f), Sc(1.9f, 2.0f, 1.7f)), R); q.Put("box", M(T(0, 1.05f, -1.7f), Sc(1.94f, .16f, 1.74f)), G); foreach (var e in new[] { -1f, 1f }) { q.Put("box", M(T(.95f * e, 2.15f, -1.7f), Sc(.06f, .8f, 1.0f)), "#ffe9a8"); q.Put("box", M(T(.96f * e, 2.15f, -1.7f), Sc(.06f, .84f, .07f)), "#fff8ea"); }
                    q.Put("box", M(T(0, 2.2f, -.83f), Sc(1.3f, .6f, .05f)), "#ffe9a8"); q.Put("box", M(T(0, 2.93f, -1.7f), Sc(2.25f, .14f, 2.1f)), D); Snowy(q, 3.04f, -1.7f, 2.05f, 1.9f, 3);
                    for (int j = 0; j < 5; j++) q.Put("box", M(T(0, .28f + j * .08f, 2.5f + .30f - j * .06f), Sc(1.5f - j * .12f, .07f, .1f)), G); // 눈 치우는 앞판
                    q.Put("box", M(T(0, .72f, 2.42f), Sc(1.8f, .22f, .16f)), "#c9463d"); for (int j = 0; j < 4; j++) q.Put("low", M(T(0, 2.33f, -.1f + j * .28f), Sc(.42f, .1f, .24f)), SN);
                });
                else Cast("train" + i, car, Vector3.zero, q =>
                {
                    string C = CARC[k]; const string W = "#fff4dc", D = "#3f4660";
                    q.Put("box", M(T(0, .72f, 0), Sc(1.7f, .26f, 4.9f)), D); q.Put("box", M(T(0, .72f, 2.62f), Sc(.2f, .14f, .5f)), D); wheels(q, .36f, 1.75f, .95f, -.95f, -1.75f);
                    q.Put("box", M(T(0, 1.28f, 0), Sc(1.96f, .92f, 4.7f)), C); q.Put("box", M(T(0, 2.08f, 0), Sc(1.9f, .72f, 4.6f)), W); q.Put("box", M(T(0, 1.74f, 0), Sc(2.0f, .09f, 4.74f)), "#f2c14e");
                    for (int j = 0; j < 5; j++) foreach (var e in new[] { -1f, 1f }) { q.Put("box", M(T(.95f * e, 2.08f, -1.8f + j * .9f), Sc(.05f, .52f, .6f)), "#ffe08a"); q.Put("box", M(T(.96f * e, 2.08f, -1.8f + j * .9f), Sc(.05f, .52f, .05f)), W); }
                    for (int j = 0; j < 4; j++) foreach (var e in new[] { -1f, 1f }) q.Put("low", M(T(.99f * e, 1.28f, -1.5f + j), Sc(.04f, .16f, .16f)), W); // 동그란 무늬
                    q.Put("box", M(T(0, 2.52f, 0), Sc(2.2f, .16f, 4.95f)), C); q.Put("mid", M(T(0, 2.58f, 0), Sc(.98f, .26f, 2.45f)), C); Snowy(q, 2.72f, 0, 1.9f, 4.6f, 6);
                });
            }
            return root;
            void Snowy(Baker q, float y, float z, float w, float l, int n) { for (int j = 0; j < n; j++) q.Put("mid", M(T((j % 2 - .5f) * .14f, y, z - l / 2 + (j + .5f) * l / n), Sc(w * .48f, .15f + (j % 3) * .03f, l / n * .72f)), SN); }
        }
    }
}
