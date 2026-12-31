namespace EternalJourney.Enemy.Strategies.Movement;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// ボスの身のこなし（シーンに番号で残すので、並びを変えないこと）
/// </summary>
public enum BossManeuver
{
    /// <summary>
    /// 船の正面に戻る
    /// </summary>
    Front,

    /// <summary>
    /// 四隅のどれかへ移る（ゆっくりのときと、素早いときがある）
    /// </summary>
    Corner,

    /// <summary>
    /// 船の真横に付ける
    /// </summary>
    Flank,

    /// <summary>
    /// 身構えてから、一気に船の後ろへ回り込む（後ろにいれば正面へ戻る）
    /// </summary>
    Behind,

    /// <summary>
    /// 船のまわりを1周する
    /// </summary>
    Circle,
}

/// <summary>
/// ボス用の移動戦略。正面から登場し、構える → 移る、を身のこなしを変えながら繰り返す
/// </summary>
public class BossMovementStrategy : IMovementStrategy
{
    /// <summary>
    /// 動きの速さの基準にする移動速度（Status.Spd がこの値のとき等倍）
    /// </summary>
    public const float BASE_SPEED = 1.3f;

    /// <summary>
    /// 移るときの平均の速さ（px/秒）。登場・ゆっくり・素早い・突進・周回
    /// </summary>
    private const float ENTER_SPEED = 150f;

    private const float DRIFT_SPEED = 130f;

    private const float HOP_SPEED = 330f;

    private const float DASH_SPEED = 560f;

    private const float CIRCLE_SPEED = 250f;

    /// <summary>
    /// 1フレームで動く距離の上限（px）。船体に押されて道から外れても、瞬間移動しないようにする
    /// </summary>
    private const float MAX_STEP = 18f;

    /// <summary>
    /// 突進の前に身構える時間（秒）と、逆向きに引く距離（px）
    /// </summary>
    private const float WIND_UP_DURATION = 0.55f;

    private const float WIND_UP_DISTANCE = 42f;

    /// <summary>
    /// 構えている間に、道に沿って揺れる幅（px）
    /// </summary>
    private const float SWAY = 24f;

    /// <summary>
    /// これより近い所へは移らない（px）
    /// </summary>
    private const float MIN_TRAVEL = 90f;

    private enum Phase
    {
        Entering,
        Holding,
        WindingUp,
        Traveling,
    }

    private readonly IReadOnlyList<BossManeuver> _maneuvers;
    private readonly float _side;
    private readonly float _front;
    private readonly float _rear;
    private readonly float _holdDuration;
    private readonly Random _random;

    private Vector2 _center;
    private BossCourse? _course;
    private Phase _phase;
    private float _time;
    private float _duration;
    private float _lastElapsed;

    /// <summary>
    /// 道の上の今いる場所・次に着く場所
    /// </summary>
    private float _from;
    private float _to;

    /// <summary>
    /// 登場した場所（最初の計算で決まる）
    /// </summary>
    private Vector2? _entry;

    /// <summary>
    /// 今の身のこなし（同じものを続けて選ばないために覚える）
    /// </summary>
    public BossManeuver Current { get; private set; }

    /// <param name="maneuvers">使う身のこなし</param>
    /// <param name="side">船の中心から左右の道までの距離（px）</param>
    /// <param name="front">船の中心から船首側の道までの距離（px）</param>
    /// <param name="rear">船の中心から船尾側の道までの距離（px）</param>
    /// <param name="holdDuration">構えている時間の基準（秒）</param>
    /// <param name="random">乱数</param>
    public BossMovementStrategy(
        IReadOnlyList<BossManeuver> maneuvers, float side, float front, float rear, float holdDuration, Random random)
    {
        _maneuvers = maneuvers.Count > 0 ? maneuvers : new[] { BossManeuver.Front, BossManeuver.Corner };
        _side = side;
        _front = front;
        _rear = rear;
        _holdDuration = holdDuration;
        _random = random;
    }

    public void SetFormation(int index, int count, Vector2 shipCenter) => _center = shipCenter;

    public void Initialize(Vector2 targetPosition)
    {
        Reset();
        _course = new BossCourse(_center, _side, _front, _rear);
    }

