// 트리포로 만든 동물과 마을 사람을 걷게 하기
//  - 모델은 한 덩어리다. 모양 파일(.bytes) 끝에 "이 점은 어느 팔다리에 얼마나 따라가는지"가 적혀 있다
//  - 팔다리의 각도는 SKCast의 DrawAct가 정하고, 여기서는 그 각도대로 점을 옮기기만 한다
//  - 화면에 안 보이거나 자세가 그대로면 계산을 쉰다 (휴대폰에서도 가볍게)
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        class Rig
        {
            public LowData d; public float S; public Mesh me; public Renderer r; public Transform[] bone; public Quaternion[] rest; public bool[] onBody; public Vector3[] v, n;
            public readonly Vector3[] X = new Vector3[6], Y = new Vector3[6], Z = new Vector3[6], T = new Vector3[6]; public bool done;
        }
        static readonly Vector3[] rX = new Vector3[6], rY = new Vector3[6], rZ = new Vector3[6], rT = new Vector3[6];

        /// 모델이 있으면 몸을 모델로 만든다. two = 두 발로 걷는 친구(팔 2, 다리 2), 아니면 네 발(다리 4, 꼬리)
        bool Rigged(Act o, string k, string mat, float S, bool two, float armOut = 0)
        {
            var d = Low(k); if (d == null || d.piv == null) return false; var m = ModelMat(mat); if (m == null) return false;
            int nb = d.piv.Length; var g = o.rig = new Rig { d = d, S = S, bone = new Transform[nb], rest = new Quaternion[nb], onBody = new bool[nb], v = new Vector3[d.v.Length], n = new Vector3[d.v.Length] };
            for (int j = 0; j < nb; j++)
            {
                bool arm = two && j < 2, tail = !two && j == 4; g.onBody[j] = two || tail; g.bone[j] = Part.Pivot(g.onBody[j] ? o.body : o.t, "뼈", d.piv[j] * S);
                g.rest[j] = arm ? Quaternion.Euler(0, 0, (j == 0 ? 1 : -1) * (90 - armOut)) : Quaternion.identity; // T자로 벌린 팔을 내린다
                if (arm) { if (j == 0) o.armL = g.bone[j]; else o.armR = g.bone[j]; } else if (tail) o.tail = g.bone[j]; else o.leg[two ? j - 2 : j] = g.bone[j];
            }
            var me = g.me = new Mesh { name = Baker.TAG + k }; me.MarkDynamic(); me.vertices = d.v; me.normals = d.n; me.uv = d.uv; me.triangles = d.t; me.bounds = new Bounds(new Vector3(0, d.size.y * S * .55f, 0), Vector3.one * (S * 2.3f));
            var go = new GameObject(k); go.transform.SetParent(o.t, false); go.AddComponent<MeshFilter>().sharedMesh = me; g.r = go.AddComponent<MeshRenderer>(); g.r.sharedMaterial = m; RigPose(o); return true;
        }
        // ───────── 두 발로 걷는 친구들의 동작 ─────────  걷기, 넘어져 버둥거리기, 털고 일어나기, 엉덩방아, 놀라기, 무서워 떨기, 화내기, 손 흔들기, 만세
        // 각도는 모두 목표를 정해 두고 부드럽게 따라가서, 동작이 바뀔 때 뚝 끊기지 않는다
        const float DOWN = 2.6f; // 차여서 넘어졌다가 일어나기까지
        static float Lying(float down) { float u = DOWN - down; return Mathf.Min(Mathf.Min(1, u * 5.5f), Mathf.Clamp01((1.95f - u) / .5f)); } // 1 = 바닥에 누움
        void ManPose(Act o, float dt, float wk, float hop)
        {
            float L = o.rig.d.piv[2].y * o.rig.S, r = o.rage, t = tt + o.seed * 7, wv = Mathf.Min(1, o.off), y = hop - (1 - Mathf.Cos(wk * .56f)) * L * .8f * r, lean = 5 * r, yaw = wk * 6 * r, roll = wk * 4 * r;
            float S(float f) => Mathf.Sin(t * f);
            float lx0 = wk * 32 * r, lx1 = -lx0, lz = 0, ax0 = -wk * 34 * r, ax1 = -ax0, op0 = 0, op1 = 0, sp = 12; // l = 다리, a = 팔 앞뒤, op = 팔을 옆으로 든 정도 (0 내림, 140 만세)
            if (o.down > 0)
            {
                float u = DOWN - o.down, f = Lying(o.down); sp = 20;
                if (u < 1.45f) { float w = Sm(1.5f, .5f, u) * .75f + .25f; lx0 = S(17) * 38 * w; lx1 = -lx0; lz = 10; op0 = 95 + S(15) * 30 * w; op1 = 95 - S(15) * 30 * w; ax0 = ax1 = 0; y += Mathf.Abs(Mathf.Sin(Mathf.Clamp01((u - .16f) / .34f) * Mathf.PI)) * .16f; roll = S(12) * 5 * w; } // 버둥버둥
                else if (f > .05f) { ax0 = ax1 = -95; op0 = op1 = 8; lx0 = lx1 = -40 * f; } // 두 팔로 밀며 일어난다
                else { yaw = S(38) * 13; op0 = op1 = 26 + S(38) * 8; roll = S(19) * 4; } // 부르르 눈 털기
            }
            else if (o.sit > .02f)
            {   // 엉덩방아: 다리를 앞으로 뻗고 팔로 뒤를 짚는다
                float s = o.sit; y = -s * (L - .11f) + Mathf.Abs(S(9)) * .012f; lx0 = lx1 = -84 * s; lx0 += S(7) * 9 * s; lx1 -= S(7) * 9 * s; lz = 13 * s; lean = -13 * s; ax0 = ax1 = 42 * s; op0 = op1 = 16 * s; roll = S(5) * 4 * s; yaw = S(3.4f) * 9 * s;
            }
            else if (o.mad > 0) { lean = 9; y += Mathf.Abs(S(11)) * .07f; ax0 = -95 + S(22) * 34; ax1 = -95 - S(22) * 34; op0 = op1 = 12; lx0 = S(11) * 16; lx1 = -lx0; sp = 22; } // 발 구르며 화내기
            else if (o.jolt > 0) { float u = 1 - o.jolt / .5f; y += Mathf.Sin(u * Mathf.PI) * .3f; op0 = op1 = 118; lz = 14; lean = -9; sp = 26; } // 깜짝!
            else if (o.fear > .05f) { float s = o.fear; ax0 = Mix(ax0, -128, s); ax1 = Mix(ax1, -128, s); op0 = op1 = -6 * s; roll += S(43) * 1.6f * s; lean -= 7 * s; y -= .03f * s; } // 얼굴을 가리고 덜덜
            else if (o.wet) { ax0 = ax1 = -52 + S(1.5f) * 6; op0 = op1 = 14; yaw = S(.7f) * 8; }
            else
            {
                if (o.cheer && wv > .05f) { op0 = op1 = 128 * wv + S(14) * 12 * wv; y += Mathf.Abs(S(7)) * .17f * wv; } // 만세!
                else if (wv > .05f) { op1 = 98 * wv + S(13) * 26 * wv; ax1 -= 26 * wv; roll -= 4 * wv; } // 안녕~
                else if (r < .12f)
                {
                    float q = Mathf.Clamp01(1 - r * 8), c = (t * .11f) % 1; int k = (int)(o.seed * 2.99f / 6) % 3; yaw += S(.55f) * 13 * q; y += S(2.1f) * .008f;
                    if (c < .28f) { float w = Mathf.Sin(c / .28f * Mathf.PI) * q; if (k == 0) { ax0 = ax1 = -78 * w; op0 = op1 = -14 * w; roll += S(36) * 1.3f * w; } else if (k == 1) { op0 = op1 = 150 * w; lean = -8 * w; } else { yaw += S(1.7f) * 26 * w; lean += 5 * w; } } // 추워서 손 비비기, 기지개, 두리번
                }
                if (o.arm > 0) { ax1 = -168 * o.arm; op1 = 10; yaw += 24 * (o.arm - .4f); lean += 12 * (1 - o.arm); sp = 26; } // 눈 던지기
            }
            float k2 = Mathf.Min(1, dt * sp); var Q = o.q; Q[0] = Mix(Q[0], ax0, k2); Q[1] = Mix(Q[1], ax1, k2); Q[2] = Mix(Q[2], op0, k2); Q[3] = Mix(Q[3], op1, k2); Q[4] = Mix(Q[4], lx0, k2); Q[5] = Mix(Q[5], lx1, k2); Q[6] = Mix(Q[6], lz, k2); Q[7] = Mix(Q[7], lean, k2); Q[8] = Mix(Q[8], yaw, k2); Q[9] = Mix(Q[9], roll, k2); Q[10] = Mix(Q[10], y, Mathf.Min(1, dt * 26));
            o.armL.localRotation = Quaternion.Euler(Q[0], 0, -Q[2]); o.armR.localRotation = Quaternion.Euler(Q[1], 0, Q[3]); o.leg[0].localRotation = Quaternion.Euler(Q[4], 0, -Q[6]); o.leg[1].localRotation = Quaternion.Euler(Q[5], 0, Q[6]);
            o.body.localPosition = new Vector3(0, Q[10], 0); o.body.localRotation = Quaternion.Euler(Q[7], Q[8], Q[9]);
        }
        void RigPose(Act o)
        {
            var g = o.rig; if (g.done && !g.r.isVisible) return; var d = g.d; int nb = g.bone.Length; float S = g.S; bool same = g.done; Quaternion qb = o.body.localRotation; Vector3 pb = o.body.localPosition;
            for (int j = 0; j <= nb; j++) // 0 = 몸, 1부터 팔다리
            {
                var q = qb; var t = pb; if (j > 0) { var b = g.bone[j - 1]; q = b.localRotation * g.rest[j - 1]; t = b.localPosition; if (g.onBody[j - 1]) { q = qb * q; t = pb + qb * t; } t -= q * (d.piv[j - 1] * S); }
                rX[j] = q * new Vector3(1, 0, 0); rY[j] = q * new Vector3(0, 1, 0); rZ[j] = q * new Vector3(0, 0, 1); rT[j] = t;
                if (same && (g.X[j] - rX[j]).sqrMagnitude + (g.Y[j] - rY[j]).sqrMagnitude + (g.T[j] - rT[j]).sqrMagnitude > 1e-6f) same = false;
            }
            if (same) return; g.done = true; for (int j = 0; j <= nb; j++) { g.X[j] = rX[j]; g.Y[j] = rY[j]; g.Z[j] = rZ[j]; g.T[j] = rT[j]; }
            Vector3 bx = rX[0], by = rY[0], bz = rZ[0], bt = rT[0]; var V = d.v; var N = d.n; var ov = g.v; var on = g.n; byte[] bi = d.bi, bw = d.bw;
            for (int i = 0; i < V.Length; i++)
            {
                float x = V[i].x * S, y = V[i].y * S, z = V[i].z * S, nx = N[i].x, ny = N[i].y, nz = N[i].z; int c = bw[i];
                if (c < 255) { ov[i] = new Vector3(bx.x * x + by.x * y + bz.x * z + bt.x, bx.y * x + by.y * y + bz.y * z + bt.y, bx.z * x + by.z * y + bz.z * z + bt.z); on[i] = new Vector3(bx.x * nx + by.x * ny + bz.x * nz, bx.y * nx + by.y * ny + bz.y * nz, bx.z * nx + by.z * ny + bz.z * nz); if (c == 0) continue; }
                int j = bi[i] + 1; Vector3 ax = rX[j], ay = rY[j], az = rZ[j], at = rT[j]; var p = new Vector3(ax.x * x + ay.x * y + az.x * z + at.x, ax.y * x + ay.y * y + az.y * z + at.y, ax.z * x + ay.z * y + az.z * z + at.z); var u = new Vector3(ax.x * nx + ay.x * ny + az.x * nz, ax.y * nx + ay.y * ny + az.y * nz, ax.z * nx + ay.z * ny + az.z * nz);
                if (c == 255) { ov[i] = p; on[i] = u; } else { float w = c / 255f; ov[i] += (p - ov[i]) * w; on[i] += (u - on[i]) * w; }
            }
            g.me.SetVertices(ov, 0, ov.Length, NOCHK); g.me.SetNormals(on, 0, on.Length, NOCHK);
        }
    }
}
