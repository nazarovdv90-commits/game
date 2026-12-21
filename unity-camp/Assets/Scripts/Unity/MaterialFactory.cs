using System.Collections.Generic;
using UnityEngine;

namespace DalnyRubezh
{
    public static class MaterialFactory
    {
        static Shader lit, overlay;
        static Dictionary<int, Material> cache = new Dictionary<int, Material>();

        public static Shader Lit
        {
            get
            {
                if (lit == null) lit = Shader.Find("DalnyRubezh/VertexColorLit");
                if (lit == null) lit = Shader.Find("Standard");
                if (lit == null) lit = Shader.Find("Sprites/Default");
                return lit;
            }
        }

        static Shader Overlay
        {
            get
            {
                if (overlay == null) overlay = Shader.Find("Sprites/Default");
                if (overlay == null) overlay = Shader.Find("Unlit/Color");
                return overlay;
            }
        }

        public static Material Solid(Color c, float glow = 0f)
        {
            Color32 k = c;
            int key = (k.r << 24) ^ (k.g << 16) ^ (k.b << 8) ^ k.a ^ ((int)(glow * 10f) << 3);
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Lit);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Glow")) m.SetFloat("_Glow", glow);
            cache[key] = m;
            return m;
        }

        public static Material Vertex()
        {
            return Solid(Color.white);
        }

        public static Material Line(Color c)
        {
            var m = new Material(Overlay);
            m.color = c;
            return m;
        }

        public static void Clear() { cache.Clear(); }
    }

    public static class MeshUtil
    {
        static Mesh cone;
        public static Mesh UnitCone()
        {
            if (cone != null) return cone;
            const int seg = 10;
            var v = new List<Vector3>(); var idx = new List<int>();
            v.Add(new Vector3(0, 1, 0));
            for (int k = 0; k < seg; k++) { float a = k * Mathf.PI * 2f / seg; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
            for (int k = 0; k < seg; k++) { idx.Add(0); idx.Add(1 + (k + 1) % seg); idx.Add(1 + k); }
            cone = new Mesh { name = "UnitCone" };
            cone.SetVertices(v); cone.SetTriangles(idx, 0); cone.RecalculateNormals();
            return cone;
        }

        public static GameObject Prim(PrimitiveType t, Transform parent, Color c, Vector3 scale, float glow = 0f)
        {
            var go = GameObject.CreatePrimitive(t);
            var col = go.GetComponent<Collider>(); if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Solid(c, glow);
            return go;
        }

        public static GameObject ConeGO(Transform parent, Color c, float radius, float height, float glow = 0f)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = UnitCone();
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Solid(c, glow);
            go.transform.localScale = new Vector3(radius, height, radius);
            return go;
        }
    }
}
