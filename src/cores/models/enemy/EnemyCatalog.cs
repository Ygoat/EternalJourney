namespace EternalJourney.Cores.Models.Enemy;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 雑魚1種類の紹介（図鑑に載せる）
/// </summary>
/// <param name="Kind">種類</param>
/// <param name="Name">名前</param>
/// <param name="Trait">動きの特徴を表す短い言葉</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">絵</param>
public sealed record EnemyInfo(EnemyKind Kind, string Name, string Trait, string Description, string IconPath);

/// <summary>
/// ボス1種類の紹介（図鑑に載せる。名前と居場所は StageCatalog が持つ）
/// </summary>
/// <param name="Kind">種類</param>
/// <param name="Trait">戦い方を表す短い言葉</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">絵</param>
public sealed record BossInfo(BossKind Kind, string Trait, string Description, string IconPath);

/// <summary>
/// 敵の紹介のマスタ（強さや出現のルールは EnemyWave が持つ）
/// </summary>
public static class EnemyCatalog
{
    /// <summary>
    /// すべての雑魚（出始める順）
    /// </summary>
    public static readonly IReadOnlyList<EnemyInfo> All = new EnemyInfo[]
    {
        new(EnemyKind.Normal, "斥候機", "直進", "まっすぐ近づきながら撃ってくる。数の多い、敵の基本の機体", IconOf("normal")),
        new(EnemyKind.SineWave, "蛇行機", "蛇行", "左右に揺れながら進む。弾が当たりにくい", IconOf("sine")),
        new(EnemyKind.StopAndGo, "待伏機", "停止と前進", "止まっては進むを繰り返し、間合いをずらしてくる", IconOf("stopgo")),
        new(EnemyKind.Swarm, "群体機", "群れ", "小型機の群れ。1機は脆いが、固まって押し寄せる。爆発でまとめて倒せる", IconOf("swarm")),
        new(EnemyKind.Homing, "追尾機", "追尾", "船を追って向きを変え続ける", IconOf("homing")),
        new(EnemyKind.Kamikaze, "突撃機", "体当たり", "撃たずに加速し、ぶつかって自爆する。近づく前に落としたい", IconOf("kamikaze")),
        new(EnemyKind.Orbit, "周回機", "周回", "船のまわりを回りながら撃つ", IconOf("orbit")),
        new(EnemyKind.Column, "隊列機", "縦列", "4機で旋回し、横一列に並んでビームを放つ", IconOf("column")),
        new(EnemyKind.Heavy, "重装機", "重装", "厚い装甲と複数の砲を持つ。倒すと大爆発を起こし、まわりを巻き込む", IconOf("heavy")),
    };

    /// <summary>
    /// すべてのボス（ステージの順）
    /// </summary>
    public static readonly IReadOnlyList<BossInfo> Bosses = new BossInfo[]
    {
        new(BossKind.Flagship, "砲撃", "4門の砲で撃ち続ける", IconOf("boss")),
        new(BossKind.Barrage, "弾幕", "回りながら輪状に弾をばらまく。撃ち終えた後に隙ができる", IconOf("barrage")),
        new(BossKind.Summoner, "召喚", "味方を次々に呼び寄せる。呼んでいる間は無防備になる", IconOf("summoner")),
        new(BossKind.Citadel, "部位破壊", "左右の砲台を壊すまで、本体にはほとんど攻撃が通らない", IconOf("citadel")),
    };

    public static BossInfo Get(BossKind kind) => Bosses.First(boss => boss.Kind == kind);

    private static string IconOf(string name) => $"res://assets/pixel/ui/enemy_{name}.png";
}
