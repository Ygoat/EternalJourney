namespace EternalJourney.Enemy.Base;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Common.Effects;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 敵に掛かっている状態異常の見た目（頭上のアイコン・機体から散る粒・混乱中の輪）。渡された状態を描くだけの表示部品
/// </summary>
public partial class EnemyStatusVisual : Node2D
{
    private const string ICON_SHEET = "res://assets/pixel/fx/status_icons.png";

    private const string PARTICLE_TEXTURE = "res://assets/pixel/fx/spark.png";

    /// <summary>
    /// アイコン1つの元の大きさ（px）
    /// </summary>
    private const int ICON_SIZE = 16;

    /// <summary>
    /// 段階ごとのアイコンの大きさ（px）
    /// </summary>
    private static readonly float[] _iconSizes = { 0f, 18f, 24f, 30f };

    private const float ICON_GAP = 3f;

    private const int TEXT_SIZE = 18;

    /// <summary>
    /// 混乱中の輪の色（味方の弾と同じ系統）
    /// </summary>
    private static readonly Color _allyColor = new(0.35f, 0.85f, 1f, 0.9f);

    private static Texture2D? _icons;

    private IReadOnlyList<StatusBadge> _badges = Array.Empty<StatusBadge>();

    private bool _confused;

    private CpuParticles2D _particles = default!;

    /// <summary>
    /// 機体の半径（px。アイコンと輪の位置に使う）
    /// </summary>
    public float BodyRadius { get; set; } = 28f;

    public override void _Ready()
    {
        // 敵の向きと色に左右されないよう、位置だけを合わせる
        TopLevel = true;
        ZIndex = 5;
        _icons ??= GD.Load<Texture2D>(ICON_SHEET);
        _particles = new CpuParticles2D
        {
            Emitting = false,
            Amount = 10,
            Lifetime = 0.35f,
            Texture = GD.Load<Texture2D>(PARTICLE_TEXTURE),
            Material = PixelFx.Add,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = BodyRadius * 0.8f,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 20f,
            InitialVelocityMax = 60f,
            ScaleAmountMin = 0.02f,
            ScaleAmountMax = 0.05f,
        };
        AddChild(_particles);
        SetProcess(false);
        Visible = false;
    }

    /// <summary>
    /// 状態異常を表示する（何も掛かっていなければ隠す）
    /// </summary>
    public void Show(IReadOnlyList<StatusBadge> badges, bool confused)
    {
        _badges = badges;
        _confused = confused;
        // いちばん重い状態異常の色の粒を、Lv2 から散らす
        StatusBadge heaviest = badges.OrderByDescending(badge => badge.Level).FirstOrDefault();
        _particles.Emitting = heaviest.Level >= 2;
        if (heaviest.Level >= 2)
        {
            _particles.Color = EffectColors.Of(heaviest.Element);
        }
        Visible = badges.Count > 0 || confused;
        SetProcess(Visible);
        Follow();
        QueueRedraw();
    }

    public override void _Process(double delta) => Follow();

    private void Follow()
    {
        if (GetParent() is Node2D body)
        {
            GlobalPosition = body.GlobalPosition;
        }
    }

    public override void _Draw()
    {
        if (_confused)
        {
            DrawArc(Vector2.Zero, BodyRadius + 6f, 0f, Mathf.Tau, 32, _allyColor, 2.5f);
        }
        if (_badges.Count == 0)
        {
            return;
        }
        Font font = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
        float[] widths = _badges.Select(badge => Math.Max(
            _iconSizes[badge.Level], badge.Text.Length == 0 ? 0f : font.GetStringSize(badge.Text, fontSize: TEXT_SIZE).X)).ToArray();
        float x = -(widths.Sum() + ICON_GAP * (widths.Length - 1)) / 2f;
        float bottom = -BodyRadius - 10f;
        for (int i = 0; i < _badges.Count; i++)
        {
            StatusBadge badge = _badges[i];
            float size = _iconSizes[badge.Level];
            DrawTextureRectRegion(_icons!,
                new Rect2(x + (widths[i] - size) / 2f, bottom - size - (badge.Text.Length == 0 ? 0f : TEXT_SIZE), size, size),
                new Rect2((int)badge.Element * ICON_SIZE, 0f, ICON_SIZE, ICON_SIZE));
            if (badge.Text.Length > 0)
            {
                Vector2 at = new(x, bottom);
                DrawStringOutline(font, at, badge.Text, HorizontalAlignment.Center, widths[i], TEXT_SIZE, 6, Colors.Black);
                DrawString(font, at, badge.Text, HorizontalAlignment.Center, widths[i], TEXT_SIZE, EffectColors.Of(badge.Element));
            }
            x += widths[i] + ICON_GAP;
        }
    }
}