    public void Reset()
    {
        _phase = Phase.Entering;
        _time = 0f;
        _duration = 0f;
        _lastElapsed = 0f;
        _from = 0f;
        _to = 0f;
        _entry = null;
        Current = BossManeuver.Front;
    }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        if (_course is not BossCourse course)
        {
            return Vector2.Zero;
        }
        _time += Mathf.Max(0f, elapsedTime - _lastElapsed);
        _lastElapsed = elapsedTime;
        float pace = speed / BASE_SPEED;
        Vector2 desired = _phase switch
        {
            Phase.Entering => Enter(course, currentPosition, pace),
            Phase.Holding => Hold(course, pace),
            Phase.WindingUp => WindUp(course, pace),
            _ => Travel(course, pace),
        };
        return (desired - currentPosition).LimitLength(MAX_STEP);
    }

    private Vector2 Enter(BossCourse course, Vector2 position, float pace)
    {
        if (_entry is not Vector2 entry)
        {
            entry = position;
            _entry = position;
            _duration = position.DistanceTo(course.PointAt(0f)) / (ENTER_SPEED * pace);
        }
        float t = Progress();
        if (t >= 1f)
        {
            StartHolding(pace, 0.6f);
        }
        // 減速しながら正面に着く
        return entry.Lerp(course.PointAt(0f), 1f - ((1f - t) * (1f - t)));
    }

    private Vector2 Hold(BossCourse course, float pace)
    {
        // 揺れは、構え始めと終わりで 0 にして、前後の動きとなめらかにつなぐ
        float envelope = Mathf.Clamp(Mathf.Min(_time, _duration - _time) / 0.5f, 0f, 1f);
        Vector2 point = course.PointAt(_from + (SWAY * envelope * Mathf.Sin(_time * 1.9f)));
        if (_time >= _duration)
        {
            Choose(course, pace);
        }
        return point + (Outward(point) * 8f * envelope * Mathf.Sin(_time * 3.1f));
    }

    private Vector2 WindUp(BossCourse course, float pace)
    {
        float t = Progress();
        float back = -Mathf.Sign(_to - _from) * WIND_UP_DISTANCE * Smooth(t);
        Vector2 point = course.PointAt(_from + back);
        if (t >= 1f)
        {
            _from += back;
            StartTraveling(DASH_SPEED * pace);
        }
        return point;
    }

    private Vector2 Travel(BossCourse course, float pace)
    {
        float t = Progress();
        Vector2 point = course.PointAt(Mathf.Lerp(_from, _to, Smooth(t)));
        if (t >= 1f)
        {
            _from = Mathf.PosMod(_to, course.Length);
            // 回り込んだ後は、長めに居座って攻める
            StartHolding(pace, Current == BossManeuver.Behind ? 1.5f : Current == BossManeuver.Circle ? 0.4f : 1f);
        }
        return point;
    }

    /// <summary>
    /// 次の身のこなしを選ぶ（同じものは続けない。今いる場所とほとんど変わらないものも選ばない）
    /// </summary>
    private void Choose(BossCourse course, float pace)
    {
        BossManeuver last = Current;
        foreach (BossManeuver maneuver in _maneuvers.Where(m => m != last).OrderBy(_ => _random.Next()).Append(BossManeuver.Corner))
        {
            if (Travel(course, maneuver) is not float travel)
            {
                continue;
            }
            Current = maneuver;
            _to = _from + travel;
            switch (maneuver)
            {
                case BossManeuver.Behind:
                    _phase = Phase.WindingUp;
                    _time = 0f;
                    _duration = WIND_UP_DURATION / pace;
                    return;
                case BossManeuver.Circle:
                    StartTraveling(CIRCLE_SPEED * pace);
                    return;
                default:
                    // 緩急を付ける
                    StartTraveling((_random.NextDouble() < 0.4 ? DRIFT_SPEED : HOP_SPEED) * pace);
                    return;
            }
        }
    }

    /// <summary>
    /// その身のこなしで動く、向きの付いた距離（動く必要がなければ null）
    /// </summary>
    private float? Travel(BossCourse course, BossManeuver maneuver)
    {
        if (maneuver == BossManeuver.Circle)
        {
            return RandomSign() * course.Length;
        }
        float[] targets = maneuver switch
        {
            BossManeuver.Corner => course.Corners,
            BossManeuver.Flank => course.Sides,
            // もう後ろにいるときは、正面へ突き抜ける
            BossManeuver.Behind => new[] { Mathf.Abs(course.Shortest(_from, course.Rear)) < course.Length / 4f ? course.Front : course.Rear },
            _ => new[] { course.Front },
        };
        float[] travels = targets.Select(target => course.Shortest(_from, target)).Where(travel => Mathf.Abs(travel) >= MIN_TRAVEL).ToArray();
        if (travels.Length == 0)
        {
            return null;
        }
        float shortest = travels[_random.Next(travels.Length)];
        // ちょうど反対側へは、どちら回りもありうる
        bool opposite = Mathf.Abs(shortest) > course.Length * 0.45f;
        return opposite && _random.Next(2) == 0 ? shortest - (Mathf.Sign(shortest) * course.Length) : shortest;
    }

    private void StartHolding(float pace, float rate)
    {
        _phase = Phase.Holding;
        _time = 0f;
        _duration = _holdDuration * rate * (0.8f + (0.4f * (float)_random.NextDouble())) / pace;
    }

    private void StartTraveling(float speed)
    {
        _phase = Phase.Traveling;
        _time = 0f;
        _duration = Mathf.Abs(_to - _from) / speed;
    }

    private float RandomSign() => _random.Next(2) == 0 ? -1f : 1f;

    private float Progress() => _duration > 0f ? Mathf.Clamp(_time / _duration, 0f, 1f) : 1f;

    private Vector2 Outward(Vector2 point) => _center.DirectionTo(point);

    /// <summary>
    /// ゆっくり動き出し、ゆっくり止まる
    /// </summary>
    private static float Smooth(float t) => t * t * (3f - (2f * t));
}
