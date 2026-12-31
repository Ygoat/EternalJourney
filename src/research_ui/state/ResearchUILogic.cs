namespace EternalJourney.ResearchUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;

/// <summary>
/// 研究UIロジックインターフェース
/// </summary>
public interface IResearchUILogic : ILogicBlock;

/// <summary>
/// 研究UIロジック
/// 研究開始 → 演出 → カード提示 → 1枚選択 → 効果適用、の流れを管理する。表示中はバトルを止める
/// </summary>
[Meta]
public partial class ResearchUILogic : LogicBlock, IResearchUILogic
{
    public ResearchUILogic()
    {
        // ステートを事前確保
        Set(new ResearchUIState.Hidden());
        Set(new ResearchUIState.Researching());
        Set(new ResearchUIState.Choosing());
        Set(new ResearchUIState.Picked());
    }

    /// <summary>
    /// 研究設定
    /// </summary>
    /// <param name="CardCount">提示するカード枚数</param>
    /// <param name="First">バトルで最初の研究の速さ</param>
    /// <param name="Repeat">2回目からの研究の速さ</param>
    public record Settings(int CardCount, Pace First, Pace Repeat)
    {
        /// <summary>
        /// これから行う研究の速さ（何度も見る演出は短くする）
        /// </summary>
        public Pace PaceFor(IBattleRepo battleRepo) => IsFirst(battleRepo) ? First : Repeat;
    }

    /// <summary>
    /// 研究の速さ
    /// </summary>
    /// <param name="Duration">溜めの長さ（秒）</param>
    /// <param name="AutoPickDelay">Auto モードでカードを見せてから選ぶまでの秒数</param>
    public record Pace(float Duration, float AutoPickDelay);

    /// <summary>
    /// このバトルで最初の研究か（まだカードを取っていない）
    /// </summary>
    public static bool IsFirst(IBattleRepo battleRepo) => battleRepo.AcquiredCards.Value.Count == 0;

    /// <summary>
    /// 演出中のタイトル
    /// </summary>
    public const string RESEARCHING_TITLE = "RESEARCHING";

    /// <summary>
    /// カード選択中のタイトル
    /// </summary>
    public const string CHOOSING_TITLE = "RESEARCH COMPLETE";

    /// <summary>
    /// Auto モードが選んだカードを見せている間の見出し
    /// </summary>
    public const string PICKED_TITLE = "CARD SELECTED";

    /// <summary>
    /// Auto モードが選んだカードを見せておく時間（秒）。その後で戦闘を再開する
    /// </summary>
    public const float PICKED_SHOW_TIME = 1.5f;

    /// <summary>
    /// カード1枚分の表示内容
    /// </summary>
    /// <param name="Rarity">レアリティ（色と輝きを決める）</param>
    /// <param name="Target">強化対象（窓に浮かべる紋章を決める）</param>
    /// <param name="TargetText">強化対象の表記</param>
    /// <param name="Name">カードの名前</param>
    /// <param name="Value">効果量（"+20%" など。ないカードは空）</param>
    /// <param name="Effect">何に効くか</param>
    /// <param name="RarityText">レアリティの表記</param>
    /// <param name="Hint">進化までの枚数（関係ないカードは空。効かないカードはその旨）</param>
    /// <param name="Works">今の装備で効くか（効かないカードは暗くする）</param>
    /// <param name="IconPath">種類の絵</param>
    public readonly record struct CardView(
        ResearchRarity Rarity, ResearchTarget Target, string TargetText, string Name,
        string Value, string Effect, string RarityText, string Hint, bool Works, string IconPath);

    /// <summary>
    /// カードを出すときの音（流れている BGM の調に合わせる）
    /// </summary>
    /// <param name="FanfarePath">カードが出るときのファンファーレ</param>
    /// <param name="ChimePitches">めくる音の高さ（1枚目から順に上がる）</param>
    /// <param name="AccentPitch">珍しいカードの音の高さ</param>
    public readonly record struct RevealSounds(string FanfarePath, IReadOnlyList<float> ChimePitches, float AccentPitch);

