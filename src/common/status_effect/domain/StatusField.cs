namespace EternalJourney.Common.StatusEffect.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Status;
using Godot;

/// <summary>
/// 戦場全体の状態異常。敵ごとの <see cref="StatusHolder"/> を持ち、処理の順番・範囲ダメージ・混乱・伝染・漏電・撃破を扱う。
/// 描画と音はイベントを受け取って動く。ルールは docs/状態異常仕様.md
/// </summary>
public sealed class StatusField
{
    private readonly StatusConfig _config;

    /// <summary>
    /// 0 以上 1 未満の乱数
    /// </summary>
    private readonly Func<double> _roll;

    private readonly Dictionary<IStatusTarget, StatusHolder> _holders = new();

    /// <summary>
    /// 出現した順の敵（処理の順番を決めるために使う）
    /// </summary>
    private readonly List<IStatusTarget> _targets = new();

    /// <summary>
    /// 混乱している敵（混乱した順）
    /// </summary>
    private readonly List<IStatusTarget> _confused = new();

    private readonly Queue<IStatusTarget> _defeats = new();

    /// <summary>
    /// 撃破の処理を待っている敵（同じ敵を二重に処理しないため）
    /// </summary>
    private readonly HashSet<IStatusTarget> _defeated = new();

    /// <summary>
    /// 撃破の列を処理している最中か（爆燃で倒れた敵は、同じ列の後ろで処理する）
    /// </summary>
    private bool _processingDefeats;

    /// <summary>
    /// 次の <see cref="Advance"/> で起こす放電（中心の敵・その位置・ダメージ）
    /// </summary>
    private readonly List<(IStatusTarget Source, Vector2 Position, float HpRate)> _discharges = new();

    /// <summary>
    /// 粉砕の弾が当たった敵（最大 HP に対する割合のダメージは、次の Advance で与える）
    /// </summary>
    private readonly List<IStatusTarget> _shattered = new();

    /// <param name="config">設定</param>
    /// <param name="roll">0 以上 1 未満の乱数（テストで差し替える）</param>
    public StatusField(StatusConfig config, Func<double> roll)
    {
        _config = config;
        _roll = roll;
    }

    #region Events
    /// <summary>段階か本数が変わった（敵・属性・前の Lv・新しい Lv・武器枠の本数）</summary>
    public event Action<IStatusTarget, StatusElement, int, int, int>? StatusLevelChanged;

    /// <summary>あと1つの属性が Lv3 になれば起爆する</summary>
    public event Action<IStatusTarget>? DetonationWarning;

    /// <summary>反応が起きた（敵・反応・強化版か）</summary>
    public event Action<IStatusTarget, StatusReaction, bool>? ReactionTriggered;

    /// <summary>継続型の反応が終わった</summary>
    public event Action<IStatusTarget, StatusReaction>? ReactionEnded;

    /// <summary>混乱が始まった</summary>
    public event Action<IStatusTarget>? ControlStarted;

    /// <summary>混乱が終わった</summary>
    public event Action<IStatusTarget>? ControlEnded;

    /// <summary>伝染した（うつした敵・うつされた敵・属性）</summary>
    public event Action<IStatusTarget, IStatusTarget, StatusElement>? StatusInfected;

    /// <summary>まわりの敵へ蓄積量をまき散らした（元の敵・半径）</summary>
    public event Action<IStatusTarget, float>? Scattered;

    /// <summary>漏電の放電が飛んだ（放電の元の位置・当たった敵）</summary>
    public event Action<Vector2, IStatusTarget>? Discharged;

    /// <summary>撃破時の状態異常の処理を始める（敵の状態異常はまだ残っている）</summary>
    public event Action<IStatusTarget>? Defeating;

    /// <summary>撃破時の状態異常の処理が済み、敵を取り除いてよい</summary>
    public event Action<IStatusTarget>? Defeated;
    #endregion Events

    /// <summary>
    /// 敵を加える（出現するたびに呼ぶ。状態異常は最初から作り直す）
    /// </summary>
    /// <param name="target">敵</param>
    /// <param name="isBoss">ボスか</param>
    /// <param name="gainScale">蓄積量の倍率</param>
    public StatusHolder Register(IStatusTarget target, bool isBoss, float gainScale = 1f)
    {
        Unregister(target);
        var holder = new StatusHolder(_config, isBoss, gainScale);
        holder.LevelChanged += (element, from, to, count) => StatusLevelChanged?.Invoke(target, element, from, to, count);
        holder.DetonationWarning += () => DetonationWarning?.Invoke(target);
        holder.ReactionTriggered += (reaction, enhanced) => ReactionTriggered?.Invoke(target, reaction, enhanced);
        holder.ReactionEnded += reaction => ReactionEnded?.Invoke(target, reaction);
        holder.Detonated += detonation => ApplyDetonation(target, detonation);
        holder.ControlStarted += () => OnControlStarted(target);
        holder.ControlEnded += () => OnControlEnded(target);
        _holders[target] = holder;
        _targets.Add(target);
        return holder;
    }

