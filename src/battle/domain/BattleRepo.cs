namespace EternalJourney.Battle.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Sync.Primitives;
using EternalJourney.Bullet.Base;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Repositories;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// バトルを一時停止させている理由（複数が重なっても、すべて解除されるまで止めておく）
/// </summary>
[Flags]
public enum PauseReason
{
    None = 0,

    /// <summary>
    /// 研究中
    /// </summary>
    Research = 1 << 0,

    /// <summary>
    /// メニューを開いている
    /// </summary>
    Menu = 1 << 1,
}

/// <summary>
/// バトルレポジトリクラス
/// </summary>
public interface IBattleRepo : IDisposable
{
    /// <summary>
    /// 戦っているステージ（敵の種類・強さ・ボス・曲が変わる）
    /// </summary>
    public StageDefinition Stage { get; }

    /// <summary>
    /// ステージを決める（バトルの始まる前に呼ぶ）
    /// </summary>
    public void SetStage(StageDefinition stage);

    /// <summary>
    /// 敵の増援の要求イベント
    /// </summary>
    public event Action<EnemyKind>? ReinforcementRequested;

    /// <summary>
    /// 敵の増援を要求する（ボスから。実際に出すのは敵の出現役）
    /// </summary>
    public void RequestReinforcement(EnemyKind kind);

    /// <summary>
    /// バトルが一時停止中か（理由が1つでも残っていれば true）
    /// </summary>
    public IAutoValue<bool> Paused { get; }

    /// <summary>
    /// 一時停止の理由を立てる／外す
    /// </summary>
    public void SetPaused(PauseReason reason, bool paused);

    /// <summary>
    /// 船のまわりに張っている盾の形
    /// </summary>
    public IAutoValue<ShieldForm> ShipShield { get; }

    /// <summary>
    /// 船の位置（まだ着いていなければ、着く予定の画面の中央）
    /// </summary>
    public Vector2 ShipPosition { get; }

    /// <summary>
    /// その場所での、敵と敵の弾の速さの倍率（スキルの「鈍化」。範囲の外では 1）
    /// </summary>
    public float SlowScaleAt(Vector2 position);

    /// <summary>
    /// 船が攻撃を受けたイベント（追加HPで受けたときも起こる）
    /// </summary>
    public event Action? ShipStruck;

    /// <summary>
    /// 船が攻撃を受けたことを通知する
    /// </summary>
    public void NotifyShipStruck();

    /// <summary>
    /// 追加HPを得る要求のイベント
    /// </summary>
    public event Action<float>? ShipShellRequested;

    /// <summary>
    /// 追加HP（HPより先に減り、しばらくすると消える）を得るよう要求する
    /// </summary>
    public void RequestShipShell(float amount);

    /// <summary>
    /// 追加HPの変化イベント（引数は今の量）
    /// </summary>
    public event Action<float>? ShipShellChanged;

    /// <summary>
    /// 追加HPの変化を通知する
    /// </summary>
    public void NotifyShipShellChanged(float amount);

    /// <summary>
    /// 船が撃墜されたか（沈んでいく演出が終わるとゲームオーバーになる）
    /// </summary>
    public IAutoValue<bool> ShipSunk { get; }

    /// <summary>
    /// 船が撃墜された：交戦を終え、以後は研究も SP も受け付けない
    /// </summary>
    public void SinkShip();

    /// <summary>
    /// 敵が船に体当たりして自爆したイベント（撃破扱いにはしない）
    /// </summary>
    public event Action<IBaseEnemy>? EnemyCrashed;

    /// <summary>
    /// 敵の体当たり自爆を通知する
    /// </summary>
    public void NotifyEnemyCrashed(IBaseEnemy enemy);

    /// <summary>
    /// 弾以外（ビーム・体当たり）による船へのダメージ要求イベント（敵の攻撃力）
    /// </summary>
    public event Action<float>? ShipDamageRequested;

    /// <summary>
    /// 弾以外の攻撃で船にダメージを与えるよう要求する（防御・敵の強化は船側で計算する）
    /// </summary>
    public void RequestShipDamage(float enemyAtk);

    /// <summary>
    /// 脅威レベル（経過時間で上がる。0 始まり）
    /// </summary>
    public IAutoValue<int> ThreatLevel { get; }

    /// <summary>
    /// 脅威レベルによる敵の攻撃力の倍率
    /// </summary>
    public float EnemyThreatAtkMultiplier { get; }

    /// <summary>
    /// 脅威レベルを更新する（攻撃力の倍率も合わせて変わる）
    /// </summary>
    public void SetThreatLevel(int level);

    /// <summary>
    /// ボス接近の警告イベント
    /// </summary>
    public event Action? BossWarning;

    /// <summary>
    /// ボス接近を警告する
    /// </summary>
    /// <param name="boss">来るボス</param>
    public void NotifyBossWarning(BossKind boss);

    /// <summary>
    /// 今のボス（警告が出たときに決まる）
    /// </summary>
    public BossKind CurrentBoss { get; }

    /// <summary>
    /// ボスの耐久の変化イベント（現在値・最大値）
    /// </summary>
    public event Action<float, float>? BossHpChanged;

    /// <summary>
    /// ボスの耐久の変化を通知する
    /// </summary>
    public void NotifyBossHpChanged(float current, float max);

    /// <summary>
    /// ボス撃破イベント
    /// </summary>
    public event Action? BossDefeated;

