namespace EternalJourney.SpaceBackdrop;

using System;
using Godot;

/// <summary>
/// 背景に漂うものの形を作る
/// </summary>
public static class DebrisMesh
{
    /// <summary>
    /// 1種類につき用意する形の数
    /// </summary>
    public const int SHAPES = 5;

    public static ArrayMesh Create(DebrisKind kind, int shape) => kind switch
    {
        DebrisKind.Wreck => CreateWreck(shape),
        DebrisKind.Structure => CreateStructure(shape),
        _ => CreateRock(shape),
    };

    /// <summary>
    /// 球の頂点をノイズで動かして、いびつな岩を作る
    /// </summary>
    private static ArrayMesh CreateRock(int seed)
    {
        using var sphere = new SphereMesh { RadialSegments = 24, Rings = 14 };
        using var noise = new FastNoiseLite { Seed = seed, Frequency = 0.55f };
        Godot.Collections.Array arrays = sphere.GetMeshArrays();
        Vector3[] vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] *= 0.75f + 0.55f * (noise.GetNoise3Dv(vertices[i] * 2f) + 0.5f);
        }
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        using var source = new ArrayMesh();
        source.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        using var tool = new SurfaceTool();
        tool.CreateFrom(source, 0);
        tool.GenerateNormals();
        tool.GenerateTangents();
        return tool.Commit();
    }

    /// <summary>
    /// 折れた船体・むき出しの骨組み・ちぎれた外板
    /// </summary>
    private static ArrayMesh CreateWreck(int shape)
    {
        using var tool = new SurfaceTool();
        var random = new Random(40 + shape);
        switch (shape)
        {
            case 0: // 船首側の船体。後ろは骨組みだけが残る
                Box(tool, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 1.3f, 0.45f));
                Box(tool, new Vector3(0f, 1.65f, 0f), new Vector3(0.45f, 0.6f, 0.32f));
                Box(tool, new Vector3(0.1f, 0.7f, 0.3f), new Vector3(0.35f, 0.5f, 0.25f));
                Ribs(tool, new Vector3(0f, -0.1f, 0f), 4, -0.38f, new Vector2(0.8f, 0.45f));
                break;
            case 1: // 推進器側の船体
                Box(tool, new Vector3(0f, 0f, 0f), new Vector3(1.0f, 0.9f, 0.5f));
                Tube(tool, new Vector3(-0.3f, -0.75f, 0f), 0.24f, 0.7f);
                Tube(tool, new Vector3(0.3f, -0.7f, 0f), 0.24f, 0.6f);
                Box(tool, new Vector3(0.85f, 0.05f, 0f), new Vector3(0.8f, 0.4f, 0.1f), 0.35f);
                Ribs(tool, new Vector3(0f, 0.6f, 0f), 2, 0.35f, new Vector2(1.0f, 0.5f));
                break;
            case 2: // 背骨と骨組み
                Box(tool, Vector3.Zero, new Vector3(0.14f, 2.8f, 0.14f));
                Ribs(tool, new Vector3(0f, 1.2f, 0f), 7, -0.4f, new Vector2(0.95f, 0.6f));
                break;
            default: // 外板の切れ端
                for (int i = 0; i < 3 + shape; i++)
                {
                    var position = new Vector3(Next(random, 0.5f), Next(random, 0.6f), Next(random, 0.15f));
                    var size = new Vector3(0.45f + Next(random, 0.25f), 0.7f + Next(random, 0.4f), 0.08f);
                    Box(tool, position, size, Next(random, 0.6f));
                }
                break;
        }
        return Finish(tool);
    }

    /// <summary>
    /// 要塞の桁・塔・砲座
    /// </summary>
    private static ArrayMesh CreateStructure(int shape)
    {
        using var tool = new SurfaceTool();
        switch (shape)
        {
            case 0: // 長い桁
            case 3:
                Box(tool, new Vector3(-0.32f, 0f, 0f), new Vector3(0.13f, 4.4f, 0.13f));
                Box(tool, new Vector3(0.32f, 0f, 0f), new Vector3(0.13f, 4.4f, 0.13f));
                for (int i = 0; i < 6; i++)
                {
                    Box(tool, new Vector3(0f, -1.85f + i * 0.74f, 0f), new Vector3(0.09f, 0.95f, 0.09f), i % 2 == 0 ? 0.75f : -0.75f);
                }
                if (shape == 3)
                {
                    Box(tool, new Vector3(0f, 0.3f, 0.1f), new Vector3(1.3f, 0.8f, 0.5f));
                }
                break;
            case 1: // 居住塔
                Box(tool, new Vector3(0f, 0f, 0f), new Vector3(0.95f, 2.4f, 0.6f));
                Box(tool, new Vector3(0f, 1.55f, 0f), new Vector3(0.6f, 0.8f, 0.45f));
                Box(tool, new Vector3(0f, 2.4f, 0f), new Vector3(0.08f, 1.1f, 0.08f));
                Box(tool, new Vector3(0.7f, -0.5f, 0f), new Vector3(0.5f, 0.9f, 0.4f));
                break;
            case 2: // 砲座
                Box(tool, new Vector3(0f, 0f, 0f), new Vector3(1.7f, 0.5f, 0.7f));
                Box(tool, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.5f, 0.55f));
                Tube(tool, new Vector3(-0.22f, 1.1f, 0f), 0.1f, 1.1f);
                Tube(tool, new Vector3(0.22f, 1.1f, 0f), 0.1f, 1.1f);
                break;
            default: // 十字の接続部
                Box(tool, Vector3.Zero, new Vector3(0.5f, 3.2f, 0.4f));
                Box(tool, new Vector3(0f, 0.4f, 0f), new Vector3(2.4f, 0.4f, 0.35f));
                Tube(tool, new Vector3(0f, -1.7f, 0f), 0.4f, 0.5f);
                break;
        }
        return Finish(tool);
    }

    private static float Next(Random random, float range) => ((float)random.NextDouble() * 2f - 1f) * range;

    /// <summary>
    /// コの字の骨を並べる
    /// </summary>
    private static void Ribs(SurfaceTool tool, Vector3 start, int count, float step, Vector2 size)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 center = start + new Vector3(0f, step * i, 0f);
            Box(tool, center + new Vector3(0f, 0f, -size.Y * 0.5f), new Vector3(size.X, 0.09f, 0.09f));
            Box(tool, center + new Vector3(-size.X * 0.5f, 0f, 0f), new Vector3(0.09f, 0.09f, size.Y));
            if (i % 3 != 1)
            {
                Box(tool, center + new Vector3(size.X * 0.5f, 0f, 0f), new Vector3(0.09f, 0.09f, size.Y));
            }
        }
    }

    private static void Box(SurfaceTool tool, Vector3 center, Vector3 size, float roll = 0f)
    {
        using var mesh = new BoxMesh { Size = size };
        tool.AppendFrom(mesh, 0, new Transform3D(new Basis(Vector3.Back, roll), center));
    }

    private static void Tube(SurfaceTool tool, Vector3 center, float radius, float height)
    {
        using var mesh = new CylinderMesh { TopRadius = radius * 0.8f, BottomRadius = radius, Height = height, RadialSegments = 10, Rings = 1 };
        tool.AppendFrom(mesh, 0, new Transform3D(Basis.Identity, center));
    }

    private static ArrayMesh Finish(SurfaceTool tool)
    {
        tool.GenerateTangents();
        return tool.Commit();
    }
}