    /// <summary>
    /// 一番良いレアリティに合わせて、カードを出すときの音を選ぶ（レジェンド以上は長く華やかなものにする）
    /// </summary>
    public static RevealSounds SoundsFor(FanfareSet fanfare, ResearchRarity best) => new(
        best >= ResearchRarity.Legendary ? fanfare.GrandPath : fanfare.RevealPath, fanfare.ChimePitches, fanfare.AccentPitch);

    /// <summary>
    /// 今の装備では効かないカードに出す文
    /// </summary>
    public const string USELESS_HINT = "今の装備では効かない";

    /// <summary>
    /// 提示カードを表示内容に変換する
    /// </summary>
    /// <param name="cards">提示するカード</param>
    /// <param name="context">今の装備と、これまでの研究</param>
    public static IReadOnlyList<CardView> ToViews(IReadOnlyList<ResearchCard> cards, ResearchContext context)
    {
        IReadOnlyList<AcquiredCard> acquired = context.Acquired ?? Array.Empty<AcquiredCard>();
        var views = new CardView[cards.Count];
        for (int i = 0; i < cards.Count; i++)
        {
            ResearchCard card = cards[i];
            ResearchCardDefinition def = ResearchCardCatalog.Get(card.Type);
            bool works = ResearchCardScorer.Score(card, context) > 0f;
            // 進化のカードは、これから上がる段階の名前と働きを見せる
            int stage = EvolutionCatalog.Find(card.Type) is EvolutionDefinition evolution ? EvolutionCatalog.StageOf(evolution, acquired) + 1 : 0;
            // 重ねると数の増えるカードは、次の1枚で何が変わるかを見せる
            (string value, string subject) = card.Type switch
            {
                ResearchCardType.MultiShot => ShotLines.DescribeNext(context.Bonus, card.Rarity, context.Weapons),
                ResearchCardType.Escort => EscortSquad.DescribeNext(context.Bonus, card.Rarity),
                _ => (def.DescribeValue(card.Rarity), stage > 0 ? def.DescribeStage(stage) : def.DescribeSubject()),
            };
            views[i] = new CardView(
                card.Rarity, def.Target, ResearchCardCatalog.TargetLabel(def.Target),
                stage > 0 ? def.NameAt(stage) : TitleOf(def, card.Weapon),
                value, subject, card.Rarity.ToString().ToUpperInvariant(),
                works ? EvolutionCatalog.HintFor(card.Type, acquired, context.Weapons) : USELESS_HINT, works,
                ResearchCardCatalog.IconOf(card.Type, card.Weapon));
        }
        return views;
    }

    /// <summary>
    /// カードの題（追加砲塔は、名札に収まるよう武器の名前だけにする。追加砲塔であることは説明文に出る）
    /// </summary>
    private static string TitleOf(ResearchCardDefinition def, WeaponType? weapon) =>
        weapon is WeaponType added ? WeaponCatalog.Get(added).Name : def.Name;

    /// <summary>
    /// 引いたカードのうち一番高いレアリティ
    /// </summary>
    public static ResearchRarity BestRarity(IReadOnlyList<ResearchCard> cards) =>
        cards.Count == 0 ? ResearchRarity.Common : cards.Max(c => c.Rarity);

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 研究開始（Repo から通知）
        /// </summary>
        public readonly record struct ResearchStarted;

        /// <summary>
        /// フレーム処理
        /// </summary>
        public readonly record struct Process(double Delta);

        /// <summary>
        /// カード選択
        /// </summary>
        public readonly record struct CardSelected(int Index);

        /// <summary>
        /// 演出を飛ばす（画面タップ）
        /// </summary>
        public readonly record struct Skip;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 研究UIを開いた（バトル停止）
        /// </summary>
        /// <param name="Title">タイトル</param>
        /// <param name="BestRarity">一番高いレアリティ</param>
        /// <param name="FanfarePath">始まりのファンファーレ（流れている BGM に合うもの）</param>
        public readonly record struct Opened(string Title, ResearchRarity BestRarity, string FanfarePath);