    /// <summary>
    /// ボスを倒した数
    /// </summary>
    public int BossDefeatedCount { get; }

    /// <summary>
    /// ボス撃破を通知する
    /// </summary>
    public void NotifyBossDefeated();

    /// <summary>
    /// メニューを開く要求イベント
    /// </summary>
    public event Action? MenuRequested;

    /// <summary>
    /// メニューを開くよう要求する（バトルUIのメニューボタンから）
    /// </summary>
    public void RequestMenu();

    /// <summary>
    /// 敵の状態異常（時間はバトルが進める）
    /// </summary>
    public StatusField Status { get; }

    /// <summary>
    /// 今掛かっている、時間で切れる効果（スキル・SPスキル）の合計
    /// </summary>
    public BattleBuff Buff { get; }

    /// <summary>
    /// 時間で切れる効果の変化イベント
    /// </summary>
    public event Action? BuffChanged;

    /// <summary>
    /// 時間で切れる効果を掛ける。同じ掛け元の効果は置き換わる（default を渡すと解除）
    /// </summary>
    /// <param name="source">掛け元の名前（スキルの種類など）</param>
    /// <param name="buff">効果</param>
    public void SetBuff(string source, BattleBuff buff);

    /// <summary>
    /// 装備中のスキルを、待ち時間に関係なく発動させるイベント（引数は続けて発動する回数）
    /// </summary>
    public event Action<int>? SkillsMobilized;

    /// <summary>
    /// 装備中のすべてのスキルを、待ち時間に関係なく発動させる
    /// </summary>
    public void MobilizeSkills(int runs);

    /// <summary>
    /// 船のまわりの援護（斉射・僚機など）を始めるイベント（引数はスキルの種類と長さ）
    /// </summary>
    public event Action<SkillType, float>? AssistStarted;

    /// <summary>
    /// 船のまわりの援護を始める
    /// </summary>
    public void StartAssist(SkillType type, float duration);

    /// <summary>
    /// スコア
    /// </summary>
    public IAutoValue<int> Score { get; }

    /// <summary>
    /// エネミー撃破数
    /// </summary>
    public IAutoValue<int> NumEnemyDestroyed { get; }

    /// <summary>
    /// スクラップ所持数（バトル中のみ保持）
    /// </summary>
    public IAutoValue<int> Scrap { get; }

    /// <summary>
    /// 次回の研究コスト（スクラップ）
    /// </summary>
    public IAutoValue<int> ResearchCost { get; }

    /// <summary>
    /// Auto モードか（スキル・SP・研究を自動で使う）
    /// </summary>
    public IAutoValue<bool> AutoMode { get; }

    /// <summary>
    /// Auto モードを切り替える
    /// </summary>
    public void SetAutoMode(bool enabled);

    /// <summary>
    /// 今効いている強化の合計（船の種類・恒久強化・研究カードと、スキルなどで一時的に掛かっているもの）
    /// </summary>
    public IAutoValue<ResearchBonus> Research { get; }

    /// <summary>
    /// 取得済みの研究カード一覧
    /// </summary>
    public IAutoValue<IReadOnlyList<AcquiredCard>> AcquiredCards { get; }

    /// <summary>
    /// 研究開始イベント
    /// </summary>
    public event Action? ResearchStarted;

    /// <summary>
    /// 強化の合計の変化イベント（AutoValue を購読しないプール運用ノード向け）
    /// </summary>
    public event Action? ResearchChanged;

    /// <summary>
    /// スクラップが足りれば消費して研究を開始する
    /// </summary>
    /// <returns>開始できたか</returns>
    public bool TryStartResearch();

    /// <summary>
    /// 研究 UI が閉じ、次の研究を受け付けられるようになったイベント
    /// </summary>
    public event Action? ResearchFinished;

    /// <summary>
    /// 研究 UI が閉じたことを通知する
    /// </summary>
    public void NotifyResearchFinished();

    /// <summary>
    /// 選択した研究カードの効果を適用する
    /// </summary>
    public void ApplyResearchCard(ResearchCard card);

    /// <summary>
    /// 船の減っているHP
    /// </summary>
    public float ShipMissingHp { get; }

    /// <summary>
    /// 0 以上 1 未満の乱数（会心・回避・状態異常の判定。テストで差し替える）
    /// </summary>
    public Func<double> Roll { get; set; }

    /// <summary>
    /// 会心が出たイベント
    /// </summary>
    public event Action<IBaseEnemy>? CriticalHit;

    /// <summary>
    /// 研究カードを選んだイベント
    /// </summary>
    public event Action<ResearchCard>? ResearchCardApplied;

    /// <summary>
    /// SPスキルのダメージ（研究効果込み）を計算する
    /// </summary>
    public float CalcSpSkillDamage(float baseDamage);

    /// <summary>
    /// 弾丸がヒットした際に呼び出されるイベント
    /// </summary>
    public event Action<IBaseBullet>? BulletHittingStarted;

    /// <summary>
    /// 弾丸がヒットし終わった際に呼び出されるイベント
    /// </summary>
    public event Action<IBaseBullet>? BulletHittingCompleted;

    /// <summary>
    /// 敵が破壊された際に呼び出されるイベント
    /// </summary>
    public event Action<IBaseEnemy> EnemyDestroyed;

    /// <summary>
    /// 弾丸が破壊された際に呼び出されるイベント
    /// </summary>
    public event Action<IBaseBullet> BulletDestroyed;

