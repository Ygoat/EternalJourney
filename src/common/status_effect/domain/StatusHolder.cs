namespace EternalJourney.Common.StatusEffect.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using Godot;

/// <summary>
/// 敵1体の状態異常（ゲージ・起爆・継続型の反応・混乱）。ルールは docs/状態異常仕様.md。
/// ほかの敵が関わる処理は <see cref="StatusField"/> が行う。敵が出現するたびに新しく作り、前の状態を残さない
/// </summary>
public sealed class StatusHolder
{
    /// <summary>
    /// 武器枠の数（銃座と、研究で増える追加砲塔）
    /// </summary>
    public const int SLOT_COUNT = WeaponCatalog.SLOT_COUNT + WeaponCatalog.MAX_EXTRA_TURRETS;

    /// <summary>
    /// 伝染分だけの属性の、武器枠番号としての順位（武器枠より後）
    /// </summary>
    private const int INFECTED_RANK = SLOT_COUNT;

    /// <summary>
    /// 反応の状態
    /// </summary>
    private sealed class ReactionState
    {
        /// <summary>継続型が続いているか</summary>
        public bool Active;
        public float ActiveTime;
        public float Cooldown;

        /// <summary>起爆型が、この機会（組のどちらかが Lv3 の間）にもう起爆したか</summary>
        public bool Spent;

        /// <summary>この機会に、起爆の予告を出したか</summary>
        public bool Warned;
    }

    private readonly StatusConfig _config;

    private readonly StatusProfile _profile;

    private readonly float _gainScale;

    private readonly StatusGauge[] _slots;

    /// <summary>
    /// 伝染分（属性の番号順。掌握は使わない）
    /// </summary>
    private readonly StatusGauge[] _infected;

    /// <summary>
    /// 武器枠と伝染分をつなげたもの（武器枠が先）
    /// </summary>
    private readonly StatusGauge[] _all;

    private readonly ReactionState[] _reactions;

    /// <summary>
    /// 最後に知らせた段階（属性の番号順）
    /// </summary>
    private readonly int[] _knownLevels = new int[StatusElements.COUNT];

    private readonly int[] _knownCounts = new int[StatusElements.COUNT];

    private double _time;

    private float _detonationCooldown;

    private float _sustainStartCooldown;

    /// <summary>
    /// 崩壊で、最後にダメージを受けてから動いた距離
    /// </summary>
    private float _collapseMoved;

    /// <summary>
    /// 崩壊が始まってから、最後に見た位置（起きていなければ null）
    /// </summary>
    private Vector2? _collapsePosition;

    private float _corrosionTimer;

    private float _burnMoveTimer;

    private float _leakageCooldown;

    private int _controlExtended;

    private float _shatterRemaining;

    private float _shatterMultiplier = 1f;

    /// <param name="config">設定</param>
    /// <param name="isBoss">ボスか</param>
    /// <param name="gainScale">敵の種類ごとの、蓄積量の倍率</param>
    public StatusHolder(StatusConfig config, bool isBoss, float gainScale = 1f)
    {
        _config = config;
        _profile = isBoss ? config.Profiles.Boss : config.Profiles.Normal;
        _gainScale = gainScale;
        _slots = Enumerable.Range(0, SLOT_COUNT).Select(_ => new StatusGauge(config.Gauge)).ToArray();
        _infected = Enum.GetValues<StatusElement>().Select(e => new StatusGauge(config.Gauge, e)).ToArray();
        _all = _slots.Concat(_infected).ToArray();
        _reactions = StatusReactions.All.Select(_ => new ReactionState()).ToArray();
    }

    #region Events
    /// <summary>
    /// 段階か本数が変わった（属性・前の Lv・新しい Lv・その属性が掛かっている武器枠の本数）
    /// </summary>
    public event Action<StatusElement, int, int, int>? LevelChanged;

    /// <summary>
    /// あと1つの属性が Lv3 になれば起爆する
    /// </summary>
    public event Action? DetonationWarning;

    /// <summary>
    /// 起爆した
    /// </summary>
    public event Action<StatusDetonation>? Detonated;

    /// <summary>
    /// 反応が起きた（継続型は始まったとき。反応・強化版か）
    /// </summary>
    public event Action<StatusReaction, bool>? ReactionTriggered;

