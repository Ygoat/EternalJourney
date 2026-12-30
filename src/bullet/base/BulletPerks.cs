namespace EternalJourney.Bullet.Base;

using Godot;

/// <summary>
/// 弾の特別な働き（どれも 0 なら何もしない。組み合わせてよい）
/// </summary>
[GlobalClass]
public partial class BulletPerks : Resource
{
    /// <summary>
    /// 特別な働きのない弾
    /// </summary>
    public static readonly BulletPerks None = new();

    [ExportGroup("状態異常")]
    /// <summary>
    /// 当たった敵をハッキングする確率
    /// </summary>
    [Export(PropertyHint.Range, "0,1")]
    public float HackChance { get; set; }

    /// <summary>
    /// 当たった敵を感電させる確率
    /// </summary>
    [Export(PropertyHint.Range, "0,1")]
    public float SparkChance { get; set; }

    [ExportGroup("命中したとき")]
    /// <summary>
    /// 稲妻が飛び移る敵の数
    /// </summary>
    [Export]
    public int ChainCount { get; set; }

    /// <summary>
    /// 稲妻が飛び移る距離（px）
    /// </summary>
    [Export]
    public float ChainRange { get; set; } = 170f;

    /// <summary>
    /// 弾の威力に対する、稲妻の威力の割合
    /// </summary>
    [Export]
    public float ChainDamageRate { get; set; } = 0.5f;

    /// <summary>
    /// 次の敵へ跳ね返る距離（px。0 なら跳ね返らない）
    /// </summary>
    [Export]
    public float RicochetRange { get; set; }

    /// <summary>
    /// 船の回復量
    /// </summary>
    [Export]
    public float LeechHeal { get; set; }

    [ExportGroup("飛んでいる間")]
    /// <summary>
    /// 飛んでいられる時間（秒。0 なら制限なし。爆発弾は時間が来ると爆発する）
    /// </summary>
    [Export]
    public float LifeSeconds { get; set; }

    /// <summary>
    /// 周りを焼く間隔（秒。0 なら焼かない）
    /// </summary>
    [Export]
    public float PulseInterval { get; set; }

    /// <summary>
    /// 周りを焼く範囲の半径（px）
    /// </summary>
    [Export]
    public float PulseRadius { get; set; } = 60f;

    /// <summary>
    /// 弾の威力に対する、周りを焼く威力の割合
    /// </summary>
    [Export]
    public float PulseDamageRate { get; set; } = 0.5f;

    [ExportGroup("爆発したとき")]
    /// <summary>
    /// まわりに広がる小さな爆発の数
    /// </summary>
    [Export]
    public int ClusterCount { get; set; }

    /// <summary>
    /// 元の爆発の中心から、小さな爆発までの距離（px）
    /// </summary>
    [Export]
    public float ClusterDistance { get; set; } = 85f;

    /// <summary>
    /// 小さな爆発の半径（px）
    /// </summary>
    [Export]
    public float ClusterRadius { get; set; } = 60f;

    /// <summary>
    /// 弾の威力に対する、小さな爆発の威力の割合
    /// </summary>
    [Export]
    public float ClusterDamageRate { get; set; } = 0.5f;
}
