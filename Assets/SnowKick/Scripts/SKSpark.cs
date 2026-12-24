// 반짝이 효과: 별똥별 꼬리, 네 갈래로 빛나는 별가루, 땅에 퍼지는 빛 고리
//  - 그림 4가지(부드러운 점, 네 갈래 별, 고리, 꼬리)를 한 장에 그려 두고, 모든 반짝이를 메시 하나로 그린다 (그리는 횟수 1번)
//  - 셰이더는 Resources/SnowKickKeep/SKGlow. 못 쓰는 기기에서는 예전 알갱이(Puff)만 나온다
using System;
using System.Collections.Generic;
using UnityEngine;
using static SnowKick.Geo;

namespace SnowKick
{
    public partial class SKGame
    {
        const int DOT = 0, STAR = 1, RING = 2, TAIL = 3;
        class Spk { public Vector3 p, v; public float t, life, s, rot, spin, g, tw, grow, al; public int k; public Color c; public bool flat; }
        readonly List<Spk> spk = new List<Spk>(); readonly Stack<Spk> spkFree = new Stack<Spk>();
        int SPKN => Mob ? 320 : 560;
        Mesh spkMesh; GameObject spkGo; Vector3[] spkV; Vector2[] spkU; Color32[] spkC; int spkQ, spkLast; bool spkNo;
        static readonly Color[] STARC = { new Color(1, .74f, .10f), new Color(1, .86f, .30f), new Color(1, .50f, .66f), new Color(.36f, .70f, 1), new Color(.70f, .52f, 1) }; // 금, 연노랑, 분홍, 하늘, 보라

