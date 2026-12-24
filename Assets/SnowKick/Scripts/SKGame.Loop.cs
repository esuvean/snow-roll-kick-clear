// 한 프레임 진행: 입력, 이동, 굴리기, 카메라, 빛
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SnowKick
{
    public partial class SKGame
    {
        public Transform worldRoot;
        Camera camU; Light sun, fireLight;
        public class CamS { public float x, z, h, dist = 19, p = .86f, zoom = 1; public bool init; }
        public CamS cam = new CamS();
        float tt;
        readonly List<(float t, Action a)> later = new List<(float, Action)>();
        void Later(float s, Action a) => later.Add((Time.time + s, a));

        public Vector3 J2U(float x, float y, float z) => new Vector3(x, y, -z);
        public Vector3 J2U(Vector3 v) => new Vector3(v.x, v.y, -v.z);

        void Awake()
        {
            I = this;
            worldRoot = new GameObject("World (z 뒤집힘)").transform;
            worldRoot.localScale = new Vector3(1, 1, -1);
            SetupScene();
            SetupFx();
            SetupLook(); SetupPerf();
            SetupFx2();
            SetupAudio();
            SetupUI();
            if (!Load()) { S = new SaveState(); S.Fix(); Enter(0); }
            cam.x = P.x; cam.z = P.z;
            ShowTitle(true);
        }

        void SetupScene()
        {
            camU = Camera.main;
            if (camU == null) { var c = new GameObject("Main Camera"); c.tag = "MainCamera"; camU = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); }
            camU.clearFlags = CameraClearFlags.SolidColor;
            camU.fieldOfView = 32; camU.nearClipPlane = .5f; camU.farClipPlane = 300;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { var g = new GameObject("Sun"); sun = g.AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.shadows = LightShadows.Soft; sun.shadowStrength = .75f;
            var fg = new GameObject("모닥불 빛"); fireLight = fg.AddComponent<Light>(); fireLight.type = LightType.Point; fireLight.color = new Color(1, .55f, .2f); fireLight.range = 9;
            fireLight.transform.position = J2U(B.FIRE.x, .9f, B.FIRE.y);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        // ───────── 입력 ─────────
        Vector2 joy; bool shiftTouch; int dragId = -99; Vector2 dragO; float lastTap = -9; Vector2 lastTapP;
        public bool IsMob => Application.isMobilePlatform || Screen.width < Screen.height;

        bool OverUI(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var pe = new PointerEventData(EventSystem.current) { position = pos };
            var res = new List<RaycastResult>(); EventSystem.current.RaycastAll(pe, res);
            return res.Count > 0;
        }

        void DragBegin(int id, Vector2 pos)
        {
            if (dragId != -99 || OverUI(pos)) return;
            if (!started || (cine != null) || (panel != null && panel != "shop")) return;
            shiftTouch = Time.time - lastTap < .38f && (pos - lastTapP).magnitude < 70 * UIScale;
            lastTap = Time.time; lastTapP = pos;
            dragId = id; dragO = pos; RingShow(true, pos, Vector2.zero);
        }
        void DragMove(int id, Vector2 pos)
        {
            if (id != dragId) return;
            var d = pos - dragO; float l = d.magnitude, mx = 60 * UIScale;
            if (l > mx) { dragO += d / l * (l - mx); d = pos - dragO; l = mx; }
            float s = 8 * UIScale;
            // 화면 오른쪽 = +x, 화면 위쪽 = 멀리(-z)
            joy = l < s ? Vector2.zero : new Vector2(d.x / l, -d.y / l) * Mathf.Min(1, (l - s) / (30 * UIScale) + .35f);
            RingShow(true, dragO, d);
        }
        void DragEnd(int id) { if (id != dragId) return; dragId = -99; joy = Vector2.zero; shiftTouch = false; RingShow(false, Vector2.zero, Vector2.zero); }

        void ReadInput()
        {
            var kb = Keyboard.current; var ms = Mouse.current; var ts = Touchscreen.current;
            bool touched = false;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    var ph = t.phase.ReadValue(); int id = t.touchId.ReadValue(); var pos = t.position.ReadValue();
                    if (ph == UnityEngine.InputSystem.TouchPhase.None) continue;
                    touched = true;
                    if (ph == UnityEngine.InputSystem.TouchPhase.Began) { if (panel == "title") StartGame(); else if (IsMob) DragBegin(id, pos); }
                    else if (ph == UnityEngine.InputSystem.TouchPhase.Moved || ph == UnityEngine.InputSystem.TouchPhase.Stationary) DragMove(id, pos);
                    else if (ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled) DragEnd(id);
                }
            }
            if (ms != null && !touched)
            {
                var pos = ms.position.ReadValue();
                if (ms.leftButton.wasPressedThisFrame)
                {
                    if (panel == "title" && !OverUI(pos)) StartGame();
                    else if (IsMob) DragBegin(-1, pos);
                    else if (started && cine == null && (panel == null || panel == "shop") && !OverUI(pos)) ToggleRoll();
                }
                if (ms.leftButton.isPressed) DragMove(-1, pos);
                if (ms.leftButton.wasReleasedThisFrame) DragEnd(-1);
                if (ms.rightButton.wasPressedThisFrame && started && !IsMob && cine == null && (panel == null || panel == "shop")) Kick();
                float sc = ms.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > .01f && !OverUI(pos)) cam.zoom = Mathf.Clamp(cam.zoom * (sc < 0 ? 1.08f : .93f), .7f, 1.5f);
            }
            if (kb == null) return;
            if (panel == "title") { if (kb.anyKey.wasPressedThisFrame) StartGame(); return; }
            if (!started) return;
            if (cine != null && !cine.done) return;
            if (panel == "clear") { if (kb.escapeKey.wasPressedThisFrame) Show(null); return; }
            if (kb.bKey.wasPressedThisFrame) { Show(panel == "dex" ? null : "dex"); return; }
            if (kb.escapeKey.wasPressedThisFrame) { Show(panel != null ? null : "menu"); return; }
            if (panel != null && panel != "shop") return;
            if (kb.eKey.wasPressedThisFrame) ToggleRoll();
            if (kb.spaceKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) Kick();
        }

        Vector2 MoveInput()
        {
            var kb = Keyboard.current; float ix = joy.x, iz = joy.y;
            if (kb != null && (panel == null || panel == "shop"))
            {
                ix += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                // 웹 버전: W = 화면 위쪽 = -z
                iz += (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0) - (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0);
            }
            return new Vector2(ix, iz);
        }
        bool RunHeld { get { var kb = Keyboard.current; return shiftTouch || (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)); } }

        // ── 한 손 조작: 눈 위에서는 저절로 굴리고, 반대로 끌면 놓는다 ──
        float arCd, arWarn;
        void AutoRoll(float ix, float iz, float m, float dt)
        {
            arCd -= dt; if (!IsMob) return;
            if (P.fall > 0 || P.kick > 0) return;
            if (P.rolling && ball != null)
            {
                if (m > 0) { float d = Mathf.DeltaAngle(P.a * Mathf.Rad2Deg, Mathf.Atan2(ix, iz) * Mathf.Rad2Deg); if (Mathf.Abs(d) > 2.4f * Mathf.Rad2Deg) { Kroll = false; P.rolling = false; arCd = .7f; } }
                return;
            }
            if (m == 0 || arCd > 0) return;
            float dd = Mathf.DeltaAngle(P.a * Mathf.Rad2Deg, Mathf.Atan2(ix, iz) * Mathf.Rad2Deg);
            if (Mathf.Abs(dd) > .6f * Mathf.Rad2Deg) return;
            if (inCamp || sd(P.x, P.z) > .1f) return;
            bool nb = ball != null && Hyp(ball.x - P.x, ball.z - P.z) - rad(ball.g) < 1 && Facing(ball);
            float fx = P.x + Mathf.Sin(P.a) * .7f, fz = P.z + Mathf.Cos(P.a) * .7f;
            if (nb || (!LadderAhead() && SnowFrac(fx, fz, .7f) >= (CleanPct > .7f ? .14f : .35f) && Hyp(fx, fz) >= B.CAMP + rad(0) + .2f)) { Kroll = true; arCd = 1.2f; }
        }

        // ───────── 매 프레임 ─────────
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); tt += dt;
            for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].t) { var a = later[i].a; later.RemoveAt(i); try { a(); } catch (Exception e) { Debug.LogWarning(e); } }
            ReadInput();
            bool live = started && cine == null && (panel == null || panel == "shop");
            if (live) { Step(dt); KeepIn(); }
            if (cine != null) CineStep(dt);
            Fx(dt);
            DrawWorld(dt);
            UIUpdate(dt);
            PerfStep();
        }

        void OnApplicationPause(bool p) { if (p) Save(); }
        Vector2 jgI, jgV; float jgH; int jgN;
        void OnApplicationQuit() { Save(); }

        void KeepIn()
        {
            for (int k = 0; k < 4; k++)
            {
                float q = sd(P.x, P.z); if (q <= .02f) break;
                const float e = .01f; float gx = (sd(P.x + e, P.z) - q) / e, gz = (sd(P.x, P.z + e) - q) / e, g = Mathf.Max(1e-4f, Hyp(gx, gz));
                P.x -= gx / g * (q + .06f); P.z -= gz / g * (q + .06f);
            }
        }

        float Slope(float a)
        {
            float g = (outH(P.x + Mathf.Sin(a) * .5f, P.z + Mathf.Cos(a) * .5f) - outH(P.x, P.z)) * 2;
            return g > .3f ? .6f : g > .1f ? .8f : MD.down && g < -.08f ? 1.2f : 1;
        }
        static float CamD(float D, bool r) => (13.5f + Mathf.Min(D, 2) * (r ? 1.6f : .6f)) * (D < 2 ? 1 : D < 4 ? Mix(1, 1.2f, (D - 2) / 2) : D < 6 ? Mix(1.2f, 1.4f, (D - 4) / 2) : D < 10 ? Mix(1.4f, 1.7f, (D - 6) / 4) : Mathf.Min(2.2f, 1.7f + (D - 10) * .05f));

        // 바람 (맵 4, 5)
        float wdT = 12, wdA, wdV; bool wdOn, windSeen;
        void WindStep(float dt)
        {
            float w = MD.wind; if (w <= 0) { wdV = 0; return; }
            wdT -= dt;
            if (wdT <= 0) { if (wdOn) { wdOn = false; wdT = 14 + Rnd * 10; } else { wdOn = true; wdT = 4.5f; wdA = Rnd < .5f ? Mathf.PI / 2 + Rnd * .5f - .25f : -Mathf.PI / 2 + Rnd * .5f - .25f; if (!windSeen) { windSeen = true; Toast("바람이 불어요! 눈덩이가 밀리지 않게 조심해요", 4); } Snd("wind"); } }
            wdV = Mix(wdV, (wdOn ? 1 : 0) * w * (S.wx == 3 ? 1.5f : 1), Mathf.Min(1, dt * 2));
            if (wdV < .05f || inCamp) return;
            if (P.rolling && ball != null) { ball.x += Mathf.Sin(wdA) * wdV * dt; ball.z += Mathf.Cos(wdA) * wdV * dt; FixBall(ball); }
            if (Rnd < wdV * dt * 20) WindFx(P.x, P.z, wdA);
        }

        float pushA; // 눈덩이 바로 뒤에서 옆으로 비켜선 각도
        public bool softAll; float softT; // 단단한 눈만 남아서 작은 눈덩이로도 치울 수 있는 상태
        /// 부드러운 눈을 다 치우고 단단한 눈만 남으면, 새 눈덩이를 키울 눈이 없어서 100%를 못 채운다. 그때는 단단한 눈도 바로 치워지게 한다
        void SoftStep(float dt)
        {
            if (MD.iceL <= 0 || (softT -= dt) > 0) return; softT = 2;
            int soft = 0, ice = 0; for (int q = 0; q < N * N; q++) if (snow[q] == 1) { if (hard[q] > 0) ice++; else soft++; }
            bool on = ice > 0 && soft < 250; if (on && !softAll) Toast("부드러운 눈을 거의 다 치웠어요!\n이제 작은 눈덩이로도 단단한 눈이 치워져요", 4, "ball"); softAll = on;
        }
        void Step(float dt)
        {
            if (!P.rolling) pushA = 0;
            SoftStep(dt);
            S.time += dt; S.t += dt;
            if (S.t >= B.day)
            {
                S.t -= B.day; S.day++;
                var w = new float[GearData.WX.Length]; for (int i = 0; i < w.Length; i++) w[i] = GearData.WX[i].p;
                S.wx = pickW(w); Toast($"{S.day}일째 아침, 오늘 날씨는 {GearData.WX[S.wx].n}");
            }
            if (climb.on) { ClimbStep(dt); WindStep(dt); EggStep(dt); EventStep(dt); return; } // 사다리를 타는 동안에는 다른 조작을 받지 않는다
            if (RideStep(dt)) { WindStep(dt); EggStep(dt); EventStep(dt); saveT += dt; if (saveT > 30) { saveT = 0; Save(); } return; } // 날아가는 중, 썰매, 낚시
            var mi = MoveInput(); float ix = mi.x, iz = mi.y, m = Hyp(ix, iz); if (stun > 0) m = 0;
            if (m > .2f) { ix /= m; iz /= m; m = 1; } else m = 0;
            AutoRoll(ix, iz, m, dt);
            if (Kroll && (P.fall > 0 || P.kick > 0)) Kroll = false;
            if (!Kroll) P.rolling = false; else if (!P.rolling) { Grab(); Kroll = P.rolling; }
            if (!P.rolling && P.kick <= 0) Near();
            P.safe -= dt; if (P.fall > 0) { P.fall -= dt; m = 0; }
            if (P.kick > 0)
            {
                float b4 = P.kick; P.kick -= dt; m = 0;
                if (b4 > .28f && P.kick <= .28f) { var b = P.hit ? ball : null; float kd = b != null ? rad(b.g) * 2 : 0, kbx = b != null ? b.x : P.x, kbz = b != null ? b.z : P.z; if (b != null && balls.Contains(b)) Burst(b); EggKick(b); EventKick(kd, kbx, kbz); }
            }
            float ox = P.x, oz = P.z, speed = 0; P.run = false;
            if (P.rolling && ball != null)
            {
                var b = ball; P.dash = false;
                if (b.kt > 0) { b.kt -= dt; b.x += b.kx * dt; b.z += b.kz * dt; FixBall(b); m = 0; }
                // 얼음판: 천천히 빨라지고, 손을 떼도 조금 더 미끄러진다
                bool slip = OnIce(b.x, b.z), push = m > 0; if (slip && !push && b.isp > .15f) { m = 1; ix = Mathf.Sin(P.a); iz = Mathf.Cos(P.a); } else if (!push) b.isp = 0;
                if (m > 0)
                {
                    float ta = Mathf.Atan2(ix, iz), d = Mathf.DeltaAngle(P.a * Mathf.Rad2Deg, ta * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    float tr = Mix(5, 3, Mathf.Min(1, b.g)) * dt;
                    P.a += Mathf.Clamp(d, -tr, tr) * (slip ? .55f : 1);
                    P.dash = !b.head && RunHeld;
                    speed = SlowK * (b.head ? 2.5f : Mathf.Max(1, 2.9f / (1 + .2f * (dia(b) - .5f)))) * shoeK * Slope(P.a) * (P.dash ? B.dash : 1);
                    if (slip) { b.isp = Mix(b.isp, push ? speed * 1.15f : 0, Mathf.Min(1, dt * (push ? 1.6f : .9f))); speed = b.isp; } else b.isp = speed;
                    float bx = b.x, bz = b.z, v = speed * dt * (Mathf.Abs(d) > 1.8f ? .35f : 1);
                    b.x += Mathf.Sin(P.a) * v; b.z += Mathf.Cos(P.a) * v; b.hitCamp = false; FixBall(b);
                    Bump(b);
                    if (balls.Contains(b)) ObStep(b, true);
                    float dx = b.x - bx, dz = b.z - bz, ds = Hyp(dx, dz), R = rad(b.g);
                    if (ds > 1e-5f) b.R = Quaternion.AngleAxis(ds / R * Mathf.Rad2Deg, new Vector3(dz / ds, 0, -dx / ds)) * b.R;
                    int tr2 = softAll || dia(b) >= 2.5f ? 4 : tier(b.g);
                    int n = ClearAt(b.x, b.z, R + .15f + EdgeReach(b, R), tr2); int st = stuck; n += BridgeSweep(b, R, tr2);
                    b.isl -= dt; if (b.isl < 0) { b.isl = .2f; n += Islands(b.x, b.z, R + (left < TOTAL * .04f ? 2 : 1.1f), tr2); }
                    if (st > 3 && !b.head && S.time > iceWarnT) { iceWarnT = S.time + 25; Warn($"단단한 눈은 {new[] { "", "1.4m", "2.1m", "2.5m", "2.5m" }[MD.iceL]}부터 치워져요. 더 크게 키워요!"); }
                    Gain(b, n); left -= n; cleaned += n; b.add = n; if (n > 0) Progress(b.x, b.z, dia(b) + .5f, n);
                    EggTouch(b);
                    if (!balls.Contains(b)) goto afterBall;
                    float ex = ds * 2 * R / (B.cell * B.cell), w = Mathf.Min(1, dt * 5);
                    b.en = Mix(b.en < 0 ? ex : b.en, n + Mathf.Min(st * .2f, ex), w); b.ex = Mix(b.ex < 0 ? ex : b.ex, ex, w);
                    b.rec = Mathf.Min(1, b.en / Mathf.Max(b.ex, 1e-4f) * 3); // 지나는 바닥의 1/3 이상이 눈이면 최고 속도로 큰다
                    if (!b.head && ds > 1e-4f)
                    {
                        float rk = Mathf.Min(1, b.rec);
                        b.rt += dt * rk * GearData.G["glove"].v[S.glove] * GrowK;
                        float D = .5f + .4f * Mathf.Sqrt(b.rt) + b.xd;
                        if (MI == 6 && Maps.OnBridge(b.x, b.z)) b.rt -= dt * rk * GearData.G["glove"].v[S.glove]; // 다리 위에서는 더 커지지 않는다
                        else if (D > dia(b) + 1e-4f) Grow(b, gOf(D) - b.g, true);
                        if (rk > .4f && ds > .3f * speed * dt)
                        {
                            int a0 = shine(b); b.ov += dt; int q = shine(b);
                            if (q > a0)
                            {
                                Snd(q % 5 == 0 ? "fan" : "item"); Puff(b.x, R * 1.6f, b.z, 16 + Mathf.Min(q, 8) * 6, PParty, 3, 4, .06f, 1);
                                for (int i = 0; i < 3; i++) { float a2 = Rnd * 6.283f; StickTo(b, TY.DK[UnityEngine.Random.Range(0, TY.DK.Length)], .8f + Rnd * .4f, -1, Mathf.Cos(a2), Rnd * 1.6f - .5f, Mathf.Sin(a2)); }
                            }
                        }
                    }
                    if (shine(b) > 0 && Rnd < dt * (4 + Mathf.Min(6, shine(b)) * 7)) SparkleFx(b);
                    if (b.hitCamp && b.warned < S.time) { b.warned = S.time + 12; Warn("눈덩이는 모닥불 구역에 못 들어가요. 밖에 두고 들어가요"); }
                    if (n > 0 && Rnd < dt * 40 * Mathf.Min(1, b.rec + .3f)) { float sd2 = Rnd < .5f ? -1 : 1, o2 = R * (.55f + Rnd * .5f); Puff(b.x + Mathf.Cos(P.a) * o2 * sd2 + Mathf.Sin(P.a) * R * .4f, .12f, b.z - Mathf.Sin(P.a) * o2 * sd2 + Mathf.Cos(P.a) * R * .4f, 2, PSnow, 1.2f, 2.2f, .035f + b.g * .03f, .55f); if (Rnd < .45f) Dust(b.x + Mathf.Cos(P.a) * o2 * sd2, .1f, b.z - Mathf.Sin(P.a) * o2 * sd2, 1, .16f + R * .3f, .7f, .30f); }
                }
            afterBall:
                if (balls.Contains(b))
                {
                    float R = rad(b.g) + .3f;
                    float bh = outH(b.x, b.z); bool bad(float x, float z) => sd(x, z) > -.22f || MD.cliff && !b.head && (Mathf.Abs(outH(x, z) - bh) > .3f || Steep(x, z)) || MD.drop.y > 0 && outH(x, z) < bh - .4f;
                    // 눈덩이 바로 뒤에 선다. 거기가 벽이나 낭떠러지면 눈덩이 둘레에서 지금 자리와 가장 가까운 빈자리로 돌아간다 (왔다 갔다 하지 않게)
                    bool at(float da) => !bad(b.x - Mathf.Sin(P.a + da) * R, b.z - Mathf.Cos(P.a + da) * R);
                    float best = 1e9f, to = pushA;
                    for (int k = -13; k <= 13; k++) { float da = k * .2f, c = Mathf.Abs(da) + Mathf.Abs(da - pushA) * .6f; if (c < best && at(da)) { best = c; to = da; } }
                    if (best < 1e8f)
                    {
                        float nx = Mathf.MoveTowards(pushA, to, dt * 7); pushA = at(nx) ? nx : to; // 눈덩이를 돌아서 걸어간다
                        P.x = b.x - Mathf.Sin(P.a + pushA) * R; P.z = b.z - Mathf.Cos(P.a + pushA) * R;
                    }
                    else if (Hyp(P.x - b.x, P.z - b.z) > R + 1.5f) { P.rolling = false; Kroll = false; }
                }
                P.sp = Mix(P.sp, speed, Mathf.Min(1, dt * 12));
            }
            else
            {
                if (m > 0)
                {
                    float ta = Mathf.Atan2(ix, iz), d = Mathf.DeltaAngle(P.a * Mathf.Rad2Deg, ta * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    P.a += d * Mathf.Min(1, dt * 13); P.run = RunHeld;
                    speed = (P.run ? B.run : B.walk) * Slope(ta) * shoeK * SlowK;
                }
                float dirx = m > 0 ? ix : Mathf.Sin(P.a), dirz = m > 0 ? iz : Mathf.Cos(P.a);
                if (OnIce(P.x, P.z)) // 얼음판: 가던 쪽으로 미끄러진다
                {
                    float sk = Mathf.Min(1, dt * (m > 0 ? 2 : 1.3f)); ivx += ((m > 0 ? ix * speed * 1.12f : 0) - ivx) * sk; ivz += ((m > 0 ? iz * speed * 1.12f : 0) - ivz) * sk; P.sp = Hyp(ivx, ivz); if (P.sp > .05f) { dirx = ivx / P.sp; dirz = ivz / P.sp; }
                    if (P.sp > 2.2f && Rnd < dt * 10) Puff(P.x, .05f, P.z, 1, PIce, .5f, .8f, .035f, .5f);
                }
                else { P.sp = Mix(P.sp, speed, Mathf.Min(1, dt * 12)); if (P.run && P.sp > 3 && Rnd < dt * 9) Dust(P.x - Mathf.Sin(P.a) * .25f, .06f, P.z - Mathf.Cos(P.a) * .25f, 1, .14f, .4f, .32f); ivx = dirx * P.sp; ivz = dirz * P.sp; }
                if (m > 0 || P.sp > .1f)
                {
                    float nx = P.x + dirx * P.sp * dt, nz = P.z + dirz * P.sp * dt;
                    float s0 = sd(P.x, P.z), lim = Mathf.Max(-.25f, s0);
                    // 울타리에 닿으면 멈추지 않고 울타리를 따라 미끄러진다 (예전에는 휘어진 울타리에서 옆으로 걸으면 그 자리에 붙어 버렸다)
                    for (int k = 0; k < 3; k++)
                    {
                        float s = sd(nx, nz); if (s <= lim) break;
                        const float e = .01f; float gx = (sd(nx + e, nz) - s) / e, gz = (sd(nx, nz + e) - s) / e, g2 = Mathf.Max(.2f, gx * gx + gz * gz);
                        nx -= gx / g2 * (s - lim + .002f); nz -= gz / g2 * (s - lim + .002f);
                    }
                    if (sd(nx, nz) > lim + .05f) { nx = P.x; nz = P.z; }
                    if (MD.cliff) CliffWalk(ref nx, ref nz, m > 0 ? ix : 0, m > 0 ? iz : 0);
                    // 좁은 구석에서 같은 쪽으로 계속 밀 때 앞뒤로 덜덜 떨지 않게: 방금과 반대로 튕기면 잠깐 제자리에 선다
                    if (m > 0 && !OnIce(P.x, P.z))
                    {
                        float vx = nx - P.x, vz = nz - P.z, vl = Hyp(vx, vz); bool same = ix * jgI.x + iz * jgI.y > .985f; if (!same) { jgH = 0; jgN = 0; } jgI = new Vector2(ix, iz);
                        if (jgH > 0) { jgH -= dt; nx = P.x; nz = P.z; }
                        else if (vl > 1e-3f) { if (same && vx * jgV.x + vz * jgV.y < -.2f * vl) { if (++jgN >= 2) { jgH = .35f; jgN = 0; nx = P.x; nz = P.z; } } jgV = new Vector2(vx, vz) / vl; }
                    }
                    if (OnIce(P.x, P.z) && dt > 1e-4f) { ivx = Mix(ivx, (nx - P.x) / dt, .5f); ivz = Mix(ivz, (nz - P.z) / dt, .5f); }
                    P.x = nx; P.z = nz;
                }
                Push(B.FIRE.x, B.FIRE.y, .95f);
                if (S.egg.has == false && MI == 0 || (S.egg.has && S.egg.off)) { var e = EggAt(); if (EG.y <= 0) Push(e.x, e.y, 1.1f); }
                // 상점 건물
                if (P.z < B.SHOPT.y - .35f && P.z > B.SHOP.y - 1.1f && Mathf.Abs(P.x - B.SHOP.x) < 1.75f)
                {
                    if (oz >= B.SHOPT.y - .36f) P.z = B.SHOPT.y - .35f; else if (oz <= B.SHOP.y - 1.09f) P.z = B.SHOP.y - 1.1f;
                    else P.x = B.SHOP.x + 1.75f * Mathf.Sign(P.x - B.SHOP.x == 0 ? 1 : P.x - B.SHOP.x);
                }
                foreach (var b in balls) if (!(P.hit && b == ball)) Push(b.x, b.z, rad(b.g) * .9f + .24f);
                if (P.kick <= 0) P.hit = false;
            }
            Push(B.DECO.x, B.DECO.y, .75f);
            if (!P.rolling) foreach (var v in evBlock) Push(v.x, v.y, v.z); // 이글루처럼 큰 것은 뚫고 지나가지 않게
            foreach (var v in villageBlock) Push(v.x, v.y, v.z);
            if (MD.cliff && !climb.on) CliffGuard(ox, oz);

            float mv = Hyp(P.x - ox, P.z - oz); P.moved += mv; P.ph += Mathf.Min(mv, B.run * dt) * (P.run ? 4.6f : 5.6f);
            int q0 = Mathf.Clamp(ciz(P.z), 0, N - 1) * N + Mathf.Clamp(ci(P.x), 0, N - 1); bool on = disp[q0] > 128;
            P.y = Mix(P.y, (on ? SNOWH * (hard[q0] > 0 ? .3f : .72f) : 0) + outH(P.x, P.z) + Bob(P.x, P.z) - wadeK * .36f, Mathf.Min(1, dt * 10));
            if (P.run && m > 0 && on) { P.runT += dt; if (P.runT >= B.fallEvery) { P.runT = 0; if (P.safe <= 0 && Rnd < B.fallP) Tumble(); } }
            P.step += mv; if (P.step > .42f) { P.step = 0; P.side *= -1; Snd(on ? "step" : "step2"); }
            comboT -= dt; finT -= dt;
            foreach (var b in balls) { b.inv -= dt; b.show -= dt; }
            if (MD.lad != null) for (int i = 0; i < balls.Count; i++) LadderClear(balls[i], dt);

            // 튜토리얼
            Ball mb = null; foreach (var b in balls) if (!b.head) { mb = b; break; }
            if (S.tut == 0 && P.moved > 4) TutNext();
            else if (S.tut == 1 && mb != null && dia(mb) >= .9f) TutNext();
            else if (S.tut == 2 && mb != null && mb.cnt >= 5) TutNext();
            else if (S.tut == 4 && inCamp) TutNext();
            else if (S.tut == 6) { tutT += dt; if (tutT > 12) { S.tut = 7; TutUI(); } }

            // 상점: 앞에 서면 열리고, 멀어지면 닫힌다
            float dsh = Hyp(P.x - B.SHOPT.x, P.z - B.SHOPT.y - .2f);
            if (dsh < 1.25f) { if (!shopSnooze && panel == null) Show("shop"); }
            else if (dsh > 1.6f) { shopSnooze = false; if (panel == "shop") Show(null); }

            WindStep(dt); EggStep(dt); EventStep(dt);
            // 남은 자투리 1%는 바람이 쓸어 간다
            string sw = MI + "-" + S.round;
            if (left > 0 && left <= TOTAL * .01f && S.swept != sw)
            {
                S.swept = sw; int n = 0; for (int q = 0; q < N * N; q++) if (snow[q] == 1) { snow[q] = 0; fading.Add(q); n++; }
                left -= n; cleaned += n; Progress(P.x, P.z, 1.5f, n); Puff(P.x, 1, P.z, 40, PSnow, 4, 4, .08f, 1); Toast("남은 자투리 눈은 바람이 싹 쓸어 갔어요!", 3.5f); Snd("wind");
            }
            if (left <= 0 && NoBalls && P.kick <= 0 && finT <= 0 && S.doneRound != S.round) { S.doneRound = S.round; StartClear(S.cleared ? 0 : MD.mile[3]); }
            Unlock60();
            saveT += dt; if (saveT > 30) { saveT = 0; Save(); }
        }
        /// 차야 할 눈덩이가 없는지 (눈사람 머리는 세지 않는다: 어디 굴러가 있으면 클리어가 안 되던 문제)
        bool NoBalls { get { foreach (var b in balls) if (!b.head) return false; return true; } }
        float iceWarnT, tutT; bool shopSnooze;
        readonly List<Vector3> villageBlock = new List<Vector3>();
        void Push(float x, float z, float R)
        {
            float dx = P.x - x, dz = P.z - z, d = Mathf.Max(.01f, Hyp(dx, dz));
            if (d < R) { P.x = x + dx / d * R; P.z = z + dz / d * R; }
        }

        void Unlock60()
        {
            if (!started || cine != null || MI >= Maps.ReadyCount - 1 || S.unl > MI || CleanPct < .6f) return;
            S.unl = MI + 1; Save(); Snd("fan"); Puff(P.x, 1.6f, P.z, 60, PParty, 3, 4, .06f, 1.3f);
            Show60();
        }

        // ───────── 연출 ─────────
        readonly List<int> fadeDone = new List<int>();
        void Fx(float dt)
        {
            foreach (var o in OB) { if (o.hop > 0) o.hop = Mathf.Max(0, o.hop - dt * 1.6f); if (o.wob > 0) { o.wob = Mathf.Max(0, o.wob - dt * 2); if (o.tr) o.tr.localRotation = Quaternion.Euler(0, o.a * Mathf.Rad2Deg, Mathf.Sin(tt * 38) * 9 * o.wob); } }
            foreach (var b in balls) if (b.wob > 0) b.wob = Mathf.Max(0, b.wob - dt * 3);
            for (int i = cf.Count - 1; i >= 0; i--)
            {
                var a = cf[i]; a.t += dt / .5f;
                if (a.tr == null) { a.tr = MakeObjVisual("coin", worldRoot).transform; a.tr.localScale = Vector3.one * 1.4f; }
                if (a.t < 1)
                {
                    float t = Mathf.Clamp01(a.t); var b = a.b; float H = dia(b);
                    a.tr.gameObject.SetActive(a.t >= 0);
                    a.tr.localPosition = new Vector3(Mix(a.x, b.x, t * t), Mix(a.y, H * .9f, t) + Mathf.Sin(t * Mathf.PI) * 1.1f + outH(a.x, a.z), Mix(a.z, b.z, t * t));
                    a.tr.localRotation = Quaternion.Euler(90, tt * 700, 0);
                    continue;
                }
                cf.RemoveAt(i); Destroy(a.tr.gameObject);
                var bb = a.b; if (!balls.Contains(bb)) continue;
                float q = Rnd * 6.283f; StickTo(bb, "coin", 1, -1, Mathf.Cos(q), .2f + Rnd * .9f, Mathf.Sin(q));
                if (a.v > 0) Pop($"+{a.v} 코인", "coin", bb.x, dia(bb) + .3f, bb.z);
                Puff(bb.x, dia(bb), bb.z, 5, PGold, 1.4f, 2.5f, .04f, .5f); Snd("cling");
            }
            for (int i = fly.Count - 1; i >= 0; i--)
            {
                var a = fly[i]; a.l -= dt;
                if (a.l <= 0 || a.tr == null) { if (a.tr) Destroy(a.tr.gameObject); fly.RemoveAt(i); continue; }
                a.vy -= 12 * dt; a.x += a.vx * dt; a.y += a.vy * dt; a.z += a.vz * dt; a.a += a.w * dt;
                if (a.y < .15f && a.vy < 0) { a.y = .15f; a.vy *= -.42f; a.vx *= .6f; a.vz *= .6f; a.w *= .5f; }
                a.tr.localPosition = new Vector3(a.x, a.y + outH(a.x, a.z), a.z);
                a.tr.localRotation = Quaternion.Euler(a.a * 40, a.a * Mathf.Rad2Deg, 0);
                a.tr.localScale = Vector3.one * a.k * Mathf.Min(1, a.l * 2);
            }
            shake = Mathf.Max(0, shake - dt * .9f); flash = Mathf.Max(0, flash - dt * 1.2f);
            if (fading.Count > 0)
            {
                var done = fadeDone; done.Clear();
                foreach (var q in fading) { float v = disp[q] - dt * 800; if (v <= 0) { disp[q] = 0; done.Add(q); } else disp[q] = (byte)v; MarkCell(q); }
                foreach (var q in done) fading.Remove(q);
            }
        }

        void CineStep(float dt)
        {
            var k = cine; k.t += dt;
            if (k.t < 3.5f) Banner(k.t > .6f ? "반짝반짝 다 치웠어요!" : "");
            else if (!k.done) { k.done = true; Banner(""); Snd("fan"); ClearUI(); Show("clear"); }
        }

        // ───────── 카메라와 빛 ─────────
        static readonly float[][] palDay = { new[] { .70f, .74f, .84f }, new[] { .30f, .40f, .60f }, new[] { .19f, .22f, .32f }, new[] { .58f, .72f, .92f } };
        static readonly float[][] palDusk = { new[] { .58f, .46f, .74f }, new[] { .26f, .27f, .48f }, new[] { .24f, .22f, .34f }, new[] { .70f, .62f, .86f } };
        static readonly float[][] palNight = { new[] { .17f, .25f, .50f }, new[] { .085f, .12f, .29f }, new[] { .05f, .06f, .15f }, new[] { .05f, .075f, .20f } };
        public float nightK;
        static Color G2(float r, float g, float b) => new Color(Mathf.LinearToGammaSpace(Mathf.Max(0, r)), Mathf.LinearToGammaSpace(Mathf.Max(0, g)), Mathf.LinearToGammaSpace(Mathf.Max(0, b)));

        readonly float[][] E = { new float[3], new float[3], new float[3], new float[3] };
        void DrawWorld(float dt)
        {
            if (camU == null) return;
            // 빛
            float t = S.t, nt = t < B.dawn ? 1 - Sm(0, B.dawn, t) : t < B.noon ? 0 : t < B.dusk ? Sm(B.noon, B.dusk, t) : 1;
            float du = t < B.dawn ? Mathf.Sin(t / B.dawn * Mathf.PI) : (t > B.noon - 40 && t < B.dusk ? Mathf.Sin((t - B.noon + 40) / (B.dusk - B.noon + 40) * Mathf.PI) : 0);
            float wx = S.wx == 0 ? 0 : S.wx == 1 ? .6f : S.wx == 2 ? .45f : .8f;
            nightK = nt;
            for (int k = 0; k < 4; k++)
            {
                for (int i = 0; i < 3; i++)
                {
                    float v = Mix(Mix(palDay[k][i], palNight[k][i], nt), palDusk[k][i], du * .75f);
                    if (k == 0) v *= 1 - wx * .38f; else if (k == 3) v = Mix(v, (palDay[3][2] * (1 - nt) + palNight[3][2] * nt) * .8f, wx * .5f); else v *= 1 + wx * .22f * (1 - nt);
                    E[k][i] = v;
                }
            }
            CaveLight(dt); nt = Mathf.Max(nt, caveK);
            float sa = t < B.dusk ? Mix(-.75f, .75f, t / B.dusk) : -.45f;
            var sd3 = new Vector3(sa, .85f, .42f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-J2U(sd3));
            float smax = Mathf.Max(E[0][0], Mathf.Max(E[0][1], E[0][2]));
            sun.color = G2(E[0][0] / smax, E[0][1] / smax, E[0][2] / smax);
            sun.intensity = smax * 1.25f;
            RenderSettings.ambientSkyColor = G2(E[1][0] * 1.6f, E[1][1] * 1.6f, E[1][2] * 1.6f);
            RenderSettings.ambientEquatorColor = G2((E[1][0] + E[2][0]) * 1.1f, (E[1][1] + E[2][1]) * 1.1f, (E[1][2] + E[2][2]) * 1.1f);
            RenderSettings.ambientGroundColor = G2(E[2][0] * 1.6f, E[2][1] * 1.6f, E[2][2] * 1.6f);
            var fogC = G2(E[3][0], E[3][1], E[3][2]);
            RenderSettings.fogColor = fogC; camU.backgroundColor = fogC;
            float fl = .88f + .08f * Mathf.Sin(tt * 9) + .05f * Mathf.Sin(tt * 23);
            fireLight.intensity = Mix(1.5f, 6f, nt) * fl;
            SetLampsNight(nt);

            // 카메라
            float asp = (float)Screen.width / Mathf.Max(1, Screen.height);
            bool rollNear = ball != null && (P.rolling || Hyp(ball.x - P.x, ball.z - P.z) < 5);
            float tx = P.x, tz = P.z, d = CamD(rollNear ? dia(ball) : .5f, P.rolling) * cam.zoom * (asp < 1 ? 1.25f : 1), pit = .86f;
            if (ball != null && P.rolling) { tx = Mix(P.x, ball.x, .6f); tz = Mix(P.z, ball.z, .6f); }
            bool title = panel == "title";
            if (title) { tx = .6f; tz = 1.9f; d = 15 * (asp < 1 ? 1.3f : 1); pit = .56f; }
            if (cine != null) { tx = 0; tz = MD.wz + (MI == 4 ? 3 : 1); d = MD.vd * Mathf.Max(1, 1.16f / asp); pit = 1.02f; }
            if (photoOn) { tx = Maps.TREE20.x; tz = Maps.TREE20.y + 4.4f; d = Mathf.Max(15, 15.6f / asp); pit = .34f; }
            float lookUp = photoOn ? .7f + Mathf.Max(0, d - 15) * .09f : 0; bool lk = LookStep2(dt, title); if (lk) { tx = P.x; tz = P.z; d = lookD; pit = lookP; lookUp = lookU; }
            bool slo = cine != null || title || lk || photoOn || cam.p < .3f;
            float kk = 1 - Mathf.Exp(-dt * (slo ? 1.8f : 6));
            float hh0 = cine != null ? MD.h(0, MD.wz) : title ? 0 : (climb.on ? P.y : outH(tx, tz)) + lookUp;
            if (!cam.init) { cam.init = true; cam.x = tx; cam.z = tz; cam.h = hh0; cam.dist = d; cam.p = pit; }
            cam.h = Mix(cam.h, hh0, 1 - Mathf.Exp(-dt * (slo ? 1.8f : 4)));
            cam.x = Mix(cam.x, tx, kk); cam.z = Mix(cam.z, tz, kk);
            cam.dist = Mix(cam.dist, d, 1 - Mathf.Exp(-dt * (slo ? 1.8f : 2.5f))); cam.p = Mix(cam.p, pit, kk);
            float fov = Mix(camU.fieldOfView, lk ? 50 : 32, kk); if (Mathf.Abs(fov - camU.fieldOfView) > .01f) camU.fieldOfView = fov;
            float sx = (Rnd - .5f) * shake * .5f, sy = (Rnd - .5f) * shake * .5f;
            var ta = new Vector3(cam.x + sx, .6f + sy + cam.h, cam.z);
            var ey = ta + new Vector3(0, Mathf.Sin(cam.p) * cam.dist, Mathf.Cos(cam.p) * cam.dist);
            camU.transform.position = J2U(ey); camU.transform.LookAt(J2U(ta));
            RenderSettings.fogStartDistance = cine != null ? 150 : title ? 30 : cam.dist + 12;
            RenderSettings.fogEndDistance = cine != null ? 280 : title ? 74 : cam.dist + 46;
            if (steamK > .01f) { RenderSettings.fogStartDistance = Mix(RenderSettings.fogStartDistance, cam.dist * .72f, steamK); RenderSettings.fogEndDistance = Mix(RenderSettings.fogEndDistance, cam.dist + 13, steamK); }
            if (cam.p < .4f && !title) { RenderSettings.fogStartDistance += 20; RenderSettings.fogEndDistance += 30; } // 올려다볼 때는 멀리까지 보이게
            LookStep(dt, nt, du);
            camU.farClipPlane = Mathf.Min(300, RenderSettings.fogEndDistance + 6); // 안개에 완전히 묻힌 먼 곳은 그리지 않는다

            // 눈덩이와 캐릭터
            foreach (var b in balls) UpdateBallTransform(b);
            DrawHero(tt); DrawSnowman(tt); DrawFire(tt); FxStep(dt); SparkStep(dt);
            foreach (var o in OB) if (o.s == 0 && o.tr) { int oq = Mathf.Clamp(ciz(o.z), 0, N - 1) * N + Mathf.Clamp(ci(o.x), 0, N - 1); float sn = snow[oq] == 1 ? SNOWH * (hard[oq] > 0 ? .3f : .8f) : 0, hp = o.hop > 0 ? Mathf.Sin(o.hop * Mathf.PI) * 1.5f : 0; if (o.sn == sn + hp) continue; o.sn = sn + hp; o.tr.localPosition = new Vector3(o.x, outH(o.x, o.z) + sn + hp, o.z); }
            UpdateSnowMesh(dt);
            SnowfallFx(ta);
        }
    }
}
