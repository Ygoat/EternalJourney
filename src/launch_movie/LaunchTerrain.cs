namespace EternalJourney.LaunchMovie;

using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// 出撃ムービーの地形と置物の形を作る
/// </summary>
public sealed class LaunchTerrain : IDisposable
{
    /// <summary>
    /// 地形の一辺（奥行きの中央は、船の進む側へずらす）
    /// </summary>
    private const int CELLS = 170;

    private readonly LaunchLand _land;
    private readonly float _middleZ;
    private readonly float _runway;
    private readonly bool _strip;
    private readonly FastNoiseLite _noise;

    /// <param name="land">土地</param>
    /// <param name="middleZ">地形の中央の z</param>
    /// <param name="runway">滑走路の長さ（0 なら円い発着場）</param>
    /// <param name="seed">形の種</param>
    /// <param name="strip">船が滑り込む帯を平らにするか（不時着）</param>
    public LaunchTerrain(LaunchLand land, float middleZ, float runway, int seed, bool strip = false)
    {
        _land = land;
        _middleZ = middleZ;
        _runway = runway;
        _strip = strip;
        _noise = new FastNoiseLite { Seed = seed, Frequency = 0.02f, FractalOctaves = 3 };
    }

    public void Dispose() => _noise.Dispose();

    /// <summary>
    /// 地面の高さ
    /// </summary>
    public float HeightAt(float x, float z)
    {
        float height = NaturalHeightAt(x, z);
        if (!_strip)
        {
            return height;
        }
        float fine = _noise.GetNoise2D(x * 5f + 300f, z * 5f);
        float outside = Mathf.Max(Mathf.Abs(x) - 7f - fine * 3f, Mathf.Max(z - 56f, -z - 12f));
        return Mathf.Lerp(fine * 0.2f, height, Mathf.SmoothStep(0f, 9f, outside));
    }

    private float NaturalHeightAt(float x, float z)
    {
        float broad = _noise.GetNoise2D(x, z);
        float fine = _noise.GetNoise2D(x * 5f + 300f, z * 5f);
        float fromCenter = Mathf.Sqrt(x * x + z * z);
        switch (_land)
        {
            case LaunchLand.Plateau:
            {
                // 谷底から切り立つ台地。段を付けて地層らしくする
                float mesa = Mathf.SmoothStep(0.06f, 0.13f, broad) * (15f + 9f * _noise.GetNoise2D(x * 0.4f, z * 0.4f + 90f));
                mesa += Mathf.SmoothStep(-0.10f, -0.05f, broad) * 5f;
                float wild = -21f + mesa + fine * 1.2f;
                float edge = _runway > 0f
                    ? Mathf.Max(Mathf.Abs(x) - 9f - fine * 4f, Mathf.Max(z - 40f, -z - _runway))
                    : fromCenter - 13f - fine * 6f;
                return Mathf.Lerp(fine * 0.15f, wild, Mathf.SmoothStep(0f, 2.2f, edge));
            }
            case LaunchLand.Ruins:
                return Mathf.Lerp(fine * 0.1f, broad * 4f + fine * 1.4f, Mathf.SmoothStep(7f, 20f, fromCenter));
            case LaunchLand.Lava:
            {
                // 進む先に火山を置く
                var toVolcano = new Vector2(x - 20f, z - 92f);
                float cone = Mathf.Max(0f, 44f - toVolcano.Length()) * 0.95f;
                float crater = Mathf.Max(0f, 9f - toVolcano.Length()) * 2f;
                float path = Mathf.SmoothStep(4f, 16f, Mathf.Abs(x));
                return broad * 7f * path + fine * (0.35f + path * 1.8f) + cone - crater;
            }
            case LaunchLand.Forest:
                return Mathf.Lerp(0f, broad * 11f + fine * 0.8f, Mathf.SmoothStep(5f, 26f, fromCenter));
            case LaunchLand.River:
            {
                float bank = Mathf.Abs(x - RiverX(z));
                return Mathf.Lerp(-1.6f, 0.9f + broad * 5f + fine * 0.6f + Mathf.Max(0f, bank - 12f) * 0.42f, Mathf.SmoothStep(3.6f, 7.5f, bank));
            }
            default:
                return -30f;
        }
    }

