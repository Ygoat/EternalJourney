namespace EternalJourney.LaunchMovie;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Launch;
using Godot;

/// <summary>
/// 出撃・不時着ムービー1本分の立体の舞台。種類に合わせて景色を組み立て、時刻に合わせて船・カメラ・噴射を動かす。
/// 表示だけで、進行の判断は持たない
/// </summary>
public partial class LaunchStage : Node3D
{
    private const string FOLDER = "res://src/launch_movie/";
    private const string ASSETS = "res://assets/launch/";

    /// <summary>
    /// 雲を抜けて宇宙に出るまでの高さ
    /// </summary>
    private const float SPACE_FROM = 38f;
    private const float SPACE_TO = 112f;

    private LaunchScene _scene;
    private LaunchPlan _plan = default!;
    private LaunchLook _look = default!;
    private readonly List<ShaderMaterial> _materials = new();
    private readonly List<(ShaderMaterial Material, bool Down)> _flames = new();
    private readonly List<(Sprite3D Sprite, int Frame, float Phase)> _crew = new();
    private readonly List<(Node3D Bird, Vector3 From, Vector3 Way, float Phase)> _birds = new();

    private Texture2D _ramps = default!;
    private Node3D _ship = default!;
    private Camera3D _camera = default!;
    private OmniLight3D _glow = default!;
    private MeshInstance3D _sky = default!;
    private ShaderMaterial _skyMaterial = default!;
    private ShaderMaterial _post = default!;
    private ShaderMaterial? _sea;
    private MultiMeshInstance3D? _clouds;
    private ShaderMaterial _hull = default!;
    private CpuParticles3D _dust = default!;
    private CpuParticles3D _trail = default!;
    private CpuParticles3D? _splash;
    private Color _fog;
    private int _splashes;

    /// <summary>
    /// 不時着の場所（ふだんの出撃なら null）
    /// </summary>
    private CrashSite? _site;
    private ShaderMaterial? _ground;
    private CpuParticles3D? _smolder;
    private CpuParticles3D? _weld;

    /// <summary>
    /// 不時着の跡が残る範囲（船の進む側の端・滑り始めた側の端の z）と深さ
    /// </summary>
    private const float FURROW_FRONT = -2.6f;
    private const float FURROW_BACK = 26f;
    private const float FURROW_DEPTH = 1.1f;

    /// <summary>
    /// 不時着した船体の焦げた色
    /// </summary>
    private static readonly Color Scorched = new("a88c84");

    /// <summary>
    /// 動きの予定（音を合わせるのに使う）
    /// </summary>
    public LaunchPlan Plan => _plan;

    /// <summary>
    /// 景色の色と場所の名前
    /// </summary>
    public LaunchLook Look => _look;