    /// <summary>
    /// 継続型の反応が終わった
    /// </summary>
    public event Action<StatusReaction>? ReactionEnded;

    /// <summary>
    /// 混乱が始まった
    /// </summary>
    public event Action? ControlStarted;

    /// <summary>
    /// 混乱が終わった
    /// </summary>
    public event Action? ControlEnded;

    /// <summary>
    /// 停止が始まった
    /// </summary>
    public event Action? StopStarted;

    /// <summary>
    /// 停止が終わった
    /// </summary>
    public event Action? StopEnded;
    #endregion Events

    /// <summary>
    /// 武器枠のゲージ
    /// </summary>
    public IReadOnlyList<StatusGauge> Slots => _slots;

    /// <summary>
    /// 伝染分のゲージ
    /// </summary>
    public StatusGauge InfectedOf(StatusElement element) => _infected[(int)element];

    /// <summary>
    /// 混乱中か
    /// </summary>
    public bool IsConfused { get; private set; }

    /// <summary>
    /// SP スキルの「支配」による混乱か（同時に混乱する数の上限に含めず、ボスにも効く）
    /// </summary>
    public bool IsDominated { get; private set; }

    /// <summary>
    /// 混乱の残り秒数
    /// </summary>
    public float ControlRemaining { get; private set; }

    /// <summary>
    /// 掌握が溜まらない残り秒数
    /// </summary>
    public float ControlCooldown { get; private set; }

    /// <summary>
    /// 停止の残り秒数
    /// </summary>
    public float StopRemaining { get; private set; }

    /// <summary>
    /// その属性の段階（武器枠と伝染分のうち最大）
    /// </summary>
    public int LevelOf(StatusElement element)
    {
        int level = _infected[(int)element].Level;
        foreach (StatusGauge gauge in _slots)
        {
            if (gauge.Element == element)
            {
                level = Math.Max(level, gauge.Level);
            }
        }
        return level;
    }

