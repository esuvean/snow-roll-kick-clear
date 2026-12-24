// 도형(공, 원기둥, 상자 등)을 코드로 만들고, 여러 개를 하나로 합쳐서 가볍게 그려요.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowKick
{
    public static class Geo
    {
        // 삼각형 목록 (위치, 법선). 원래 웹 버전과 같은 크기: 공 반지름 1, 원기둥 높이 1(바닥 y=0), 상자 한 변 1
        public class Shape { public Vector3[] p, n; }
        public static readonly Dictionary<string, Shape> G = new Dictionary<string, Shape>();

        static Shape Sphere(int a, int b)
        {
            var P = new List<Vector3>(); var Nn = new List<Vector3>();
            Vector3 pt(int i, int j) { float t = (float)i / a * 2 * Mathf.PI, u = (float)j / b * Mathf.PI; return new Vector3(Mathf.Sin(u) * Mathf.Cos(t), Mathf.Cos(u), Mathf.Sin(u) * Mathf.Sin(t)); }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++)
            {
                var q = new[] { pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1) };
                foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) { P.Add(q[k]); Nn.Add(q[k]); }
            }
            return Fix(P, Nn);
        }
        static Shape Dome(int a, int b)
        {
            var P = new List<Vector3>(); var Nn = new List<Vector3>();
            Vector3 pt(int i, int j) { float t = (float)i / a * 2 * Mathf.PI, u = (float)j / b * Mathf.PI / 2; return new Vector3(Mathf.Sin(u) * Mathf.Cos(t), Mathf.Cos(u), Mathf.Sin(u) * Mathf.Sin(t)); }
            for (int j = 0; j < b; j++) for (int i = 0; i < a; i++)
            {
                var q = new[] { pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1) };
                foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) { P.Add(q[k]); Nn.Add(q[k]); }
            }
            for (int i = 0; i < a; i++) { P.Add(Vector3.zero); P.Add(pt(i + 1, b)); P.Add(pt(i, b)); for (int k = 0; k < 3; k++) Nn.Add(Vector3.down); }
            return Fix(P, Nn);
        }
        static Shape Cyl(float top, int n)
        {
            var P = new List<Vector3>(); var Nn = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n * 2 * Mathf.PI, b = (float)(i + 1) / n * 2 * Mathf.PI;
                Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), C = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Vector3 At = new Vector3(A.x * top, 1, A.z * top), Ct = new Vector3(C.x * top, 1, C.z * top);
                float k = 1 - top, L = Mathf.Sqrt(1 + k * k);
                Vector3 na = new Vector3(A.x / L, k / L, A.z / L), nb = new Vector3(C.x / L, k / L, C.z / L);
                P.AddRange(new[] { A, At, Ct, A, Ct, C }); Nn.AddRange(new[] { na, na, nb, na, nb, nb });
                if (top > 0) { P.AddRange(new[] { At, new Vector3(0, 1, 0), Ct }); Nn.AddRange(new[] { Vector3.up, Vector3.up, Vector3.up }); }
                P.AddRange(new[] { A, Vector3.zero, C }); Nn.AddRange(new[] { Vector3.down, Vector3.down, Vector3.down });
            }
            return Fix(P, Nn);
        }
        static Shape Box()
        {
            var P = new List<Vector3>(); var Nn = new List<Vector3>();
            Vector3[][] ax = { new[] { Vector3.right, Vector3.up, Vector3.forward }, new[] { Vector3.up, Vector3.forward, Vector3.right }, new[] { Vector3.forward, Vector3.right, Vector3.up } };
            foreach (var f in ax) foreach (var s in new[] { 1f, -1f })
                {
                    Vector3 pp(float a, float b) => (f[0] * s + f[1] * a + f[2] * b) / 2;
                    foreach (var ab in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                    { P.Add(pp(ab.x, ab.y)); Nn.Add(f[0] * s); }
                }
            return Fix(P, Nn);
        }
        // 유니티는 시계 방향 삼각형만 앞면으로 그려서, 법선 쪽이 앞이 되게 순서를 맞춘다
        static Shape Fix(List<Vector3> P, List<Vector3> Nn)
        {
            for (int i = 0; i < P.Count; i += 3)
            {
                var c = Vector3.Cross(P[i + 1] - P[i], P[i + 2] - P[i]);
                var n = Nn[i] + Nn[i + 1] + Nn[i + 2];
                if (Vector3.Dot(c, n) < 0) { var t = P[i + 1]; P[i + 1] = P[i + 2]; P[i + 2] = t; var u = Nn[i + 1]; Nn[i + 1] = Nn[i + 2]; Nn[i + 2] = u; }
            }
            return new Shape { p = P.ToArray(), n = Nn.ToArray() };
        }
        static Geo()
        {
            G["ball"] = Sphere(32, 20); G["sph"] = Sphere(16, 10); G["low"] = Sphere(9, 6); G["mid"] = Sphere(12, 8); G["rnd"] = Sphere(14, 9);
            G["dome"] = Dome(16, 6); G["cyl2"] = Cyl(1, 20); G["tiny"] = Sphere(6, 4); G["oct"] = Sphere(4, 2); G["cyl"] = Cyl(1, 12); G["cone"] = Cyl(0, 10); G["tap"] = Cyl(.72f, 12); G["box"] = Box();
        }

        static readonly Dictionary<string, Mesh> single = new Dictionary<string, Mesh>();
        public static Mesh Mesh(string g)
        {
            if (single.TryGetValue(g, out var m)) return m;
            var b = new Baker(); b.Put(g, Matrix4x4.identity, Color.white);
            m = b.BuildSingle(); single[g] = m; return m;
        }

        // 행렬 도우미 (웹 버전과 같은 방향)
        public static Matrix4x4 T(float x, float y, float z) => Matrix4x4.Translate(new Vector3(x, y, z));
        public static Matrix4x4 Sc(float x) => Matrix4x4.Scale(new Vector3(x, x, x));
        public static Matrix4x4 Sc(float x, float y, float z) => Matrix4x4.Scale(new Vector3(x, y, z));
        public static Matrix4x4 RX(float a) => Matrix4x4.Rotate(Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0));
        public static Matrix4x4 RY(float a) => Matrix4x4.Rotate(Quaternion.Euler(0, a * Mathf.Rad2Deg, 0));
        public static Matrix4x4 RZ(float a) => Matrix4x4.Rotate(Quaternion.Euler(0, 0, a * Mathf.Rad2Deg));
        public static Matrix4x4 UpTo(Vector3 u) => Matrix4x4.Rotate(Quaternion.FromToRotation(Vector3.up, u.normalized));
        public static Matrix4x4 M(params Matrix4x4[] a) { var r = a[0]; for (int i = 1; i < a.Length; i++) r = r * a[i]; return r; }
    }

    public static class Mats
    {
        static Material baseMat;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        public static Material Base
        {
            get
            {
                if (baseMat == null)
                {
                    // 웹·휴대폰 빌드에서는 기본 상자의 재질이 빠질 수 있어서, 만들어 둔 재질을 먼저 쓴다
                    var keep = Resources.Load<Material>("SnowKickKeep/grass");
                    if (keep != null) { baseMat = new Material(keep); baseMat.enableInstancing = false; }
                    else
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        baseMat = new Material(go.GetComponent<MeshRenderer>().sharedMaterial);
                        Object.Destroy(go);
                    }
                    if (baseMat.HasProperty("_Smoothness")) baseMat.SetFloat("_Smoothness", .12f);
                }
                return baseMat;
            }
        }
        public static Material Get(Color c)
        {
            c.a = 1;
            if (cache.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Base);
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            cache[c] = m; return m;
        }
        public static Material Get(string hex) => Get(Pal.H(hex));
    }

    /// 여러 도형을 색깔별로 모아 메시 하나로 만든다
    public class Baker
    {
        public const string TAG = "bake:"; // 코드로 만든 메시 표시 (나중에 지울 때 찾는다)
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> order = new List<Color>();
        readonly Dictionary<Color, List<int>> sub = new Dictionary<Color, List<int>>();
        public int Count => v.Count;
        public void Put(string g, Matrix4x4 m, Color c)
        {
            var s = Geo.G[g]; c.a = 1;
            if (!sub.TryGetValue(c, out var idx)) { idx = new List<int>(); sub[c] = idx; order.Add(c); }
            var nm = m.inverse.transpose;
            bool flip = m.determinant < 0;
            for (int i = 0; i < s.p.Length; i += 3)
            {
                int o = v.Count;
                for (int k = 0; k < 3; k++) { v.Add(m.MultiplyPoint3x4(s.p[i + k])); var q = nm.MultiplyVector(s.n[i + k]); n.Add(q.sqrMagnitude > 1e-12f ? q.normalized : Vector3.up); }
                if (flip) { idx.Add(o); idx.Add(o + 2); idx.Add(o + 1); } else { idx.Add(o); idx.Add(o + 1); idx.Add(o + 2); }
            }
        }
        public void Put(string g, Matrix4x4 m, string hex) => Put(g, m, Pal.H(hex));

        public Mesh BuildSingle()
        {
            var me = new Mesh { indexFormat = IndexFormat.UInt32 };
            me.SetVertices(v); me.SetNormals(n);
            var all = new List<int>(); foreach (var c in order) all.AddRange(sub[c]);
            me.SetTriangles(all, 0); me.RecalculateBounds(); return me;
        }
        /// 모든 색을 팔레트 그림 한 장으로 칠한 메시 (재질 하나로 그린다)
        public Mesh BuildPal(System.Func<Color, Vector2> uv)
        {
            var me = new Mesh { indexFormat = IndexFormat.UInt32 }; var u = new Vector2[v.Count]; var all = new List<int>();
            foreach (var c in order) { var w = uv(c); foreach (int i in sub[c]) u[i] = w; all.AddRange(sub[c]); }
            me.SetVertices(v); me.SetNormals(n); me.uv = u; me.SetTriangles(all, 0); me.RecalculateBounds(); return me;
        }
        public Mesh Build(out Material[] mats)
        {
            var me = new Mesh { indexFormat = IndexFormat.UInt32 };
            me.SetVertices(v); me.SetNormals(n);
            me.subMeshCount = order.Count; mats = new Material[order.Count];
            for (int i = 0; i < order.Count; i++) { me.SetTriangles(sub[order[i]], i, false); mats[i] = Mats.Get(order[i]); }
            me.RecalculateBounds(); return me;
        }
        /// 만든 메시를 붙인 게임 오브젝트
        public GameObject Make(string name, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (v.Count == 0) return go;
            var me = Build(out var mats); me.name = TAG + name;
            go.AddComponent<MeshFilter>().sharedMesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
        public void Clear() { v.Clear(); n.Clear(); order.Clear(); sub.Clear(); }
    }

    /// 움직이는 부품 하나 (색 하나, 도형 하나)
    public static class Part
    {
        public static Transform Add(Transform parent, string g, Color c, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = new GameObject(g);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = Geo.Mesh(g);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(c);
            return go.transform;
        }
        public static Transform Add(Transform parent, string g, string hex, Vector3 pos, Vector3 scale, Vector3 euler = default) => Add(parent, g, Pal.H(hex), pos, scale, euler);
        public static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; return go.transform;
        }
        public static void SetColor(Transform t, Color c) { var r = t.GetComponent<MeshRenderer>(); if (r) r.sharedMaterial = Mats.Get(c); }
    }
}
