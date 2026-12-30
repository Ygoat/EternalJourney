namespace EternalJourney.Battle.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Sync.Primitives;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;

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
    /// 船のバリア（張っている間は被弾しない）
    /// </summary>
    public IAutoValue<bool> ShipBarrier { get; }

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
    public void NotifyBossWarning();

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
    /// 毒ダメージ（研究・スキルの強化込み）
    /// </summary>
    public float PoisonDamage { get; }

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
    /// スキルの待ち時間をなくす要求のイベント
    /// </summary>
    public event Action? SkillRefreshRequested;

    /// <summary>
    /// すべてのスキルの待ち時間をなくす
    /// </summary>
    public void RequestSkillRefresh();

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
    public void NotifyShipArrived();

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
    public event Action<Godot.Vector2>? ShieldStruck;

    /// <summary>
    /// 敵の攻撃が船のシールドに当たったことを伝える
    /// </summary>
    public void NotifyShieldStruck(Godot.Vector2 position);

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
    public void RequestShipHeal(float amount);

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
    /// 弾が敵に当たったときの、敵の残り耐久を計算する（防御・相乗効果・受けるダメージの倍率を含む）
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, IBaseBullet bullet);

    /// <summary>
    /// 弾以外（レーザー・放射・毒・爆発・SP）が敵に当たったときの、敵の残り耐久を計算する（敵の防御は無視する）
    /// </summary>
    /// <param name="enemy">当たった敵</param>
    /// <param name="atk">威力</param>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="weapon">当てた武器（毒・敵の爆発・SP などは null）</param>
    public float HitEnemy(IBaseEnemy enemy, float atk, DamageKind kind, WeaponType? weapon = null);

    /// <summary>
    /// 相乗効果が起きたイベント（起きた種類と、起きた敵）
    /// </summary>
    public event Action<SynergyType, IBaseEnemy>? SynergyTriggered;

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
    /// 毒の1回のダメージ（強化なし）
    /// </summary>
    public const float BASE_POISON_DAMAGE = 1.75f;

    /// <summary>
    /// 会心の威力の倍率
    /// </summary>
    public const float CRIT_DAMAGE = 2f;

    /// <summary>
    /// 逆境の強化が働く、船のHPの割合
    /// </summary>
    public const float LAST_STAND_HP_RATIO = 0.5f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float PoisonDamage => BASE_POISON_DAMAGE * (1f + _research.Value.PoisonRate);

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
        _shipBarrier.Value = Buff.Barrier > 0;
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
    public event Action? SkillRefreshRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestSkillRefresh() => SkillRefreshRequested?.Invoke();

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
    public IAutoValue<bool> ShipBarrier => _shipBarrier;

    private readonly AutoValue<bool> _shipBarrier = new(false);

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
    public void NotifyBossWarning()
    {
        _tally.BossMet(Stage.Boss);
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
        _tally.BossDefeated(Stage.Boss);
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
    public void NotifyShipArrived() => ShipArrived?.Invoke();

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
    }

    /// <summary>
    /// <inheritdoc>
    /// </summary>
    public void ScoreCountUp(int score)
    {
        _score.Value = _score.Value + score;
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
        _spPercent = Math.Min(100f, _spPercent + (amount * (1f + _research.Value.SpGainRate)));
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
    public event Action<Godot.Vector2>? ShieldStruck;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyShieldStruck(Godot.Vector2 position) => ShieldStruck?.Invoke(position);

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
        // 同じ種類・レアリティは回数を加算し、新しいリストとして公開する（AutoValue の変化検知のため）
        List<AcquiredCard> list = _acquiredCards.Value.ToList();
        int index = list.FindIndex(c => c.Type == card.Type && c.Rarity == card.Rarity);
        if (index >= 0)
        {
            list[index] = list[index] with { Count = list[index].Count + 1 };
        }
        else
        {
            list.Add(new AcquiredCard(card.Type, card.Rarity, 1));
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
        if (baseEnemy.IsPoisoned && baseEnemy.ExplosionRadius > 0f)
        {
            NotifySynergy(SynergyType.Ignite, baseEnemy);
        }
        BlastRequest? burst = TakeBurst(baseEnemy);
        EnemyDestroyed?.Invoke(baseEnemy);
        if (burst is BlastRequest request)
        {
            RequestBlast(request);
        }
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
    public void RequestShipHeal(float amount)
    {
        // スキルによる回復だけがここを通るため、研究の回復強化を掛ける
        ShipHealRequested?.Invoke(amount * (1f + _research.Value.HealRate));
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, IBaseBullet bullet) => Hit(
        enemy, bullet.Status.Atk * bullet.DamageMultiplier, bullet.CollisionStrategy.DamageKind, bullet.Status.Def, enemy.Status.Def, bullet.SourceWeapon);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float HitEnemy(IBaseEnemy enemy, float atk, DamageKind kind, WeaponType? weapon = null) => Hit(enemy, atk, kind, 0f, 0f, weapon);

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

    private void NotifySynergy(SynergyType type, IBaseEnemy enemy)
    {
        _tally.SynergyTriggered(type);
        SynergyTriggered?.Invoke(type, enemy);
    }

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
    private float SpecialMultiplier(IBaseEnemy enemy, DamageKind kind)
    {
        ResearchBonus bonus = _research.Value;
        float multiplier = enemy.IsBoss ? 1f + bonus.BossDamageRate : 1f;
        if (_shipHpRatio <= LAST_STAND_HP_RATIO)
        {
            multiplier *= 1f + bonus.LastStandRate;
        }
        // 敵どうしの誘爆は自分の攻撃ではないので、会心は起きない
        if (bonus.CritRate > 0f && kind is not (DamageKind.ChainBlast or DamageKind.Burst) && Roll() < bonus.CritRate)
        {
            multiplier *= CRIT_DAMAGE;
            CriticalHit?.Invoke(enemy);
        }
        return multiplier;
    }

    private float Hit(IBaseEnemy enemy, float atk, DamageKind kind, float bulletDef, float enemyDef, WeaponType? weapon)
    {
        SynergyType? synergy = WeaponSynergy.OnHit(kind, enemy.IsStunned, enemy.IsPoisoned);
        float synergyRate = WeaponSynergy.DamageMultiplier(synergy, enemy.IsBoss);
        float damage = atk * enemy.DamageTakenScale * synergyRate
            * SpecialMultiplier(enemy, kind);
        if (synergy is SynergyType type && damage > 0f)
        {
            NotifySynergy(type, enemy);
        }
        float before = enemy.Status.CurrentDur;
        float after = ReduceEnemyDurability(before, damage, bulletDef, enemyDef, kind);
        _tally.Damaged(kind, weapon, before, before - after, synergyRate);
        if (before > 0f)
        {
            MarkBurst(enemy, weapon, after <= 0f && WeaponSynergy.Bursts(synergy, enemy.IsBoss));
        }
        return after;
    }

    /// <summary>
    /// 相乗効果で耐久が尽きた敵と、倒した武器（撃破が伝わるのは次の物理フレームなので、それまで覚えておく）
    /// </summary>
    private readonly Dictionary<IBaseEnemy, WeaponType?> _bursts = new();

    /// <summary>
    /// 破裂する敵を覚える。使い回された敵に前の印が残らないよう、破裂しない命中では消す
    /// </summary>
    private void MarkBurst(IBaseEnemy enemy, WeaponType? weapon, bool bursts)
    {
        if (bursts)
        {
            _bursts[enemy] = weapon;
        }
        else
        {
            _bursts.Remove(enemy);
        }
    }

    /// <summary>
    /// 相乗効果で倒した敵の破裂を取り出す（ふつうに倒したなら null）
    /// </summary>
    private BlastRequest? TakeBurst(IBaseEnemy enemy)
    {
        if (!_bursts.Remove(enemy, out WeaponType? weapon))
        {
            return null;
        }
        return new BlastRequest(
            enemy.GlobalPosition, WeaponSynergy.BURST_RADIUS, enemy.Status.MaxDur * WeaponSynergy.BURST_DAMAGE_RATE,
            Weapon: weapon, Kind: DamageKind.Burst, Source: enemy);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<SynergyType, IBaseEnemy>? SynergyTriggered;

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
        float baseDamage = bulletAtk * (1f + Buff.BulletAtk) * (1f + Buff.WeaponAtk);
        float shipCorrected = baseDamage * (1f + Buff.ShipAtk) * (1f + _research.Value.AtkRate);
        float effectiveDef = Math.Max(0f, enemyDef - (bulletDef + Buff.ArmorPierce));
        float finalDamage = shipCorrected * (100f / (100f + effectiveDef));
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
                _shipBarrier.Dispose();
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
