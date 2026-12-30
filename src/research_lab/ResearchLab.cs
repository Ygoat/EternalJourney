namespace EternalJourney.ResearchLab;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.ResearchLab.State;
using Godot;

/// <summary>
/// 研究室インターフェース
/// </summary>
public interface IResearchLab : INode2D
{
    /// <summary>
    /// 研究室をタップした時と同じ処理を行う（入力・テスト用）
    /// </summary>
    void Press();
}

/// <summary>
/// 研究室クラス（船の中央に置き、タップでスクラップを消費して研究を始める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ResearchLab : Node2D, IResearchLab
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 研究室ロジック
    /// </summary>
    public IResearchLabLogic ResearchLabLogic { get; set; } = default!;

    /// <summary>
    /// 研究室ロジックバインド
    /// </summary>
    public LogicBlock.Binding ResearchLabBinding { get; set; } = default!;

    /// <summary>
    /// 描画中の色
    /// </summary>
    private Color _drawColor;
    #endregion State

    #region Exports
    /// <summary>
    /// 研究室の輪の画像（未設定なら線で描く）
    /// </summary>
    [Export]
    public Texture2D? RingTexture { get; set; }

    /// <summary>
    /// タップ判定・描画の半径（px）
    /// </summary>
    [Export]
    public float Radius { get; set; } = 48f;

    /// <summary>
    /// 研究できる時の色
    /// </summary>
    [Export]
    public Color AvailableColor { get; set; } = new Color(0.3f, 1f, 0.7f, 0.9f);

    /// <summary>
    /// スクラップが足りない時の色
    /// </summary>
    [Export]
    public Color UnavailableColor { get; set; } = new Color(0.4f, 0.4f, 0.4f, 0.6f);

    /// <summary>
    /// 研究室の名前（必要なスクラップは数字で出さず、円周のゲージで表す）
    /// </summary>
    [Export]
    public string Caption { get; set; } = "LAB";

    /// <summary>
    /// 文字サイズ
    /// </summary>
    [Export]
    public int FontSize { get; set; } = 26;

    /// <summary>
    /// 溜まり具合の変化が見た目に追いつくまでの時間（秒）
    /// </summary>
    [Export]
    public float ChargeFade { get; set; } = 0.35f;

    /// <summary>
    /// コアが船体を照らす明るさ（溜まる途中の最大）
    /// </summary>
    [Export]
    public float ChargingLight { get; set; } = 0.35f;

    /// <summary>
    /// コアが船体を照らす明るさ（研究できるとき）
    /// </summary>
    [Export]
    public float ReadyLight { get; set; } = 1.3f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// プラズマと円周のゲージの絵（シェーダーで描く）
    /// </summary>
    [Node]
    public ColorRect Plasma { get; set; } = default!;

    /// <summary>
    /// 船体を照らす光
    /// </summary>
    [Node]
    public PointLight2D CoreLight { get; set; } = default!;
    #endregion Nodes

    private Tween? _chargeTween;

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    public void Setup()
    {
        ResearchLabLogic = new ResearchLabLogic();
        ResearchLabBinding = ResearchLabLogic.Bind();
        _drawColor = UnavailableColor;
    }

    public void OnResolved()
    {
        ResearchLabLogic.Set(BattleRepo);
        ResearchLabBinding
            .OnOutput((in ResearchLabLogic.Output.AvailabilityChanged output) =>
            {
                _drawColor = output.CanResearch ? AvailableColor : UnavailableColor;
                QueueRedraw();
                ShowCharge(output.Charge, output.CanResearch);
            })
            .OnOutput((in ResearchLabLogic.Output.Charged _) =>
            {
                SparkBurst.Spawn(this, GlobalPosition, new Color(0.6f, 1f, 1f),
                    count: 16, speed: 280f, lifetime: 0.45f, width: 2f, flashRadius: 40f);
            });
        ResearchLabLogic.Start<ResearchLabState.Watching>();
    }

    /// <summary>
    /// プラズマ・円周のゲージ・光の強さを、溜まり具合に合わせてなめらかに変える
    /// </summary>
    private void ShowCharge(float charge, bool ready)
    {
        _chargeTween?.Kill();
        _chargeTween = CreateTween().SetParallel();
        _chargeTween.TweenProperty(Plasma.Material, "shader_parameter/charge", charge, ChargeFade);
        _chargeTween.TweenProperty(Plasma.Material, "shader_parameter/ready", ready ? 1f : 0f, ChargeFade);
        _chargeTween.TweenProperty(CoreLight, "energy", ready ? ReadyLight : ChargingLight * charge, ChargeFade);
    }

    public override void _Input(InputEvent @event)
    {
        // UIの下に置かれるため、GUIより先に届く _Input で円内のタップを判定する
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            && GetLocalMousePosition().Length() <= Radius)
        {
            Press();
        }
    }

    public void Press() => ResearchLabLogic.Input(new ResearchLabLogic.Input.Pressed());

    public override void _Draw()
    {
        if (RingTexture != null)
        {
            // 輪の画像は 1ドット = 1px で描かれているので、ドットの大きさだけ拡大する
            Vector2 size = RingTexture.GetSize() * PixelFx.DOT;
            DrawTextureRect(RingTexture, new Rect2(-size / 2f, size), false, _drawColor);
        }
        else
        {
            DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 48, _drawColor, 3f);
        }
        // 文字は白＋縁取りで、背景の船に埋もれないようにする（研究可否は輪の色で示す）
        Font font = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
        var textPos = new Vector2(-Radius, FontSize / 2f - 2f);
        DrawStringOutline(font, textPos, Caption, HorizontalAlignment.Center, Radius * 2f, FontSize, 8, new Color(0f, 0f, 0f, 0.9f));
        DrawString(font, textPos, Caption, HorizontalAlignment.Center, Radius * 2f, FontSize, Colors.White);
    }

    public void OnExitTree()
    {
        ResearchLabBinding.Dispose();
        ((System.IDisposable)ResearchLabLogic).Dispose();
    }
}