    /// <summary>
    /// 種類に合わせて舞台を組み立てる（ツリーに入れてから呼ぶ）
    /// </summary>
    public void Build(LaunchScene scene, string shipModelPath)
    {
        _scene = scene;
        _plan = LaunchPlan.Of(scene);
        _look = LaunchLook.Of(scene);
        _ramps = GD.Load<Texture2D>(ASSETS + "ramps.png");
        _fog = new Color(_look.Fog);
        _site = CrashCatalog.SiteOf(scene);
        // 不時着と、そこからの出撃は、同じ場所に見えるよう同じ種で作る
        var random = new Random((_site is CrashSite site ? 100 + (int)site : (int)scene) * 31 + 7);

        BuildSky();
        AddChild(new DirectionalLight3D
        {
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 58f,
            // 太陽が低いと影が伸びすぎるので、光の向きだけ少し高くする
            Basis = Basis.LookingAt(-(_look.Sun.Normalized() + Vector3.Up * 0.35f).Normalized()),
        });
        BuildShip(shipModelPath);
        BuildLand(scene, random);
        BuildParticles();
        BuildClouds(random);

        _camera = new Camera3D { Near = 0.2f, Far = 700f, Current = true };
        AddChild(_camera);
        _post = new ShaderMaterial { Shader = Load("launch_post"), RenderPriority = 100 };
        _post.SetShaderParameter("ray_color", new Color(_look.SunColor));
        _camera.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh(),
            MaterialOverride = _post,
            ExtraCullMargin = 16384f,
            Position = new Vector3(0f, 0f, -1f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    /// <summary>
    /// その時刻の姿にする
    /// </summary>
    public void Animate(float time)
    {
        Vector3 position = _plan.Ship.At(time);
        Vector3 turn = _plan.Turn.At(time);
        Vector3 thrust = _plan.Thrust.At(time);
        // 浮いている間の細かな揺れ
        float hover = Mathf.Clamp(position.Y - 1f, 0f, 1f);
        position += new Vector3(Mathf.Sin(time * 5.3f), Mathf.Sin(time * 7.1f), 0f) * 0.05f * hover;
        // 最後はカメラを置いて、画面の上へ飛び去る
        _ship.Position = position + new Basis(Vector3.Up, Mathf.DegToRad(turn.Y)) * Vector3.Forward * _plan.LeadOf(time);
        _ship.RotationDegrees = new Vector3(turn.X, turn.Y, turn.Z);

        foreach ((ShaderMaterial material, bool down) in _flames)
        {
            material.SetShaderParameter("power", down ? thrust.Y : thrust.X);
        }
        AnimateCamera(time, position, turn.Y);
        AnimateGround(time, position, thrust);
        AnimateSpace(position.Y);
        AnimateLife(time);
    }

    private void AnimateCamera(float time, Vector3 ship, float heading)
    {
        LaunchShot shot = _plan.Shots[_plan.ShotIndexAt(time)];
        bool ascent = shot.TopView;
        var yaw = new Basis(Vector3.Up, Mathf.DegToRad(heading));
        Vector3 eye = shot.Position.At(time);
        if (ascent)
        {
            eye = ship + yaw * eye;
        }
        else if (shot.Follow)
        {
            eye += ship;
        }
        Vector3 target = shot.Target.At(time) + (shot.LookAtShip ? ship : Vector3.Zero);
        // 点火と、海から飛び出した直後は大きく揺らす
        float kick = 0f;
        foreach (float moment in _plan.Jolts.Append(_plan.IgnitionTime).Append(_scene == LaunchScene.OceanBurst ? 1.3f : -9f))
        {
            float since = time - moment;
            kick = Mathf.Max(kick, moment > 0f && since > 0f ? Mathf.Exp(-since * 2.2f) : 0f);
        }
        float shake = ascent ? 0.01f : 0.02f + (_plan.IsCrash ? 0.3f : 0.13f) * kick;
        eye += new Vector3(Mathf.Sin(time * 61f), Mathf.Sin(time * 53f + 1f), Mathf.Sin(time * 47f + 2f)) * shake;
        // 突き抜ける雲は上昇のカットだけに出す（下から見ると板の並びに見え、太陽も隠すため）
        if (_clouds != null)
        {
            _clouds.Visible = shot.Clouds;
        }
        _camera.Fov = shot.Fov;
        _camera.LookAtFromPosition(eye, target, ascent ? yaw * Vector3.Forward : Vector3.Up);
        _sky.Position = eye;

        _post.SetShaderParameter("focus", shot.Focus);
        _post.SetShaderParameter("focus_range", shot.Focus * 0.7f);
        Vector3 sun = eye + _look.Sun.Normalized() * 200f;
        bool facing = !_camera.IsPositionBehind(sun);
        _post.SetShaderParameter("rays", facing && !ascent ? _look.Rays : 0f);
        if (facing)
        {
            _post.SetShaderParameter("sun_uv", _camera.UnprojectPosition(sun) / GetViewport().GetVisibleRect().Size);
        }
    }

    private void AnimateGround(float time, Vector3 ship, Vector3 thrust)
    {
        float ground = _look.Land == LaunchLand.Ocean ? 0f : _look.Land == LaunchLand.River ? -0.2f : 0f;
        float height = ship.Y - ground;
        bool near = height is > -0.5f and < 9f;
        float push = near ? Mathf.Clamp(thrust.X * 0.35f + thrust.Y, 0f, 1.4f) * Mathf.Clamp(1.1f - height / 9f, 0f, 1f) : 0f;

        _glow.LightEnergy = 1.1f * Mathf.Max(thrust.X, thrust.Y) * (0.85f + 0.15f * Mathf.Sin(time * 60f));
        _dust.Position = new Vector3(ship.X, ground + 0.3f, ship.Z + (_plan.Turn.At(time).Y > 90f ? -2f : 2f));
        bool sliding = _plan.IsCrash && time >= _plan.IgnitionTime && time < LaunchPlan.CRASH_REST;
        _dust.Emitting = (push > 0.12f || sliding) && (_look.Land != LaunchLand.Plateau || Mathf.Abs(ship.Z) < 26f);
        _trail.Position = _ship.Transform * new Vector3(0f, 0f, 3.6f);
        _trail.Emitting = thrust.X > 1.2f && height > 3f && !_plan.IsCrash;
        AnimateWreck(time, ship);

        if (_sea == null)
        {
            return;
        }
        _sea.SetShaderParameter("ship_at", new Vector2(ship.X, ship.Z));
        _sea.SetShaderParameter("shadow", Mathf.Clamp(Mathf.Abs(height) / 12f + (height < 0f ? 1f : 0f), 0f, 1f));
        if (_plan.IsCrash)
        {
            // 落ちるたびに水柱が上がり、滑った跡が泡立つ
            float since = time - _plan.IgnitionTime;
            _sea.SetShaderParameter("wake", since > 0f ? Mathf.Clamp(1.6f - since * 0.5f, 0.25f, 1f) : 0f);
            _sea.SetShaderParameter("ring", since > 0f ? since * 8f : -1f);
            int splashes = (time >= _plan.IgnitionTime ? 1 : 0) + _plan.Jolts.Count(jolt => time >= jolt);
            if (splashes > _splashes && _splash != null)
            {
                _splashes = splashes;
                _splash.Position = new Vector3(ship.X, 0f, ship.Z);
                _splash.Restart();
            }
        }
        else if (_scene == LaunchScene.OceanBurst)
        {
            // 海中から近づくと海面が泡立ち、飛び出すと波紋が広がる
            float boil = Mathf.Clamp(time / 1.1f, 0f, 1f) * 2.6f;
            float spread = Mathf.Max(0f, time - 1.25f) * 9f;
            _sea.SetShaderParameter("ship_at", new Vector2(0f, 3f));
            _sea.SetShaderParameter("ring", boil + spread);
            if (_splashes == 0 && time > 1.2f && _splash != null)
            {
                _splashes = 1;
                _splash.Emitting = true;
            }
        }
        else
        {
            _sea.SetShaderParameter("wake", Mathf.Clamp(1.3f - height / 6f, 0f, 1f));
        }
    }

    /// <summary>
    /// 不時着の跡: 船が削った溝・船体の煙・直しているクルーの溶接の火花
    /// </summary>
    private void AnimateWreck(float time, Vector3 ship)
    {
        if (_site is null)
        {
            return;
        }
        if (_ground != null)
        {
            // 落ちるまでは平らで、船が滑った所までが掘れていく
            bool dug = !_plan.IsCrash || time >= _plan.IgnitionTime;
            float front = _plan.IsCrash ? ship.Z + FURROW_FRONT : FURROW_FRONT;
            _ground.SetShaderParameter("furrow", new Vector3(front, FURROW_BACK, dug ? FURROW_DEPTH : 0f));
        }
        if (_smolder != null)
        {
            _smolder.Position = _ship.Transform * new Vector3(1.1f, 0.6f, 1.4f);
            // 出撃では、エンジンが掛かると煙が吹き飛ばされる
            _smolder.Emitting = _plan.IsCrash || time < _plan.IgnitionTime + 0.5f;
        }
        if (_weld != null)
        {
            _weld.Emitting = time < _plan.IgnitionTime - 0.9f && Mathf.PosMod(time, 0.5f) < 0.3f;
        }
    }

    /// <summary>
    /// 高く昇るほど、空と霧を宇宙の色に変える
    /// </summary>
    private void AnimateSpace(float height)
    {
        float space = Mathf.SmoothStep(SPACE_FROM, SPACE_TO, height);
        _skyMaterial.SetShaderParameter("space", space);
        // 宇宙では船体が白く飛ばないよう、少し青暗くしてバトルの見え方に寄せる
        _hull.SetShaderParameter("tint", (_site is null ? new Color(_look.Tint) : new Color(_look.Tint) * Scorched).Lerp(new Color("b4c0dc"), space));
        Color fog = _fog.Lerp(new Color("04051a"), Mathf.SmoothStep(0f, 0.8f, space));
        foreach (ShaderMaterial material in _materials)
        {
            material.SetShaderParameter("fog_color", fog);
            // 宇宙に出たら、地上の景色をすべて闇に沈める
            material.SetShaderParameter("fog_near", Mathf.Lerp(_look.FogNear, 25f, space));
            material.SetShaderParameter("fog_far", Mathf.Lerp(_look.FogFar, 50f, space));
            material.SetShaderParameter("vanish", material == _hull ? 0f : Mathf.SmoothStep(0.72f, 0.98f, space));
        }
    }

    private void AnimateLife(float time)
    {
        foreach ((Sprite3D sprite, int frame, float phase) in _crew)
        {
            // 0・1 が待機、4・5 が作業（手を動かす）
            sprite.Frame = frame + (Mathf.PosMod(time * 3f + phase, 2f) < 1f ? 0 : 1);
        }
        foreach ((Node3D bird, Vector3 from, Vector3 way, float phase) in _birds)
        {
            float t = Mathf.Max(0f, time - _plan.IgnitionTime - phase * 0.12f);
            bird.Position = from + way * t + Vector3.Up * (t * 1.5f + Mathf.Sin(time * 4f + phase) * 0.15f);
            bird.Scale = new Vector3(1f, Mathf.Sin(time * 17f + phase * 2f), 1f);
            bird.Visible = t > 0f;
        }
    }

    // ---- 組み立て ----

    private static Shader Load(string name) => GD.Load<Shader>($"{FOLDER}{name}.gdshader");

    /// <summary>
    /// 景色の色を入れた材質を作る
    /// </summary>
    private ShaderMaterial Paint(string shader, params (string Name, Variant Value)[] values)
    {
        var material = new ShaderMaterial { Shader = Load(shader) };
        material.SetShaderParameter("ramps", _ramps);
        material.SetShaderParameter("tint", new Color(_look.Tint));
        material.SetShaderParameter("ambient", _look.Ambient);
        material.SetShaderParameter("fog_color", _fog);
        material.SetShaderParameter("fog_near", _look.FogNear);
        material.SetShaderParameter("fog_far", _look.FogFar);
        material.SetShaderParameter("mist", _look.Mist);
        material.SetShaderParameter("mist_height", _look.MistHeight);
        foreach ((string name, Variant value) in values)
        {
            material.SetShaderParameter(name, value);
        }
        _materials.Add(material);
        return material;
    }

    private MeshInstance3D Place(Mesh mesh, Material material, Node? parent = null, bool shadow = true)
    {
        var instance = new MeshInstance3D
        {
            Mesh = mesh,
            MaterialOverride = material,
            CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        (parent ?? this).AddChild(instance);
        return instance;
    }

    private MultiMeshInstance3D? Plant(Mesh mesh, Material material, IReadOnlyList<Transform3D> places, bool shadow = true)
    {
        if (places.Count == 0)
        {
            return null;
        }
        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = places.Count };
        for (int i = 0; i < places.Count; i++)
        {
            multi.SetInstanceTransform(i, places[i]);
        }
        var instance = new MultiMeshInstance3D
        {
            Multimesh = multi,
            MaterialOverride = material,
            CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(instance);
        return instance;
    }

    private void BuildSky()
    {
        _skyMaterial = Paint("launch_sky",
            ("zenith", new Color(_look.Zenith)), ("middle", new Color(_look.Middle)), ("horizon", new Color(_look.Horizon)),
            ("cloud_light", new Color(_look.CloudLight)), ("cloud_dark", new Color(_look.CloudDark)), ("clouds", _look.Clouds),
            ("sun_dir", _look.Sun), ("sun_color", new Color(_look.SunColor)), ("sun_size", _look.SunSize),
            ("moon", _look.Moon ? 1f : 0f), ("stars", _look.Stars));
        _sky = Place(new SphereMesh { Radius = 300f, Height = 600f, RadialSegments = 32, Rings = 16 }, _skyMaterial, shadow: false);
    }

    private void BuildShip(string modelPath)
    {
        _ship = new Node3D();
        AddChild(_ship);
        Node model = GD.Load<PackedScene>(modelPath).Instantiate();
        Mesh mesh = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First().Mesh;
        model.Free();
        _hull = Paint("launch_mesh", ("row_scale", 17f), ("grain", 0f), ("mist", 0f));
        Place(mesh, _hull, _ship);

        // 後ろの3つの噴射口と、離陸用の下向きの4つ（1ドット = 1/30）
        foreach ((float x, float radius, float length) in new[] { (-2.13f, 0.24f, 1.9f), (2.13f, 0.24f, 1.9f), (0f, 0.36f, 2.6f) })
        {
            AddFlame(new Vector3(x, -0.05f, x == 0f ? 3.2f : 2.62f), radius, length, down: false);
        }
        foreach (float x in new[] { -1.27f, 1.27f })
        {
            foreach (float z in new[] { -1.73f, 1.73f })
            {
                AddFlame(new Vector3(x, -0.6f, z), 0.2f, 1.1f, down: true);
            }
        }
        _glow = new OmniLight3D { LightColor = new Color("ff9c48"), OmniRange = 11f, Position = new Vector3(0f, -1.2f, 2.6f) };
        _ship.AddChild(_glow);
    }

    private void AddFlame(Vector3 position, float radius, float length, bool down)
    {
        var material = new ShaderMaterial { Shader = Load("launch_flame") };
        MeshInstance3D flame = Place(LaunchTerrain.BuildFlame(radius), material, _ship, shadow: false);
        flame.Position = position;
        // 円すいは下向きに作ってあるので、後ろの噴射は寝かせる
        flame.Basis = (down ? Basis.Identity : new Basis(Vector3.Right, -Mathf.Pi / 2f)) * Basis.FromScale(new Vector3(1f, length, 1f));
        _flames.Add((material, down));
    }

    private void BuildLand(LaunchScene scene, Random random)
    {
        float middle = scene switch
        {
            LaunchScene.WastelandLava => 20f,
            LaunchScene.ForestMist => 4f,
            _ when _site is not null => 10f,
            _ => -28f,
        };
        float runway = scene == LaunchScene.PlateauNight ? 26f : 0f;
        if (_look.Land == LaunchLand.Ocean)
        {
            AddSea(420f, 0f, LaunchRow.SEA, new Vector3(0f, 0f, -60f));
            return;
        }

        using var terrain = new LaunchTerrain(_look.Land, middle, runway, _site is null ? (int)scene + 3 : 40 + (int)_site, strip: _site is not null);
        (float top, float side, float patch, float patches, float strata, float cracks) = _look.Land switch
        {
            LaunchLand.Plateau => (LaunchRow.SAND, LaunchRow.STRATA, LaunchRow.DUST, 0.36f, 1f, 0f),
            LaunchLand.Ruins => (LaunchRow.DUST, LaunchRow.ASH, LaunchRow.ASH, 0.5f, 0.3f, 0.3f),
            LaunchLand.Lava => (LaunchRow.BASALT, LaunchRow.BASALT, LaunchRow.ASH, 0.28f, 0.5f, 1f),
            _ => (LaunchRow.GRASS, LaunchRow.TRUNK, LaunchRow.LEAF, 0.45f, 0.4f, 0f),
        };
        _ground = Paint("launch_ground",
            ("row_top", top), ("row_side", side), ("row_patch", patch), ("patches", patches), ("strata", strata), ("cracks", _look.Land == LaunchLand.Lava ? cracks : 0f));
        Place(terrain.BuildGround(), _ground);

        ShaderMaterial props = Paint("launch_mesh");
        ShaderMaterial leaves = Paint("launch_mesh", ("sway", 0.02f), ("variety", 0.5f), ("grain", 1.3f), ("texel_scale", 7f));
        // 不時着の場所には発着場がなく、滑ってくる船とカメラの通り道を空ける
        bool wild = _site is not null;
        bool Open(float x, float z) => !wild || Mathf.Abs(x) > 6.5f && !(Mathf.Abs(x) < 13f && z is > -14f and < 13f) || z < -16f;
        if (wild && !_plan.IsCrash)
        {
            // 船を直しているクルー
            AddCrew(random, new Vector3[] { new(-3.5f, 0f, 3.6f), new(-4.1f, 0f, 1.2f), new(3.9f, 0f, 2.2f) }, working: true);
        }
        switch (_look.Land)
        {
            case LaunchLand.Plateau:
                if (!wild)
                {
                    Place(terrain.BuildPad(), props);
                }
                Plant(LaunchTerrain.BuildRock(1, LaunchRow.STRATA), props, terrain.Scatter(random, 5f, 60f, 0.3f, 1.5f,
                    (x, z, _) => Open(x, z) && Mathf.Sqrt(x * x + z * z) > 8f && (runway == 0f || Mathf.Abs(x) > 6f || z < -28f)));
                Plant(LaunchTerrain.BuildDeadTree(2), props, terrain.Scatter(random, 11f, 50f, 0.6f, 1f,
                    (x, z, y) => Open(x, z) && y > -4f && Mathf.Sqrt(x * x + z * z) > 8f && Mathf.Abs(x) > 6f));
                if (!wild)
                {
                    AddCrew(random, runway > 0f
                        ? new Vector3[] { new(-5.6f, 0f, -6f), new(-6.3f, 0f, -7f), new(6.6f, 0f, -11f) }
                        : new Vector3[] { new(3.4f, 0f, 5.6f), new(4.1f, 0f, 4.4f), new(-5.6f, 0f, 2.6f) });
                }
                break;
            case LaunchLand.Ruins:
            {
                if (!wild)
                {
                    Place(terrain.BuildPad(), props);
                }
                ShaderMaterial walls = Paint("launch_mesh", ("windows", 1f), ("grain", 0.8f), ("texel_scale", 5f));
                List<Transform3D> sites = terrain.Scatter(random, 9f, 56f, 0.8f, 1.15f, (x, z, _) => Open(x, z) && (!wild || Mathf.Abs(x) > 15f || z < -22f) && Mathf.Sqrt(x * x + z * z) > 11f && !(Mathf.Abs(x) < 14f && z is > 0f and < 24f)); // カメラの通り道は空ける
                for (int kind = 0; kind < 5; kind++)
                {
                    Plant(LaunchTerrain.BuildTower(kind + 20), walls, sites.Where((_, i) => i % 5 == kind).ToArray());
                }
                Plant(LaunchTerrain.BuildRock(5, LaunchRow.CONCRETE), props, terrain.Scatter(random, 3.4f, 40f, 0.2f, 0.8f, (x, z, _) => Open(x, z) && Mathf.Sqrt(x * x + z * z) > 6f && (wild || z < 2f || x > 2f)));
                if (!wild)
                {
                    AddCrew(random, new Vector3[] { new(-2.6f, 0f, 6.2f), new(-1.8f, 0f, 6.8f), new(5.6f, 0f, 2f) });
                }
                break;
            }
            case LaunchLand.Lava:
                Plant(LaunchTerrain.BuildRock(8, LaunchRow.BASALT), props, terrain.Scatter(random, 4.2f, 62f, 0.3f, 2.2f, (x, z, _) => Open(x, z) && Mathf.Abs(x) > 5f));
                Plant(LaunchTerrain.BuildDeadTree(4), props, terrain.Scatter(random, 9f, 50f, 0.7f, 1.3f, (x, z, y) => Open(x, z) && Mathf.Abs(x) > 5f && y < 6f));
                AddSmokeColumn(new Vector3(20f, 34f, 92f));
                break;
            default:
            {
                bool river = _look.Land == LaunchLand.River;
                bool Free(float x, float z, float y) => river
                    ? Mathf.Abs(x - LaunchTerrain.RiverX(z)) > 6.4f
                    : Open(x, z) && Mathf.Sqrt(x * x + z * z) > 7.4f;
                if (river)
                {
                    AddSea(170f, -0.2f, LaunchRow.TEAL, new Vector3(0f, 0f, middle));
                    _sea!.SetShaderParameter("swell_height", 0.2f);
                }
                else
                {
                    if (!wild)
                    {
                        Place(terrain.BuildPad(), props);
                        AddCrew(random, new Vector3[] { new(-5.2f, 0f, 2.6f), new(5.4f, 0f, 1.4f) });
                    }
                    AddBirds(random);
                }
                List<Transform3D> spots = terrain.Scatter(random, 3f, 64f, 0.85f, river ? 2f : 1.3f, Free);
                for (int kind = 0; kind < 4; kind++)
                {
                    // 川は針葉樹、樹海は広葉樹を多めにする
                    bool pine = river ? kind != 0 : kind == 0;
                    Plant(pine ? LaunchTerrain.BuildPine(kind) : LaunchTerrain.BuildBroadleaf(kind), leaves, spots.Where((_, i) => i % 4 == kind).ToArray());
                }
                Plant(LaunchTerrain.BuildRock(3, LaunchRow.ASH), props, terrain.Scatter(random, 4f, 40f, 0.3f, 1f, (x, z, _) => river
                    ? Mathf.Abs(x - LaunchTerrain.RiverX(z)) is > 3.4f and < 6.4f
                    : Open(x, z) && Mathf.Sqrt(x * x + z * z) is > 5.6f and < 9f));
                break;
            }
        }
    }

    private void AddSea(float size, float y, float row, Vector3 center)
    {
        _sea = Paint("launch_sea", ("row_sea", row), ("sun_dir", _look.Sun.Normalized()), ("texel_scale", 6f));
        MeshInstance3D sea = Place(new PlaneMesh { Size = new Vector2(size, size), SubdivideWidth = 160, SubdivideDepth = 160 }, _sea, shadow: false);
        sea.Position = center with { Y = y };
    }

    /// <summary>
    /// 見送るクルーや、船を直すクルー（戦闘画面と同じドット絵の板）
    /// </summary>
    private void AddCrew(Random random, IReadOnlyList<Vector3> places, bool working = false)
    {
        foreach (Vector3 place in places)
        {
            var sprite = new Sprite3D
            {
                Texture = GD.Load<Texture2D>($"res://assets/pixel/crew/{random.Next(11, 19)}.png"),
                Hframes = 6,
                Billboard = BaseMaterial3D.BillboardModeEnum.FixedY,
                AlphaCut = SpriteBase3D.AlphaCutMode.Discard,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
                PixelSize = 0.042f,
                Modulate = new Color(_look.Tint).Lerp(Colors.White, 0.35f),
                Position = place + Vector3.Up * 0.46f,
            };
            AddChild(sprite);
            _crew.Add((sprite, working || random.Next(2) != 0 ? 4 : 0, (float)random.NextDouble() * 2f));
        }
    }

    /// <summary>
    /// 点火に驚いて飛び立つ鳥
    /// </summary>
    private void AddBirds(Random random)
    {
        ShaderMaterial material = Paint("launch_mesh");
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        tool.SetUV(new Vector2(LaunchRow.HULL, 0f));
        tool.SetColor(new Color(0.8f, 0f, 0f));
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (Vector3 point in new Vector3[] { new(0f, 0f, -0.18f), new(0f, 0f, 0.18f), new(side * 0.55f, 0.35f, 0.1f) })
            {
                tool.AddVertex(point);
            }
        }
        ArrayMesh mesh = tool.Commit();
        for (int i = 0; i < 16; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.Tau;
            var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            MeshInstance3D bird = Place(mesh, material, shadow: false);
            _birds.Add((bird, way * 8f + Vector3.Up * (6f + (float)random.NextDouble() * 2f), way * (3.5f + 2f * (float)random.NextDouble()), i));
        }
    }

    // ---- 煙・しぶき・雲 ----

    private CpuParticles3D Puffs(ShaderMaterial material, int amount, float lifetime, float size, Action<CpuParticles3D> tune)
    {
        var particles = new CpuParticles3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * size },
            MaterialOverride = material,
            Amount = amount,
            Lifetime = lifetime,
            LocalCoords = false,
            Emitting = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // 船と一緒に大きく動くので、画面外の判定で消えないようにする
            ExtraCullMargin = 400f,
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.25f,
            ScaleAmountCurve = Curve((0f, 0.35f), (0.25f, 0.85f), (1f, 1f)),
            ColorRamp = Fade(),
        };
        tune(particles);
        AddChild(particles);
        return particles;
    }

