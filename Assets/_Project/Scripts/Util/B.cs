using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieEscape
{
    /// <summary>Small geometry-building helpers used by the level and prop builders.</summary>
    public static class B
    {
        public static Transform Root;

        /// <summary>World-space static box. Registers a NavMesh source when nav is true.</summary>
        public static GameObject Box(string name, Vector3 center, Vector3 size, Material m, Transform parent = null,
            bool collider = true, bool nav = true, float uv = 0.5f, bool shadows = true, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.SetPositionAndRotation(center, rot ?? Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Box(size, uv);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            if (nav) NavBaker.AddBox(go.transform, size);
            return go;
        }

        /// <summary>Box positioned in the parent's local space (for props / moving parts). No nav source.</summary>
        public static GameObject LBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material m,
            bool collider = false, Quaternion? localRot = null, float uv = 1f, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Box(size, uv);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        /// <summary>Primitive mesh (sphere/cylinder/capsule) in local space with explicit scale. No collider by default.</summary>
        public static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 localPos, Vector3 scale, Material m,
            Quaternion? localRot = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Primitive(t);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Textured quad in local space; front faces local -Z.</summary>
        public static GameObject Quad(Transform parent, string name, Vector3 localPos, float w, float h, Material m, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad(w, h);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Invisible static collider (optionally a NavMesh obstacle source) in a parent's local space.</summary>
        public static GameObject Collider(Transform parent, Vector3 localCenter, Vector3 size, bool nav = true)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.AddComponent<BoxCollider>().size = size;
            if (nav) NavBaker.AddBox(go.transform, size);
            return go;
        }

        public static Transform Group(string name, Transform parent = null, Vector3? pos = null, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.localPosition = pos ?? Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go.transform;
        }

        public static Light PointLight(string name, Vector3 pos, Color c, float intensity, float range, bool shadows = false, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.85f;
            l.shadowNearPlane = 0.2f;
            return l;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }
    }
}