    /// <summary>
    /// 川の中心の x
    /// </summary>
    public static float RiverX(float z) => Mathf.Sin(z * 0.06f) * 2.2f * Mathf.SmoothStep(6f, 26f, Mathf.Abs(z));

    /// <summary>
    /// 地面の網
    /// </summary>
    public ArrayMesh BuildGround()
    {
        int side = CELLS + 1;
        var heights = new float[side + 2, side + 2];
        float half = CELLS / 2f;
        for (int j = 0; j < side + 2; j++)
        {
            for (int i = 0; i < side + 2; i++)
            {
                heights[i, j] = HeightAt(i - 1 - half, j - 1 - half + _middleZ);
            }
        }
        var vertices = new Vector3[side * side];
        var normals = new Vector3[side * side];
        var indices = new int[CELLS * CELLS * 6];
        int at = 0;
        for (int j = 0; j < side; j++)
        {
            for (int i = 0; i < side; i++)
            {
                int k = j * side + i;
                vertices[k] = new Vector3(i - half, heights[i + 1, j + 1], j - half + _middleZ);
                normals[k] = new Vector3(heights[i, j + 1] - heights[i + 2, j + 1], 2f, heights[i + 1, j] - heights[i + 1, j + 2]).Normalized();
                if (i < CELLS && j < CELLS)
                {
                    foreach (int index in new[] { k, k + 1, k + side, k + 1, k + side + 1, k + side })
                    {
                        indices[at++] = index;
                    }
                }
            }
        }
        return ToMesh(vertices, normals, null, null, indices);
    }

    /// <summary>
    /// 条件に合う地面に、ばらばらの向きと大きさで並べる位置を作る
    /// </summary>
    /// <param name="random">乱数</param>
    /// <param name="spacing">並べる間隔</param>
    /// <param name="reach">並べる範囲（地形の中央からの距離）</param>
    /// <param name="scaleMin">大きさの下限</param>
    /// <param name="scaleMax">大きさの上限</param>
    /// <param name="accept">置いてよい場所か（x, z, 高さ）</param>
    public List<Transform3D> Scatter(Random random, float spacing, float reach, float scaleMin, float scaleMax, Func<float, float, float, bool> accept)
    {
        var places = new List<Transform3D>();
        for (float z = -reach; z < reach; z += spacing)
        {
            for (float x = -reach; x < reach; x += spacing)
            {
                float px = x + Range(random, -0.45f, 0.45f) * spacing;
                float pz = z + _middleZ + Range(random, -0.45f, 0.45f) * spacing;
                float y = HeightAt(px, pz);
                if (!accept(px, pz, y))
                {
                    continue;
                }
                float scale = Range(random, scaleMin, scaleMax);
                var basis = new Basis(Vector3.Up, Range(random, 0f, Mathf.Tau)).Scaled(new Vector3(scale, scale * Range(random, 0.85f, 1.2f), scale));
                places.Add(new Transform3D(basis, new Vector3(px, y - 0.1f, pz)));
            }
        }
        return places;
    }

