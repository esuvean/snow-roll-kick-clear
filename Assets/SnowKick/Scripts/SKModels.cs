// 트리포 3D 모델 바꿔 끼우기
// Assets/SnowKick/Resources/SnowKickModels/ 폴더에 이름을 맞춘 FBX를 넣으면 코드로 만든 모양 대신 그 모델을 써요.
// 파일이 없으면 지금처럼 코드로 만든 모양을 써요. 크기와 위치는 자동으로 맞춰요.
using System.Collections.Generic;
using UnityEngine;

namespace SnowKick
{
    public partial class SKGame
    {
        static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        static readonly HashSet<string> missing = new HashSet<string>();

        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            ["tree"] = "pine", ["decotree"] = "pine", ["mush2"] = "mush",
        };

        public static GameObject LoadModel(string k)
        {
            if (models.TryGetValue(k, out var m)) return m;
            if (missing.Contains(k)) return null;
            m = Resources.Load<GameObject>("SnowKickModels/" + k);
            // 따로 모델이 없으면 비슷한 모델을 빌려 쓴다
            if (m == null && Alias.TryGetValue(k, out var a)) m = Resources.Load<GameObject>("SnowKickModels/" + a);
            if (m == null) { missing.Add(k); return null; }
            models[k] = m; return m;
        }

        static readonly Dictionary<string, Material> modelMats = new Dictionary<string, Material>();

        /// 트리포가 같이 준 색 그림(이름_basecolor.jpg)을 게임의 무광 재질에 입힌다.
        /// 유니티가 FBX 안의 그림 연결을 놓쳐도 하얗게 나오지 않게 하는 안전장치
        static Material ModelMat(string k, string path = null)
        {
            if (modelMats.TryGetValue(k, out var m)) return m;
            var tex = Resources.Load<Texture2D>(path ?? "SnowKickModels/" + k + "_basecolor");
            if (tex != null)
            {
                m = new Material(Mats.Base);
                m.color = Color.white;
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
                m.SetFloat("_Smoothness", .15f);
            }
            modelMats[k] = m; return m;
        }

        /// 모델을 만들고, 바닥 가운데가 (0,0,0)이 되게 놓은 뒤, 크기를 size에 맞춘다.
        /// byHeight = true면 높이를, false면 가로·세로 중 큰 쪽을 size에 맞춘다
        public static Transform FitModel(GameObject prefab, Transform parent, float size, bool byHeight)
        {
            var box = new GameObject(prefab.name + " (트리포)").transform;
            var inst = Object.Instantiate(prefab);
            // FBX 파일은 바닥 방향을 맞추려고 원래 회전값을 가지고 있어요. 그 회전을 지우면 모델이 눕기 때문에 그대로 둔다
            Quaternion r0 = prefab.transform.localRotation; Vector3 s0 = prefab.transform.localScale;
            inst.transform.position = Vector3.zero; inst.transform.rotation = r0; inst.transform.localScale = s0;
            ToBindPose(inst);
            var rs = inst.GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
            foreach (var r in rs) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            float cur = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float s = cur > 1e-4f ? size / cur : 1;
            inst.transform.SetParent(box, false);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * s;
            inst.transform.localRotation = r0; inst.transform.localScale = s0 * s;
            var tm = ModelMat(prefab.name);
            foreach (var r in rs)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (tm != null) r.sharedMaterial = tm;
            }
            box.SetParent(parent, false);
            return box;
        }

        /// 뼈대가 있는 모델을 '뼈를 심을 때의 차렷 자세'로 되돌린다.
        /// 캐릭터 FBX는 파일 속 기본 자세가 움직이는 도중의 비틀린 자세라서, 그대로 쓰면 머리와 팔이 꼬인다
        static void ToBindPose(GameObject inst)
        {
            foreach (var s in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var me = s.sharedMesh; var bs = s.bones; if (me == null || bs == null) continue;
                var bp = me.bindposes; if (bp == null || bp.Length != bs.Length) continue;
                var W = s.transform.localToWorldMatrix; var L = new List<(int, int)>();
                for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; int d = 0; for (var t = bs[i]; t != null; t = t.parent) d++; L.Add((d, i)); }
                L.Sort(); // 부모 뼈부터 차례로
                foreach (var q in L) { var m = W * bp[q.Item2].inverse; bs[q.Item2].SetPositionAndRotation(m.MultiplyPoint3x4(Vector3.zero), Quaternion.LookRotation(m.MultiplyVector(Vector3.forward), m.MultiplyVector(Vector3.up))); }
            }
        }

        /// 맵 풍경에 모델 놓기. 모델이 없으면 false
        bool PlaceModel(string k, float x, float y, float z, float size, bool byHeight, float yaw = 0)
        {
            if (batching && BatchAdd(k, x, y, z, size, byHeight, yaw)) return true; // 나무·바위처럼 많은 풍경은 가벼운 모양으로 합쳐서
            var p = LoadModel(k); if (p == null) return false;
            var t = FitModel(p, mapRoot, size, byHeight);
            t.localPosition = new Vector3(x, y, z); t.localRotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            return true;
        }

        /// 붙일 물건: 코드로 만든 모양과 같은 크기로 맞춘다
        GameObject ObjModel(string t, Transform parent, Mesh proc)
        {
            var low = LowObject(t, parent, proc); if (low != null) return low;
            var p = LoadModel(t); if (p == null) return null;
            var bb = proc != null ? proc.bounds : new Bounds(Vector3.zero, Vector3.one * .4f);
            float size = Mathf.Max(bb.size.x, bb.size.z);
            var tr = FitModel(p, parent, size, false);
            tr.name = TY.D.ContainsKey(t) ? TY.D[t].n : t;
            return tr.gameObject;
        }
    }
}