        /// <summary>
        /// 演出の進み具合（0〜1）
        /// </summary>
        public readonly record struct Progress(float Ratio);

        /// <summary>
        /// カード提示
        /// </summary>
        /// <param name="Title">タイトル</param>
        /// <param name="Cards">提示するカード</param>
        /// <param name="BestRarity">一番高いレアリティ</param>
        /// <param name="Instant">めくる演出なしで一度に出す</param>
        /// <param name="Quick">めくる演出を速くする（2回目からの研究）</param>
        /// <param name="Sounds">カードを出すときの音</param>
        public readonly record struct CardsShown(
            string Title, IReadOnlyList<CardView> Cards, ResearchRarity BestRarity, bool Instant, bool Quick, RevealSounds Sounds);

        /// <summary>
        /// 研究UIを閉じた（バトル再開）
        /// </summary>
        public readonly record struct Closed;

        /// <summary>
        /// カードの登場演出を終わらせ、すべて出しきる
        /// </summary>
        public readonly record struct RevealSkipped;

        /// <summary>
        /// Auto モードがカードを選んだ
        /// </summary>
        /// <param name="Index">選んだカード</param>
        /// <param name="Title">見出し</param>
        public readonly record struct CardPicked(int Index, string Title);
    }
}

/// <summary>
/// 研究UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record ResearchUIState : LogicBlockState
{
    /// <summary>
    /// 今の装備と、これまでの研究（カードを引く・効くかを示す・自動で選ぶ、のどれも同じものを見る）
    /// </summary>
    protected ResearchContext Context()
    {
        IGameRepo gameRepo = Get<IGameRepo>();
        IBattleRepo battleRepo = Get<IBattleRepo>();
        IReadOnlyList<AcquiredCard> acquired = battleRepo.AcquiredCards.Value;
        return new ResearchContext(
            gameRepo.SelectedWeapons.Concat(ResearchContext.ExtraWeapons(acquired)).ToArray(), gameRepo.SelectedSkills, gameRepo.SelectedSpSkill,
            battleRepo.Research.Value, Get<ISaveRepo>().Settings.ResearchPolicy, acquired);
    }

    /// <summary>
    /// 非表示（研究開始待ち）
    /// </summary>
    public record Hidden : ResearchUIState, IGet<ResearchUILogic.Input.ResearchStarted>
    {
        public Hidden()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().ResearchStarted += OnResearchStarted;
                Get<IBattleRepo>().SetPaused(PauseReason.Research, false);
                Output(new ResearchUILogic.Output.Closed());
                // 次の研究を受け付けられるようになったことを伝える（Auto モードの研究室が再判定する）
                Get<IBattleRepo>().NotifyResearchFinished();
            });
            this.OnExit(() => Get<IBattleRepo>().ResearchStarted -= OnResearchStarted);
        }

        private void OnResearchStarted() => Input(new ResearchUILogic.Input.ResearchStarted());

        public Type On(in ResearchUILogic.Input.ResearchStarted input) => To<Researching>();
    }

    /// <summary>
    /// 研究中（演出）
    /// </summary>
    public record Researching : ResearchUIState, IGet<ResearchUILogic.Input.Process>, IGet<ResearchUILogic.Input.Skip>
    {
        /// <summary>
        /// 経過時間（OnEnterで初期化する）
        /// </summary>
        private float _elapsed;

        public Researching()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Get<IBattleRepo>().SetPaused(PauseReason.Research, true);
                // 先に抽選しておき、溜めの演出で一番良いレアリティの色をほのめかす
                Choosing choosing = Get<Choosing>();
                choosing.Cards = ResearchCardPicker.Draw(
                    Get<Random>(), Get<ResearchUILogic.Settings>().CardCount, Context());
                choosing.Instant = false;
                Output(new ResearchUILogic.Output.Opened(
                    ResearchUILogic.RESEARCHING_TITLE, ResearchUILogic.BestRarity(choosing.Cards),
                    FanfareCatalog.For(Get<IAppRepo>().Bgm.Value).StartPath));
            });
        }

        public Type On(in ResearchUILogic.Input.Process input)
        {
            float duration = Get<ResearchUILogic.Settings>().PaceFor(Get<IBattleRepo>()).Duration;
            _elapsed += (float)input.Delta;
            Output(new ResearchUILogic.Output.Progress(Math.Min(1f, _elapsed / duration)));
            if (_elapsed < duration)
            {
                return ToSelf();
            }

            return To<Choosing>();
        }

        public Type On(in ResearchUILogic.Input.Skip input)
        {
            // 溜めを飛ばして、カードを一度に出す
            Get<Choosing>().Instant = true;
            return To<Choosing>();
        }
    }

    /// <summary>
    /// カード選択中
    /// </summary>
    public record Choosing : ResearchUIState,
        IGet<ResearchUILogic.Input.CardSelected>,
        IGet<ResearchUILogic.Input.Process>,
        IGet<ResearchUILogic.Input.Skip>
    {
        /// <summary>
        /// 登場演出なしで出すか（溜めを飛ばしたとき）
        /// </summary>
        public bool Instant { get; set; }

        /// <summary>
        /// カードを見せてからの経過時間（OnEnterで初期化する）
        /// </summary>
        private float _elapsed;

        /// <summary>
        /// 提示中のカード（遷移前に設定される）
        /// </summary>
        public IReadOnlyList<ResearchCard> Cards { get; set; } = Array.Empty<ResearchCard>();

        public Choosing()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                ResearchRarity best = ResearchUILogic.BestRarity(Cards);
                Output(new ResearchUILogic.Output.CardsShown(
                    ResearchUILogic.CHOOSING_TITLE,
                    ResearchUILogic.ToViews(Cards, Context()),
                    best, Instant,
                    Quick: !ResearchUILogic.IsFirst(Get<IBattleRepo>()),
                    ResearchUILogic.SoundsFor(FanfareCatalog.For(Get<IAppRepo>().Bgm.Value), best)));
                Instant = false;
            });
        }

        public Type On(in ResearchUILogic.Input.Process input)
        {
            // Auto モードでは少し見せてから、今の装備と方針に一番合うカードを選ぶ
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (!battleRepo.AutoMode.Value)
            {
                return ToSelf();
            }
            _elapsed += (float)input.Delta;
            if (_elapsed < Get<ResearchUILogic.Settings>().PaceFor(battleRepo).AutoPickDelay)
            {
                return ToSelf();
            }
            int best = ResearchCardPicker.BestIndex(Cards, Context());
            battleRepo.ApplyResearchCard(Cards[best]);
            Output(new ResearchUILogic.Output.CardPicked(best, ResearchUILogic.PICKED_TITLE));
            return To<Picked>();
        }

        public Type On(in ResearchUILogic.Input.Skip input)
        {
            Output(new ResearchUILogic.Output.RevealSkipped());
            return ToSelf();
        }

        public Type On(in ResearchUILogic.Input.CardSelected input)
        {
            if (input.Index < 0 || input.Index >= Cards.Count)
            {
                return ToSelf();
            }
            Get<IBattleRepo>().ApplyResearchCard(Cards[input.Index]);
            return To<Hidden>();
        }
    }

    /// <summary>
    /// Auto モードが選んだカードを見せている（戦闘はまだ止めておく。タップすると待たずに再開する）
    /// </summary>
    public record Picked : ResearchUIState, IGet<ResearchUILogic.Input.Process>, IGet<ResearchUILogic.Input.Skip>
    {
        /// <summary>
        /// 残り時間（OnEnterで初期化する）
        /// </summary>
        private float _left;

        public Picked()
        {
            this.OnEnter(() => _left = ResearchUILogic.PICKED_SHOW_TIME);
        }

        public Type On(in ResearchUILogic.Input.Process input)
        {
            _left -= (float)input.Delta;
            return _left > 0f ? ToSelf() : To<Hidden>();
        }

        public Type On(in ResearchUILogic.Input.Skip input) => To<Hidden>();
    }
}
