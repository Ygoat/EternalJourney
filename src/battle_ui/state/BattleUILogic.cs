namespace EternalJourney.BattleUI.State;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;
using EternalJourney.SkillButton;
using Godot;

/// <summary>
/// バトルUIロジック
/// </summary>
public interface IBattleUILogic : ILogicBlock;

/// <summary>
/// アプリケーションロジック
/// </summary>
[Meta]
public partial class BattleUILogic : LogicBlock, IBattleUILogic
{
    public BattleUILogic()
    {
        // ステートを事前確保
        Set(new BattleUIState.InActive());
        Set(new BattleUIState.Active());
    }


    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 物理プロセス
        /// </summary>
        public readonly record struct PhysicsProcess(float Delta);

        /// <summary>
        /// バトル開始
        /// </summary>
        public readonly record struct BattleStarted;

        /// <summary>
        /// SPボタン押下
        /// </summary>
        public readonly record struct SPButtonPressed;

        /// <summary>
        /// Auto トグルの切り替え
        /// </summary>
        public readonly record struct AutoToggled(bool Enabled);

        /// <summary>
        /// メニューボタン押下
        /// </summary>
        public readonly record struct MenuPressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// スコア変化
        /// </summary>
        public readonly record struct ScoreChanged(string Text);

        /// <summary>
        /// 1分間に積み上げたダメージの変化
        /// </summary>
        /// <param name="Text">数字</param>
        /// <param name="Level">段階（<see cref="DamageLevel"/>）</param>
        /// <param name="Raised">段階が上がった（目立たせる）</param>
        public readonly record struct DamageChanged(string Text, int Level, bool Raised);

        /// <summary>
        /// 今の DPS の変化
        /// </summary>
        /// <param name="Text">表示（例: DPS 45）</param>
        /// <param name="Level">高さの段階（<see cref="DpsLevel"/>）</param>
        /// <param name="Raised">段階が上がった（目立たせる）</param>
        public readonly record struct DpsChanged(string Text, int Level, bool Raised);

        /// <summary>
        /// 1分間のダメージをスコアに換算した
        /// </summary>
        /// <param name="Damage">1分間のダメージ</param>
        /// <param name="Score">加算したスコア</param>
        /// <param name="Level">届いた段階（<see cref="DamageLevel"/>）</param>
        public readonly record struct DamageBonusShown(string Damage, string Score, int Level);

        /// <summary>
        /// スクラップ変化
        /// </summary>
        public readonly record struct ScrapChanged(string Text);

        /// <summary>
        /// ゲーム終了
        /// </summary>
        public readonly record struct GameOver;

        /// <summary>
        /// 船HP変化
        /// </summary>
        public readonly record struct ShipHpChanged(float Ratio, string Text);

        /// <summary>
        /// バトルUI起動
        /// </summary>
        public readonly record struct ActivateBattleUI;

        /// <summary>
        /// 経過時間の表示の変化（1秒ごと）
        /// </summary>
        public readonly record struct TimeChanged(string Text);

        /// <summary>
        /// Auto モードの状態（前のバトルから引き継いだ状態をトグルに反映する）
        /// </summary>
        public readonly record struct AutoModeChanged(bool Enabled);

        /// <summary>
        /// SPパーセント変化
        /// </summary>
        public readonly record struct SpPercentChanged(float Ratio, string Text, bool Ready);

        /// <summary>
        /// スキルのクールダウン倍率変化（研究効果）
        /// </summary>
        public readonly record struct SkillCooldownChanged(float Multiplier);

        /// <summary>
        /// 選択中のSPスキル（SPボタンに表示する）
        /// </summary>
        public readonly record struct SpSkillChanged(string Name, string IconPath, EffectTone Tone);

        /// <summary>
        /// スキルを自動で発動する（Auto モード）
        /// </summary>
        public readonly record struct ActivateSkill(int Index);