    /// <summary>
    /// 赤 = 熱さ（出た直後だけ光る）、透明度 = 消え方
    /// </summary>
    private static Gradient Fade() => new()
    {
        Offsets = new[] { 0f, 0.18f, 0.6f, 1f },
        Colors = new[] { new Color(1f, 1f, 1f), new Color(0f, 1f, 1f), new Color(0f, 1f, 1f), new Color(0f, 1f, 1f, 0f) },
    };

    private static Curve Curve(params (float X, float Y)[] points)
    {
        var curve = new Curve();
        foreach ((float x, float y) in points)
        {
            curve.AddPoint(new Vector2(x, y));
        }
        return curve;
    }

    private ShaderMaterial PuffMaterial(float row, float glowRow = -1f, float minTone = 0f) => Paint("launch_puff",
        ("sheet", GD.Load<Texture2D>(ASSETS + "puff.png")), ("frames", 4f), ("row", row), ("glow_row", glowRow), ("min_tone", minTone));

    private void BuildParticles()
    {
        // 噴射で地面から巻き上がる煙（輪になって外へ走る）
        _dust = Puffs(PuffMaterial(_look.DustRow), 130, 1.3f, 1.05f, p =>
        {
            p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring;
            p.EmissionRingAxis = Vector3.Up;
            p.EmissionRingRadius = 2.6f;
            p.EmissionRingInnerRadius = 0.6f;
            p.EmissionRingHeight = 0.2f;
            p.Direction = Vector3.Up;
            p.Spread = 88f;
            p.InitialVelocityMin = 4f;
            p.InitialVelocityMax = 10f;
            p.Gravity = new Vector3(0f, 0.8f, 0f);
            p.DampingMin = 4f;
            p.DampingMax = 7f;
        });
        // 船が引く煙の尾
        _trail = Puffs(PuffMaterial(LaunchRow.SMOKE, LaunchRow.GLOW_ORANGE), 90, 1f, 0.8f, p =>
        {
            p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
            p.EmissionBoxExtents = new Vector3(1.9f, 0.1f, 0.2f);
            p.Direction = Vector3.Down;
            p.Spread = 25f;
            p.InitialVelocityMin = 0.5f;
            p.InitialVelocityMax = 2f;
            p.Gravity = Vector3.Zero;
        });
        if (_look.Land == LaunchLand.Ocean)
        {
            // 飛び出した瞬間の水柱
            _splash = Puffs(PuffMaterial(LaunchRow.CLOUD, minTone: 1f), 230, 2f, 0.95f, p =>
            {
                p.OneShot = true;
                p.Explosiveness = 0.82f;
                p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring;
                p.EmissionRingAxis = Vector3.Up;
                p.EmissionRingRadius = 2.8f;
                p.EmissionRingInnerRadius = 1.2f;
                p.EmissionRingHeight = 0.4f;
                p.Direction = Vector3.Up;
                p.Spread = 24f;
                p.InitialVelocityMin = 6f;
                p.InitialVelocityMax = 17f;
                p.Gravity = new Vector3(0f, -13f, 0f);
                p.Position = new Vector3(0f, 0f, 3f);
            });
        }
        if (_site is not null)
        {
            BuildWreckParticles();
        }
        if (_look.DriftRow >= 0f)
        {
            // 風に舞う砂・灰・火の粉・木の葉
            Puffs(PuffMaterial(_look.DriftRow, minTone: 2f), 130, 3.2f, 0.16f, p =>
            {
                p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
                p.EmissionBoxExtents = new Vector3(12f, 5f, 16f);
                p.Position = new Vector3(0f, 6f, _look.Land is LaunchLand.Lava or LaunchLand.River ? 8f : -2f);
                p.Direction = new Vector3(1f, _look.Land == LaunchLand.Lava ? 0.8f : -0.1f, 0.2f);
                p.Spread = 30f;
                p.InitialVelocityMin = 1.2f;
                p.InitialVelocityMax = 4f;
                p.Gravity = new Vector3(0f, _look.Land == LaunchLand.Forest ? 1.2f : -0.3f, 0f);
                p.ScaleAmountCurve = Curve((0f, 1f), (1f, 1f));
                p.LocalCoords = true;
                p.Preprocess = 3f;
                p.Emitting = true;
            });
        }
    }

