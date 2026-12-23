// 가벼운 모델 (휴대폰 최적화)
// 트리포 모델은 솔방울 하나도 삼각형이 8,000개쯤이라, 맵 하나에 200만 개가 넘게 깔렸다.
// Resources/SnowKickLow/ 에 겉모습은 그대로 두고 삼각형만 350~1,100개로 줄인 모양(.bytes)을 넣어 두고 그걸 쓴다.
// 색 그림은 원래 모델 것(SnowKickModels/<이름>_basecolor)을 그대로 쓴다.
// 가벼운 모양이 없는 이름은 예전처럼 원래 FBX를 쓴다.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowKick
{
    public partial class SKGame
    {
        class LowData { public Vector3[] v, n; public Vector2[] uv; public int[] t; public Vector3 size; public Mesh mesh; }
        static readonly Dictionary<string, LowData> lows = new Dictionary<string, LowData>();
        static readonly Dictionary<string, string> LowAlias = new Dictionary<string, string> { ["tree"] = "pine", ["mush2"] = "mush" };
        static string LowKey(string k) => LowAlias.TryGetValue(k, out var a) ? a : k;

        /// 파일 형식: 점 개수, 번호 개수, 점마다 (위치 3, 법선 3, 그림 좌표 2), 삼각형 번호
        static LowData Low(string k)
        {
            if (lows.TryGetValue(k, out var d)) return d;
            var ta = Resources.Load<TextAsset>("SnowKickLow/" + k);
            if (ta == null) { lows[k] = null; return null; }
            var b = ta.bytes; int nv = BitConverter.ToInt32(b, 0), ni = BitConverter.ToInt32(b, 4);
            var f = new float[nv * 8]; Buffer.BlockCopy(b, 8, f, 0, nv * 32);
            var ix = new ushort[ni]; Buffer.BlockCopy(b, 8 + nv * 32, ix, 0, ni * 2);
            d = new LowData { v = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], t = new int[ni] };
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            for (int i = 0; i < nv; i++)
            {
                int o = i * 8; d.v[i] = new Vector3(f[o], f[o + 1], f[o + 2]); d.n[i] = new Vector3(f[o + 3], f[o + 4], f[o + 5]); d.uv[i] = new Vector2(f[o + 6], f[o + 7]);
                lo = Vector3.Min(lo, d.v[i]); hi = Vector3.Max(hi, d.v[i]);
            }
            for (int i = 0; i < ni; i++) d.t[i] = ix[i];
            d.size = hi - lo;
            d.mesh = LowMake(d, 1); d.mesh.name = "가벼운 " + k;
            lows[k] = d; return d;
        }
        static Mesh LowMake(LowData d, float s)
        {
            var v = d.v; if (s != 1) { v = new Vector3[d.v.Length]; for (int i = 0; i < v.Length; i++) v[i] = d.v[i] * s; }
            var m = new Mesh(); m.vertices = v; m.normals = d.n; m.uv = d.uv; m.triangles = d.t; m.RecalculateBounds(); return m;
        }

        /// 가벼운 조각 하나 놓기 (이벤트에서 사용). 없으면 null
        Transform LowPart(Transform parent, string k, Material mat, Vector3 pos, float scale)
        {
            var d = Low(k); if (d == null || mat == null) return null;
            var go = new GameObject(k); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = d.mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        // ── 붙일 물건: 크기까지 맞춘 모양을 종류마다 한 번만 만들어 같이 쓴다 ──
        readonly Dictionary<string, Mesh> lowObj = new Dictionary<string, Mesh>();
        GameObject LowObject(string t, Transform parent, Mesh proc)
        {
            string k = LowKey(t); var d = Low(k); if (d == null) return null; var mat = ModelMat(k); if (mat == null) return null;
            if (!lowObj.TryGetValue(t, out var me) || !me)
            {
                var bb = proc != null ? proc.bounds : new Bounds(Vector3.zero, Vector3.one * .4f);
                me = LowMake(d, Mathf.Max(bb.size.x, bb.size.z) / Mathf.Max(1e-4f, Mathf.Max(d.size.x, d.size.z))); me.name = "물건 " + t; lowObj[t] = me;
            }
            var go = new GameObject(TY.D.ContainsKey(t) ? TY.D[t].n : t); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return go;
        }

        // ── 풍경: 같은 종류끼리 16m 구역마다 하나로 합친다 (그리는 횟수를 줄이고, 화면 밖 구역은 안 그리게) ──
        const float BATCH = 16;
        readonly Dictionary<(string, int, int), List<CombineInstance>> batches = new Dictionary<(string, int, int), List<CombineInstance>>();
        bool batching;
        bool BatchAdd(string k0, float x, float y, float z, float size, bool byH, float yaw)
        {
            string k = LowKey(k0); var d = Low(k); if (d == null || ModelMat(k) == null) return false;
            float s = size / Mathf.Max(1e-4f, byH ? d.size.y : Mathf.Max(d.size.x, d.size.z));
            var key = (k, Mathf.FloorToInt(x / BATCH), Mathf.FloorToInt(z / BATCH));
            if (!batches.TryGetValue(key, out var L)) batches[key] = L = new List<CombineInstance>();
            L.Add(new CombineInstance { mesh = d.mesh, transform = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0), Vector3.one * s) });
            return true;
        }
        void BatchFlush(Transform parent = null)
        {
            foreach (var kv in batches)
            {
                int n = 0; foreach (var c in kv.Value) n += c.mesh.vertexCount;
                var me = new Mesh { name = Baker.TAG + kv.Key.Item1, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                me.CombineMeshes(kv.Value.ToArray(), true, true); me.RecalculateBounds(); me.UploadMeshData(true);
                var go = new GameObject("풍경 " + kv.Key.Item1); go.transform.SetParent(parent ? parent : mapRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<MeshRenderer>().sharedMaterial = ModelMat(kv.Key.Item1);
            }
            batches.Clear();
        }

        /// 맵을 바꾸거나 마을을 다시 놓을 때, 코드로 만든 메시도 같이 지운다 (안 지우면 메모리가 계속 쌓임)
        static void DestroyBaked(Transform root)
        {
            if (!root) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && f.sharedMesh.name.StartsWith(Baker.TAG, StringComparison.Ordinal)) Destroy(f.sharedMesh);
            Destroy(root.gameObject);
        }
    }
}
