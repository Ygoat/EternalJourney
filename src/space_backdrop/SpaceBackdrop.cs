namespace EternalJourney.SpaceBackdrop;

using System;
using Godot;

/// <summary>
/// 3D の宇宙背景（星雲・惑星・小惑星帯）。低い解像度で描いて拡大し、ドット絵の前景となじませる
/// 表示だけで、ゲームの状態は持たない
/// </summary>
public partial class SpaceBackdrop : SubViewportContainer
{
    /// <summary>
    /// 小惑星の形の種類
    /// </summary>
    private const int ROCK_SHAPES = 5;

    /// <summary>
    /// 小惑星の数
    /// </summary>
    [Export]
    public int RockCount { get; set; } = 48;

    /// <summary>
    /// そのうち手前でぼける大きな小惑星の数
    /// </summary>
    [Export]
    public int NearRockCount { get; set; } = 5;

    /// <summary>
    /// 小惑星が流れる速さ（3D の単位/秒）
    /// </summary>
    [Export]
    public float RockSpeed { get; set; } = 0.35f;

    /// <summary>
    /// 惑星が流れる速さ（3D の単位/秒）
    /// </summary>
    [Export]
    public float PlanetSpeed { get; set; } = 0.02f;

    /// <summary>
    /// 小惑星の材質
    /// </summary>
    [Export]
    public Material? RockMaterial { get; set; }

    [Export]
    public Camera3D Camera { get; set; } = default!;

    [Export]
    public Node3D Planet { get; set; } = default!;

    [Export]
    public Node3D Rocks { get; set; } = default!;

    /// <summary>
    /// 小惑星1つ分
    /// </summary>
    private struct Rock
    {
        public Vector3 Position;
        public Vector3 Axis;
        public float Angle;
        public float Spin;
        public float Scale;
    }

    private readonly Random _random = new(5);
    private readonly MultiMesh[] _meshes = new MultiMesh[ROCK_SHAPES];
    private Rock[] _rocks = Array.Empty<Rock>();
    private float _planetStartY;

    public override void _Ready()
    {
        _planetStartY = Planet.Position.Y;
        _rocks = new Rock[RockCount];
        for (int i = 0; i < _rocks.Length; i++)
        {
            _rocks[i] = CreateRock(i < NearRockCount, i);
        }
        for (int shape = 0; shape < ROCK_SHAPES; shape++)
        {
            _meshes[shape] = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = CreateRockMesh(shape),
                InstanceCount = (RockCount + ROCK_SHAPES - 1 - shape) / ROCK_SHAPES,
            };
            Rocks.AddChild(new MultiMeshInstance3D { Multimesh = _meshes[shape], MaterialOverride = RockMaterial });
        }
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < _rocks.Length; i++)
        {
            ref Rock rock = ref _rocks[i];
            rock.Position.Y -= RockSpeed * (float)delta;
            rock.Angle += rock.Spin * (float)delta;
            // 下に抜けたら上から入り直す
            float limit = HalfHeight(rock.Position.Z) + rock.Scale * 2f;
            if (rock.Position.Y < -limit)
            {
                rock.Position.Y = limit;
            }
            var basis = new Basis(rock.Axis, rock.Angle).Scaled(Vector3.One * rock.Scale);
            _meshes[i % ROCK_SHAPES].SetInstanceTransform(i / ROCK_SHAPES, new Transform3D(basis, rock.Position));
        }

        Planet.Position += Vector3.Down * PlanetSpeed * (float)delta;
        float bottom = HalfHeight(Planet.Position.Z) + 12f;
        if (Planet.Position.Y < -bottom)
        {
            Planet.Position = Planet.Position with { Y = Mathf.Max(bottom, _planetStartY) };
        }
    }

    /// <summary>
    /// その奥行きで画面に入る高さの半分
    /// </summary>
    private float HalfHeight(float z) => (Camera.Position.Z - z) * Mathf.Tan(Mathf.DegToRad(Camera.Fov) * 0.5f);

    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();

    private Rock CreateRock(bool isNear, int index)
    {
        float z = isNear ? Range(4.2f, 5.6f) : Range(-26f, 2f);
        float halfHeight = HalfHeight(z);
        float halfWidth = halfHeight * 9f / 16f;
        // 手前の岩は画面の端に寄せ、戦闘の邪魔をしない
        float x = isNear
            ? (index % 2 == 0 ? 1f : -1f) * halfWidth * Range(0.8f, 1.05f)
            : Range(-1.15f, 1.15f) * halfWidth;
        return new Rock
        {
            Position = new Vector3(x, Range(-1f, 1f) * halfHeight, z),
            Axis = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(0.2f, 1f)).Normalized(),
            Angle = Range(0f, Mathf.Tau),
            Spin = Range(0.08f, 0.45f),
            Scale = isNear ? Range(0.22f, 0.42f) : Range(0.10f, 0.42f),
        };
    }

    /// <summary>
    /// 球の頂点をノイズで動かして、いびつな岩を作る
    /// </summary>
    private static ArrayMesh CreateRockMesh(int seed)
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
}
