import io

p = "Assets/Editor/Km2TrainingBuilder.cs"
s = io.open(p, encoding="utf-8").read()

old = '''    static void Wedge(string name, float xMin, float xMax, float z0, float y0, float z1, float y1, Material mat, Transform parent)
    {
        var verts = new List<Vector3>();
        var normals = new List<Vector3>();
        var tris = new List<int>();

        var a = new Vector3(xMin, 0f, z0); var b = new Vector3(xMax, 0f, z0);
        var cc = new Vector3(xMin, y0, z0); var d = new Vector3(xMax, y0, z0);
        var e = new Vector3(xMin, 0f, z1); var f = new Vector3(xMax, 0f, z1);
        var g = new Vector3(xMin, y1, z1); var hh = new Vector3(xMax, y1, z1);

        AddQuad(verts, normals, tris, cc, d, hh, g);   // 顶面
        AddQuad(verts, normals, tris, a, b, f, e);     // 底面
        AddQuad(verts, normals, tris, a, cc, g, e);    // 左侧
        AddQuad(verts, normals, tris, b, f, hh, d);    // 右侧
        if (y0 > 0.001f) AddQuad(verts, normals, tris, a, b, d, cc);
        if (y1 > 0.001f) AddQuad(verts, normals, tris, e, g, hh, f);

        var mesh = new Mesh { name = name + "_mesh" };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
'''

new = '''    static void Wedge(string name, float xMin, float xMax, float z0, float y0, float z1, float y1, Material mat, Transform parent)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        // 近端（z0，高度 y0）与远端（z1，高度 y1）共 8 个角点
        Vector3 a = new Vector3(xMin, 0f, z0), b = new Vector3(xMax, 0f, z0);
        Vector3 c = new Vector3(xMin, y0, z0), d = new Vector3(xMax, y0, z0);
        Vector3 e = new Vector3(xMin, 0f, z1), f = new Vector3(xMax, 0f, z1);
        Vector3 g = new Vector3(xMin, y1, z1), h = new Vector3(xMax, y1, z1);

        Tri(verts, tris, c, g, h); Tri(verts, tris, c, h, d);   // 顶面  +Y
        Tri(verts, tris, a, b, f); Tri(verts, tris, a, f, e);   // 底面  -Y
        Tri(verts, tris, a, e, g); Tri(verts, tris, a, g, c);   // 左侧  -X
        Tri(verts, tris, b, d, h); Tri(verts, tris, b, h, f);   // 右侧  +X
        Tri(verts, tris, a, c, d); Tri(verts, tris, a, d, b);   // 近端  -Z
        Tri(verts, tris, e, f, h); Tri(verts, tris, e, h, g);   // 远端  +Z

        var mesh = new Mesh { name = name + "_mesh" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
'''

assert old in s
s = s.replace(old, new, 1)

anchor = '''    static void AddQuad(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)'''
tri_fn = '''    /// <summary>加一个三角形；退化（面积为 0）的直接扔掉，避免出现法线乱指的垃圾面。</summary>
    static void Tri(List<Vector3> verts, List<int> tris, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        Vector3 nrm = Vector3.Cross(p1 - p0, p2 - p0);
        if (nrm.sqrMagnitude < 1e-6f) return;
        int i = verts.Count;
        verts.Add(p0); verts.Add(p1); verts.Add(p2);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

'''
assert anchor in s
s = s.replace(anchor, tri_fn + anchor, 1)

io.open(p, "w", encoding="utf-8", newline="").write(s)
print("wedge rewritten")