        /// <summary>
        /// 取得済み研究カードの変化
        /// </summary>
        /// <param name="Cards">アイコン</param>
        /// <param name="Details">アイコンにマウスを乗せたときの説明（アイコンと同じ順）</param>
        public readonly record struct AcquiredCardsChanged(IReadOnlyList<AcquiredCardIcon> Cards, IReadOnlyList<InfoEntry> Details);

        /// <summary>
        /// 船のまわりを見やすくするため、表示を半透明にする／戻す（マウスを近づけると、はっきり見える）
        /// </summary>
        public readonly record struct HudFadeChanged(bool Faded);

        /// <summary>
        /// 脅威レベルの変化
        /// </summary>
        /// <param name="Text">表示（例: THREAT LV 3）</param>
        /// <param name="Raised">レベルが上がった（目立たせる）</param>
        public readonly record struct ThreatChanged(string Text, bool Raised);

        /// <summary>
        /// ボス接近の警告を出す
        /// </summary>
        public readonly record struct BossWarning(string Title, string Subtitle, string BossName);

        /// <summary>
        /// ボスの耐久ゲージ
        /// </summary>
        public readonly record struct BossHpChanged(float Ratio);

        /// <summary>
        /// 船が撃墜された（表示をすべて消す）
        /// </summary>
        public readonly record struct Dismissed;