    /// <summary>
    /// 針葉樹（ぎざぎざの円すいを4段重ねる）
    /// </summary>
    public static ArrayMesh BuildPine(int seed)
    {
        var random = new Random(seed);
        var shape = new Shape();
        shape.Cone(0f, 0f, 1.4f, 0.22f, 0.16f, 6, LaunchRow.TRUNK, random, 0f);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.9f + i * 1.15f;
            shape.Cone(0f, y, y + 1.9f - i * 0.12f, 1.65f - i * 0.36f, 0.02f, 11, LaunchRow.PINE, random, 0.28f, i * 0.07f);
        }
        return shape.Commit();
    }

    /// <summary>
    /// 広葉樹（でこぼこの球を寄せ集める）
    /// </summary>
    public static ArrayMesh BuildBroadleaf(int seed)
    {
        var random = new Random(seed);
        var shape = new Shape();
        shape.Cone(0f, 0f, 2.6f, 0.34f, 0.24f, 6, LaunchRow.TRUNK, random, 0f);
        shape.Blob(new Vector3(0f, 3.7f, 0f), 1.7f, LaunchRow.LEAF, random, 0.1f);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * Mathf.Tau / 4f + Range(random, 0f, 0.8f);
            shape.Blob(new Vector3(Mathf.Cos(angle) * 1.25f, Range(random, 2.7f, 3.7f), Mathf.Sin(angle) * 1.25f), Range(random, 0.9f, 1.25f), LaunchRow.LEAF, random, Range(random, -0.15f, 0.12f));
        }
        return shape.Commit();
    }

    /// <summary>
    /// 枯れ木
    /// </summary>
    public static ArrayMesh BuildDeadTree(int seed)
    {
        var random = new Random(seed);
        var shape = new Shape();
        shape.Cone(0f, 0f, 3f, 0.22f, 0.08f, 5, LaunchRow.TRUNK, random, 0f);
        for (int i = 0; i < 5; i++)
        {
            float angle = Range(random, 0f, Mathf.Tau);
            float y = Range(random, 1.2f, 2.7f);
            shape.Beam(new Vector3(0f, y, 0f), new Vector3(Mathf.Cos(angle) * 1.1f, y + Range(random, 0.4f, 1.1f), Mathf.Sin(angle) * 1.1f), 0.07f, LaunchRow.TRUNK);
        }
        return shape.Commit();
    }

    /// <summary>
    /// 岩
    /// </summary>
    public static ArrayMesh BuildRock(int seed, float row)
    {
        var random = new Random(seed);
        var shape = new Shape();
        shape.Blob(new Vector3(0f, 0.2f, 0f), 0.8f, row, random, 0f, 0.5f);
        return shape.Commit();
    }

    /// <summary>
    /// 崩れた塔（上ほど欠けた箱を積み、骨組みを残す）
    /// </summary>
    public static ArrayMesh BuildTower(int seed)
    {
        var random = new Random(seed);
        var shape = new Shape();
        float height = Range(random, 9f, 24f);
        float w = Range(random, 1.8f, 3.2f);
        float d = Range(random, 1.8f, 3f);
        float row = random.Next(4) == 0 ? LaunchRow.RUST : LaunchRow.CONCRETE;
        shape.Box(new Vector3(-w, -2f, -d), new Vector3(w, height * 0.6f, d), row, 0f);
        // 上の方は4つの角ごとに残った高さが違う
        for (int i = 0; i < 4; i++)
        {
            float sx = i % 2 == 0 ? -1f : 1f;
            float sz = i < 2 ? -1f : 1f;
            float top = height * Range(random, 0.62f, 1f);
            var a = new Vector3(Mathf.Min(0f, sx * w), height * 0.6f, Mathf.Min(0f, sz * d));
            shape.Box(a, new Vector3(a.X + w, top, a.Z + d), row, Range(random, -0.12f, 0.1f));
            for (int k = 0; k < 2; k++)
            {
                var foot = new Vector3(sx * w * Range(random, 0.3f, 0.95f), top - 0.5f, sz * d * Range(random, 0.3f, 0.95f));
                shape.Beam(foot, foot + new Vector3(Range(random, -0.5f, 0.5f), Range(random, 1f, 2.8f), Range(random, -0.5f, 0.5f)), 0.07f, LaunchRow.RUST);
            }
        }
        // 足元のがれき
        for (int i = 0; i < 6; i++)
        {
            var c = new Vector3(Range(random, -1.6f, 1.6f) * w, 0f, Range(random, -1.6f, 1.6f) * d);
            float s = Range(random, 0.3f, 0.9f);
            shape.Box(c - new Vector3(s, 0.6f, s * 0.7f), c + new Vector3(s, s * 0.8f, s * 0.7f), row, 0f);
        }
        return shape.Commit();
    }

    /// <summary>
    /// 発着場の床と誘導灯
    /// </summary>
    public ArrayMesh BuildPad()
    {
        var shape = new Shape();
        if (_runway > 0f)
        {
            shape.Box(new Vector3(-4.6f, -0.4f, -_runway + 1f), new Vector3(4.6f, 0.16f, 24f), LaunchRow.STEEL, -0.1f);
            for (float z = -_runway + 2f; z < 24f; z += 3f)
            {
                shape.Box(new Vector3(-0.12f, 0.16f, z), new Vector3(0.12f, 0.19f, z + 1.5f), LaunchRow.HULL, 0f);
                foreach (float x in new[] { -4.4f, 4.4f })
                {
                    shape.Box(new Vector3(x - 0.12f, 0.16f, z), new Vector3(x + 0.12f, 0.42f, z + 0.24f), z < -_runway + 9f ? LaunchRow.GLOW_RED : LaunchRow.GLOW_CYAN, 0f);
                }
            }
            return shape.Commit();
        }
        var random = new Random(3);
        shape.Cone(0f, -0.4f, 0.16f, 4.9f, 4.7f, 12, LaunchRow.STEEL, random, 0f, -0.05f);
        shape.Cone(0f, 0.1f, 0.2f, 3.5f, 3.5f, 12, LaunchRow.CONCRETE, random, 0f, -0.1f);
        for (int i = 0; i < 12; i++)
        {
            float angle = (i + 0.5f) * Mathf.Tau / 12f;
            var at = new Vector3(Mathf.Cos(angle) * 4.3f, 0.16f, Mathf.Sin(angle) * 4.3f);
            shape.Box(at - new Vector3(0.14f, 0f, 0.14f), at + new Vector3(0.14f, 0.22f, 0.14f), i % 3 == 0 ? LaunchRow.GLOW_ORANGE : LaunchRow.GLOW_CYAN, 0f);
        }
        return shape.Commit();
    }

    /// <summary>
    /// 噴射の炎（下向きの円すい。長さ1）
    /// </summary>
    public static ArrayMesh BuildFlame(float radius)
    {
        const int SIDES = 8;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        for (int i = 0; i < SIDES; i++)
        {
            float a = i * Mathf.Tau / SIDES;
            float b = (i + 1) * Mathf.Tau / SIDES;
            foreach ((float angle, float r, float v) in new[] { (a, 0.75f, 0f), (b, 0.75f, 0f), (a, 1f, 0.3f), (b, 0.75f, 0f), (b, 1f, 0.3f), (a, 1f, 0.3f), (a, 1f, 0.3f), (b, 1f, 0.3f), (a, 0f, 1f) })
            {
                vertices.Add(new Vector3(Mathf.Cos(angle) * r * radius, -v, Mathf.Sin(angle) * r * radius));
                uvs.Add(new Vector2(0f, v));
            }
        }
        return ToMesh(vertices.ToArray(), null, uvs.ToArray(), null, null);
    }

    private static float Range(Random random, float min, float max) => min + (max - min) * (float)random.NextDouble();

    private static ArrayMesh ToMesh(Vector3[] vertices, Vector3[]? normals, Vector2[]? uvs, Color[]? colors, int[]? indices)
    {
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        if (normals != null)
        {
            arrays[(int)Mesh.ArrayType.Normal] = normals;
        }
        if (uvs != null)
        {
            arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        }
        if (colors != null)
        {
            arrays[(int)Mesh.ArrayType.Color] = colors;
        }
        if (indices != null)
        {
            arrays[(int)Mesh.ArrayType.Index] = indices;
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>
    /// 面を足しながら形を組み立てる。色の行は UV.x、明るさのずれは頂点の色に入れる
    /// </summary>
    private sealed class Shape
    {
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Vector2> _rows = new();
        private readonly List<Color> _tones = new();

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, float row, float tone)
        {
            _vertices.AddRange(new[] { a, b, c });
            _normals.AddRange(new[] { na, nb, nc });
            for (int i = 0; i < 3; i++)
            {
                _rows.Add(new Vector2(row, 0f));
                _tones.Add(new Color(0.5f + tone, 0f, 0f));
            }
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float row, float tone)
        {
            Triangle(a, b, c, normal, normal, normal, row, tone);
            Triangle(a, c, d, normal, normal, normal, row, tone);
        }

        public void Box(Vector3 min, Vector3 max, float row, float tone)
        {
            Vector3 P(int x, int y, int z) => new(x == 0 ? min.X : max.X, y == 0 ? min.Y : max.Y, z == 0 ? min.Z : max.Z);
            Quad(P(0, 1, 0), P(1, 1, 0), P(1, 1, 1), P(0, 1, 1), Vector3.Up, row, tone);
            Quad(P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), Vector3.Back, row, tone);
            Quad(P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0), Vector3.Forward, row, tone);
            Quad(P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0), Vector3.Left, row, tone);
            Quad(P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1), Vector3.Right, row, tone);
        }

        /// <summary>
        /// 立てた円すい台。jag で裾をぎざぎざにする
        /// </summary>
        public void Cone(float x, float y0, float y1, float r0, float r1, int sides, float row, Random random, float jag, float tone = 0f)
        {
            float slope = (r0 - r1) / (y1 - y0);
            var foot = new float[sides];
            for (int i = 0; i < sides; i++)
            {
                foot[i] = r0 * (1f + (i % 2 == 0 ? jag : -jag) * Range(random, 0.5f, 1.2f));
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                float a = i * Mathf.Tau / sides;
                float b = (i + 1) * Mathf.Tau / sides;
                var da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 na = (da + Vector3.Up * slope).Normalized();
                Vector3 nb = (db + Vector3.Up * slope).Normalized();
                var shift = new Vector3(x, 0f, 0f);
                Vector3 p0 = shift + da * foot[i] + Vector3.Up * (y0 - (jag > 0f && i % 2 == 0 ? 0.25f : 0f));
                Vector3 p1 = shift + db * foot[j] + Vector3.Up * (y0 - (jag > 0f && j % 2 == 0 ? 0.25f : 0f));
                Vector3 q0 = shift + da * r1 + Vector3.Up * y1;
                Vector3 q1 = shift + db * r1 + Vector3.Up * y1;
                Triangle(p0, p1, q0, na, nb, na, row, tone);
                Triangle(p1, q1, q0, nb, nb, na, row, tone);
                Triangle(q0, q1, shift + Vector3.Up * y1, Vector3.Up, Vector3.Up, Vector3.Up, row, tone);
            }
        }

        /// <summary>
        /// でこぼこの球
        /// </summary>
        public void Blob(Vector3 center, float radius, float row, Random random, float tone, float rough = 0.25f)
        {
            const int RINGS = 5;
            const int SIDES = 8;
            var points = new Vector3[RINGS + 1, SIDES];
            for (int r = 0; r <= RINGS; r++)
            {
                float polar = r * Mathf.Pi / RINGS;
                float pole = 1f + Range(random, -rough, rough) * 0.5f;
                for (int s = 0; s < SIDES; s++)
                {
                    float angle = (s + r * 0.5f) * Mathf.Tau / SIDES;
                    float size = r is 0 or RINGS ? pole : 1f + Range(random, -rough, rough);
                    points[r, s] = new Vector3(Mathf.Sin(polar) * Mathf.Cos(angle), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(angle)) * radius * size;
                }
            }
            for (int r = 0; r < RINGS; r++)
            {
                for (int s = 0; s < SIDES; s++)
                {
                    int next = (s + 1) % SIDES;
                    Vector3 a = points[r, s];
                    Vector3 b = points[r, next];
                    Vector3 c = points[r + 1, s];
                    Vector3 d = points[r + 1, next];
                    Triangle(center + a, center + b, center + c, a.Normalized(), b.Normalized(), c.Normalized(), row, tone);
                    Triangle(center + b, center + d, center + c, b.Normalized(), d.Normalized(), c.Normalized(), row, tone);
                }
            }
        }

        /// <summary>
        /// 2点を結ぶ細い棒
        /// </summary>
        public void Beam(Vector3 from, Vector3 to, float half, float row)
        {
            Vector3 along = (to - from).Normalized();
            Vector3 side = along.Cross(Mathf.Abs(along.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
            Vector3 up = side.Cross(along);
            foreach ((Vector3 u, Vector3 v) in new[] { (side, up), (-side, -up), (up, -side), (-up, side) })
            {
                Quad(from + (u + v) * half, to + (u + v) * half, to + (u - v) * half, from + (u - v) * half, u, row, 0f);
            }
        }

        public ArrayMesh Commit() => ToMesh(_vertices.ToArray(), _normals.ToArray(), _rows.ToArray(), _tones.ToArray(), null);
    }
}