    /// <summary>
    /// 船HP変化イベント
    /// </summary>
    public event Action<float, float>? ShipHpChanged;

    /// <summary>
    /// ゲームオーバーイベント
    /// </summary>
    public event Action? GameOverOccurred;

    /// <summary>
    /// 船回復要求イベント
    /// </summary>
    public event Action<float>? ShipHealRequested;

    /// <summary>
    /// SPパーセント（0〜100）
    /// </summary>
    public float SpPercent { get; }

    /// <summary>
    /// SPパーセント変化イベント
    /// </summary>
    public event Action<float>? SpPercentChanged;

    /// <summary>
    /// SP発動イベント
    /// </summary>
    public event Action? SPActivated;

    /// <summary>
    /// SPを発動する（SP100%時のみ有効）
    /// </summary>
    public void ActivateSP();

    /// <summary>
    /// バトル開始イベント
    /// </summary>
    public event Action? BattleStarted;

    /// <summary>
    /// バトル開始を通知する
    /// </summary>
    public void NotifyBattleStarted();

    /// <summary>
    /// 船が画面の中央に着いたイベント
    /// </summary>
    public event Action? ShipArrived;

    /// <summary>
    /// 船が画面の中央に着いたことを通知する
    /// </summary>
    /// <param name="position">船の位置</param>
    public void NotifyShipArrived(Vector2 position);

    /// <summary>
    /// 敵との交戦が始まっているか（始まりの演出の間は false。敵の出現・戦闘時間・Auto のスキル発動はこれを待つ）
    /// </summary>
    public IAutoValue<bool> Engaged { get; }

    /// <summary>
    /// 敵との交戦を始める
    /// </summary>
    public void StartEngagement();

    /// <summary>
    /// スコアカウントアップ
    /// </summary>
    public void ScoreCountUp(int score);

    /// <summary>
    /// 今の1分間に、敵へ与えて積み上げたダメージ
    /// </summary>
    public float MinuteDamage { get; }

    /// <summary>
    /// 今の DPS（敵に与えた、1秒あたりのダメージ）
    /// </summary>
    public float Dps { get; }

    /// <summary>
    /// 1分間に与えた最大のダメージ
    /// </summary>
    public float MaxMinuteDamage { get; }

    /// <summary>
    /// 最大の DPS
    /// </summary>
    public float MaxDps { get; }

    /// <summary>
    /// ダメージを積み上げる時間を進める。戦闘時間の1分ごとに、積み上げたダメージに応じたスコアを加算し、0 に戻す
    /// </summary>
    public void AdvanceDamageMeter(float delta);

    /// <summary>
    /// 1分間のダメージのボーナススコアを加算したイベント
    /// </summary>
    public event Action<DamageBonus>? DamageBonusEarned;

    /// <summary>
    /// エネミー撃破数カウントアップ
    /// </summary>
    public void NumEnemyDestroyedCountUp();

    /// <summary>
    /// スクラップを加算する
    /// </summary>
    public void AddScrap(int amount);

    /// <summary>
    /// エナジーコアを回収して SP を溜める（研究の SP 獲得の強化が乗る）
    /// </summary>
    /// <param name="amount">溜まる SP（%）</param>
    public void AddEnergy(float amount);

    /// <summary>
    /// SP ゲージを奪われる（%）
    /// </summary>
    public void DrainEnergy(float amount);

    /// <summary>
    /// 敵の攻撃が船のシールドに当たった（引数は当たった位置。光線など、弾以外の攻撃）
    /// </summary>
    public event Action<Vector2>? ShieldStruck;

    /// <summary>
    /// 敵の攻撃が船のシールドに当たったことを伝える
    /// </summary>
    public void NotifyShieldStruck(Vector2 position);

    /// <summary>
    /// 敵が倒されたことをバトルに通知する
    /// </summary>
    public void OnEnemyDestroyed(IBaseEnemy baseEnemy);

    /// <summary>
    /// 弾丸が当たったことをバトルに通知する
    /// </summary>
    /// <param name="baseBullet"></param>
    public void StartBulletHitting(IBaseBullet baseBullet);

    /// <summary>
    /// 弾丸が破壊されたことをバトルに通知する
    /// </summary>
    public void OnBulletDestroyed(IBaseBullet baseBullet);

    /// <summary>
    /// 倒された敵の数をバトルに通知する
    /// </summary>
    /// <param name="numEnemyDestroyed"></param>
    public void SetNumEnemyDestroyed(int numEnemyDestroyed);

    /// <summary>
    /// 船HP変化をバトルUIに通知する
    /// </summary>
    public void NotifyShipHpChanged(float currentHp, float maxHp);

    /// <summary>
    /// ゲームオーバーを通知する
    /// </summary>
    public void NotifyGameOver();

    /// <summary>
    /// 船の武器が弾を撃ったイベント（引数は武器の種類。演出・効果音用）
    /// </summary>
    public event Action<WeaponType>? PlayerWeaponFired;

    /// <summary>
    /// 船の武器が弾を撃ったことを通知する
    /// </summary>
    public void NotifyPlayerWeaponFired(WeaponType type);

    /// <summary>
    /// 船の武器が照射を始めた・止めたイベント（引数は銃座番号・武器の種類・照射しているか。効果音用）
    /// </summary>
    public event Action<int, WeaponType, bool>? PlayerBeamChanged;