    /// <summary>
    /// その属性が掛かっている武器枠の本数（伝染分は数えない）
    /// </summary>
    public int CountOf(StatusElement element)
    {
        int count = 0;
        foreach (StatusGauge gauge in _slots)
        {
            if (gauge.Element == element && gauge.Level > 0)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// 継続型の反応が続いているか
    /// </summary>
    public bool IsActive(StatusReaction reaction) => _reactions[(int)reaction].Active;

    /// <summary>
    /// 両方の属性が Lv3 で、継続型が強化版になっているか
    /// </summary>
    public bool IsEnhanced(StatusReaction reaction)
    {
        StatusReactionDefinition def = StatusReactions.Get(reaction);
        return LevelOf(def.First) == 3 && LevelOf(def.Second) == 3;
    }

    #region 命中と伝染
    /// <summary>
    /// 命中による蓄積
    /// </summary>
    public void Hit(in StatusHit hit)
    {
        StatusGauge gauge = _slots[hit.Slot];
        int recentHits = gauge.CountHit(hit.Element, hit.StatusPower, _time);
        if (hit.Element == StatusElement.Control && ControlCooldown > 0f)
        {
            return;
        }
        gauge.Add(
            hit.BaseGain * _gainScale * ElementMultiplier(hit, recentHits),
            hit.Element == StatusElement.Control ? _profile.ControlValueMax : null);
        NotifyLevels();
    }

    /// <summary>
    /// 属性補正
    /// </summary>
    private float ElementMultiplier(in StatusHit hit, int recentHits)
    {
        StatusGaugeConfig config = _config.Gauge;
        return hit.Element switch
        {
            StatusElement.Shock => Math.Min(1f + config.ShockBonusPerHit * (recentHits - 1), config.ShockMaxMultiplier),
            StatusElement.ArmorBreak => Math.Clamp(
                hit.BaseDamage / config.ArmorBreakReferenceDamage, config.ArmorBreakMinMultiplier, config.ArmorBreakMaxMultiplier),
            StatusElement.Control => Math.Min(
                1f + config.ControlBonusPerElement * Spreadable().Count(), config.ControlMaxMultiplier),
            _ => 1f,
        };
    }

    /// <summary>
    /// ほかの敵からうつる（掌握はうつらない）
    /// </summary>
    /// <returns>うつったか</returns>
    public bool Infect(StatusElement element, float value, float statusPower)
    {
        if (element == StatusElement.Control)
        {
            return false;
        }
        _infected[(int)element].Infect(value, statusPower);
        NotifyLevels();
        return true;
    }

    /// <summary>
    /// 溜まり方によらず Lv3 にする（SP スキル。長さはボスだけ短い）。掌握なら混乱させる
    /// </summary>
    public void ForceLv3(StatusElement element, float statusPower)
    {
        if (element == StatusElement.Control)
        {
            Dominate(_profile.DominateDuration);
            return;
        }
        _infected[(int)element].ForceLv3(_profile.ForcedLv3Duration, statusPower);
        NotifyLevels();
    }

    /// <summary>
    /// 起爆（スキル）。Lv3 の属性がなければ、掛かっているゲージをすべて Lv3 に引き上げる。
    /// すでに Lv3 の属性があれば、それを組にもつ起爆型の反応から1つを選び、条件によらず起こす（なければ全部から選ぶ）
    /// </summary>
    /// <param name="roll">0 以上 1 未満の乱数</param>
    /// <returns>何か起きたか</returns>
    public bool Ignite(double roll)
    {
        StatusGauge[] active = _all.Where(gauge => gauge.Level > 0).ToArray();
        if (active.Length == 0)
        {
            return false;
        }
        StatusGauge[] ready = active.Where(gauge => gauge.IsLv3).ToArray();
        if (ready.Length == 0)
        {
            foreach (StatusGauge gauge in active)
            {
                Raise(gauge);
            }
            NotifyLevels();
            return true;
        }
        StatusReactionDefinition[] own = StatusReactions.Detonating
            .Where(def => ready.Any(gauge => gauge.Element is StatusElement element && def.Has(element)))
            .ToArray();
        IReadOnlyList<StatusReactionDefinition> candidates = own.Length > 0 ? own : StatusReactions.Detonating;
        Detonate(candidates[(int)(roll * candidates.Count)], ready.Max(gauge => gauge.StatusPower));
        return true;
    }

    /// <summary>
    /// 必要量に届いていなくても Lv3 にする（ボスの掌握は Lv3 にならない）
    /// </summary>
    private void Raise(StatusGauge gauge)
    {
        if (gauge.Element == StatusElement.Control)
        {
            if (_profile.ControlValueMax != null)
            {
                return;
            }
            gauge.EnterLv3(_profile.Lv3Duration);
            Confuse();
            return;
        }
        gauge.EnterLv3(_profile.Lv3Duration);
    }

    /// <summary>
    /// ほかの敵にうつせる状態異常（Lv2 以上で、掌握以外）
    /// </summary>
    public IEnumerable<StatusPayload> Spreadable()
    {
        for (StatusElement element = 0; element < StatusElement.Control; element++)
        {
            if (LevelOf(element) >= 2)
            {
                yield return new StatusPayload(element, MaxPowerOf(element));
            }
        }
    }

    /// <summary>
    /// その属性の、掛かっているゲージのうち最大の状態異常威力
    /// </summary>
    public float MaxPowerOf(StatusElement element)
    {
        float power = 0f;
        foreach (StatusGauge gauge in _slots.Append(_infected[(int)element]))
        {
            if (gauge.Element == element && gauge.Level > 0)
            {
                power = Math.Max(power, gauge.StatusPower);
            }
        }
        return power;
    }
    #endregion 命中と伝染

    #region 毎フレームの処理（11章の順に StatusField が呼ぶ）
    /// <summary>
    /// 手順2: タイマーを進め、ゲージを減らす
    /// </summary>
    /// <param name="delta">経過秒数</param>
    /// <param name="held">どのゲージも減らない間か（スキルの「固着」。Lv3 の残り時間は減る）</param>
    public void Tick(float delta, bool held = false)
    {
        _time += delta;
        _detonationCooldown = Math.Max(0f, _detonationCooldown - delta);
        _sustainStartCooldown = Math.Max(0f, _sustainStartCooldown - delta);
        _leakageCooldown = Math.Max(0f, _leakageCooldown - delta);
        _shatterRemaining = Math.Max(0f, _shatterRemaining - delta);
        ControlCooldown = Math.Max(0f, ControlCooldown - delta);
        if (StopRemaining > 0f)
        {
            StopRemaining = Math.Max(0f, StopRemaining - delta);
            if (StopRemaining <= 0f)
            {
                StopEnded?.Invoke();
            }
        }
        if (IsConfused)
        {
            ControlRemaining -= delta;
        }
        foreach (ReactionState state in _reactions)
        {
            state.Cooldown = Math.Max(0f, state.Cooldown - delta);
            if (state.Active)
            {
                state.ActiveTime += delta;
            }
        }
        bool permeated = IsActive(StatusReaction.Permeation);
        foreach (StatusGauge gauge in _all)
        {
            gauge.Tick(delta, held || (permeated && gauge.Element == StatusElement.Corrosion));
        }
    }

    /// <summary>
    /// 手順3: 必要量に達したゲージを Lv3 にする（伝染分は溜まっただけでは Lv3 にならない）
    /// </summary>
    public void Promote()
    {
        foreach (StatusGauge gauge in _slots)
        {
            if (!gauge.ReachesLv3(_profile))
            {
                continue;
            }
            gauge.EnterLv3(_profile.Lv3Duration);
            if (gauge.Element == StatusElement.Control)
            {
                Confuse();
            }
        }
    }

    /// <summary>
    /// 混乱を始める。混乱中なら延ばす
    /// </summary>
    private void Confuse()
    {
        if (!IsConfused)
        {
            StartControl(_config.Control.Duration);
        }
        else if (_controlExtended < _config.Control.MaxExtensions)
        {
            _controlExtended++;
            ControlRemaining += _config.Control.Extension;
        }
    }

    /// <summary>
    /// 混乱を始める（すでに混乱中のときと、混乱しない敵では何もしない）
    /// </summary>
    /// <returns>始まったか</returns>
    public bool StartControl(float duration)
    {
        if (IsConfused || _profile.ControlValueMax != null)
        {
            return false;
        }
        BeginControl(duration);
        return true;
    }

    /// <summary>
    /// 支配する（SP スキル）。ボスも混乱し、混乱中なら支配に切り替わる
    /// </summary>
    private void Dominate(float duration)
    {
        IsDominated = true;
        if (IsConfused)
        {
            ControlRemaining = Math.Max(ControlRemaining, duration);
            return;
        }
        BeginControl(duration);
    }

    private void BeginControl(float duration)
    {
        IsConfused = true;
        ControlRemaining = duration;
        _controlExtended = 0;
        ControlStarted?.Invoke();
    }

    /// <summary>
    /// 停止させる（すでに止まっているなら、長いほうを残す）
    /// </summary>
    public void Stop(float duration)
    {
        bool starts = StopRemaining <= 0f && duration > 0f;
        StopRemaining = Math.Max(StopRemaining, duration);
        if (starts)
        {
            StopStarted?.Invoke();
        }
    }

    /// <summary>
    /// 手順4: 組の両方が Lv3 なら起爆してから、時間切れの Lv3 を Lv1 に戻し、続けて混乱の時間切れを処理する
    /// </summary>
    public void Expire()
    {
        if (_detonationCooldown <= 0f && NextDetonation() is StatusReactionDefinition next)
        {
            Detonate(next, LatestLv3(next).StatusPower);
        }
        foreach (StatusGauge gauge in _all)
        {
            if (gauge.IsLv3 && gauge.Element != StatusElement.Control && gauge.Lv3Remaining <= TIME_EPSILON)
            {
                gauge.ReturnToLv1(_profile.HalfGainDuration);
            }
        }
        if (IsConfused && ControlRemaining <= TIME_EPSILON)
        {
            EndControl();
        }
        UpdateChances();
    }

    /// <summary>
    /// 混乱を終える（時間切れ、または同時数の上限による解除）
    /// </summary>
    public void EndControl()
    {
        if (!IsConfused)
        {
            return;
        }
        IsConfused = false;
        IsDominated = false;
        ControlRemaining = 0f;
        ControlCooldown = _config.Control.Cooldown;
        foreach (StatusGauge gauge in _slots)
        {
            if (gauge.Element == StatusElement.Control && gauge.IsLv3)
            {
                gauge.ReturnToLv1(_profile.HalfGainDuration);
            }
        }
        ControlEnded?.Invoke();
    }

    /// <summary>
    /// 次に起爆する反応（両方が Lv3 で、この機会にまだ起爆していないもの。武器枠番号の若い組が先）
    /// </summary>
    private StatusReactionDefinition? NextDetonation() => YoungestPair(
        StatusReactions.Detonating, 3, def => !StateOf(def).Spent && StateOf(def).Cooldown <= 0f);

    /// <summary>
    /// 起爆する。Lv3 は終わらせず、同じ組はこの機会には再び起爆しない
    /// </summary>
    private void Detonate(StatusReactionDefinition def, float statusPower)
    {
        ReactionState state = StateOf(def);
        state.Spent = true;
        state.Cooldown = def.Reaction == StatusReaction.Halt ? _profile.HaltInterval : _profile.SameReactionInterval;
        _detonationCooldown = _profile.DetonationInterval;
        Apply(def.Reaction);
        ReactionTriggered?.Invoke(def.Reaction, true);
        Detonated?.Invoke(new StatusDetonation(def.Reaction, true, statusPower));
    }

    /// <summary>
    /// 起爆の効果のうち、自分の状態だけで決まるもの（粉砕・停止）
    /// </summary>
    private void Apply(StatusReaction reaction)
    {
        if (reaction == StatusReaction.Shatter)
        {
            _shatterRemaining = _config.Reactions.Shatter.Expire;
            _shatterMultiplier = _config.Reactions.Shatter.Multiplier;
        }
        else if (reaction == StatusReaction.Halt)
        {
            Stop(_config.Reactions.Halt.Duration);
        }
    }

    /// <summary>
    /// 組のうち、後から Lv3 になったゲージ（同時なら武器枠番号の若いもの。伝染分は最後）
    /// </summary>
    private StatusGauge LatestLv3(StatusReactionDefinition def)
    {
        StatusGauge? latest = null;
        foreach (StatusGauge gauge in _all)
        {
            if (gauge.IsLv3 && gauge.Element is StatusElement element && def.Has(element)
                && (latest == null || gauge.Lv3Remaining > latest.Lv3Remaining))
            {
                latest = gauge;
            }
        }
        return latest!;
    }

    /// <summary>
    /// 条件を満たす反応のうち、組の武器枠番号の小さいほう、次に大きいほうが若いもの
    /// </summary>
    /// <param name="defs">候補</param>
    /// <param name="level">両方の属性に必要な段階</param>
    /// <param name="isReady">ほかの条件</param>
    private StatusReactionDefinition? YoungestPair(
        IReadOnlyList<StatusReactionDefinition> defs, int level, Func<StatusReactionDefinition, bool> isReady)
    {
        StatusReactionDefinition? best = null;
        (int Low, int High) bestRank = (int.MaxValue, int.MaxValue);
        foreach (StatusReactionDefinition def in defs)
        {
            if (LevelOf(def.First) < level || LevelOf(def.Second) < level || !isReady(def))
            {
                continue;
            }
            int first = RankOf(def.First, level);
            int second = RankOf(def.Second, level);
            (int Low, int High) rank = (Math.Min(first, second), Math.Max(first, second));
            if (rank.CompareTo(bestRank) < 0)
            {
                best = def;
                bestRank = rank;
            }
        }
        return best;
    }

    /// <summary>
    /// その段階以上のゲージのうち、最も若い武器枠番号（武器枠になければ、伝染分として最後）
    /// </summary>
    private int RankOf(StatusElement element, int level)
    {
        int slot = Array.FindIndex(_slots, gauge => gauge.Element == element && gauge.Level >= level);
        return slot >= 0 ? slot : INFECTED_RANK;
    }

    private ReactionState StateOf(StatusReactionDefinition def) => _reactions[(int)def.Reaction];

    /// <summary>
    /// 撃破時の起爆（倒れた敵に意味があるのは爆燃だけ。相手は Lv2 でもよく、間隔は無視する。この機会に起爆していれば起きない）
    /// </summary>
    public StatusDetonation? DetonateOnDefeat()
    {
        StatusReactionDefinition def = StatusReactions.Get(StatusReaction.Deflagration);
        int first = LevelOf(def.First);
        int second = LevelOf(def.Second);
        if (StateOf(def).Spent || Math.Max(first, second) < 3 || Math.Min(first, second) < 2)
        {
            return null;
        }
        bool enhanced = first == second;
        ReactionTriggered?.Invoke(def.Reaction, enhanced);
        return new StatusDetonation(def.Reaction, enhanced, LatestLv3(def).StatusPower);
    }

    /// <summary>
    /// 両方の Lv3 が終わった組を、また起爆できるようにする。片方が Lv3、相手が Lv2 になった組は1回だけ予告する
    /// </summary>
    private void UpdateChances()
    {
        foreach (StatusReactionDefinition def in StatusReactions.Detonating)
        {
            ReactionState state = StateOf(def);
            int first = LevelOf(def.First);
            int second = LevelOf(def.Second);
            if (Math.Max(first, second) < 3)
            {
                state.Spent = false;
                state.Warned = false;
            }
            else if (!state.Spent && !state.Warned && Math.Min(first, second) == 2)
            {
                state.Warned = true;
                DetonationWarning?.Invoke();
            }
        }
    }

    /// <summary>
    /// 手順5: 継続型の開始・終了・一定時間ごとの効果
    /// </summary>
    public void Sustain(float delta)
    {
        foreach (StatusReactionDefinition def in StatusReactions.Sustained)
        {
            ReactionState state = StateOf(def);
            if (state.Active && (!IsMet(def) || state.ActiveTime >= _profile.SustainMaxDuration - TIME_EPSILON))
            {
                state.Active = false;
                state.Cooldown = _profile.SustainRest;
                ReactionEnded?.Invoke(def.Reaction);
            }
        }
        if (_sustainStartCooldown <= 0f && NextSustained() is StatusReactionDefinition next)
        {
            ReactionState state = StateOf(next);
            state.Active = true;
            state.ActiveTime = 0f;
            _sustainStartCooldown = _profile.SustainStartInterval;
            ReactionTriggered?.Invoke(next.Reaction, IsEnhanced(next.Reaction));
        }
        NotifyLevels();
    }

    /// <summary>
    /// 両方の属性が Lv2 以上か
    /// </summary>
    private bool IsMet(StatusReactionDefinition def) => LevelOf(def.First) >= 2 && LevelOf(def.Second) >= 2;

    /// <summary>
    /// 次に始められる継続型（武器枠番号の若い組が先）
    /// </summary>
    private StatusReactionDefinition? NextSustained() => YoungestPair(
        StatusReactions.Sustained, 2, def => !StateOf(def).Active && StateOf(def).Cooldown <= 0f);

    /// <summary>
    /// 崩壊している敵が動いた分を数え、ダメージを受ける回数を返す
    /// </summary>
    /// <param name="position">今の位置</param>
    public int TakeCollapse(Vector2 position)
    {
        if (!IsActive(StatusReaction.Collapse))
        {
            _collapsePosition = null;
            _collapseMoved = 0f;
            return 0;
        }
        float distance = _config.Reactions.Collapse.Distance;
        // 一気に飛び去る動き（回り込みなど）でも、1フレームに受けるのは1回まで
        _collapseMoved += Math.Min(distance, _collapsePosition?.DistanceTo(position) ?? 0f);
        _collapsePosition = position;
        if (_collapseMoved < distance)
        {
            return 0;
        }
        _collapseMoved -= distance;
        return 1;
    }

    /// <summary>
    /// 腐食のダメージが、掛け合わせで増えている倍率（増えていなければ 1）
    /// </summary>
    public float CorrosionBoost
    {
        get
        {
            float boost = 1f;
            if (IsActive(StatusReaction.Electrolysis))
            {
                boost *= _config.Reactions.Electrolysis.DivisorOf(IsEnhanced(StatusReaction.Electrolysis));
            }
            if (IsActive(StatusReaction.Permeation))
            {
                boost *= _config.Reactions.Permeation.MultiplierOf(IsEnhanced(StatusReaction.Permeation));
            }
            return boost;
        }
    }

    /// <summary>
    /// 起きている反応が、1回に与える最大 HP に対する割合（起きていなければ 0）
    /// </summary>
    public float HpRateOf(StatusReaction reaction) =>
        IsActive(reaction) ? _config.Reactions.HpDamage[reaction].RateOf(IsEnhanced(reaction)) : 0f;

    /// <summary>
    /// 最大 HP に対する割合のダメージに掛かる倍率
    /// </summary>
    public float HpDamageScale => _profile.HpDamageScale;

    /// <summary>
    /// 受けるダメージの倍率（停止している間は増える）
    /// </summary>
    public float DamageTakenScale => StopRemaining > 0f ? _config.Reactions.Halt.DamageTaken : 1f;

    /// <summary>
    /// 手順7: このフレームに受ける腐食のダメージ（なければ 0）
    /// </summary>
    /// <param name="delta">経過秒数</param>
    /// <param name="ticks">ダメージを受ける回数</param>
    public float TakeCorrosion(float delta, out int ticks)
    {
        ticks = 0;
        float perSecond = WeightedDamage(StatusElement.Corrosion);
        if (perSecond <= 0f)
        {
            _corrosionTimer = 0f;
            return 0f;
        }
        float interval = _config.Effects.CorrosionTickInterval;
        float amount = perSecond * interval;
        if (IsActive(StatusReaction.Electrolysis))
        {
            // 1回の量は変えず、間隔だけを短くする
            interval /= _config.Reactions.Electrolysis.DivisorOf(IsEnhanced(StatusReaction.Electrolysis));
        }
        if (IsActive(StatusReaction.Permeation))
        {
            amount *= _config.Reactions.Permeation.MultiplierOf(IsEnhanced(StatusReaction.Permeation));
        }
        _corrosionTimer += delta;
        ticks = (int)((_corrosionTimer + TIME_EPSILON) / interval);
        _corrosionTimer -= ticks * interval;
        return amount * ticks;
    }

    /// <summary>
    /// 射撃しない敵が動いた時間を進め、射撃とみなす回数を返す
    /// </summary>
    public int TakeBurnMoves(float delta)
    {
        if (LevelOf(StatusElement.Burn) == 0 || !CanMove)
        {
            return 0;
        }
        _burnMoveTimer += delta;
        int moves = (int)((_burnMoveTimer + TIME_EPSILON) / _config.Effects.BurnMoveInterval);
        _burnMoveTimer -= moves * _config.Effects.BurnMoveInterval;
        return moves;
    }

    /// <summary>
    /// 段階の変化を知らせる
    /// </summary>
    private void NotifyLevels()
    {
        for (int i = 0; i < _knownLevels.Length; i++)
        {
            var element = (StatusElement)i;
            int level = LevelOf(element);
            int count = CountOf(element);
            if (level == _knownLevels[i] && count == _knownCounts[i])
            {
                continue;
            }
            int from = _knownLevels[i];
            _knownLevels[i] = level;
            _knownCounts[i] = count;
            LevelChanged?.Invoke(element, from, level, count);
        }
    }
    #endregion 毎フレームの処理（11章の順に StatusField が呼ぶ）

    #region 効果
    /// <summary>
    /// 移動できるか
    /// </summary>
    public bool CanMove => StopRemaining <= 0f || !_profile.HaltStopsMovement;

    /// <summary>
    /// 射撃できるか
    /// </summary>
    public bool CanShoot => StopRemaining <= 0f;

    /// <summary>
    /// 移動速度の倍率
    /// </summary>
    public float MoveSpeedScale => CanMove ? 1f - ReductionOf(StatusElement.Freeze) : 0f;

    /// <summary>
    /// 発射間隔の倍率
    /// </summary>
    public float FireIntervalScale => 1f / (1f - ReductionOf(StatusElement.Shock));

    /// <summary>
    /// 防御の倍率
    /// </summary>
    public float DefenceScale => 1f - ReductionOf(StatusElement.ArmorBreak);

    /// <summary>
    /// 射撃1回の自損
    /// </summary>
    public StatusBurn BurnPerShot
    {
        get
        {
            float boost = 1f;
            if (IsActive(StatusReaction.Misfire))
            {
                boost *= _config.Reactions.Misfire.MultiplierOf(IsEnhanced(StatusReaction.Misfire));
            }
            bool spreading = IsActive(StatusReaction.Spreadfire);
            if (spreading)
            {
                boost *= _config.Reactions.Spreadfire.MultiplierOf(IsEnhanced(StatusReaction.Spreadfire));
            }
            return new StatusBurn(WeightedDamage(StatusElement.Burn) * boost, spreading, boost);
        }
    }

    /// <summary>
    /// 粉砕の倍率を取り出す（効くのは破甲の武器枠の、次の1発だけ。効かない命中では消費しない。
    /// SP スキルで破甲を Lv3 にしている間は、どの武器枠でもよい）
    /// </summary>
    /// <param name="slot">命中した武器枠（武器以外の攻撃は null）</param>
    public float TakeShatter(int? slot)
    {
        if (_shatterRemaining <= 0f || slot is not int index
            || (_slots[index].Element != StatusElement.ArmorBreak && !_infected[(int)StatusElement.ArmorBreak].IsLv3))
        {
            return 1f;
        }
        _shatterRemaining = 0f;
        return _shatterMultiplier;
    }

    /// <summary>
    /// 被弾したときに漏電で放つダメージを、当たる敵の最大 HP に対する割合で取り出す（漏電していない・間隔が空いていないなら 0）
    /// </summary>
    public float TakeLeakage()
    {
        if (!IsActive(StatusReaction.Leakage) || _leakageCooldown > 0f)
        {
            return 0f;
        }
        _leakageCooldown = _config.Reactions.Leakage.Interval;
        return HpRateOf(StatusReaction.Leakage);
    }

    /// <summary>
    /// 腐食・燃焼の合計。武器枠は寄与の大きい順に重みを掛けて足し、伝染分は単体で比べて大きいほうを使う
    /// </summary>
    private float WeightedDamage(StatusElement element)
    {
        Span<float> contributions = stackalloc float[SLOT_COUNT];
        for (int i = 0; i < SLOT_COUNT; i++)
        {
            contributions[i] = _slots[i].Element == element ? Contribution(_slots[i]) : 0f;
        }
        contributions.Sort();
        float total = 0f;
        // 重みのない5つ目からは、寄与しない
        for (int i = 0; i < Math.Min(SLOT_COUNT, _config.Effects.DamageStackWeights.Count); i++)
        {
            total += contributions[SLOT_COUNT - 1 - i] * _config.Effects.DamageStackWeights[i];
        }
        return Math.Max(total, Contribution(_infected[(int)element]));
    }

    private float Contribution(StatusGauge gauge) =>
        gauge.StatusPower * ByLevel(_config.Effects.DamageMultiplierByLevel, gauge.Level);

    /// <summary>
    /// 凍結・感電・破甲の低下率。武器枠は最大の Lv に残りの枠の分を足し、伝染分は単体で比べて大きいほうを使う
    /// </summary>
    private float ReductionOf(StatusElement element)
    {
        IReadOnlyList<float> byLevel = element switch
        {
            StatusElement.Freeze => _config.Effects.FreezeByLevel,
            StatusElement.Shock => _config.Effects.ShockByLevel,
            _ => _config.Effects.ArmorBreakByLevel,
        };
        Span<int> counts = stackalloc int[4];
        foreach (StatusGauge gauge in _slots)
        {
            if (gauge.Element == element)
            {
                counts[gauge.Level]++;
            }
        }
        // Lv の高いほうから数え、いちばん高いものに、ほかの分を足す（ダメージと同じで、5つ目からは寄与しない）
        int max = 0;
        float bonus = 0f;
        int left = _config.Effects.DamageStackWeights.Count;
        for (int level = counts.Length - 1; level > 0; level--)
        {
            for (; counts[level] > 0 && left > 0; counts[level]--, left--)
            {
                bonus += max == 0 ? 0f : ByLevel(_config.Effects.PercentStackBonusByLevel, level);
                max = Math.Max(max, level);
            }
        }
        return Math.Min(
            Math.Max(ByLevel(byLevel, max) + bonus, ByLevel(byLevel, _infected[(int)element].Level)), MAX_REDUCTION);
    }

    private static float ByLevel(IReadOnlyList<float> values, int level) => level == 0 ? 0f : values[level - 1];

    /// <summary>
    /// 低下率の上限（設定値を大きくしても、発射間隔が無限に延びないようにする）
    /// </summary>
    private const float MAX_REDUCTION = 0.95f;

    /// <summary>
    /// フレーム時間を足した誤差で、1フレーム遅れるのを防ぐ
    /// </summary>
    private const float TIME_EPSILON = 0.0005f;
    #endregion 効果
}
