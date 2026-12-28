namespace EternalJourney.SpaceBackdrop;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Stages;
using Godot;

/// <summary>
/// 宇宙背景インターフェース
/// </summary>
public interface ISpaceBackdrop : IControl
{
}

/// <summary>
/// 3D の宇宙背景（星雲・惑星・漂うもの）。低い解像度で描いて拡大し、ドット絵の前景となじませる。
/// AppRepo で決まったステージに合わせて見た目を切り替える
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SpaceBackdrop : SubViewportContainer, ISpaceBackdrop
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 背景の見た目（StageId の順）
    /// </summary>
    [Export]
    public BackdropTheme[] Themes { get; set; } = Array.Empty<BackdropTheme>();

    /// <summary>
    /// 漂うものが流れる速さ（3D の単位/秒）
    /// </summary>
    [Export]
    public float DebrisSpeed { get; set; } = 0.35f;

    /// <summary>
    /// 惑星が流れる速さ（3D の単位/秒）
    /// </summary>
    [Export]
    public float PlanetSpeed { get; set; } = 0.02f;

    /// <summary>
    /// 切り替わりの片道の時間（秒）
    /// </summary>
    [Export]
    public float FadeDuration { get; set; } = 0.25f;

    /// <summary>
    /// 漂うものの材質
    /// </summary>
    [Export]
    public ShaderMaterial DebrisMaterial { get; set; } = default!;

    [Export]
    public ShaderMaterial NebulaMaterial { get; set; } = default!;

    [Export]
    public ShaderMaterial PlanetMaterial { get; set; } = default!;

    [Export]
    public Camera3D Camera { get; set; } = default!;

    [Export]
    public Node3D Planet { get; set; } = default!;

    [Export]
    public Node3D Debris { get; set; } = default!;
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>();
    #endregion Dependencies

    /// <summary>
    /// 漂うもの1つ分
    /// </summary>
    private struct Piece
    {
        public Vector3 Position;
        public Vector3 Axis;
        public float Angle;
        public float Spin;
        public float Scale;
    }

    private readonly MultiMesh[] _meshes = new MultiMesh[DebrisMesh.SHAPES];

    private AutoValue<StageId>.Binding? _binding;

    private Random _random = new(5);

    private Piece[] _pieces = Array.Empty<Piece>();

    private BackdropTheme? _theme;

    private Tween? _tween;

    public void OnReady() => SetProcess(true);

    public void OnResolved()
    {
        _binding = AppRepo.Stage.Bind();
        _binding.OnValue(stage => Show(Themes[(int)stage]));
    }

    public void OnProcess(double delta)
    {
        for (int i = 0; i < _pieces.Length; i++)
        {
            ref Piece piece = ref _pieces[i];
            piece.Position.Y -= DebrisSpeed * (float)delta;
            piece.Angle += piece.Spin * (float)delta;
            // 下に抜けたら上から入り直す
            float limit = HalfHeight(piece.Position.Z) + piece.Scale * 3f;
            if (piece.Position.Y < -limit)
            {
                piece.Position.Y = limit;
            }
            var basis = new Basis(piece.Axis, piece.Angle).Scaled(Vector3.One * piece.Scale);
            _meshes[i % DebrisMesh.SHAPES].SetInstanceTransform(i / DebrisMesh.SHAPES, new Transform3D(basis, piece.Position));
        }

        Planet.Position += Vector3.Down * PlanetSpeed * (float)delta;
        float bottom = HalfHeight(Planet.Position.Z) + 12f;
        if (_theme != null && Planet.Position.Y < -bottom)
        {
            Planet.Position = Planet.Position with { Y = Mathf.Max(bottom, _theme.PlanetPosition.Y) };
        }
    }

    /// <summary>
    /// 見た目を切り替える（最初の1回はすぐに、以降は一度暗くしてから）
    /// </summary>
    private void Show(BackdropTheme theme)
    {
        if (_theme == theme)
        {
            return;
        }
        bool first = _theme == null;
        _tween?.Kill();
        if (first)
        {
            Apply(theme);
            return;
        }
        _tween = CreateTween().SetIgnoreTimeScale();
        _tween.TweenProperty(this, "modulate", Colors.Black, FadeDuration);
        _tween.TweenCallback(Callable.From(() => Apply(theme)));
        _tween.TweenProperty(this, "modulate", Colors.White, FadeDuration * 1.6f);
    }

    private void Apply(BackdropTheme theme)
    {
        _theme = theme;
        NebulaMaterial.SetShaderParameter("deep", theme.Deep);
        NebulaMaterial.SetShaderParameter("mid", theme.Mid);
        NebulaMaterial.SetShaderParameter("high", theme.High);
        NebulaMaterial.SetShaderParameter("hot", theme.Hot);
        NebulaMaterial.SetShaderParameter("density", theme.Density);

        Planet.Visible = theme.ShowPlanet;
        Planet.Position = theme.PlanetPosition;
        Planet.Scale = Vector3.One * theme.PlanetScale;
        for (int i = 0; i < theme.PlanetRamp.Length; i++)
        {
            PlanetMaterial.SetShaderParameter($"ramp{i}", theme.PlanetRamp[i]);
        }
        PlanetMaterial.SetShaderParameter("land", theme.Land);
        PlanetMaterial.SetShaderParameter("cloud", theme.Cloud);
        PlanetMaterial.SetShaderParameter("rim", theme.Rim);
        PlanetMaterial.SetShaderParameter("haze", theme.Haze);
        PlanetMaterial.SetShaderParameter("haze_color", theme.HazeColor);
        PlanetMaterial.SetShaderParameter("star", theme.IsStar ? 1f : 0f);

        for (int i = 0; i < theme.DebrisRamp.Length; i++)
        {
            DebrisMaterial.SetShaderParameter($"c{i}", theme.DebrisRamp[i]);
        }
        DebrisMaterial.SetShaderParameter("bumps", theme.Bumps);
        DebrisMaterial.SetShaderParameter("lamp", theme.Lamp);
        Scatter(theme);
    }

    /// <summary>
    /// 漂うものを並べ直す
    /// </summary>
    private void Scatter(BackdropTheme theme)
    {
        foreach (Godot.Node child in Debris.GetChildren())
        {
            child.QueueFree();
        }
        _random = new Random(5);
        _pieces = new Piece[theme.DebrisCount];
        for (int i = 0; i < _pieces.Length; i++)
        {
            _pieces[i] = CreatePiece(theme, i < theme.NearDebrisCount, i);
        }
        for (int shape = 0; shape < DebrisMesh.SHAPES; shape++)
        {
            _meshes[shape] = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = DebrisMesh.Create(theme.Debris, shape),
                InstanceCount = (theme.DebrisCount + DebrisMesh.SHAPES - 1 - shape) / DebrisMesh.SHAPES,
            };
            Debris.AddChild(new MultiMeshInstance3D { Multimesh = _meshes[shape], MaterialOverride = DebrisMaterial });
        }
    }

    /// <summary>
    /// その奥行きで画面に入る高さの半分
    /// </summary>
    private float HalfHeight(float z) => (Camera.Position.Z - z) * Mathf.Tan(Mathf.DegToRad(Camera.Fov) * 0.5f);

    private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();

    private Piece CreatePiece(BackdropTheme theme, bool isNear, int index)
    {
        float z = isNear ? Range(4.2f, 5.6f) : Range(-26f, 2f);
        float halfHeight = HalfHeight(z);
        float halfWidth = halfHeight * 9f / 16f;
        float side = index % 2 == 0 ? 1f : -1f;
        bool fixedInPlace = theme.Debris == DebrisKind.Structure;
        // 手前のものと構造物は画面の端に寄せ、戦闘の邪魔をしない
        float x = isNear
            ? side * halfWidth * Range(0.8f, 1.05f)
            : fixedInPlace
                ? side * halfWidth * Range(0.55f, 1.15f)
                : Range(-1.15f, 1.15f) * halfWidth;
        return new Piece
        {
            Position = new Vector3(x, Range(-1f, 1f) * halfHeight, z),
            // 構造物は組み上がったもの。回さず、少しだけ傾ける
            Axis = fixedInPlace
                ? Vector3.Up
                : new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(0.2f, 1f)).Normalized(),
            Angle = fixedInPlace ? Range(-0.7f, 0.7f) : Range(0f, Mathf.Tau),
            Spin = fixedInPlace ? 0f : Range(0.08f, 0.45f),
            Scale = (isNear ? Range(0.22f, 0.42f) : Range(0.10f, 0.42f)) * theme.DebrisScale,
        };
    }

    public void OnExitTree() => _binding?.Dispose();
}