    /// <summary>
    /// 船の武器が照射を始めた・止めたことを通知する
    /// </summary>
    public void NotifyPlayerBeamChanged(int station, WeaponType type, bool active);

    /// <summary>
    /// 船回復を要求する
    /// </summary>
    /// <param name="amount">回復する量</param>
    /// <param name="overflowToShell">満タンで余った分を、追加HPにするか</param>
    public void RequestShipHeal(float amount, bool overflowToShell = false);

    /// <summary>
    /// クルーによる船体の修理を要求する（研究の回復強化は乗らない）
    /// </summary>
    public void RequestShipRepair(float amount);

    /// <summary>
    /// 敵耐久値減少処理
    /// </summary>
    public float ReduceEnemyDurability(
        float curDurability, float bulletAtk, float bulletDef, float enemyDef, DamageKind kind = DamageKind.Bullet);

    /// <summary>
    /// この試合で会ったもの・起こしたことの回数（図鑑の名前ごと）
    /// </summary>
    public IReadOnlyDictionary<string, int> Findings { get; }

    /// <summary>
    /// この試合で与えたダメージの内訳
    /// </summary>
    public DamageReport DamageReport { get; }

    /// <summary>
    /// 弾が敵に当たったときの、敵の残り耐久を計算する（防御・粉砕・受けるダメージの倍率を含む。状態異常も溜まる）
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, IBaseBullet bullet);

    /// <summary>
    /// 弾以外（レーザー・放射・爆発・SP）が敵に当たったときの、敵の残り耐久を計算する（状態異常も溜まる）
    /// </summary>
    /// <param name="enemy">当たった敵</param>
    /// <param name="atk">威力</param>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="source">当てた武器（敵の爆発・SP などは null）</param>
    public float HitEnemy(IBaseEnemy enemy, float atk, DamageKind kind, WeaponSource? source = null);

    /// <summary>
    /// 状態異常・掛け合わせによるダメージを受けたときの、敵の残り耐久を計算する（状態異常は溜まらない）
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, StatusDamage damage);

    /// <summary>
    /// 爆発の要求イベント（敵の撃破によらないもの）
    /// </summary>
    public event Action<BlastRequest>? BlastRequested;

    /// <summary>
    /// 爆発を要求する
    /// </summary>
    public void RequestBlast(BlastRequest request);

    /// <summary>
    /// 敵にダメージを与えたイベント（引数はダメージ量と種類。手ごたえの演出用）
    /// </summary>
    public event Action<float, DamageKind>? EnemyDamaged;

    /// <summary>
    /// 弾丸耐久値減少処理
    /// </summary>
    /// <param name="curDurability">現在耐久値</param>
    /// <param name="damage">ダメージ</param>
    /// <returns></returns>
    public float ReduceBulletDurability(float curDurability, float damage);
}

