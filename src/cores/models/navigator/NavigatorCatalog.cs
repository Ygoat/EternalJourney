namespace EternalJourney.Cores.Models.Navigators;

using System.Collections.Generic;

/// <summary>
/// 戦闘中に指揮官用AIが話すきっかけ
/// </summary>
public enum NavigatorCue
{
    /// <summary>
    /// 船が戦場に着いた
    /// </summary>
    BattleStarted,

    /// <summary>
    /// ボスが近づいている
    /// </summary>
    BossWarning,

    /// <summary>
    /// 船の耐久が残り少ない
    /// </summary>
    HullLow,

    /// <summary>
    /// ボスを倒した
    /// </summary>
    BossDefeated,

    /// <summary>
    /// 貴重な研究カード（レジェンド・進化）を取った
    /// </summary>
    RareCard,

    /// <summary>
    /// SP スキルを発動した
    /// </summary>
    SpActivated,
}

/// <summary>
/// 指揮官用AIが案内する場面
/// </summary>
public enum NavigatorGuidance
{
    Stage,
    Skill,
    SpSkill,
    Weapon,
    Crew,

    /// <summary>
    /// リザルト: 今のコアで強化できる
    /// </summary>
    Upgrade,

    /// <summary>
    /// リザルト: 強化するにはコアが足りない
    /// </summary>
    SaveCores,
}

/// <summary>
/// 指揮官用AI（プレイヤーを「指揮官」と呼ぶ、このゲームの案内役）のマスタ
/// </summary>
public static class NavigatorCatalog
{
    /// <summary>
    /// 名前
    /// </summary>
    public const string NAME = "ポラリス";

    private static readonly Dictionary<NavigatorCue, string[]> _battleLines = new()
    {
        [NavigatorCue.BattleStarted] = new[]
        {
            "航行システム正常。\n行きましょう、指揮官。",
            "索敵を開始します。\n周囲はお任せを。",
            "出撃を確認。\nご武運を、指揮官。",
        },
        [NavigatorCue.BossWarning] = new[]
        {
            "大型の反応を確認。\n備えてください。",
            "来ます。\n……とても大きいです。",
            "ボス接近。\n切り札の準備はいいですか？",
        },
        [NavigatorCue.HullLow] = new[]
        {
            "損傷が危険域です。\n修理を急いで！",
            "まだ沈ませません。\n立て直しましょう。",
            "指揮官、船がもちません！",
        },
        [NavigatorCue.BossDefeated] = new[]
        {
            "目標の沈黙を確認。\nお見事です！",
            "やりましたね、指揮官。",
            "記録しました。\nすばらしい戦果です。",
        },
        [NavigatorCue.RareCard] = new[]
        {
            "貴重な研究成果です。\n活かしましょう。",
            "これは……流れが変わりますよ。",
            "いい引きです、指揮官。",
        },
        [NavigatorCue.SpActivated] = new[]
        {
            "切り札、起動します！",
            "出力最大。\n押し返しましょう！",
            "今です、指揮官！",
        },
    };

    private static readonly Dictionary<NavigatorGuidance, string[]> _guideLines = new()
    {
        [NavigatorGuidance.Stage] = new[]
        {
            "次の航路を選んでください、指揮官。\nどこへでもお供します。",
            "行き先を決めましょう。\n航路ごとに敵とボスが変わります。",
        },
        [NavigatorGuidance.Skill] = new[]
        {
            "持ち込むスキルを4つ選びましょう。\n「合う」は、今の武器に効く印です。",
            "役割の違うスキルを組み合わせるのが\nおすすめです。",
        },
        [NavigatorGuidance.SpSkill] = new[]
        {
            "ここぞという時の切り札です。\n1つ選んでください。",
            "エナジーコアを集めてSPが満ちると\n使えます。どれを託しますか？",
        },
        [NavigatorGuidance.Weapon] = new[]
        {
            "4つの銃座に武器を載せましょう。\n色枠の武器は、相性の良い相手です。",
            "燃やして凍らせれば「熱衝撃」です。\n違う属性を並べてみませんか？",
        },
        [NavigatorGuidance.Crew] = new[]
        {
            "乗せる仲間を選びましょう。\n指揮官役が1人、作業役が4人です。",
            "性格で動きが変わります。\n慎重な人ほど早めに修理しますよ。",
        },
        [NavigatorGuidance.Upgrade] = new[]
        {
            "コアが貯まりました。ハンガーに\n移動して、武装を強化しましょう。",
            "ハンガーに寄って武装を強化すれば、\n次はもっと先へ進めます。",
            "次の出撃の前にハンガーへ。\n今のコアで武装を強化できます。",
        },
        [NavigatorGuidance.SaveCores] = new[]
        {
            "コアが貯まったらハンガーへ。\n武装を強化してさらに先へ。",
            "あと少しで武装を強化できます。\nハンガーで値段を見ておきましょう。",
        },
    };

    /// <summary>
    /// 戦闘中のきっかけに合う言葉（どれを言うかは呼ぶ側が選ぶ）
    /// </summary>
    public static IReadOnlyList<string> Lines(NavigatorCue cue) => _battleLines[cue];

    /// <summary>
    /// 画面で案内する言葉（どれを言うかは呼ぶ側が選ぶ）
    /// </summary>
    public static IReadOnlyList<string> Lines(NavigatorGuidance guidance) => _guideLines[guidance];
}
