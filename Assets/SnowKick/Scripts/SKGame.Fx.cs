// 눈가루, 반짝이, 코인 같은 효과와 소리 (소리는 코드로 즉석에서 만든다)
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        // ───────── 효과 ─────────
        readonly List<ParticleSystem> fxs = new List<ParticleSystem>();
        public int[] PSnow, PParty, PGold, PFire, PGreen, PIce;
        ParticleSystem snowfall;

        ParticleSystem MakePs(string name, Color c, float grav, string mesh = "tiny", int max = 1200)
        {
            var go = new GameObject("효과 " + name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max; main.gravityModifier = grav; main.startSpeed = 0; main.startLifetime = 1; main.startSize = .1f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Geo.Mesh(mesh); r.sharedMaterial = Mats.Get(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mesh == "box" || mesh == "cyl2") { main.startSize3D = true; main.startRotation3D = true; } // 납작한 종이·코인은 빙글빙글 돌며 난다
            ps.Play();
            return ps;
        }
        /// 모양: 색종이(box)와 코인(cyl2)은 납작하게, 얼음은 뾰족하게
        readonly List<Vector3> fxS = new List<Vector3>();
        int AddPs(string n, string hex, float grav, string mesh = "tiny") { fxs.Add(MakePs(n, Pal.H(hex), grav, mesh)); fxS.Add(mesh == "box" ? new Vector3(1.5f, .16f, .95f) : mesh == "cyl2" ? new Vector3(.95f, .28f, .95f) : Vector3.zero); return fxs.Count - 1; }
        static Vector3 Rot3() => new Vector3(Rnd * 360, Rnd * 360, Rnd * 360);

        void SetupFx()
        {
            PSnow = new[] { AddPs("눈", "#f2f6ff", 1.1f) };
            PParty = new[] { AddPs("금", "#ffc83a", .55f, "box"), AddPs("빨강", "#f2667a", .55f, "box"), AddPs("파랑", "#6cc6f2", .55f, "box"), AddPs("초록", "#8de07a", .55f, "box"), AddPs("보라", "#b79af0", .55f, "box") };
            PGold = new[] { AddPs("코인", "#ffcf45", 1.2f, "cyl2") };
            PFire = new[] { AddPs("불티", "#ffa13a", -.15f) };
            PIce = new[] { AddPs("얼음 조각", "#a5dcf7", 1.3f) };
            PGreen = new[] { AddPs("반짝", "#fff1a8", 0) };
            snowfall = MakePs("내리는 눈", Pal.H("#ffffff"), 0, "oct", 4000);
            var sm = snowfall.main; sm.loop = true; sm.startLifetime = 4.5f; sm.startSize = new ParticleSystem.MinMaxCurve(.03f, .07f);
            var sh = snowfall.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40, 1, 40);
            var vel = snowfall.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-.3f, .6f); vel.y = new ParticleSystem.MinMaxCurve(-2f, -1.4f); vel.z = new ParticleSystem.MinMaxCurve(-.3f, .3f);
            var sol = snowfall.sizeOverLifetime; sol.enabled = false;
            var em = snowfall.emission; em.enabled = true; em.rateOverTime = 0;
            snowfall.Play();
        }

        public void Puff(float x, float y, float z, int n, int[] cols, float v = 3, float up = 4, float s = .05f, float l = 1.2f)
        {
            float gy = outH(x, z); if (n >= 5) PuffGlow(x, y, z, n, cols, v, up, s);
            for (int i = 0; i < n; i++)
            {
                float a = Rnd * 6.3f, q = Rnd * v; int pi = cols[i % cols.Length];
                var ep = new ParticleSystem.EmitParams
                {
                    position = J2U(x, y + gy, z),
                    velocity = J2U(Mathf.Cos(a) * q, up * (.4f + Rnd * .8f), Mathf.Sin(a) * q),
                    startSize = s * (.5f + Rnd) * 1.6f, startLifetime = l * (.6f + Rnd * .6f), applyShapeToPosition = false
                };
                var fs = fxS[pi]; if (fs.x > 0) { ep.startSize3D = fs * (ep.startSize * 1.25f); ep.rotation3D = Rot3(); ep.angularVelocity3D = Rot3() * 2 - Vector3.one * 360; ep.startLifetime *= 1.25f; }
                fxs[pi].Emit(ep, 1);
            }
        }
        void BurstFx(float x, float y, float z, float R, int n)
        {
            float gy = outH(x, z);
            for (int i = 0; i < n; i++)
            {
                float a = Rnd * 6.3f, u = Rnd * 2 - 1, q = R * Mathf.Pow(Rnd, 1 / 3f), v = 1.5f + Rnd * 5 * (.6f + Mathf.Min(1.5f, ball != null ? ball.g : .5f) * .6f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = J2U(x + Mathf.Cos(a) * q, y + u * q + gy, z + Mathf.Sin(a) * q),
                    velocity = J2U(Mathf.Cos(a) * v + Mathf.Sin(P.a) * 2.5f, 2 + Rnd * 5, Mathf.Sin(a) * v + Mathf.Cos(P.a) * 2.5f),
                    startSize = (.04f + Rnd * Rnd * .16f) * (.7f + R) * 1.5f, startLifetime = 1.2f + Rnd * .9f, applyShapeToPosition = false
                };
                fxs[PSnow[0]].Emit(ep, 1);
            }
            // 눈구름이 확 부풀고, 땅에는 고리가 퍼지고, 얼음 가루가 반짝인다
            Dust(x, y * .7f, z, Mob ? 9 : 14, R * .7f, 2.2f + R * 1.3f, .8f); Dust(x, .15f, z, Mob ? 7 : 11, R, 3.4f + R * 1.6f, .65f);
            Shock(x, z, R * 1.1f + .4f, ICEC, 1); Shock(x, z, R * .7f + .3f, DUSTC, .9f); Stars(x, y, z, Mob ? 10 : 18, R, 2.6f + R, ICEP, 1.35f);
        }
        void CoinFx(float x, float y, float z, int n) => Puff(x, y, z, n, PGold, 2.5f, 6, .07f, 1.1f);
        void SparkleFx(Ball b)
        {
            float R = rad(b.g), a = Rnd * 6.283f, u = Rnd * 2 - .6f, c = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Min(1, u * u)));
            var ep = new ParticleSystem.EmitParams { position = J2U(b.x + Mathf.Cos(a) * c * R * 1.06f, R + u * R + outH(b.x, b.z), b.z + Mathf.Sin(a) * c * R * 1.06f), velocity = new Vector3(0, .7f, 0), startSize = .05f + shine(b) * .012f, startLifetime = .6f, applyShapeToPosition = false };
            fxs[PGreen[0]].Emit(ep, 1);
        }
        void WindFx(float px, float pz, float a)
        {
            float o = (Rnd - .5f) * 18, q = -9;
            var ep = new ParticleSystem.EmitParams { position = J2U(px + Mathf.Sin(a) * q + Mathf.Cos(a) * o, .3f + Rnd * 2.4f, pz + Mathf.Cos(a) * q - Mathf.Sin(a) * o), velocity = J2U(Mathf.Sin(a) * (11 + Rnd * 5), 0, Mathf.Cos(a) * (11 + Rnd * 5)), startSize = .03f + Rnd * .03f, startLifetime = 1.4f, applyShapeToPosition = false };
            fxs[PSnow[0]].Emit(ep, 1);
        }
        void SnowfallFx(Vector3 ta)
        {
            if (!snowfall) return;
            snowfall.transform.position = J2U(ta) + Vector3.up * 9;
            var em = snowfall.emission; em.rateOverTime = cine != null ? 0 : (S.wx == 3 ? 520 : S.wx == 2 ? 160 : 0) * (Mob ? .5f : 1);
        }

        // ───────── 소리 ─────────
        const int SR = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> srcs = new List<AudioSource>();
        AudioSource rollSrc, musicSrc; int srcI;

        AudioClip Clip(string name, float len, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(len * SR); var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f((float)i / SR), -1, 1);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static float Tri(float x) { x -= Mathf.Floor(x); return x < .5f ? 4 * x - 1 : 3 - 4 * x; }
        static float Env(float t, float att, float dec) => t < att ? t / att : Mathf.Exp(-(t - att) / dec * 6);
        System.Random nr = new System.Random(3);
        float Noise() => (float)nr.NextDouble() * 2 - 1;
        float lp; float LowNoise(float k) { lp += (Noise() - lp) * k; return lp; }
        float Tone(float t, float f, float st, float dur, float v, bool tri = true) { float q = t - st; if (q < 0 || q > dur) return 0; float w = tri ? Tri(f * q) : Mathf.Sin(2 * Mathf.PI * f * q); return w * v * Env(q, .01f, dur); }

        void SetupAudio()
        {
            var host = camU ? camU.gameObject : gameObject;
            for (int i = 0; i < 10; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; srcs.Add(s); }
            clips["step"] = Clip("step", .12f, t => LowNoise(.5f) * .5f * Env(t, .005f, .07f));
            clips["step2"] = Clip("step2", .08f, t => LowNoise(.15f) * .5f * Env(t, .005f, .05f));
            clips["make"] = Clip("make", .2f, t => LowNoise(.3f) * .6f * Env(t, .01f, .18f));
            clips["whoosh"] = Clip("whoosh", .18f, t => LowNoise(.6f) * .45f * Env(t, .03f, .14f));
            clips["burst"] = Clip("burst", .55f, t => LowNoise(.35f) * .9f * Env(t, .005f, .45f) + Mathf.Sin(2 * Mathf.PI * (110 - 60 * t) * t) * .5f * Env(t, .005f, .28f));
            clips["coin"] = Clip("coin", .5f, t => Tone(t, 988, 0, .25f, .4f) + Tone(t, 1319, .07f, .25f, .4f) + Tone(t, 1568, .14f, .25f, .4f));
            clips["item"] = Clip("item", .5f, t => Tone(t, 784, 0, .35f, .4f) + Tone(t, 1047, .09f, .35f, .4f));
            clips["fan"] = Clip("fan", .9f, t => Tone(t, 523, 0, .5f, .35f) + Tone(t, 659, .09f, .5f, .35f) + Tone(t, 784, .18f, .5f, .35f) + Tone(t, 1047, .27f, .5f, .35f) + Tone(t, 1319, .36f, .5f, .35f));
            clips["fall"] = Clip("fall", .4f, t => Tone(t, 420, 0, .12f, .4f, false) + Tone(t, 260, .1f, .2f, .4f, false) + (t > .1f ? LowNoise(.2f) * .5f * Env(t - .1f, .01f, .25f) : 0));
            clips["no"] = Clip("no", .16f, t => Tone(t, 220, 0, .14f, .35f));
            clips["tick"] = Clip("tick", .18f, t => Tone(t, 520, 0, .16f, .3f));
            clips["stick"] = Clip("stick", .2f, t => Tone(t, 392, 0, .16f, .45f) + LowNoise(.7f) * .3f * Env(t, .002f, .05f));
            clips["cling"] = Clip("cling", .15f, t => Tone(t, 1400, 0, .14f, .2f));
            clips["bell"] = Clip("bell", 2.2f, t => Tone(t, 659, 0, 2.1f, .34f, false) + Tone(t, 1318, 0, 1.5f, .2f, false) + Tone(t, 1977, 0, .9f, .12f, false) + Tone(t, 330, 0, 2.1f, .16f, false));
            clips["bonk"] = Clip("bonk", .3f, t => Tone(t, 150, 0, .2f, .7f, false) + Tone(t, 92, .02f, .25f, .6f, false) + LowNoise(.2f) * .6f * Env(t, .005f, .16f));
            clips["wind"] = Clip("wind", 3.5f, t => LowNoise(.08f) * .9f * Mathf.Sin(Mathf.PI * t / 3.5f));
            rollSrc = gameObject.AddComponent<AudioSource>(); rollSrc.clip = Clip("roll", 2, t => LowNoise(.12f) * .8f); rollSrc.loop = true; rollSrc.volume = 0; rollSrc.Play();
            // 배경 음악: 포근한 화음을 천천히
            musicSrc = gameObject.AddComponent<AudioSource>();
            float[][] ch = { new[] { 262f, 330, 392, 494 }, new[] { 220f, 262, 330, 392 }, new[] { 175f, 220, 262, 330 }, new[] { 196f, 247, 294, 392 } };
            float[] sc = { 523, 587, 659, 784, 880, 1047 }; var rr = new System.Random(5);
            var mel = new float[4, 6]; for (int b = 0; b < 4; b++) for (int i = 0; i < 6; i++) mel[b, i] = rr.NextDouble() < .5 ? sc[rr.Next(6)] : 0;
            const float bar = 3.36f;
            musicSrc.clip = Clip("music", bar * 4, t =>
            {
                int b = Mathf.Min(3, (int)(t / bar)); float q = t - b * bar, v = Tone(q, ch[b][0] / 2, 0, 3.5f, .1f, false);
                for (int i = 0; i < 4; i++) v += Tone(q, ch[b][i], i * .42f, 1.8f, .05f);
                for (int i = 0; i < 6; i++) if (mel[b, i] > 0) v += Tone(q, mel[b, i], i * .56f, 1.6f, .05f);
                return v;
            });
            musicSrc.loop = true; musicSrc.volume = .55f;
        }
        public void Snd(string k, float v = 1) => Snd(k, (int)0, v);
        public void Snd(string k, int n, float v = 1)
        {
            if (S.mute || !clips.TryGetValue(k, out var c)) return;
            var s = srcs[srcI++ % srcs.Count];
            s.pitch = k == "stick" ? Mathf.Pow(2, new[] { 0, 2, 4, 7, 9 }[n % 5] / 12f + n / 5) : k == "tick" ? 1 + n * .01f : k == "cling" ? 1 + Rnd * .2f : k.StartsWith("step") ? .9f + Rnd * .25f : 1;
            s.volume = (k.StartsWith("step") ? .35f : k == "wind" ? .5f : .7f) * Mathf.Clamp(v, .2f, 1);
            s.PlayOneShot(c);
        }
        void AudioUpdate()
        {
            bool live = started && (panel == null || panel == "shop");
            if (rollSrc) rollSrc.volume = Mathf.MoveTowards(rollSrc.volume, !S.mute && live && P.rolling && P.sp > .5f ? .16f + .2f * (ball != null ? Mathf.Min(1, ball.g) : 0) : 0, Time.deltaTime * 2);
            if (musicSrc) { if (S.mute && musicSrc.isPlaying) musicSrc.Pause(); else if (!S.mute && started && !musicSrc.isPlaying) musicSrc.Play(); }
        }
    }
}