/// <summary>
/// バトルレポジトリクラス
/// </summary>
public class BattleRepo : IBattleRepo
{
    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public StageDefinition Stage { get; private set; } = StageCatalog.All[0];

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetStage(StageDefinition stage)
    {
        Stage = stage;
        SetThreatLevel(_threatLevel.Value);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<EnemyKind>? ReinforcementRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestReinforcement(EnemyKind kind) => ReinforcementRequested?.Invoke(kind);

    /// <summary>
    /// 会心の威力の倍率
    /// </summary>
    public const float CRIT_DAMAGE = 2f;

    /// <summary>
    /// 逆境の強化が働く、船のHPの割合
    /// </summary>
    public const float LAST_STAND_HP_RATIO = 0.5f;

    /// <summary>
    /// 状態異常の設定値
    /// </summary>
    private readonly StatusConfig _statusConfig = StatusConfigReader.Load();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public StatusField Status { get; }

    /// <summary>
    /// 掛け元ごとの、時間で切れる効果
    /// </summary>
    private readonly Dictionary<string, BattleBuff> _buffs = new();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public BattleBuff Buff { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BuffChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetBuff(string source, BattleBuff buff)
    {
        if (buff.IsActive)
        {
            _buffs[source] = buff;
        }
        else if (!_buffs.Remove(source))
        {
            return;
        }
        BattleBuff previous = Buff;
        Buff = _buffs.Values.Aggregate(default(BattleBuff), (total, next) => total + next);
        Status.Held = Buff.HoldsStatus;
        _shipShield.Value = Buff.Shield;
        if (Buff.Bonus != previous.Bonus)
        {
            UpdateResearch();
        }
        BuffChanged?.Invoke();
    }

    /// <summary>
    /// 船の種類・恒久強化・研究カードによる、試合の間ずっと続く強化
    /// </summary>
    private ResearchBonus _permanentBonus;

    /// <summary>
    /// 続く強化と、時間で切れる強化を合わせて公開し直す
    /// </summary>
    private void UpdateResearch()
    {
        _research.Value = _permanentBonus + Buff.Bonus;
        ResearchChanged?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<int>? SkillsMobilized;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void MobilizeSkills(int runs) => SkillsMobilized?.Invoke(runs);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<SkillType, float>? AssistStarted;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void StartAssist(SkillType type, float duration) => AssistStarted?.Invoke(type, duration);

    private float _spPercent = 0f;
    public float SpPercent => _spPercent;
    public event Action<float>? SpPercentChanged;
    public event Action? SPActivated;

    /// <summary>
    /// スコア
    /// </summary>
    public IAutoValue<int> Score => _score;

    private readonly AutoValue<int> _score;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<int> NumEnemyDestroyed => _numEnemyDestroyed;

    private readonly AutoValue<int> _numEnemyDestroyed;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<int> Scrap => _scrap;

    private readonly AutoValue<int> _scrap;

    /// <summary>
    /// 初回の研究コスト
    /// </summary>
    public const int INITIAL_RESEARCH_COST = 10;

    /// <summary>
    /// 研究1回ごとのコスト増加量
    /// </summary>
    public const int RESEARCH_COST_STEP = 12;

    /// <summary>
    /// 敵の弾が船に与えるダメージの基本倍率（バランス調整用。SPスキルのデバフとは別に掛かる）
    /// </summary>
    public const float ENEMY_BASE_ATK_MULTIPLIER = 0.44f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<int> ResearchCost => _researchCost;

    private readonly AutoValue<int> _researchCost = new(INITIAL_RESEARCH_COST);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<bool> AutoMode => _autoMode;

    private readonly AutoValue<bool> _autoMode = new(false);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<bool> Paused => _paused;

    private readonly AutoValue<bool> _paused = new(false);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<ShieldForm> ShipShield => _shipShield;

    private readonly AutoValue<ShieldForm> _shipShield = new(ShieldForm.None);

    /// <summary>
    /// 「鈍化」が効く、船からの距離（px）
    /// </summary>
    public const float SLOW_RADIUS = 280f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Vector2 ShipPosition { get; private set; } = new(357f, 637f);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float SlowScaleAt(Vector2 position) =>
        Buff.Slow > 0f && position.DistanceSquaredTo(ShipPosition) <= SLOW_RADIUS * SLOW_RADIUS ? 1f - Buff.Slow : 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? ShipStruck;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShipStruck() => ShipStruck?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float>? ShipShellRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestShipShell(float amount) => ShipShellRequested?.Invoke(amount);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float>? ShipShellChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShipShellChanged(float amount) => ShipShellChanged?.Invoke(amount);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<bool> ShipSunk => _shipSunk;

    private readonly AutoValue<bool> _shipSunk = new(false);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SinkShip()
    {
        _engaged.Value = false;
        _shipSunk.Value = true;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseEnemy>? EnemyCrashed;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyEnemyCrashed(IBaseEnemy enemy) => EnemyCrashed?.Invoke(enemy);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float>? ShipDamageRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestShipDamage(float enemyAtk) => ShipDamageRequested?.Invoke(enemyAtk);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<int> ThreatLevel => _threatLevel;

    private readonly AutoValue<int> _threatLevel = new(0);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float EnemyThreatAtkMultiplier { get; private set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetThreatLevel(int level)
    {
        EnemyThreatAtkMultiplier = EnemyWave.AtkMultiplier(level, Stage);
        _threatLevel.Value = level;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BossWarning;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public BossKind CurrentBoss { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBossWarning(BossKind boss)
    {
        CurrentBoss = boss;
        _tally.BossMet(boss);
        BossWarning?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float, float>? BossHpChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBossHpChanged(float current, float max) => BossHpChanged?.Invoke(current, max);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BossDefeated;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBossDefeated()
    {
        BossDefeatedCount++;
        _tally.BossDefeated(CurrentBoss);
        BossDefeated?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public int BossDefeatedCount { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? MenuRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestMenu() => MenuRequested?.Invoke();

    /// <summary>
    /// 立っている一時停止の理由
    /// </summary>
    private PauseReason _pauseReasons;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetPaused(PauseReason reason, bool paused)
    {
        _pauseReasons = paused ? _pauseReasons | reason : _pauseReasons & ~reason;
        _paused.Value = _pauseReasons != PauseReason.None;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetAutoMode(bool enabled) => _autoMode.Value = enabled;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<ResearchBonus> Research => _research;

    private readonly AutoValue<ResearchBonus> _research;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<IReadOnlyList<AcquiredCard>> AcquiredCards => _acquiredCards;

    private readonly AutoValue<IReadOnlyList<AcquiredCard>> _acquiredCards = new(Array.Empty<AcquiredCard>());

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? ResearchStarted;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? ResearchChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseBullet>? BulletHittingStarted;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseBullet>? BulletHittingCompleted;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseEnemy>? EnemyDestroyed;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseBullet>? BulletDestroyed;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float, float>? ShipHpChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? GameOverOccurred;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float>? ShipHealRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BattleStarted;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBattleStarted() => BattleStarted?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? ShipArrived;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShipArrived(Vector2 position)
    {
        ShipPosition = position;
        ShipArrived?.Invoke();
    }

    private readonly AutoValue<bool> _engaged = new(false);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<bool> Engaged => _engaged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void StartEngagement() => _engaged.Value = true;

    private bool _disposedValue;

    /// <summary>
    /// コンストラクタ
    /// </summary>
    /// <param name="startingBonus">試合の始めから掛かっている強化（恒久強化・船の種類）</param>
    public BattleRepo(ResearchBonus startingBonus = default)
    {
        _permanentBonus = startingBonus;
        _research = new AutoValue<ResearchBonus>(startingBonus);
        _numEnemyDestroyed = new AutoValue<int>(0);
        _score = new AutoValue<int>(0);
        _scrap = new AutoValue<int>(0);
        Status = CreateStatusField();
    }

    /// <summary>
    /// コンストラクタ
    /// </summary>
    internal BattleRepo(
      AutoValue<int> numEnemyDestroyed,
      AutoValue<int> score
    )
    {
        _research = new AutoValue<ResearchBonus>(default);
        _numEnemyDestroyed = numEnemyDestroyed;
        _score = score;
        _scrap = new AutoValue<int>(0);
        Status = CreateStatusField();
    }

    private StatusField CreateStatusField()
    {
        var field = new StatusField(_statusConfig, () => Roll());
        field.ReactionTriggered += (_, reaction, _) => _tally.ReactionTriggered(reaction);
        // 進化「腐食の連鎖」: 腐食した敵が倒れると、まわりの敵へ腐食が広がる
        field.Defeating += target =>
        {
            EvolutionStep step = _research.Value.StepOf(Evolution.Plague);
            if (step.Amount > 0)
            {
                field.Spread(target, StatusElement.Corrosion, step.Amount, step.Rate);
            }
        };
        return field;
    }

    /// <summary>
    /// <inheritdoc>
    /// </summary>
    public void ScoreCountUp(int score)
    {
        _score.Value = _score.Value + score;
    }

    private readonly DamageMeter _damageMeter = new();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float MinuteDamage => _damageMeter.Total;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float Dps => _damageMeter.Dps;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float MaxMinuteDamage => _damageMeter.MaxTotal;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float MaxDps => _damageMeter.MaxDps;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<DamageBonus>? DamageBonusEarned;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void AdvanceDamageMeter(float delta)
    {
        if (_damageMeter.Advance(delta) is DamageBonus bonus)
        {
            ScoreCountUp(bonus.Score);
            DamageBonusEarned?.Invoke(bonus);
        }
    }

    /// <summary>
    /// <inheritdoc>
    /// </summary>
    public void NumEnemyDestroyedCountUp()
    {
        _numEnemyDestroyed.Value = _numEnemyDestroyed.Value + 1;
    }

    /// <summary>
    /// スクラップ増量の、まだ足していない端数
    /// </summary>
    private float _scrapCarry;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void AddScrap(int amount)
    {
        // 増量の端数は次に持ち越す
        float gained = amount * (1f + _research.Value.ScrapGainRate) + _scrapCarry;
        int whole = (int)MathF.Floor(gained + 0.0001f);
        _scrapCarry = gained - whole;
        _scrap.Value = _scrap.Value + whole;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void AddEnergy(float amount)
    {
        float gained = amount * (1f + _research.Value.SpGainRate) * EnemyWave.SpGainMultiplier(ThreatLevel.Value);
        _spPercent = Math.Min(100f, _spPercent + gained);
        SpPercentChanged?.Invoke(_spPercent);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void DrainEnergy(float amount)
    {
        if (_spPercent <= 0f)
        {
            return;
        }
        _spPercent = Math.Max(0f, _spPercent - amount);
        SpPercentChanged?.Invoke(_spPercent);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<Vector2>? ShieldStruck;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShieldStruck(Vector2 position) => ShieldStruck?.Invoke(position);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <summary>
    /// 研究中か（研究開始からカード選択まで）
    /// </summary>
    private bool _researchInProgress;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? ResearchFinished;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyResearchFinished() => ResearchFinished?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool TryStartResearch()
    {
        int cost = _researchCost.Value;
        // 研究は同時に1つまで（カードを選ぶまで次の研究は始めない）
        if (_researchInProgress || _shipSunk.Value || _scrap.Value < cost)
        {
            return false;
        }
        _researchInProgress = true;
        _scrap.Value = _scrap.Value - cost;
        _researchCost.Value = cost + RESEARCH_COST_STEP;
        ResearchStarted?.Invoke();
        return true;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void ApplyResearchCard(ResearchCard card)
    {
        _researchInProgress = false;
        // 同じ種類・レアリティ・武器は回数を加算し、新しいリストとして公開する（AutoValue の変化検知のため）
        List<AcquiredCard> list = _acquiredCards.Value.ToList();
        int index = list.FindIndex(c => c.Type == card.Type && c.Rarity == card.Rarity && c.Weapon == card.Weapon);
        if (index >= 0)
        {
            list[index] = list[index] with { Count = list[index].Count + 1 };
        }
        else
        {
            list.Add(new AcquiredCard(card.Type, card.Rarity, 1, card.Weapon));
        }
        _acquiredCards.Value = list;
        _permanentBonus = _permanentBonus.Apply(card);
        UpdateResearch();
        ResearchCardApplied?.Invoke(card);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<ResearchCard>? ResearchCardApplied;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float CalcSpSkillDamage(float baseDamage) =>
        baseDamage * (1f + _research.Value.SpDamageRate);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void StartBulletHitting(IBaseBullet baseBullet)
    {
        BulletHittingStarted?.Invoke(baseBullet);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetNumEnemyDestroyed(int numEnemyDestroyed)
    {
        _numEnemyDestroyed.Value = numEnemyDestroyed;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void OnEnemyDestroyed(IBaseEnemy baseEnemy)
    {
        NumEnemyDestroyedCountUp();
        _tally.EnemyDestroyed(baseEnemy);
        // 部位が壊れただけなら、状態異常は本体に残る
        if (ReferenceEquals(baseEnemy.StatusHost, baseEnemy))
        {
            Status.Defeat(baseEnemy);
        }
        EnemyDestroyed?.Invoke(baseEnemy);
    }

    public void ActivateSP()
    {
        if (_spPercent < 100f || _shipSunk.Value) return;
        SPActivated?.Invoke();
        _spPercent = 0f;
        SpPercentChanged?.Invoke(_spPercent);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void OnBulletDestroyed(IBaseBullet baseBullet)
    {
        BulletDestroyed?.Invoke(baseBullet);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShipHpChanged(float currentHp, float maxHp)
    {
        ShipMissingHp = Math.Max(0f, maxHp - currentHp);
        _shipHpRatio = maxHp > 0f ? currentHp / maxHp : 1f;
        ShipHpChanged?.Invoke(currentHp, maxHp);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyGameOver()
    {
        GameOverOccurred?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<WeaponType>? PlayerWeaponFired;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyPlayerWeaponFired(WeaponType type) => PlayerWeaponFired?.Invoke(type);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<int, WeaponType, bool>? PlayerBeamChanged;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyPlayerBeamChanged(int station, WeaponType type, bool active) => PlayerBeamChanged?.Invoke(station, type, active);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestShipRepair(float amount) => ShipHealRequested?.Invoke(amount);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestShipHeal(float amount, bool overflowToShell = false)
    {
        // スキルによる回復だけがここを通るため、研究の回復強化を掛ける
        float healed = amount * (1f + _research.Value.HealRate);
        float overflow = healed - ShipMissingHp;
        ShipHealRequested?.Invoke(healed);
        if (overflowToShell && overflow > 0f)
        {
            RequestShipShell(overflow);
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, IBaseBullet bullet)
    {
        float after = Hit(enemy, bullet.Status.Atk * bullet.DamageMultiplier, bullet.CollisionStrategy.DamageKind,
            bullet.Status.Def, bullet.Source, byPlayer: bullet.IsPlayerOwned);
        // 誤射・混乱中の敵の弾は、撃った敵の状態異常をうつす
        if (!bullet.IsPlayerOwned && bullet.Shooter is IBaseEnemy shooter)
        {
            Status.InfectByBullet(shooter.StatusHost, enemy.StatusHost, bullet.Payload);
        }
        return after;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, float atk, DamageKind kind, WeaponSource? source = null) =>
        Hit(enemy, atk, kind, 0f, source, byPlayer: kind != DamageKind.ChainBlast);

    /// <summary>
    /// 「吸命」で溜めた回復がこの量になったら、まとめて船を回復する（当たるたびに回復すると、表示が細かく揺れる）
    /// </summary>
    private const float DRAIN_FLUSH = 4f;

    /// <summary>
    /// 「吸命」でまだ回復していない量
    /// </summary>
    private float _drained;

    /// <summary>
    /// 与えたダメージの一部を、船の回復に回す
    /// </summary>
    /// <param name="dealt">実際に敵の耐久を減らした量</param>
    private void Drain(float dealt)
    {
        if (Buff.Drain <= 0f)
        {
            return;
        }
        _drained += dealt * Buff.Drain;
        if (_drained >= DRAIN_FLUSH)
        {
            RequestShipRepair(_drained);
            _drained = 0f;
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, StatusDamage damage)
    {
        float before = enemy.Status.CurrentDur;
        float halted = Status.DamageTakenScale(enemy.StatusHost);
        float scale = enemy.DamageTakenScale * halted;
        float after = damage.HpRate > 0f
            ? ReduceByHpRate(before, enemy.Status.MaxDur * damage.HpRate * scale)
            : ReduceEnemyDurability(before, damage.Amount * scale * SpecialMultiplier(enemy, canCrit: false),
                0f, damage.IgnoresDefence ? 0f : DefenceOf(enemy), DamageKind.Status);
        _damageMeter.Add(_tally.Damaged(damage, before, before - after, halted * damage.Boost));
        Drain(Math.Min(before, before - after));
        return after;
    }

    /// <summary>
    /// 最大 HP に対する割合で決まるダメージを引く（攻撃力も防御も影響しない）
    /// </summary>
    private float ReduceByHpRate(float curDurability, float damage)
    {
        EnemyDamaged?.Invoke(damage, DamageKind.Status);
        return curDurability - damage;
    }

    /// <summary>
    /// 会ったもの・起こしたことの数え役
    /// </summary>
    private readonly BattleTally _tally = new();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IReadOnlyDictionary<string, int> Findings => _tally.With(_acquiredCards.Value);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public DamageReport DamageReport => _tally.Report();

    /// <summary>
    /// 船の残りHPの割合
    /// </summary>
    private float _shipHpRatio = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Func<double> Roll { get; set; } = Random.Shared.NextDouble;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<IBaseEnemy>? CriticalHit;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float ShipMissingHp { get; private set; }

    /// <summary>
    /// ボス特効・逆境・会心による威力の倍率
    /// </summary>
    /// <param name="enemy">当たった敵</param>
    /// <param name="canCrit">会心が起きる攻撃か（敵どうしの誘爆と、状態異常のダメージでは起きない）</param>
    private float SpecialMultiplier(IBaseEnemy enemy, bool canCrit)
    {
        ResearchBonus bonus = _research.Value;
        float multiplier = enemy.IsBoss ? 1f + bonus.BossDamageRate : 1f;
        if (_shipHpRatio <= LAST_STAND_HP_RATIO)
        {
            multiplier *= 1f + bonus.LastStandRate;
        }
        if (canCrit && bonus.CritRate > 0f && Roll() < bonus.CritRate)
        {
            multiplier *= CRIT_DAMAGE;
            CriticalHit?.Invoke(enemy);
        }
        return multiplier;
    }

    /// <summary>
    /// 状態異常で下がった、今の防御
    /// </summary>
    private float DefenceOf(IBaseEnemy enemy) => enemy.Status.Def * (Status.Of(enemy.StatusHost)?.DefenceScale ?? 1f);

    /// <param name="enemy">当たった敵</param>
    /// <param name="atk">威力</param>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="pierce">防御を無視する値</param>
    /// <param name="source">当てた武器</param>
    /// <param name="byPlayer">船の攻撃か（敵どうしの攻撃では、状態異常は溜まらない）</param>
    private float Hit(IBaseEnemy enemy, float atk, DamageKind kind, float pierce, WeaponSource? source, bool byPlayer)
    {
        IStatusTarget host = enemy.StatusHost;
        // 威力のない攻撃（SP の凍結の波など）で、粉砕を使い切らない
        float shatter = byPlayer && atk > 0f ? Status.TakeShatter(host, source?.Slot) : 1f;
        // 粉砕と停止による上乗せ
        float reaction = shatter * Status.DamageTakenScale(host);
        float scale = reaction;
        if (byPlayer)
        {
            scale *= Status.ControlDamageScale(host) * PursuitMultiplier(host);
            // 砲台の強化は、スキルの攻撃や僚機には乗らない
            scale *= source is { BySkill: false } ? 1f + Buff.TurretAtk : 1f;
        }
        float before = enemy.Status.CurrentDur;
        float after = ReduceEnemyDurability(
            before, atk * enemy.DamageTakenScale * scale * SpecialMultiplier(enemy, canCrit: byPlayer), pierce, DefenceOf(enemy), kind);
        _damageMeter.Add(_tally.Damaged(kind, source, before, before - after, reaction));
        if (byPlayer)
        {
            Drain(Math.Min(before, before - after));
            StatusHit? hit = StatusHitOf(source);
            Status.Hit(host, hit);
            if (Buff.Scatter > 0f && hit is StatusHit shared)
            {
                Status.Scatter(host, shared, Buff.Scatter);
            }
        }
        return after;
    }

    /// <summary>
    /// 「追撃」: 敵に掛かっている状態異常の種類の数だけ、威力が増える
    /// </summary>
    private float PursuitMultiplier(IStatusTarget host)
    {
        if (Buff.Pursuit <= 0f || Status.Of(host) is not StatusHolder holder)
        {
            return 1f;
        }
        int kinds = Enumerable.Range(0, StatusElements.COUNT).Count(element => holder.LevelOf((StatusElement)element) > 0);
        return 1f + (Buff.Pursuit * kinds);
    }

    /// <summary>
    /// 武器の命中で溜まる状態異常（属性のない武器なら null。「増幅」の間は、代わりに掌握を与える）
    /// </summary>
    private StatusHit? StatusHitOf(WeaponSource? source)
    {
        if (source is not WeaponSource weapon)
        {
            return null;
        }
        WeaponDefinition definition = WeaponCatalog.Get(weapon.Type);
        WeaponSpec spec = definition.Spec;
        StatusWeaponConfig config;
        if (definition.Element != null)
        {
            config = _statusConfig.Weapons[weapon.Type];
        }
        else if (Buff.GrantsControl)
        {
            // 連射の速さが違っても、当て続けたときの溜まり方が同じになるようにする
            StatusAmplifyConfig amplify = _statusConfig.Amplify;
            config = new StatusWeaponConfig(amplify.ControlGainPerSecond * spec.Interval / spec.Pellets, amplify.ControlPower);
        }
        else
        {
            return null;
        }
        ResearchBonus bonus = _research.Value;
        return new StatusHit(weapon.Slot, definition.Element ?? StatusElement.Control, config.Gain * weapon.Gain * (1f + bonus.StatusGainRate),
            config.Power * weapon.Power * (1f + bonus.StatusPowerRate), spec.Damage);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<BlastRequest>? BlastRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestBlast(BlastRequest request) =>
        BlastRequested?.Invoke(request with { Radius = request.Radius * _research.Value.BlastRadiusMultiplier });

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float ReduceEnemyDurability(
        float curDurability, float bulletAtk, float bulletDef, float enemyDef, DamageKind kind = DamageKind.Bullet)
    {
        float effectiveDef = Math.Max(0f, enemyDef - bulletDef);
        float finalDamage = bulletAtk * (1f + Buff.Atk) * (1f + _research.Value.AtkRate) * (100f / (100f + effectiveDef));
        EnemyDamaged?.Invoke(finalDamage, kind);
        return curDurability - finalDamage;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<float, DamageKind>? EnemyDamaged;

    public float ReduceBulletDurability(float curDurability, float damage)
    {
        return curDurability -= damage;
    }

    #region Internals

    protected void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            if (disposing)
            {
                _score.Dispose();
                _numEnemyDestroyed.Dispose();
                _scrap.Dispose();
                _researchCost.Dispose();
                _autoMode.Dispose();
                _paused.Dispose();
                _threatLevel.Dispose();
                _shipShield.Dispose();
                _shipSunk.Dispose();
                _engaged.Dispose();
                _research.Dispose();
                _acquiredCards.Dispose();
            }

            _disposedValue = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    #endregion Internals
}
