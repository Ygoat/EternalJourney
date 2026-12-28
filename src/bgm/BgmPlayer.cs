namespace EternalJourney.Bgm;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Audio;
using Godot;

/// <summary>
/// BGM 再生インターフェース
/// </summary>
public interface IBgmPlayer : INode
{
}

/// <summary>
/// AppRepo で決まった曲を流す。曲が変わったら、前の曲を下げながら次の曲を上げる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BgmPlayer : Node, IBgmPlayer
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// タイトル・選択画面の曲
    /// </summary>
    [Export]
    public AudioStream? TitleTrack { get; set; }

    /// <summary>
    /// 小惑星帯のバトルの曲
    /// </summary>
    [Export]
    public AudioStream? BattleTrack { get; set; }

    /// <summary>
    /// ボス戦の曲
    /// </summary>
    [Export]
    public AudioStream? BossTrack { get; set; }

    /// <summary>
    /// 星雲のバトルの曲
    /// </summary>
    [Export]
    public AudioStream? NebulaTrack { get; set; }

    /// <summary>
    /// 廃船の墓場のバトルの曲
    /// </summary>
    [Export]
    public AudioStream? GraveyardTrack { get; set; }

    /// <summary>
    /// 敵要塞のバトルの曲
    /// </summary>
    [Export]
    public AudioStream? FortressTrack { get; set; }

    /// <summary>
    /// 曲が切り替わる時間（秒）
    /// </summary>
    [Export]
    public float FadeDuration { get; set; } = 1.2f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 再生機（2つを交互に使って曲を重ねながら切り替える）
    /// </summary>
    [Node]
    public AudioStreamPlayer PlayerA { get; set; } = default!;

    [Node]
    public AudioStreamPlayer PlayerB { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>();
    #endregion Dependencies

    private AutoValue<BgmTrack>.Binding? _binding;

    private AudioStreamPlayer _current = default!;

    private Tween? _tween;

    /// <summary>
    /// 聞こえない大きさ（dB）
    /// </summary>
    private const float SILENT_DB = -50f;

    public void OnResolved()
    {
        _current = PlayerA;
        _binding = AppRepo.Bgm.Bind();
        _binding.OnValue(Play);
    }

    private void Play(BgmTrack track)
    {
        AudioStreamPlayer previous = _current;
        AudioStreamPlayer next = previous == PlayerA ? PlayerB : PlayerA;
        AudioStream? stream = StreamOf(track);
        _current = next;

        _tween?.Kill();
        // 撃破時のスロー演出で切り替わりが間延びしないよう、時間の速さは無視する
        _tween = CreateTween().SetParallel().SetIgnoreTimeScale();
        if (previous.Playing)
        {
            _tween.TweenProperty(previous, "volume_db", SILENT_DB, FadeDuration).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            _tween.TweenCallback(Callable.From(previous.Stop)).SetDelay(FadeDuration);
        }
        next.Stop();
        if (stream != null)
        {
            next.Stream = stream;
            next.VolumeDb = SILENT_DB;
            next.Play();
            _tween.TweenProperty(next, "volume_db", 0f, FadeDuration).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        }
        else
        {
            _tween.TweenInterval(FadeDuration);
        }
    }

    private AudioStream? StreamOf(BgmTrack track) => track switch
    {
        BgmTrack.Title => TitleTrack,
        BgmTrack.Battle => BattleTrack,
        BgmTrack.Boss => BossTrack,
        BgmTrack.Nebula => NebulaTrack,
        BgmTrack.Graveyard => GraveyardTrack,
        BgmTrack.Fortress => FortressTrack,
        _ => null,
    };

    public void OnExitTree() => _binding?.Dispose();
}