    /// <summary>
    /// 壊れた船体から出る黒い煙と、直している火花
    /// </summary>
    private void BuildWreckParticles()
    {
        _smolder = Puffs(PuffMaterial(LaunchRow.BASALT, LaunchRow.GLOW_ORANGE), 110, 1.9f, 1.15f, p =>
        {
            p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere;
            p.EmissionSphereRadius = 0.5f;
            p.Direction = new Vector3(0.25f, 1f, 0.1f);
            p.Spread = 16f;
            p.InitialVelocityMin = 1.6f;
            p.InitialVelocityMax = 3.4f;
            p.Gravity = new Vector3(0.7f, 0.6f, 0f);
            // 出撃のムービーは、くすぶっているところから始まる
            p.Preprocess = _plan.IsCrash ? 0f : 2f;
        });
        if (_plan.IsCrash || _look.Land == LaunchLand.Ocean)
        {
            return;
        }
        _weld = Puffs(PuffMaterial(LaunchRow.GLOW_CYAN, minTone: 3f), 26, 0.45f, 0.13f, p =>
        {
            p.Direction = new Vector3(-0.6f, 1f, 0.4f);
            p.Spread = 60f;
            p.InitialVelocityMin = 2f;
            p.InitialVelocityMax = 4.5f;
            p.Gravity = new Vector3(0f, -9f, 0f);
            p.Position = new Vector3(-2.9f, 0.7f, 3f);
        });
    }

