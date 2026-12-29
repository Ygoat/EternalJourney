namespace EternalJourney.Navigator;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Godot;

/// <summary>
/// 指揮官用AIを映す通信モニターインターフェース
/// </summary>
public interface INavigatorScreen : ITextureRect
{
    /// <summary>
    /// 画面を点ける（中央の横線から上下に開く）
    /// </summary>
    void PowerOn();

    /// <summary>
    /// 映像を一瞬乱す（話し始めの合図）
    /// </summary>
    void Jolt();
}

/// <summary>
/// 指揮官用AIを映す通信モニター（選択画面の案内と、戦闘中の通信で使う）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class NavigatorScreen : TextureRect, INavigatorScreen
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 画面が開ききるまでの時間（秒）
    /// </summary>
    [Export]
    public float PowerTime { get; set; } = 0.35f;

    /// <summary>
    /// 映像の乱れが収まるまでの時間（秒）
    /// </summary>
    [Export]
    public float JoltTime { get; set; } = 0.4f;
    #endregion Exports

    private Tween? _powerTween;
    private Tween? _joltTween;

    /// <inheritdoc/>
    public void PowerOn() => Sweep(ref _powerTween, "power", 0f, 1f, PowerTime);

    /// <inheritdoc/>
    public void Jolt() => Sweep(ref _joltTween, "jolt", 1f, 0f, JoltTime);

    private void Sweep(ref Tween? tween, string parameter, float from, float to, float time)
    {
        string path = $"material:shader_parameter/{parameter}";
        tween?.Kill();
        tween = CreateTween();
        tween.TweenProperty(this, path, to, time).From(from).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }
}
