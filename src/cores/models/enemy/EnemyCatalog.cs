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
/// ボス1種類の紹介（図鑑に載せる。居場所は StageCatalog が持つ）
/// </summary>
/// <param name="Kind">種類</param>
/// <param name="Name">名前</param>
/// <param name="Trait">戦い方を表す短い言葉</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">絵</param>
public sealed record BossInfo(BossKind Kind, string Name, string Trait, string Description, string IconPath);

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
        new(EnemyKind.Squad, "編隊機", "編隊", "5機で隊を組み、くさび形や横一列に形を変えながら船の前を飛び回る", IconOf("squad")),
        new(EnemyKind.Orbit, "周回機", "周回", "船のまわりを回りながら撃つ", IconOf("orbit")),
        new(EnemyKind.Leech, "吸着機", "吸着", "船体に取り付いて、傷つけながら SP を吸い取る。撃ち落とすまで離れない", IconOf("leech")),
        new(EnemyKind.Splitter, "分裂機", "分裂", "倒すと3つの分裂体に分かれる。範囲の広い武器でまとめて片付けたい", IconOf("splitter")),
        new(EnemyKind.Fragment, "分裂体", "破片", "分裂機のかけら。弾け飛んだあと、船へまっすぐ突っ込んでくる", IconOf("fragment")),
        new(EnemyKind.Column, "隊列機", "縦列", "4機で旋回し、横一列に並んでビームを放つ", IconOf("column")),
        new(EnemyKind.Guardian, "盾持ち機", "盾", "大きな盾で、武器の狙いを自分に引きつける。耐久が半分を切ると盾が割れる", IconOf("guardian")),
        new(EnemyKind.Lancer, "光線砲機", "溜め撃ち", "離れた場所で力を溜め、強力なレーザーを放つ。溜めている間に落としたい", IconOf("lancer")),
        new(EnemyKind.Runner, "疾走機", "疾走", "速いジグザグで走り続ける。動くほど傷つく「崩壊」がよく効く", IconOf("runner")),
        new(EnemyKind.Spiral, "渦巻機", "旋回", "船のまわりを大きく回りながら近づく。長く動くので「崩壊」がよく効く", IconOf("spiral")),
        new(EnemyKind.Gatler, "速射機", "連射", "厚い装甲で居座り、弾をばらまき続ける。撃つたびに傷つく「延焼」がよく効く", IconOf("gatler")),
        new(EnemyKind.Battery, "砲列機", "一斉射撃", "並べた4門の砲で撃つ、装甲の厚い機体。撃つ数が多く「延焼」がよく効く", IconOf("battery")),
        new(EnemyKind.Regenerator, "再生機", "再生", "傷が直り続け、少しずつ削っても倒せない。一撃で砕く「粉砕」がよく効く", IconOf("regenerator")),
        new(EnemyKind.Bulwark, "重殻機", "重殻", "とても耐久の高い殻に覆われている。最大HPの割合で砕く「粉砕」がよく効く", IconOf("bulwark")),
        new(EnemyKind.Heavy, "重装機", "重装", "厚い装甲と複数の砲を持つ。倒すと大爆発を起こし、まわりを巻き込む", IconOf("heavy")),
    };

    /// <summary>
    /// すべてのボス
    /// </summary>
    public static readonly IReadOnlyList<BossInfo> Bosses = new BossInfo[]
    {
        new(BossKind.Flagship, "旗艦", "砲撃", "4門の砲で撃ち続ける", IconOf("boss")),
        new(BossKind.Barrage, "弾幕機", "弾幕", "回りながら輪状に弾をばらまく。撃ち終えた後に隙ができる", IconOf("barrage")),
        new(BossKind.Summoner, "母艦", "召喚", "味方を次々に呼び寄せる。呼んでいる間は無防備になる", IconOf("summoner")),
        new(BossKind.Citadel, "要塞砲台", "部位破壊", "左右の砲台を壊すまで、本体にはほとんど攻撃が通らない", IconOf("citadel")),
        new(BossKind.Burner, "焼却艦", "火炎放射", "船のそばまで寄り、2門の火炎放射器で焼く。ナパーム弾も撃つ", IconOf("burner")),
        new(BossKind.Miner, "機雷敷設艦", "機雷", "機雷とクラスター弾をまきながら、船のまわりを移っていく", IconOf("miner")),
        new(BossKind.Prism, "光刃機", "薙ぎ払い", "2本のレーザーを交差させて薙ぎ払う。溜めの予告線が合図", IconOf("prism")),
        new(BossKind.Storm, "雷雲機", "雷撃", "船のまわりを回りながら、雷撃弾とプラズマ球を浴びせる", IconOf("storm")),
        new(BossKind.Reaper, "死神", "強襲", "残像を残して一気に背後へ回り、刃と狙撃弾で攻める。装甲は薄い", IconOf("reaper")),
        new(BossKind.Plague, "疫病艦", "毒霧", "広い毒霧と、追いかけてくるミサイルを使い分ける", IconOf("plague")),
        new(BossKind.Cannon, "主砲艦", "極太レーザー", "長く力を溜めて、極太のレーザーを放つ。溜めている間に畳みかけたい", IconOf("cannon")),
        new(BossKind.Emperor, "皇帝機", "全兵装", "火炎・レーザー・ミサイルをすべて積み、自在に動き回る最強の機体", IconOf("emperor")),
    };

    public static BossInfo Get(BossKind kind) => Bosses.First(boss => boss.Kind == kind);

    private static string IconOf(string name) => $"res://assets/pixel/ui/enemy_{name}.png";
}