        /// <summary>
        /// ボスを倒した（ゲージを消す）
        /// </summary>
        public readonly record struct BossCleared;
    }

    /// <summary>
    /// 取得済みカードのアイコン1つ分の表示内容
    /// </summary>
    /// <param name="IconPath">絵</param>
    /// <param name="CountText">枚数（1枚なら空）</param>
    /// <param name="Rarity">いちばん高いレアリティ（枠の色）</param>
    public readonly record struct AcquiredCardIcon(string IconPath, string CountText, ResearchRarity Rarity);

    /// <summary>
    /// ボス接近の警告の見出し
    /// </summary>
    public const string WARNING_TITLE = "WARNING";

    /// <summary>
    /// ボス接近の警告の補足
    /// </summary>
    public const string WARNING_SUBTITLE = "HUGE ENEMY APPROACHING";

    /// <summary>
    /// 取得済みカードの、種類ごとの説明（アイコンと同じ順に並ぶ）
    /// </summary>
    public static IReadOnlyList<InfoEntry> ToDetails(IReadOnlyList<AcquiredCard> cards) =>
        AcquiredResearch.Merge(cards).Select(item => item.ToInfo()).ToArray();

    /// <summary>
    /// 取得済みカードを、種類ごとのアイコンに変換する（取った順に並ぶ）
    /// </summary>
    public static IReadOnlyList<AcquiredCardIcon> ToIcons(IReadOnlyList<AcquiredCard> cards) =>
        AcquiredResearch.Merge(cards)
            .Select(item => new AcquiredCardIcon(item.IconPath, item.Count > 1 ? $"{item.Count}" : "", item.BestRarity)).ToArray();

    /// <summary>
    /// HP の文字（小数第1位まで）。残りがわずかでも 0.0 に見えないよう、端数は切り上げる
    /// </summary>
    public static string HpText(float current, float max, float shell)
    {
        string added = shell > 0f ? $" +{Tenths(shell)}" : "";
        return $"HP {Tenths(current)} / {Tenths(max)}{added}";
    }

    /// <summary>
    /// ダメージの文字。1つずつ積み上がるのが分かるよう、100万までは略さない
    /// </summary>
    public static string DamageText(int value) =>
        value < 1_000_000 ? value.ToString("N0", CultureInfo.InvariantCulture) : CompactNumber.Of(value);

    private static string Tenths(float value) =>
        // 計算の誤差で、ちょうどの値まで切り上げてしまわないようにする
        (MathF.Max(0f, MathF.Ceiling((value * 10f) - 0.01f)) / 10f).ToString("0.0", CultureInfo.InvariantCulture);

    // 不必要なヒープの割り当てを減らすために、入力と出力は読み取り専用のレコード構造体（readonly record struct）にすべき

}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleUIState : LogicBlockState
{
    /// <summary>
    /// 非アクティブ（バトル開始待ち）
    /// </summary>
    public record InActive : BattleUIState, IGet<BattleUILogic.Input.BattleStarted>
    {
        public InActive()
        {
            this.OnEnter(() => Get<IBattleRepo>().BattleStarted += OnBattleStarted);
            this.OnExit(() => Get<IBattleRepo>().BattleStarted -= OnBattleStarted);
        }

        private void OnBattleStarted() => Input(new BattleUILogic.Input.BattleStarted());

        public Type On(in BattleUILogic.Input.BattleStarted input)
        {
            IBattleUI battleUI = Get<IBattleUI>();
            ISkillButton[] slots = { battleUI.SkillButton1, battleUI.SkillButton2, battleUI.SkillButton3, battleUI.SkillButton4 };
            var skills = Get<IGameRepo>().SelectedSkills;
            for (int i = 0; i < slots.Length && i < skills.Count; i++)
            {
                SkillDefinition skill = SkillCatalog.Get(skills[i]);
                slots[i].SetLabel(skill.ButtonLabel ?? skill.Name);
                slots[i].SetBaseCooldown(skill.Cooldown);
                slots[i].SetIcon(skill.IconPath, skill.Tone);
                slots[i].Activated += battleUI.GetSkill(skills[i]).Activate;
            }
            SpSkillDefinition sp = SpSkillCatalog.Get(Get<IGameRepo>().SelectedSpSkill);
            Output(new BattleUILogic.Output.SpSkillChanged(sp.Name, sp.IconPath, sp.Tone));
            Output(new BattleUILogic.Output.ActivateBattleUI());
            // Auto モードで自動発動の対象にするのは、スキルを割り当てたスロットだけ
            Get<Active>().AssignedSkillCount = Math.Min(slots.Length, skills.Count);
            return To<Active>();
        }
    }

    /// <summary>
    /// アクティブ（バトル中）
    /// </summary>
    public record Active : BattleUIState,
        IGet<BattleUILogic.Input.PhysicsProcess>,
        IGet<BattleUILogic.Input.SPButtonPressed>,
        IGet<BattleUILogic.Input.AutoToggled>,
        IGet<BattleUILogic.Input.MenuPressed>
    {
        /// <summary>
        /// スキルを割り当てたスロット数（遷移前に設定される）
        /// </summary>
        public int AssignedSkillCount { get; set; }

        /// <summary>
        /// Auto モード購読用バインディング
        /// </summary>
        private AutoValue<bool>.Binding? _autoBinding;

        /// <summary>
        /// スコア購読用バインディング
        /// </summary>
        private AutoValue<int>.Binding? _scoreBinding;

        /// <summary>
        /// スクラップ購読用バインディング
        /// </summary>
        private AutoValue<int>.Binding? _scrapBinding;

        /// <summary>
        /// 研究効果購読用バインディング
        /// </summary>
        private AutoValue<ResearchBonus>.Binding? _researchBinding;

        /// <summary>
        /// 取得済みカード購読用バインディング
        /// </summary>
        private AutoValue<IReadOnlyList<AcquiredCard>>.Binding? _acquiredBinding;

        private AutoValue<int>.Binding? _threatBinding;

        private AutoValue<bool>.Binding? _sunkBinding;

        /// <summary>
        /// 戦闘が始まったかの購読
        /// </summary>
        private AutoValue<bool>.Binding? _engagedBinding;

        /// <summary>
        /// 直前の脅威レベル（上がったときだけ目立たせる。OnEnterで初期化する）
        /// </summary>
        private int _lastThreat = -1;

        /// <summary>
        /// 戦った時間（秒。一時停止中は進まない。OnEnterで初期化する）
        /// </summary>
        private double _elapsed;

        private int _shownSecond = -1;

        /// <summary>
        /// 表示しているダメージ（積み上がる様子が見えるよう、実際の値へ少し遅れて追いつかせる。OnEnterで初期化する）
        /// </summary>
        private float _rolling;

        private int _shownDamage = -1;

        private int _damageLevel;

        /// <summary>
        /// 表示している DPS と、その段階（OnEnterで初期化する）
        /// </summary>
        private int _shownDps = -1;

        private int _dpsLevel;

        /// <summary>
        /// 実際のダメージに追いつく速さ（1秒あたりに縮める差の割合）
        /// </summary>
        private const float ROLL_SPEED = 8f;

        /// <summary>
        /// 追いつく速さの下限（1秒あたりのダメージ）
        /// </summary>
        private const float ROLL_MIN = 20f;

        public Active()
        {
            this.OnEnter(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                _elapsed = 0;
                _hp = default;
                _shell = 0f;
                _shownSecond = -1;
                UpdateTime();
                ResetDamage();
                _shownDps = -1;
                _dpsLevel = 0;
                ShowDps();
                // 前のバトルの Auto の状態を引き継ぐ
                battleRepo.SetAutoMode(Get<ISaveRepo>().Settings.AutoMode);
                Output(new BattleUILogic.Output.AutoModeChanged(battleRepo.AutoMode.Value));
                // 購読登録時に現在値が即時通知される
                _scoreBinding = battleRepo.Score.Bind();
                _scoreBinding.OnValue(OnScoreCountUp);
                _scrapBinding = battleRepo.Scrap.Bind();
                _scrapBinding.OnValue(OnScrapCountUp);
                _researchBinding = battleRepo.Research.Bind();
                _researchBinding.OnValue(OnResearchChanged);
                _acquiredBinding = battleRepo.AcquiredCards.Bind();
                _acquiredBinding.OnValue(OnAcquiredCardsChanged);
                _autoBinding = battleRepo.AutoMode.Bind();
                _autoBinding.OnValue(OnAutoModeChanged);
                _lastThreat = -1;
                _threatBinding = battleRepo.ThreatLevel.Bind();
                _threatBinding.OnValue(OnThreatChanged);
                _sunkBinding = battleRepo.ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
                // 始まりの演出の間ははっきり見せ、敵が来るようになったら半透明にする
                _engagedBinding = battleRepo.Engaged.Bind();
                _engagedBinding.OnValue(OnEngagedChanged);
                battleRepo.BossWarning += OnBossWarning;
                battleRepo.BossHpChanged += OnBossHpChanged;
                battleRepo.BossDefeated += OnBossDefeated;
                battleRepo.ShipHpChanged += OnShipHpChanged;
                battleRepo.GameOverOccurred += OnGameOver;
                battleRepo.SpPercentChanged += OnSpPercentChanged;
                battleRepo.ShipShellChanged += OnShipShellChanged;
                battleRepo.DamageBonusEarned += OnDamageBonusEarned;
            });
            this.OnExit(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                _scoreBinding?.Dispose();
                _scoreBinding = null;
                _scrapBinding?.Dispose();
                _scrapBinding = null;
                _researchBinding?.Dispose();
                _researchBinding = null;
                _acquiredBinding?.Dispose();
                _acquiredBinding = null;
                _autoBinding?.Dispose();
                _autoBinding = null;
                _threatBinding?.Dispose();
                _threatBinding = null;
                _sunkBinding?.Dispose();
                _sunkBinding = null;
                _engagedBinding?.Dispose();
                _engagedBinding = null;
                battleRepo.BossWarning -= OnBossWarning;
                battleRepo.BossHpChanged -= OnBossHpChanged;
                battleRepo.BossDefeated -= OnBossDefeated;
                battleRepo.ShipHpChanged -= OnShipHpChanged;
                battleRepo.GameOverOccurred -= OnGameOver;
                battleRepo.SpPercentChanged -= OnSpPercentChanged;
                battleRepo.ShipShellChanged -= OnShipShellChanged;
                battleRepo.DamageBonusEarned -= OnDamageBonusEarned;
            });
        }

        private void OnThreatChanged(int level)
        {
            Output(new BattleUILogic.Output.ThreatChanged(EnemyWave.LevelText(level), _lastThreat >= 0 && level > _lastThreat));
            _lastThreat = level;
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Output(new BattleUILogic.Output.Dismissed());
            }
        }

        /// <summary>
        /// 戦闘が始まったら、表示を半透明にする
        /// </summary>
        private void OnEngagedChanged(bool engaged) => Output(new BattleUILogic.Output.HudFadeChanged(engaged));

        private void OnBossWarning() =>
            Output(new BattleUILogic.Output.BossWarning(
                BattleUILogic.WARNING_TITLE, BattleUILogic.WARNING_SUBTITLE, EnemyCatalog.Get(Get<IBattleRepo>().CurrentBoss).Name));

        private void OnBossHpChanged(float current, float max) =>
            Output(new BattleUILogic.Output.BossHpChanged(max > 0f ? Math.Clamp(current / max, 0f, 1f) : 0f));

        private void OnBossDefeated() => Output(new BattleUILogic.Output.BossCleared());

        public void OnScoreCountUp(int currentScore) =>
            Output(new BattleUILogic.Output.ScoreChanged($"Score: {CompactNumber.Of(currentScore)}"));

        public void OnScrapCountUp(int currentScrap) =>
            Output(new BattleUILogic.Output.ScrapChanged($"Scrap: {CompactNumber.Of(currentScrap)}"));

        public void OnResearchChanged(ResearchBonus bonus) =>
            Output(new BattleUILogic.Output.SkillCooldownChanged(bonus.CooldownMultiplier));

        public void OnAcquiredCardsChanged(IReadOnlyList<AcquiredCard> cards) =>
            Output(new BattleUILogic.Output.AcquiredCardsChanged(BattleUILogic.ToIcons(cards), BattleUILogic.ToDetails(cards)));

        /// <summary>
        /// 船のHP（追加HPだけが変わったときにも、表示を作り直すために覚える。OnEnterで初期化する）
        /// </summary>
        private (float Current, float Max) _hp;

        private float _shell;

        public void OnShipHpChanged(float currentHp, float maxHp)
        {
            _hp = (currentHp, maxHp);
            ShowHp();
        }

        private void OnShipShellChanged(float shell)
        {
            _shell = shell;
            ShowHp();
        }

        private void ShowHp()
        {
            Output(new BattleUILogic.Output.ShipHpChanged(
                CalcHpGaugeRatio(_hp.Current, _hp.Max), BattleUILogic.HpText(_hp.Current, _hp.Max, _shell)));
        }

        public void OnGameOver()
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            Get<IGameRepo>().SaveResult(new BattleResult(
                battleRepo.Score.Value,
                (float)_elapsed,
                battleRepo.NumEnemyDestroyed.Value,
                battleRepo.BossDefeatedCount,
                battleRepo.ThreatLevel.Value + 1,
                battleRepo.Stage.Id,
                battleRepo.Findings,
                battleRepo.ShipSunk.Value,
                battleRepo.DamageReport,
                battleRepo.MaxMinuteDamage,
                battleRepo.MaxDps));
            Get<IGameRepo>().NotifyGameOver();
            Output(new BattleUILogic.Output.GameOver());
        }

        public Type On(in BattleUILogic.Input.PhysicsProcess input)
        {
            // 始まりの演出の間は、時間を数えず、Auto のスキルも温存する
            if (!Get<IBattleRepo>().Engaged.Value)
            {
                return ToSelf();
            }
            _elapsed += input.Delta;
            UpdateTime();
            Get<IBattleRepo>().AdvanceDamageMeter(input.Delta);
            RollDamage(input.Delta);
            ShowDps();
            if (Get<IBattleRepo>().AutoMode.Value)
            {
                // Auto モード: クールダウンが明けたスキルをすぐ発動する
                IBattleUI battleUI = Get<IBattleUI>();
                ISkillButton[] slots = { battleUI.SkillButton1, battleUI.SkillButton2, battleUI.SkillButton3, battleUI.SkillButton4 };
                for (int i = 0; i < AssignedSkillCount && i < slots.Length; i++)
                {
                    if (slots[i].IsReady)
                    {
                        Output(new BattleUILogic.Output.ActivateSkill(i));
                    }
                }
            }
            return ToSelf();
        }

        public Type On(in BattleUILogic.Input.SPButtonPressed input)
        {
            Get<IBattleRepo>().ActivateSP();
            return ToSelf();
        }

        public Type On(in BattleUILogic.Input.AutoToggled input)
        {
            Get<IBattleRepo>().SetAutoMode(input.Enabled);
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetSettings(saveRepo.Settings with { AutoMode = input.Enabled });
            return ToSelf();
        }

        /// <summary>
        /// 秒が変わったときだけ表示を更新する
        /// </summary>
        private void UpdateTime()
        {
            int second = (int)_elapsed;
            if (second != _shownSecond)
            {
                _shownSecond = second;
                Output(new BattleUILogic.Output.TimeChanged($"Time: {TimeText.Format(second)}"));
            }
        }

        /// <summary>
        /// 0 から積み上げ直す
        /// </summary>
        private void ResetDamage()
        {
            _rolling = 0f;
            _shownDamage = -1;
            _damageLevel = 0;
            ShowDamage();
        }

        /// <summary>
        /// 表示しているダメージを、実際の値へ近づける
        /// </summary>
        private void RollDamage(float delta)
        {
            float total = Get<IBattleRepo>().MinuteDamage;
            float step = MathF.Max((total - _rolling) * ROLL_SPEED, ROLL_MIN) * delta;
            _rolling = MathF.Min(total, _rolling + step);
            ShowDamage();
        }

        /// <summary>
        /// 数字が変わったときだけ表示を更新する
        /// </summary>
        private void ShowDamage()
        {
            int shown = (int)_rolling;
            if (shown == _shownDamage)
            {
                return;
            }
            _shownDamage = shown;
            int level = DamageLevel.Of(shown);
            Output(new BattleUILogic.Output.DamageChanged(BattleUILogic.DamageText(shown), level, level > _damageLevel));
            _damageLevel = level;
        }

        /// <summary>
        /// 数字が変わったときだけ DPS の表示を更新する
        /// </summary>
        private void ShowDps()
        {
            float dps = Get<IBattleRepo>().Dps;
            int shown = (int)MathF.Round(dps);
            if (shown == _shownDps)
            {
                return;
            }
            _shownDps = shown;
            int level = DpsLevel.Of(dps, _dpsLevel);
            Output(new BattleUILogic.Output.DpsChanged($"DPS {BattleUILogic.DamageText(shown)}", level, level > _dpsLevel));
            _dpsLevel = level;
        }

        private void OnDamageBonusEarned(DamageBonus bonus)
        {
            Output(new BattleUILogic.Output.DamageBonusShown(
                $"DMG {BattleUILogic.DamageText((int)bonus.Damage)}",
                $"SCORE +{BattleUILogic.DamageText(bonus.Score)}",
                DamageLevel.Of(bonus.Damage)));
            ResetDamage();
        }

        public Type On(in BattleUILogic.Input.MenuPressed input)
        {
            Get<IBattleRepo>().RequestMenu();
            return ToSelf();
        }

        public void OnSpPercentChanged(float spPercent)
        {
            bool ready = spPercent >= 100f;
            Output(new BattleUILogic.Output.SpPercentChanged(
                spPercent / 100f,
                ready ? "SP READY!" : $"SP {Mathf.FloorToInt(spPercent)}%",
                ready));
            TryAutoSp();
        }

        private void OnAutoModeChanged(bool enabled)
        {
            if (enabled)
            {
                TryAutoSp();
            }
        }

        /// <summary>
        /// Auto モードで SP が満タンなら発動する
        /// </summary>
        private void TryAutoSp()
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (battleRepo.AutoMode.Value && battleRepo.SpPercent >= 100f)
            {
                battleRepo.ActivateSP();
            }
        }

        public float CalcHpGaugeRatio(float currentHp, float maxHp)
        {
            float ratio = maxHp > 0f ? currentHp / maxHp : 0f;
            return ratio;
        }
    }
}
