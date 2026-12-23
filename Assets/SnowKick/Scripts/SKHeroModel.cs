// 트리포로 만든 캐릭터(뼈대) 쓰기 — 아기자기한 손맛 모션
// SnowKickModels 폴더에 hero.fbx 가 있으면 코드로 만든 캐릭터 대신 그 모델을 보여 준다.
// 트리포 모션(실제 사람 움직임)은 우리 게임에 너무 사실적이라 쓰지 않고,
// 뼈대를 코드로 직접 움직인다: 통통 튀는 걸음, 좌우 뒤뚱, 크게 흔드는 팔, 끄덕이는 머리.
// 걸음은 실제 이동 거리로 계산하므로 발걸음과 이동 속도가 항상 맞는다.
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        Transform heroModel, heroVis;
        float armSideL = -1, armSideR = 1, armRestL, armRestR; // armRest = 처음 모델의 팔이 수평에서 이미 내려가 있는 각도
        const float HERO_H = 1.32f; // 캐릭터 키 (m) — 화면에서 잘 보이게 키움

        // 뼈대
        class Bone { public Transform t; public Quaternion rest; public Bone parent; public Quaternion d = Quaternion.identity, D; }
        Bone bHips, bSpine, bChest, bNeck, bHead, bLArm, bLFore, bRArm, bRFore, bLUp, bLLeg, bLFoot, bRUp, bRLeg, bRFoot;
        Bone[] heroBones;
        Vector3 hipsRestLocal;
        float wRoll, wRun, wKick, wFall, wMove, wClimb, wSit; float heroHip = .42f; // 동작이 바뀔 때 부드럽게 섞기

        void TryHeroModel()
        {
            var prefab = LoadModel("hero"); if (prefab == null) return;
            var box = FitModel(prefab, heroRoot, HERO_H, true);
            heroModel = box;
            // 월드는 z축이 뒤집혀(거울) 있어서 뼈 회전 계산이 꼬인다. 캐릭터 모델만 거울이 아닌 곳에 따로 둔다
            heroVis = new GameObject("캐릭터 모델 (트리포)").transform;
            heroVis.position = heroRoot.position; heroVis.rotation = Quaternion.LookRotation(HeroFwd(), Vector3.up);
            box.SetParent(heroVis, false); box.localPosition = Vector3.zero; box.localRotation = Quaternion.identity;
            var inst = box.childCount > 0 ? box.GetChild(0) : box;

            // 코드로 만든 캐릭터 조각은 숨긴다
            foreach (var r in heroRoot.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            // 파일에 들어 있는 모션은 끈다 (뼈대는 아래에서 직접 움직임)
            var an = inst.GetComponent<Animation>(); if (an != null) { an.Stop(); an.enabled = false; }
            var anr = inst.GetComponent<Animator>(); if (anr != null) anr.enabled = false;

            Bone B_(string n, Bone p) { var t = FindBone(inst, n); return t == null ? null : new Bone { t = t, parent = p }; }
            bHips = B_("Hips", null);
            bSpine = B_("Spine", bHips); bChest = B_("Spine2", bSpine) ?? B_("Spine1", bSpine); bNeck = B_("Neck", bChest); bHead = B_("Head", bNeck ?? bChest);
            bLArm = B_("LeftArm", bChest); bLFore = B_("LeftForeArm", bLArm);
            bRArm = B_("RightArm", bChest); bRFore = B_("RightForeArm", bRArm);
            bLUp = B_("LeftUpLeg", bHips); bLLeg = B_("LeftLeg", bLUp); bLFoot = B_("LeftFoot", bLLeg);
            bRUp = B_("RightUpLeg", bHips); bRLeg = B_("RightLeg", bRUp); bRFoot = B_("RightFoot", bRLeg);
            heroBones = new[] { bHips, bSpine, bChest, bNeck, bHead, bLArm, bLFore, bRArm, bRFore, bLUp, bLLeg, bLFoot, bRUp, bRLeg, bRFoot };
            if (bHips == null) { heroBones = null; return; }

            // 캐릭터가 앞을 보게: 발끝이 heroRoot 앞쪽을 향하지 않으면 180도 돌린다
            var toe = FindBone(inst, "LeftToeBase");
            if (toe != null && bLFoot != null)
            {
                var face = toe.position - bLFoot.t.position; face.y = 0;
                if (Vector3.Dot(face, heroVis.forward) < 0) inst.Rotate(0, 180, 0, Space.World);
            }
            // 팔이 몸의 어느 쪽에 있는지 (오른쪽 = +)
            if (bChest != null && bLArm != null) armSideL = Mathf.Sign(Vector3.Dot(bLArm.t.position - bChest.t.position, heroVis.right));
            if (bChest != null && bRArm != null) armSideR = Mathf.Sign(Vector3.Dot(bRArm.t.position - bChest.t.position, heroVis.right));
            // 모델이 처음부터 A자(팔이 내려간 자세)일 수 있으니, 처음 팔 각도를 재 둔다
            armRestL = ArmDrop(bLArm, bLFore); armRestR = ArmDrop(bRArm, bRFore);
            // 기준 자세 저장 (캐릭터 상자 기준)
            foreach (var b in heroBones) if (b != null) b.rest = Quaternion.Inverse(box.rotation) * b.t.rotation;
            hipsRestLocal = bHips.t.localPosition; heroHip = Mathf.Clamp(bHips.t.position.y - heroVis.position.y, .2f, .7f); // 앉을 때 엉덩이 높이
        }

        float ArmDrop(Bone a, Bone f)
        {
            if (a == null || f == null) return 0;
            var v = f.t.position - a.t.position;
            float x = Mathf.Abs(Vector3.Dot(v, heroVis.right)), y = Vector3.Dot(v, heroVis.up);
            return Mathf.Clamp(Mathf.Atan2(-y, Mathf.Max(x, 1e-4f)) * Mathf.Rad2Deg, -20, 80);
        }

        float heroPushShift; Vector3 heroPushDir;
        /// 굴릴 때 손이 눈덩이에 닿도록 캐릭터 모델을 눈덩이 쪽으로 당긴다
        void HeroPushReach(float dt)
        {
            float want = 0;
            if (P.rolling && ball != null)
            {
                float R = rad(ball.g), d = Hyp(ball.x - P.x, ball.z - P.z) - R;
                want = Mathf.Clamp(d - .2f, 0, 1.8f); // 몸 앞이 눈덩이에 거의 닿을 때까지 당김 (손은 표면에 붙음)
                var bw = worldRoot.TransformPoint(new Vector3(ball.x, P.y, ball.z)) - heroRoot.position; bw.y = 0;
                if (bw.sqrMagnitude > 1e-6f) heroPushDir = bw.normalized;
            }
            heroPushShift = Mix(heroPushShift, want, 1 - Mathf.Exp(-dt * 10));
        }

        Vector3 HeroFwd() { var f = heroRoot.TransformDirection(Vector3.forward); f.y = 0; return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward; }

        static Transform FindBone(Transform t, string key)
        {
            if (t.name == key || t.name.EndsWith(":" + key)) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindBone(t.GetChild(i), key); if (r != null) return r; }
            return null;
        }

        /// 매 프레임 위치와 방향만 맞춘다. 모델이 있으면 true
        bool HeroModelStep()
        {
            if (heroModel == null) return false;
            heroRoot.localPosition = new Vector3(P.x, P.y, P.z);
            heroRoot.localRotation = Quaternion.Euler(0, P.a * Mathf.Rad2Deg, 0);
            if (heroVis != null)
            {
                var fw = HeroFwd();
                // 굴릴 땐 눈덩이 쪽을 바라보고 그쪽으로 붙는다
                var dir = heroPushDir.sqrMagnitude > .5f ? Vector3.Slerp(fw, heroPushDir, wRoll) : fw;
                if (dir.sqrMagnitude < 1e-6f) dir = fw;
                heroVis.position = heroRoot.position + dir * heroPushShift; heroVis.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
            return true;
        }

        // 캐릭터 기준 축: x = 오른쪽, y = 위, z = 앞. 각도는 도(°)
        static Quaternion RXd(float a) => Quaternion.AngleAxis(a, Vector3.right);
        static Quaternion RYd(float a) => Quaternion.AngleAxis(a, Vector3.up);
        static Quaternion RZd(float a) => Quaternion.AngleAxis(a, Vector3.forward);

        void LateUpdate() { HeroPushReach(Mathf.Min(Time.deltaTime, .05f)); HeroPose(); }

        void HeroPose()
        {
            if (heroModel == null || heroBones == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f), t = Time.time;
            float mvT = Mathf.Clamp01(P.sp / 2.5f);
            float kE = 1 - Mathf.Exp(-dt * 10);
            wMove = Mix(wMove, mvT, kE);
            wRun = Mix(wRun, P.run && P.sp > .5f ? 1 : 0, kE);
            wRoll = Mix(wRoll, P.rolling ? 1 : 0, kE);
            float kick = P.kick > 0 ? Mathf.Sin(Mathf.Clamp01((.5f - P.kick) / .42f) * Mathf.PI) : 0;
            wKick = Mix(wKick, kick, 1 - Mathf.Exp(-dt * 25));
            float fall = P.fall > 0 ? Sm(0, .18f, B.fallT - P.fall) * Sm(0, .25f, P.fall) : 0;
            wFall = Mix(wFall, fall, 1 - Mathf.Exp(-dt * 14));

            wClimb = Mix(wClimb, climb.on ? 1 : 0, 1 - Mathf.Exp(-dt * 16));
            wSit = Mix(wSit, P.sit ? 1 : 0, 1 - Mathf.Exp(-dt * 12));
            float cl = Mathf.Sin(climb.ph) * wClimb; // 사다리: 발판 하나마다 손과 발을 번갈아 척척

            float ph = P.ph, mv = wMove, amp = Mix(1, 1.35f, wRun);
            float sL = Mathf.Sin(ph), sR = -sL, cL = Mathf.Cos(ph), cR = -cL;
            float breathe = Mathf.Sin(t * 2.4f);

            // 몸통: 앞으로 살짝 숙임 + 좌우 뒤뚱 + 굴릴 땐 더 숙임
            float lean = 6 * mv + 8 * wRun + 20 * wRoll - 8 * wKick + 70 * wFall;
            float waddle = sL * 7 * mv * (1 - wRoll * .5f);
            bHips.d = RXd(lean * .45f) * RZd(waddle) * RYd(sL * 6 * mv);
            if (bSpine != null) bSpine.d = RXd(lean * .35f + breathe * 1.2f) * RZd(-waddle * .6f);
            if (bChest != null) bChest.d = RXd(lean * .2f + breathe * 1.5f) * RYd(-sL * 8 * mv);
            // 머리: 걸음마다 끄덕, 서 있으면 갸웃
            float nod = Mathf.Sin(ph * 2) * 4 * mv;
            if (bNeck != null) bNeck.d = RXd(-lean * .35f + nod * .5f);
            if (bHead != null) bHead.d = RXd(-lean * .25f + nod) * RZd(Mathf.Sin(t * 1.3f) * 4 * (1 - mv) - waddle * .4f);

            // 팔: T자에서 내려서 몸 옆에 동그랗게 + 걸음 반대로 크게 흔들기
            // 목표: 팔이 수평에서 58°쯤 내려가 몸 옆으로 동그랗게 벌어진 자세 (손이 패딩 밖으로 보이게)
            float target = Mix(58, 52, mv) + breathe * 1.5f;
            float tgt = Mix(target, 80, Mathf.Max(wRoll, wClimb)); // 굴릴 땐 팔을 모아서 앞으로 (끌어안지 않게)
            float downL = tgt - armRestL, downR = tgt - armRestR;
            float fwd = -12 * (1 - wRoll); // 손이 살짝 앞으로 나와서 위에서도 보이게
            float swing = 38 * amp * mv;
            float ballR = ball != null ? rad(ball.g) : .3f;
            float pushF = -(58 + 34 * Mathf.Clamp01((ballR - .3f) / .7f)) * wRoll, kickOut = 35 * wKick, fallUp = -110 * wFall;
            if (bLArm != null) bLArm.d = RXd(sR * swing * (1 - wRoll) + pushF + fallUp + fwd * (1 - wClimb) - 118 * wClimb - 30 * cl - 38 * wSit) * RZd(-armSideL * (downL - kickOut));
            if (bRArm != null) bRArm.d = RXd(sL * swing * (1 - wRoll) + pushF + fallUp + fwd * (1 - wClimb) - 118 * wClimb + 30 * cl - 38 * wSit) * RZd(-armSideR * (downR - kickOut));
            if (bLFore != null) bLFore.d = RXd(-(22 + 18 * mv) * (1 - wRoll * .7f));
            if (bRFore != null) bRFore.d = RXd(-(22 + 18 * mv) * (1 - wRoll * .7f));

            // 다리: 짧고 통통한 걸음 (무릎을 콩콩 들어 올림)
            float th = 32 * amp * mv, kn = 48 * amp * mv;
            float kickTh = -85 * wKick;
            if (bLUp != null) bLUp.d = RXd(-sL * th + 6 * wRoll - 30 * wFall - 34 * wClimb + 28 * cl - 82 * wSit);
            if (bLLeg != null) bLLeg.d = RXd(Mathf.Max(0, cL) * kn + 4 * mv + 40 * wFall + 48 * wClimb - 34 * cl + (sledOn ? 28 : 74) * wSit);
            if (bLFoot != null) bLFoot.d = RXd(-Mathf.Max(0, cL) * 12 * mv);
            if (bRUp != null) bRUp.d = RXd(-sR * th * (1 - wKick) + 6 * wRoll + kickTh - 30 * wFall - 34 * wClimb - 28 * cl - 82 * wSit);
            if (bRLeg != null) bRLeg.d = RXd(Mathf.Max(0, cR) * kn * (1 - wKick) + 4 * mv + 25 * wKick * (1 - wKick) * 4 + 40 * wFall + 48 * wClimb + 34 * cl + (sledOn ? 28 : 74) * wSit);
            if (bRFoot != null) bRFoot.d = RXd(-Mathf.Max(0, cR) * 12 * mv);

            // 캐릭터 기준 축 → 실제 세계 회전으로 바꿔서, 부모부터 차례로 적용
            var box = heroModel;
            Quaternion F = heroVis.rotation, Fi = Quaternion.Inverse(F);
            foreach (var b in heroBones)
            {
                if (b == null) continue;
                var w = F * b.d * Fi;
                b.D = b.parent != null && b.parent.t != null ? b.parent.D * w : w;
                b.t.rotation = b.D * (box.rotation * b.rest);
            }
            // 통통 튀기: 걸음마다 살짝 뛰어오름 (굴릴 땐 작게), 서 있을 땐 숨쉬기
            float hop = Mathf.Abs(sL) * .055f * amp * mv * (1 - wRoll * .6f) + breathe * .004f - wFall * .12f;
            bHips.t.localPosition = hipsRestLocal;
            bHips.t.position += Vector3.up * hop;
        }
    }
}