    /// <summary>
    /// 火口から立ちのぼる噴煙
    /// </summary>
    private void AddSmokeColumn(Vector3 position) =>
        Puffs(PuffMaterial(LaunchRow.BASALT, LaunchRow.GLOW_ORANGE), 90, 4f, 9f, p =>
        {
            p.EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere;
            p.EmissionSphereRadius = 4f;
            p.Direction = Vector3.Up;
            p.Spread = 14f;
            p.InitialVelocityMin = 8f;
            p.InitialVelocityMax = 15f;
            p.Gravity = new Vector3(2f, 0f, 0f);
            p.LocalCoords = true;
            p.Preprocess = 4f;
            p.Emitting = true;
            p.Position = position;
        });

    /// <summary>
    /// 上昇中に突き抜ける雲
    /// </summary>
    private void BuildClouds(Random random)
    {
        ShaderMaterial material = Paint("launch_puff", ("sheet", GD.Load<Texture2D>(ASSETS + "cloud.png")), ("frames", 3f), ("row", LaunchRow.CLOUD), ("near_cut", 15f));
        // 船の通り道の雲だけを厚くする。船に被らないよう、中心は空ける
        Vector3 from = _plan.Ship.At(_plan.IsCrash ? 2.3f : LaunchPlan.ASCENT_START);
        Vector3 to = _plan.Ship.At(_plan.IsCrash ? 0f : LaunchPlan.LAUNCH_DURATION);
        var places = new List<Transform3D>();
        for (int i = 0; i < 90; i++)
        {
            float t = 0.10f + 0.36f * i / 90f;
            Vector3 center = from.Lerp(to, t);
            float angle = (float)random.NextDouble() * Mathf.Tau;
            float distance = 6.5f + 20f * (float)random.NextDouble();
            float size = 6f + 7f * (float)random.NextDouble();
            places.Add(new Transform3D(Basis.FromScale(Vector3.One * size), center + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance)));
        }
        _clouds = Plant(new QuadMesh { Size = new Vector2(1.75f, 1f) }, material, places, shadow: false);
    }
}