    /// <summary>
    /// 敵を加える（蓄積量の倍率は、種類ごとの設定から決める）
    /// </summary>
    /// <param name="target">敵</param>
    /// <param name="species">雑魚の種類（ボスは null）</param>
    public StatusHolder Register(IStatusTarget target, EnemyKind? species) =>
        Register(target, species == null, _config.GainScales.Of(species));

    /// <summary>
    /// 敵を外す（撃破の処理をせずに消えたとき）
    /// </summary>
    public void Unregister(IStatusTarget target)
    {
        if (_holders.Remove(target))
        {
            _targets.Remove(target);
            _confused.Remove(target);
            _defeated.Remove(target);
        }
    }

    /// <summary>
    /// どの敵のゲージも減らない間か（スキルの「固着」）
    /// </summary>
    public bool Held { get; set; }

    /// <summary>
    /// 設定値
    /// </summary>
    public StatusConfig Config => _config;

    /// <summary>
    /// 戦場にいる敵（出現した順）
    /// </summary>
    public IReadOnlyList<IStatusTarget> Targets => _targets;

    /// <summary>
    /// 敵の状態異常（加えられていなければ null）
    /// </summary>
    public StatusHolder? Of(IStatusTarget target) => _holders.GetValueOrDefault(target);

    /// <summary>
    /// その属性の武器で撃てば掛け合わせになる敵か（ほかの属性が掛かっている。混乱中は、同士討ちに任せるので除く）
    /// </summary>
    public bool Invites(IStatusTarget target, StatusElement element)
    {
        if (Of(target) is not StatusHolder holder || holder.IsConfused)
        {
            return false;
        }
        for (int other = 0; other < StatusElements.COUNT; other++)
        {
            if (other != (int)element && holder.LevelOf((StatusElement)other) > 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 時間を進める（11章の手順2〜8。手順1の命中は、当たった時点で処理しておく）
    /// </summary>
    public void Advance(float delta)
    {
        Discharge();
        foreach (IStatusTarget target in _shattered)
        {
            DealHp(target, StatusReaction.Shatter, _config.Reactions.HpDamage[StatusReaction.Shatter].EnhancedRate);
        }
        _shattered.Clear();
        // 途中で敵が増減しても、このフレームの対象は変えない
        IStatusTarget[] targets = _targets.ToArray();
        ForEach(targets, holder => holder.Tick(delta, Held));
        ForEach(targets, holder => holder.Promote());
        ForEach(targets, holder => holder.Expire());
        ForEach(targets, holder => holder.Sustain(delta));
        foreach (IStatusTarget target in targets)
        {
            if (Of(target) is not StatusHolder holder || target.IsDefeated)
            {
                continue;
            }
            if (holder.TakeCorrosion(delta, out int ticks) is float corrosion and > 0f)
            {
                Deal(target, new StatusDamage(corrosion, Element: StatusElement.Corrosion, Boost: holder.CorrosionBoost));
                DealHp(target, StatusReaction.Permeation, holder.HpRateOf(StatusReaction.Permeation) * ticks);
                DealHp(target, StatusReaction.Electrolysis, holder.HpRateOf(StatusReaction.Electrolysis) * ticks);
            }
            DealHp(target, StatusReaction.Collapse, holder.TakeCollapse(target.GlobalPosition) * holder.HpRateOf(StatusReaction.Collapse));
            if (!target.Shoots)
            {
                for (int moves = holder.TakeBurnMoves(delta); moves > 0; moves--)
                {
                    BurnOnShot(target);
                }
            }
        }
        foreach (IStatusTarget target in targets)
        {
            if (target.IsDefeated)
            {
                EnqueueDefeat(target);
            }
        }
        ProcessDefeats();
    }

    private void ForEach(IStatusTarget[] targets, Action<StatusHolder> action)
    {
        foreach (IStatusTarget target in targets)
        {
            if (!target.IsDefeated && Of(target) is StatusHolder holder)
            {
                action(holder);
            }
        }
    }

    #region 命中
    /// <summary>
    /// 粉砕の倍率を取り出す（次の一撃だけに掛かる。起きていなければ 1）。ダメージを与える前に呼ぶ
    /// </summary>
    /// <param name="target">当たった敵</param>
    /// <param name="slot">武器枠（武器以外の攻撃は null）</param>
    public float TakeShatter(IStatusTarget target, int? slot)
    {
        float multiplier = Of(target)?.TakeShatter(slot) ?? 1f;
        if (multiplier > 1f)
        {
            // 当たった弾のダメージの計算中に、割り込まないようにする
            _shattered.Add(target);
        }
        return multiplier;
    }

    /// <summary>
    /// 受けるダメージの倍率（停止している敵は増える）
    /// </summary>
    public float DamageTakenScale(IStatusTarget target) => Of(target)?.DamageTakenScale ?? 1f;

    /// <summary>
    /// 混乱中の敵に、プレイヤーが与えるダメージの倍率（混乱していなければ 1）
    /// </summary>
    public float ControlDamageScale(IStatusTarget target)
    {
        // 支配で全員が混乱している間まで弱めると、撃つ相手がいなくなる
        if (Of(target) is not { IsConfused: true, IsDominated: false })
        {
            return 1f;
        }
        return NearestEnemy(target) != null ? _config.Control.PlayerDamageMultiplier : _config.Control.NoTargetDamageMultiplier;
    }

    /// <summary>
    /// プレイヤーの攻撃が当たった後の処理（ゲージの蓄積と漏電）
    /// </summary>
    /// <param name="target">当たった敵</param>
    /// <param name="hit">状態異常（与えない攻撃は null）</param>
    public void Hit(IStatusTarget target, StatusHit? hit)
    {
        if (Of(target) is not StatusHolder holder)
        {
            return;
        }
        if (hit is StatusHit status)
        {
            holder.Hit(status);
        }
        if (holder.TakeLeakage() is float leakage and > 0f)
        {
            // 当たった敵のダメージの計算中に、ほかの敵が倒れて割り込まないよう、次の Advance で放つ
            _discharges.Add((target, target.GlobalPosition, leakage));
        }
    }

    /// <summary>
    /// 漏電の放電を周囲の敵に放つ。ダメージは Hit を通らないので、ゲージは溜まらず、別の漏電も起きない
    /// </summary>
    private void Discharge()
    {
        StatusLeakageReaction config = _config.Reactions.Leakage;
        foreach ((IStatusTarget source, Vector2 position, float hpRate) in _discharges)
        {
            foreach (IStatusTarget other in Near(source, position, config.Radius).Take(config.MaxTargets).ToArray())
            {
                Discharged?.Invoke(position, other);
                DealHp(other, StatusReaction.Leakage, hpRate);
            }
        }
        _discharges.Clear();
    }

    /// <summary>
    /// 溜まり方によらず Lv3 にする（SP スキル）。掌握なら混乱させ、数の上限に含めない
    /// </summary>
    /// <param name="target">敵</param>
    /// <param name="element">属性</param>
    /// <param name="powerScale">状態異常威力の倍率</param>
    public void ForceLv3(IStatusTarget target, StatusElement element, float powerScale)
    {
        if (!target.IsDefeated)
        {
            Of(target)?.ForceLv3(element, _config.Special.Power * powerScale);
        }
    }

    /// <summary>
    /// 起爆させる（スキル）。掛かっている状態異常を Lv3 に引き上げ、すでに Lv3 なら強制的に起爆する
    /// </summary>
    /// <returns>何か起きたか</returns>
    public bool Ignite(IStatusTarget target) => !target.IsDefeated && Of(target)?.Ignite(_roll()) == true;

    /// <summary>
    /// 命中で溜まった量の一部を、まわりの敵にもまき散らす（スキルの「拡散」）
    /// </summary>
    /// <param name="target">命中した敵</param>
    /// <param name="hit">命中の状態異常</param>
    /// <param name="rate">まき散らす割合</param>
    public void Scatter(IStatusTarget target, StatusHit hit, float rate)
    {
        StatusScatterConfig config = _config.Scatter;
        StatusHit shared = hit with { BaseGain = hit.BaseGain * rate };
        int count = 0;
        foreach (IStatusTarget other in Others(target, config.Radius).Take(config.MaxTargets).ToArray())
        {
            Of(other)?.Hit(shared);
            count++;
        }
        if (count > 0)
        {
            Scattered?.Invoke(target, config.Radius);
        }
    }

    /// <summary>
    /// 倒れた敵の状態異常を、まわりの敵へうつす（進化「腐食の連鎖」）
    /// </summary>
    /// <param name="source">倒れた敵</param>
    /// <param name="element">属性</param>
    /// <param name="radius">範囲の半径</param>
    /// <param name="rate">うつる量（Lv3 に必要な量に対する割合）</param>
    public void Spread(IStatusTarget source, StatusElement element, float radius, float rate)
    {
        if (Of(source) is not StatusHolder holder || holder.LevelOf(element) == 0)
        {
            return;
        }
        StatusPayload[] payload = { new(element, holder.MaxPowerOf(element)) };
        foreach (IStatusTarget other in Others(source, radius).ToArray())
        {
            Infect(source, other, payload, _config.Gauge.Lv3Threshold * rate);
        }
    }

    /// <summary>
    /// 敵の弾がほかの敵に当たり、状態異常がうつる
    /// </summary>
    public void InfectByBullet(IStatusTarget source, IStatusTarget target, IReadOnlyList<StatusPayload> payload) =>
        Infect(source, target, payload, _config.Infection.BulletValue);

    private void Infect(IStatusTarget source, IStatusTarget target, IReadOnlyList<StatusPayload> payload, float value)
    {
        if (target.IsDefeated || Of(target) is not StatusHolder holder)
        {
            return;
        }
        foreach (StatusPayload status in payload)
        {
            if (holder.Infect(status.Element, value, status.StatusPower))
            {
                StatusInfected?.Invoke(source, target, status.Element);
            }
        }
    }
    #endregion 命中

    #region 敵の射撃
    /// <summary>
    /// 敵の次の射撃を決める（停止・混乱・誤射・照準のぶれ）
    /// </summary>
    public StatusShot PlanShot(IStatusTarget target)
    {
        if (Of(target) is not StatusHolder holder)
        {
            return PlainShot;
        }
        if (!holder.CanShoot)
        {
            return BlockedShot;
        }
        if (holder.IsConfused)
        {
            // 狙える敵がいない間は撃たない
            return NearestEnemy(target) is IStatusTarget enemy
                ? new StatusShot(true, enemy, 0f, holder.Spreadable().ToArray())
                : BlockedShot;
        }
        int level = holder.LevelOf(StatusElement.Control);
        if (level == 0)
        {
            return PlainShot;
        }
        float error = ((float)_roll() * 2f - 1f) * _config.Control.AimErrorDegrees;
        if (level >= 2 && _roll() < _config.Control.MisfireChance && Others(target).FirstOrDefault() is IStatusTarget other)
        {
            return new StatusShot(true, other, error, holder.Spreadable().ToArray());
        }
        return new StatusShot(true, null, error, Array.Empty<StatusPayload>());
    }

    /// <summary>
    /// 敵が射撃した（1回の発射操作につき1回呼ぶ。同時に出る弾の数は数えない）
    /// </summary>
    public void BurnOnShot(IStatusTarget target)
    {
        if (Of(target) is StatusHolder { BurnPerShot: { Amount: > 0f } burn } holder)
        {
            Deal(target, new StatusDamage(burn.Amount, Element: StatusElement.Burn, IgnoresDefence: burn.IgnoresDefence, Boost: burn.Boost));
            DealHp(target, StatusReaction.Misfire, holder.HpRateOf(StatusReaction.Misfire));
            DealHp(target, StatusReaction.Spreadfire, holder.HpRateOf(StatusReaction.Spreadfire));
        }
    }

    private static readonly StatusShot PlainShot = new(true, null, 0f, Array.Empty<StatusPayload>());

    private static readonly StatusShot BlockedShot = new(false, null, 0f, Array.Empty<StatusPayload>());
    #endregion 敵の射撃

    #region 撃破
    /// <summary>
    /// 敵が倒れた。次の <see cref="Advance"/> を待たずに撃破の処理をする（処理が済んでいれば何もしない）
    /// </summary>
    public void Defeat(IStatusTarget target)
    {
        EnqueueDefeat(target);
        ProcessDefeats();
    }

    /// <summary>
    /// HP が尽きた敵を、撃破の列に並べる
    /// </summary>
    private void EnqueueDefeat(IStatusTarget target)
    {
        if (_holders.ContainsKey(target) && _defeated.Add(target))
        {
            _defeats.Enqueue(target);
        }
    }

    /// <summary>
    /// 撃破を順に処理する。爆燃でほかの敵が倒れても再帰せず、列の後ろに並べる
    /// </summary>
    private void ProcessDefeats()
    {
        if (_processingDefeats)
        {
            return;
        }
        _processingDefeats = true;
        while (_defeats.TryDequeue(out IStatusTarget? target))
        {
            if (!_defeated.Contains(target) || Of(target) is not StatusHolder holder)
            {
                continue;
            }
            Defeating?.Invoke(target);
            if (holder.IsConfused)
            {
                StatusPayload[] payload = holder.Spreadable().ToArray();
                foreach (IStatusTarget other in Others(target, _config.Infection.DeathRadius).ToArray())
                {
                    Infect(target, other, payload, _config.Infection.DeathValue);
                }
            }
            if (holder.DetonateOnDefeat() is StatusDetonation detonation)
            {
                ApplyDetonation(target, detonation);
            }
            Unregister(target);
            Defeated?.Invoke(target);
        }
        _processingDefeats = false;
    }
    #endregion 撃破

    /// <summary>
    /// 起爆のダメージを与える（粉砕と停止は <see cref="StatusHolder"/> が済ませている）
    /// </summary>
    private void ApplyDetonation(IStatusTarget target, StatusDetonation detonation)
    {
        float hpRate = _config.Reactions.HpDamage.GetValueOrDefault(detonation.Reaction)?.RateOf(detonation.Enhanced) ?? 0f;
        if (detonation.Reaction == StatusReaction.ThermalShock)
        {
            Deal(target, new StatusDamage(
                detonation.StatusPower * _config.Reactions.ThermalShock.Power, Reaction: detonation.Reaction));
            DealHp(target, detonation.Reaction, hpRate);
        }
        else if (detonation.Reaction == StatusReaction.Deflagration)
        {
            StatusAreaReaction config = _config.Reactions.Deflagration;
            var damage = new StatusDamage(detonation.StatusPower * config.PowerOf(detonation.Enhanced), Reaction: detonation.Reaction);
            foreach (IStatusTarget other in Others(target, config.Radius).ToArray())
            {
                Deal(other, damage);
                DealHp(other, detonation.Reaction, hpRate);
            }
            Deal(target, damage);
            DealHp(target, detonation.Reaction, hpRate);
        }
    }

    /// <summary>
    /// 最大 HP に対する割合のダメージを与える（割合が 0 なら何もしない）
    /// </summary>
    private void DealHp(IStatusTarget target, StatusReaction reaction, float rate)
    {
        if (rate > 0f && Of(target) is StatusHolder holder)
        {
            Deal(target, new StatusDamage(0f, Reaction: reaction, IgnoresDefence: true, HpRate: rate * holder.HpDamageScale));
        }
    }

    private void Deal(IStatusTarget target, StatusDamage damage)
    {
        if (target.IsDefeated)
        {
            return;
        }
        target.TakeStatusDamage(damage);
        if (target.IsDefeated)
        {
            EnqueueDefeat(target);
        }
    }

    private void OnControlStarted(IStatusTarget target)
    {
        _confused.Add(target);
        ControlStarted?.Invoke(target);
        // 支配による混乱は、上限に含めない
        IStatusTarget[] controlled = _confused.Where(other => Of(other)?.IsDominated == false).ToArray();
        if (controlled.Length > _config.Control.MaxControlledEnemies)
        {
            // 最も早く混乱した敵を解除する
            Of(controlled[0])?.EndControl();
        }
    }

    private void OnControlEnded(IStatusTarget target)
    {
        _confused.Remove(target);
        ControlEnded?.Invoke(target);
    }

    /// <summary>
    /// 混乱中の敵が狙う相手（最も近い、混乱していない敵。支配されている敵は、いなければ混乱した敵とも撃ち合う）
    /// </summary>
    private IStatusTarget? NearestEnemy(IStatusTarget target) =>
        Others(target).FirstOrDefault(other => Of(other)?.IsConfused == false)
            ?? (Of(target)?.IsDominated == true ? Others(target).FirstOrDefault() : null);

    /// <summary>
    /// 生きているほかの敵（近い順）
    /// </summary>
    /// <param name="target">中心の敵</param>
    /// <param name="radius">範囲（既定は制限なし）</param>
    private IEnumerable<IStatusTarget> Others(IStatusTarget target, float radius = float.PositiveInfinity) =>
        Near(target, target.GlobalPosition, radius);

    /// <summary>
    /// ある位置に近い、生きているほかの敵（近い順）
    /// </summary>
    private IEnumerable<IStatusTarget> Near(IStatusTarget target, Vector2 center, float radius)
    {
        return _targets
            .Where(other => other != target && !other.IsDefeated && center.DistanceSquaredTo(other.GlobalPosition) <= radius * radius)
            .OrderBy(other => center.DistanceSquaredTo(other.GlobalPosition));
    }
}