        bool SparkOn()
        {
            if (spkGo) return true; if (spkNo) return false;
            var sh = Resources.Load<Shader>("SnowKickKeep/SKGlow"); if (sh == null || !sh.isSupported) { spkNo = true; return false; }
            int n = SPKN + 40; spkV = new Vector3[n * 4]; spkU = new Vector2[n * 4]; spkC = new Color32[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++) { int o = i * 4, q = i * 6; t[q] = o; t[q + 1] = o + 2; t[q + 2] = o + 1; t[q + 3] = o; t[q + 4] = o + 3; t[q + 5] = o + 2; }
            spkMesh = new Mesh { name = "반짝이" }; spkMesh.MarkDynamic(); spkMesh.vertices = spkV; spkMesh.uv = spkU; spkMesh.colors32 = spkC; spkMesh.triangles = t; spkMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400);
            var m = new Material(sh); m.SetTexture("_MainTex", SparkTex());
            spkGo = new GameObject("반짝이"); spkGo.AddComponent<MeshFilter>().sharedMesh = spkMesh; var r = spkGo.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return true;
        }
        /// 그림 네 칸: 왼쪽 아래 점, 오른쪽 아래 별, 왼쪽 위 고리, 오른쪽 위 꼬리 (왼쪽이 끝, 오른쪽이 머리)
        Texture2D SparkTex()
        {
            const int S = 256, H = 128; var px = new Color32[S * S];
            for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
                {
                    int k = i / H + j / H * 2; float x = (i % H + .5f) / H * 2 - 1, y = (j % H + .5f) / H * 2 - 1, d = Mathf.Sqrt(x * x + y * y), a, w, edge = Sm(1, .8f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)));
                    if (k == DOT) { a = Mathf.Exp(-d * d * 5) * Sm(1, .7f, d); w = Sm(.22f, 0, d) * .8f; }
                    else if (k == STAR)
                    {
                        float ax = Mathf.Abs(x), ay = Mathf.Abs(y), q = Mathf.Pow(Mathf.Pow(ax, .55f) + Mathf.Pow(ay, .55f), 1 / .55f); // 네 갈래로 뾰족한 별
                        a = Mathf.Clamp01(Sm(1, .72f, q) + Mathf.Exp(-d * d * 14) * .8f + Mathf.Exp(-d * d * 4) * .22f) * edge; w = Sm(.42f, .08f, q);
                    }
                    else if (k == RING) { float r = (d - .8f) / .10f; a = Mathf.Exp(-r * r) + (d < .8f ? .22f * d : 0); a *= Sm(1, .93f, d); w = Mathf.Exp(-r * r * 3) * .7f; }
                    else { float u = (x + 1) / 2, wd = Mix(.05f, .62f, u * u), e = y / wd; a = Mathf.Exp(-e * e * 2.2f) * Mathf.Pow(u, 1.5f) * Sm(1, .93f, u) * edge; w = Mathf.Exp(-e * e * 9) * Sm(.35f, 1, u); }
                    px[j * S + i] = new Color32((byte)(Mathf.Clamp01(w) * 255), 0, 0, (byte)(Mathf.Clamp01(a) * 255));
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels32(px); t.Apply(true); return t;
        }

        /// 반짝이 하나. tw = 깜빡이는 빠르기, grow = 1초에 커지는 배수, flat = 땅에 눕힌 고리
        void Spark(int k, Vector3 p, Vector3 v, float size, float life, Color c, float g = 0, float tw = 0, float grow = 0, bool flat = false)
        {
            if (!SparkOn() || spk.Count >= SPKN) return; var s = spkFree.Count > 0 ? spkFree.Pop() : new Spk();
            s.k = k; s.p = p; s.v = v; s.s = size; s.life = life; s.t = 0; s.c = c; s.g = g; s.tw = tw; s.grow = grow; s.flat = flat; s.al = 1; s.rot = k == STAR ? (Rnd - .5f) * .5f : 0; s.spin = k == STAR ? (Rnd - .5f) * 1.6f : 0; spk.Add(s);
        }
        /// 모락모락 김: 하얗고 옅은 동그라미가 커지면서 천천히 올라간다
        void Steam(float x, float y, float z, float size, float al, float up = .8f, float life = 2.4f)
        {
            int n = spk.Count; Spark(DOT, J2U(x, y + outH(x, z), z), new Vector3((Rnd - .5f) * .4f, up * (.7f + Rnd * .6f), (Rnd - .5f) * .3f), size * (.7f + Rnd * .6f), life * (.8f + Rnd * .4f), STEAMC, -.25f, 0, .45f);
            if (spk.Count > n) spk[n].al = al;
        }
        static readonly Color STEAMC = new Color(.97f, .98f, 1);
        // ───────── 여러 곳에서 같이 쓰는 이펙트 조각 ─────────
        static readonly Color DUSTC = new Color(.70f, .81f, .98f), ICEC = new Color(.40f, .68f, 1), FIREC = new Color(1, .62f, .18f), WATERC = new Color(.78f, .95f, 1);
        static readonly Color[] ICEP = { new Color(.45f, .75f, 1), new Color(.62f, .86f, 1), new Color(.74f, .70f, 1) }, GOLDP = { STARC[0], STARC[1] };
        /// 몽실몽실 눈구름: 옅은 동그라미가 사방으로 퍼지며 커졌다가 사라진다
        void Dust(float x, float y, float z, int n, float R, float v, float al)
        {
            if (!SparkOn()) return; float h = TopY(x, z);
            for (int i = 0; i < n; i++) { float a = (i + Rnd) / n * 6.283f, q = R * (.35f + Rnd * .5f), k = .5f + Rnd * .6f; int c = spk.Count; Spark(DOT, J2U(x + Mathf.Cos(a) * q, h + y + Rnd * R * .5f, z + Mathf.Sin(a) * q), J2U(Mathf.Cos(a) * v * k, .35f + Rnd * .8f, Mathf.Sin(a) * v * k), (.24f + R * .42f) * (.7f + Rnd * .6f), .55f + Rnd * .45f, DUSTC, .3f, 0, .95f); if (spk.Count > c) spk[c].al = al * (.7f + Rnd * .3f); }
        }
        /// 땅에 퍼지는 고리
        void Shock(float x, float z, float R, Color c, float al)
        {
            int k = spk.Count; Spark(RING, J2U(x, TopY(x, z) + .08f + Rnd * .04f, z), Vector3.zero, R * .32f, .5f + R * .06f, c, 0, 0, 5.5f, true); if (spk.Count > k) spk[k].al = al;
        }
        /// 네 갈래 별가루
        void Stars(float x, float y, float z, int n, float R, float v, Color[] cs, float size = 1)
        {
            if (!SparkOn()) return; float h = outH(x, z);
            for (int i = 0; i < n; i++) { var d = RndDir(); Spark(STAR, J2U(x + d.x * R, h + y + d.y * R * .7f, z + d.z * R), J2U(d.x * v, Mathf.Abs(d.y) * v * .9f + .6f, d.z * v), (.09f + Rnd * .13f) * size, .6f + Rnd * .7f, cs[(int)(Rnd * (cs.Length - .01f))], 2.2f, 9 + Rnd * 9); }
        }
        /// 알갱이(Puff)에 맞춰 은은한 빛과 구름을 함께 넣는다
        void PuffGlow(float x, float y, float z, int n, int[] cols, float v, float up, float s)
        {
            if (cols == PSnow) Dust(x, y, z, Mathf.Min(Mob ? 6 : 9, 1 + n / 6), Mathf.Min(.75f, .16f + n * .011f), v * .7f, Mathf.Min(.5f, .26f + n * .005f));
            else if (cols == PParty) { Stars(x, y, z, Mathf.Min(Mob ? 9 : 16, n / 4), .25f, v * 1.1f, STARC, 1.5f); if (n >= 30) { Shock(x, z, .8f, STARC[0], .7f); int c = spk.Count; Spark(DOT, J2U(x, outH(x, z) + y + .4f, z), Vector3.zero, .7f, .35f, STARC[1], 0, 0, .9f); if (spk.Count > c) spk[c].al = .4f; } }
            else if (cols == PGold) Stars(x, y, z, Mathf.Min(Mob ? 7 : 12, 1 + n / 3), .2f, v, GOLDP, 1.1f);
            else if (cols == PIce) { Stars(x, y, z, Mathf.Min(Mob ? 6 : 10, n / 4), .2f, v * .9f, ICEP); if (n >= 12) Dust(x, y, z, 4, .3f, v * .6f, .3f); }
        }
        static Vector3 RndDir() { float a = Rnd * 6.283f, u = Rnd * 2 - 1, r = Mathf.Sqrt(1 - u * u); return new Vector3(Mathf.Cos(a) * r, u, Mathf.Sin(a) * r); }

        void Quad(int k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float al)
        {
            if (spkQ * 4 + 4 > spkV.Length) return; int o = spkQ++ * 4; float u = k % 2 * .5f, v = k / 2 * .5f; const float E = .004f;
            spkV[o] = a; spkV[o + 1] = b; spkV[o + 2] = c; spkV[o + 3] = d; spkU[o] = new Vector2(u + E, v + E); spkU[o + 1] = new Vector2(u + .5f - E, v + E); spkU[o + 2] = new Vector2(u + .5f - E, v + .5f - E); spkU[o + 3] = new Vector2(u + E, v + .5f - E);
            col.a = Mathf.Clamp01(al); Color32 q = col; spkC[o] = spkC[o + 1] = spkC[o + 2] = spkC[o + 3] = q;
        }
        void Bill(int k, Vector3 p, float size, float rot, Color c, float al)
        {
            var t = camU.transform; float cs = Mathf.Cos(rot) * size, sn = Mathf.Sin(rot) * size; Vector3 x = t.right * cs + t.up * sn, y = t.up * cs - t.right * sn; Quad(k, p - x - y, p + x - y, p + x + y, p - x + y, c, al);
        }
        /// 꼬리: head에서 dir 쪽으로 길게 늘어난 빛줄기. 언제나 카메라에 넓은 면을 보인다
        void Streak(Vector3 head, Vector3 dir, float len, float wide, Color c, float al)
        {
            var side = Vector3.Cross(dir, (head - camU.transform.position).normalized); if (side.sqrMagnitude < 1e-5f) return; side = side.normalized * wide; var end = head + dir * len; Quad(TAIL, end - side, head - side, head + side, end + side, c, al);
        }

        /// 매 프레임 맨 끝에 한 번: 별똥별을 움직이고 모든 반짝이를 새로 그린다
        void SparkStep(float dt)
        {
            FallStep(dt); if (!spkGo) return;
            for (int i = spk.Count - 1; i >= 0; i--)
            {
                var s = spk[i]; s.t += dt; if (s.t >= s.life) { spkFree.Push(s); spk[i] = spk[spk.Count - 1]; spk.RemoveAt(spk.Count - 1); continue; }
                s.v.y -= s.g * dt; s.v *= Mathf.Exp(-dt * 1.1f); s.p += s.v * dt; s.rot += s.spin * dt;
                float u = s.t / s.life, sz = s.s * (1 + s.grow * s.t) * (s.grow > 0 ? 1 : Sm(0, .12f, u)), al = Sm(1, .45f, u) * s.al * (s.grow > 0 && s.al < 1 ? Sm(0, .2f, u) : 1); if (s.tw > 0) { float b = .5f + .5f * Mathf.Sin(s.t * s.tw + s.life * 40); sz *= .35f + .75f * b; al *= .45f + .55f * b; }
                if (s.flat) { var x = new Vector3(sz, 0, 0); var z = new Vector3(0, 0, sz); Quad(s.k, s.p - x - z, s.p + x - z, s.p + x + z, s.p - x + z, s.c, al); } else Bill(s.k, s.p, sz, s.rot, s.c, al);
            }
            for (int i = spkQ * 4; i < spkLast * 4; i++) spkV[i] = Vector3.zero; // 지난번에만 있던 칸 지우기
            if (spkQ > 0 || spkLast > 0) { spkMesh.vertices = spkV; spkMesh.uv = spkU; spkMesh.colors32 = spkC; }
            if (spkGo.activeSelf != spkQ > 0) spkGo.SetActive(spkQ > 0); spkLast = spkQ; spkQ = 0;
        }

        // ───────── 별똥별 ─────────
        class Fall { public Vector3 to, from; public float t, d, em, spin; public Transform tr; public Action land; }
        readonly List<Fall> falls = new List<Fall>();
        class Glint { public Vector3 p; public float t, em; }
        readonly List<Glint> glints = new List<Glint>(); // 떨어진 자리에 잠깐 남는 반짝임
        /// 하늘에서 (x,z)로 별똥별을 떨어뜨린다. 닿으면 land 실행
        void ShootStar(float x, float z, Action land)
        {
            float a = Rnd * 6.283f; var to = J2U(x, outH(x, z) + .35f, z); var f = new Fall { to = to, from = to + J2U((a > 3.14f ? 1 : -1) * (8 + Rnd * 2.5f), 6.5f + Rnd, -5.5f - Rnd * 2.5f), d = 1.45f + Rnd * .3f, land = land };
            f.tr = Part.Pivot(mapRoot, "별똥별", new Vector3(x, 60, z)); var s = LowPart(f.tr, "star", ModelMat("star"), new Vector3(0, -.3f, 0), .62f); if (!s) s = EA(f.tr, "sph", "#fff1a8", Vector3.zero, Vector3.one * .25f);
            if (!SparkOn()) Glowify(EA(f.tr, "cone", "#fff6b0", Vector3.zero, new Vector3(.12f, 3, .12f))); falls.Add(f); Snd("whoosh", .5f);
        }
        void FallStep(float dt)
        {
            for (int i = falls.Count - 1; i >= 0; i--)
            {
                var f = falls[i]; if (!f.tr) { falls.RemoveAt(i); continue; }
                f.t += dt; float u = Mathf.Clamp01(f.t / f.d), q = u * (.7f + .3f * u); var p = f.from + (f.to - f.from) * q; var back = (f.from - f.to).normalized; float on = Sm(0, .18f, u);
                f.tr.position = p; f.spin += dt * 420; if (SparkOn()) f.tr.rotation = camU.transform.rotation * Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, f.spin, 0); else f.tr.rotation = Quaternion.FromToRotation(Vector3.up, back);
                if (SparkOn())
                {
                    // 꼬리 세 겹(보라 → 금 → 하얀 심), 머리의 빛무리와 네 갈래 빛
                    float fl = 1 + .12f * Mathf.Sin(f.t * 47); Streak(p - back * .2f, back, 8.5f * on, .95f, STARC[4], .42f * on); Streak(p - back * .25f, back, 6.2f * on, .62f, STARC[0], .85f * on); Streak(p - back * .2f, back, 3.4f * on, .26f, Color.white, .95f * on);
                    Bill(DOT, p, 1.25f * fl, 0, STARC[0], .55f * on); Bill(STAR, p, 1.35f * fl, f.t * 1.2f, STARC[1], .95f * on); Bill(STAR, p, .75f, .785f - f.t * 1.2f, Color.white, .7f * on);
                    // 지나간 길에 흩날리는 별가루
                    f.em += dt * (Mob ? 60 : 95); while (f.em > 1) { f.em--; var r = RndDir(); Spark(Rnd < .72f ? STAR : DOT, p + back * (Rnd * 1.4f) + r * .22f, r * (.5f + Rnd * .9f) + back * (1.2f + Rnd * 2.2f), .10f + Rnd * .17f, .7f + Rnd * .9f, STARC[(int)(Rnd * 4.99f)], 1.6f, 9 + Rnd * 9); }
                }
                if (u < 1) continue;
                falls.RemoveAt(i); Destroy(f.tr.gameObject); StarBurst(f.to, 1); f.land?.Invoke();
            }
            for (int i = glints.Count - 1; i >= 0; i--)
            {
                var g = glints[i]; g.t -= dt; if (g.t <= 0) { glints.RemoveAt(i); continue; }
                g.em += dt * 9; while (g.em > 1) { g.em--; float a = Rnd * 6.283f, r = Rnd * .65f; Spark(STAR, g.p + new Vector3(Mathf.Cos(a) * r, Rnd * .25f, Mathf.Sin(a) * r), new Vector3(0, .5f + Rnd * .5f, 0), .09f + Rnd * .12f, .8f + Rnd * .7f, STARC[(int)(Rnd * 4.99f)], 0, 8 + Rnd * 6); }
            }
        }
        /// 번쩍! 큰 네 갈래 빛, 땅에 퍼지는 고리 두 겹, 사방으로 튀는 별가루
        void StarBurst(Vector3 p, float k)
        {
            if (!SparkOn()) return; var up = p + Vector3.up * .25f;
            Spark(DOT, up, Vector3.zero, 1.15f * k, .4f, STARC[0], 0, 0, .8f); Spark(STAR, up, Vector3.zero, 1.25f * k, .5f, STARC[1], 0, 0, 1.6f); Spark(STAR, up, Vector3.zero, .85f * k, .65f, STARC[0], 0, 0, 1.2f); spk[spk.Count - 1].rot = .785f;
            Spark(RING, p + Vector3.up * .1f, Vector3.zero, .35f * k, .6f, STARC[0], 0, 0, 13, true); Spark(RING, p + Vector3.up * .12f, Vector3.zero, .25f * k, .85f, STARC[2], 0, 0, 8, true);
            for (int i = 0, n = Mob ? 34 : 56; i < n; i++) { float a = Rnd * 6.283f, v = (1.2f + Rnd * 4.2f) * k; Spark(i % 4 == 0 ? DOT : STAR, up, new Vector3(Mathf.Cos(a) * v, 2.2f + Rnd * 4.4f, Mathf.Sin(a) * v), .10f + Rnd * .20f, .8f + Rnd * .9f, STARC[i % 5], 6.5f, 10 + Rnd * 10); }
            glints.Add(new Glint { p = p, t = 7 });
        }
        void SparkClear() { SparkOn(); /* 처음 쓸 때 멈칫하지 않게 미리 준비 */ falls.Clear(); glints.Clear(); foreach (var s in spk) spkFree.Push(s); spk.Clear(); }
    }
}
