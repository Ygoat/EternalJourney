namespace EternalJourney.Codex.State;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;

/// <summary>
/// 図鑑画面のタブ
/// </summary>
public enum CodexTab
{
    Achievement,
    Enemy,
    Boss,
    Weapon,
    Card,
    History,
}

/// <summary>
/// 実績の行の見た目
/// </summary>
public enum AchievementLook
{
    /// <summary>
    /// まだ達成していない
    /// </summary>
    InProgress,

    /// <summary>
    /// 達成して、報酬を受け取れる
    /// </summary>
    Claimable,

    /// <summary>
    /// 報酬を受け取った
    /// </summary>
    Claimed,
}

/// <summary>
/// 図鑑ロジックインターフェース
/// </summary>
public interface ICodexLogic : ILogicBlock;

/// <summary>
/// 図鑑ロジック。実績の進みと報酬、これまでに会った敵・ボス・武器・カード、最近の戦歴を見せる
/// </summary>
[Meta]
public partial class CodexLogic : LogicBlock, ICodexLogic
{
    public CodexLogic()
    {
        // ステートを事前確保
        Set(new CodexState.Closed());
        Set(new CodexState.Achievements());
        Set(new CodexState.Entries());
        Set(new CodexState.History());
    }

    /// <summary>
    /// 選んでいるものがない
    /// </summary>
    public const int NO_SELECTION = -1;

    /// <summary>
    /// まだ載っていないものの名前
    /// </summary>
    public const string UNKNOWN = "？？？";

    /// <summary>
    /// 戦歴の説明に出す、与ダメージの内訳の数
    /// </summary>
    public const int DAMAGE_STATS = 4;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 開く
        /// </summary>
        public readonly record struct Requested;

        /// <summary>
        /// タブを選んだ
        /// </summary>
        public readonly record struct TabPressed(CodexTab Tab);

        /// <summary>
        /// 図鑑の項目・戦歴の1行を選んだ
        /// </summary>
        public readonly record struct ItemPressed(int Index);

        /// <summary>
        /// 実績の報酬を受け取るボタンを押した
        /// </summary>
        public readonly record struct ClaimPressed;

        /// <summary>
        /// 閉じるボタンを押した
        /// </summary>
        public readonly record struct ClosePressed;
    }

    /// <summary>
    /// 実績1行分の表示
    /// </summary>
    /// <param name="Name">名前</param>
    /// <param name="Description">条件</param>
    /// <param name="Progress">進み（例: 230 / 1,000）</param>
    /// <param name="Ratio">進みの割合（0〜1）</param>
    /// <param name="Reward">もらえるコア、または受取済みの知らせ</param>
    /// <param name="Look">行の見た目</param>
    public readonly record struct AchievementRowView(
        string Name, string Description, string Progress, float Ratio, string Reward, AchievementLook Look);

    /// <summary>
    /// 図鑑の項目1つ分の表示
    /// </summary>
    /// <param name="Label">名前（載っていなければ伏せる）</param>
    /// <param name="IconPath">絵</param>
    /// <param name="Known">載っているか（載っていなければ影だけ見せる）</param>
    public readonly record struct EntryView(string Label, string IconPath, bool Known);

    /// <summary>
    /// 戦歴1行分の表示
    /// </summary>
    /// <param name="Stage">戦ったステージ</param>
    /// <param name="Date">終わった日時</param>
    /// <param name="Score">スコア</param>
    /// <param name="Detail">時間と脅威レベル</param>
    /// <param name="Best">自己ベストのスコアか</param>
    public readonly record struct BattleRowView(string Stage, string Date, string Score, string Detail, bool Best);

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 画面を出す／隠す
        /// </summary>
        public readonly record struct VisibilityChanged(bool Visible);

        /// <summary>
        /// 持っているコア
        /// </summary>
        public readonly record struct CoresChanged(string Text);

        /// <summary>
        /// 実績の一覧
        /// </summary>
        /// <param name="Rows">行</param>
        /// <param name="Count">達成した数の表示</param>
        /// <param name="ClaimText">受け取りボタンの文字</param>
        /// <param name="CanClaim">受け取れるものがあるか</param>
        public readonly record struct AchievementsChanged(
            IReadOnlyList<AchievementRowView> Rows, string Count, string ClaimText, bool CanClaim);

        /// <summary>
        /// 図鑑の一覧
        /// </summary>
        /// <param name="Tab">タブ</param>
        /// <param name="Items">項目</param>
        /// <param name="Count">載っている数の表示</param>
        /// <param name="Large">絵の大きい項目か（ボス）</param>
        public readonly record struct EntriesChanged(CodexTab Tab, IReadOnlyList<EntryView> Items, string Count, bool Large);

        /// <summary>
        /// 戦歴の一覧
        /// </summary>
        /// <param name="Rows">行（新しい順）</param>
        /// <param name="Count">件数の表示</param>
        public readonly record struct HistoryChanged(IReadOnlyList<BattleRowView> Rows, string Count);

        /// <summary>
        /// 選んでいる項目
        /// </summary>
        public readonly record struct SelectionChanged(int Selected, IReadOnlyList<InfoEntry> Infos);

        /// <summary>
        /// 報酬を受け取った（演出用）
        /// </summary>
        public readonly record struct Claimed;
    }

    /// <summary>
    /// 図鑑のタブに並べる分類
    /// </summary>
    public static CodexKind KindOf(CodexTab tab) => tab switch
    {
        CodexTab.Boss => CodexKind.Boss,
        CodexTab.Weapon => CodexKind.Weapon,
        CodexTab.Card => CodexKind.Card,
        _ => CodexKind.Enemy,
    };

    /// <summary>
    /// 実績の行の表示
    /// </summary>
    public static AchievementRowView ToRow(AchievementDefinition achievement, AchievementState state)
    {
        string Number(long value) => achievement.IsTime ? TimeText.Format(value) : ProgressText.Cores(value);
        return new AchievementRowView(
            achievement.Name,
            achievement.Description,
            $"{Number(state.Current)} / {Number(achievement.Goal)}",
            (float)state.Current / achievement.Goal,
            state.Claimed ? "受取済" : $"+{achievement.Cores}",
            state.Claimed ? AchievementLook.Claimed : state.Done ? AchievementLook.Claimable : AchievementLook.InProgress);
    }

    /// <summary>
    /// 図鑑の項目の表示
    /// </summary>
    public static EntryView ToView(CodexEntry entry, ProgressData data)
    {
        bool known = data.IsKnown(entry);
        return new EntryView(known ? entry.Name : UNKNOWN, entry.IconPath, known);
    }

    /// <summary>
    /// 選んだ項目の説明（まだ載っていなければ手がかりだけ）
    /// </summary>
    public static InfoEntry Describe(CodexEntry entry, ProgressData data)
    {
        if (!data.IsKnown(entry))
        {
            return new InfoEntry("UNKNOWN / 未発見", UNKNOWN, "", entry.Hint, Array.Empty<InfoStat>());
        }
        int count = data.Codex.GetValueOrDefault(entry.Id);
        (string caption, InfoStat stat) = entry.Kind switch
        {
            CodexKind.Enemy => ("ENEMY", new InfoStat("撃破数", ProgressText.Cores(count))),
            CodexKind.Boss => ("BOSS", new InfoStat("撃破数", ProgressText.Cores(count))),
            CodexKind.Weapon => ("WEAPON", new InfoStat("強化", $"LV {data.LevelOf(entry.Id)}")),
            _ => ("RESEARCH", new InfoStat("取得数", ProgressText.Cores(count))),
        };
        return new InfoEntry(caption, entry.Name, entry.Trait, entry.Description, new[] { stat }, entry.IconPath);
    }

    /// <summary>
    /// 戦歴の行の表示
    /// </summary>
    /// <param name="record">バトル</param>
    /// <param name="bestScore">自己ベストのスコア</param>
    public static BattleRowView ToRow(BattleRecord record, int bestScore) => new(
        StageCatalog.Get(record.Stage).Name,
        DateOf(record),
        CompactNumber.Of(record.Score),
        $"{TimeText.Format(record.TimeSeconds)}   Threat LV {record.ThreatLevel}",
        record.Score > 0 && record.Score >= bestScore);

    /// <summary>
    /// 選んだバトルの説明（結果・構成・与ダメージの内訳）
    /// </summary>
    public static IReadOnlyList<InfoEntry> Describe(BattleRecord record)
    {
        string stage = StageCatalog.Get(record.Stage).Name;
        var stats = new List<InfoStat>
        {
            new("スコア", ProgressText.Cores(record.Score)),
            new("時間", TimeText.Format(record.TimeSeconds)),
            new("脅威", $"LV {record.ThreatLevel}"),
            new("撃破", ProgressText.Cores(record.Kills)),
            new("ボス", $"{record.Bosses}"),
        };
        // 最大値を測る前の古い記録には、値がない
        if (record.MaxDamage > 0f)
        {
            stats.Add(new("最大DMG", $"{ProgressText.Cores((int)record.MaxDamage)}/分"));
            stats.Add(new("最大DPS", ProgressText.Cores((int)MathF.Round(record.MaxDps))));
        }
        var result = new InfoEntry(
            DateOf(record), stage, record.Sunk ? "撃墜" : "帰還",
            record.Loadout is Loadout loadout ? BuildInfo.BodyOf(loadout) : "",
            stats);
        InfoStat[] shares = DamageStats(record.Damage);
        return shares.Length == 0
            ? new[] { result }
            : new[]
            {
                result,
                new InfoEntry($"与ダメージの内訳（掛け合わせ {record.Damage!.ReactionCount}回）", "", "", "", shares),
            };
    }

    /// <summary>
    /// 与ダメージの割合（多い順に DAMAGE_STATS 個まで）
    /// </summary>
    private static InfoStat[] DamageStats(DamageReport? report)
    {
        float total = report?.Shares.Sum(share => share.Damage) ?? 0f;
        return report is null || total <= 0f
            ? Array.Empty<InfoStat>()
            : report.Shares.OrderByDescending(share => share.Damage).Take(DAMAGE_STATS)
                .Select(share => new InfoStat(share.Name, $"{100f * share.Damage / total:0}%")).ToArray();
    }

    private static string DateOf(BattleRecord record) =>
        record.EndedAt.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture);
}

/// <summary>
/// 図鑑の状態定義
/// </summary>
[StateDiagram]
public abstract partial record CodexState : LogicBlockState
{
    /// <summary>
    /// 閉じている
    /// </summary>
    public record Closed : CodexState, IGet<CodexLogic.Input.Requested>
    {
        public Closed()
        {
            this.OnEnter(() => Get<IAppRepo>().CodexRequested += OnRequested);
            this.OnEnter(() => Output(new CodexLogic.Output.VisibilityChanged(false)));
            this.OnExit(() => Output(new CodexLogic.Output.VisibilityChanged(true)));
            this.OnExit(() => Get<IAppRepo>().CodexRequested -= OnRequested);
        }

        private void OnRequested() => Input(new CodexLogic.Input.Requested());

        public Type On(in CodexLogic.Input.Requested input) => To<Achievements>();
    }

    /// <summary>
    /// 開いている（タブで実績と図鑑を行き来する）
    /// </summary>
    public abstract record Open : CodexState,
        IGet<CodexLogic.Input.TabPressed>,
        IGet<CodexLogic.Input.ClosePressed>
    {
        public virtual Type On(in CodexLogic.Input.TabPressed input)
        {
            switch (input.Tab)
            {
                case CodexTab.Achievement:
                    return To<Achievements>();
                case CodexTab.History:
                    return To<History>();
                default:
                    Get<Entries>().Show(input.Tab);
                    return To<Entries>();
            }
        }

        public Type On(in CodexLogic.Input.ClosePressed input) => To<Closed>();
    }

    /// <summary>
    /// 実績を見ている
    /// </summary>
    public record Achievements : Open, IGet<CodexLogic.Input.ClaimPressed>
    {
        private AutoValue<ProgressData>.Binding? _progressBinding;

        public Achievements()
        {
            this.OnEnter(() =>
            {
                // 登録した時点で今の値が届くので、ここで最初の表示も済む
                _progressBinding = Get<IProgressRepo>().Progress.Bind();
                _progressBinding.OnValue(Refresh);
            });
            this.OnExit(() =>
            {
                _progressBinding?.Dispose();
                _progressBinding = null;
            });
        }

        public Type On(in CodexLogic.Input.ClaimPressed input)
        {
            if (Get<IProgressRepo>().ClaimAchievements() > 0)
            {
                Output(new CodexLogic.Output.Claimed());
            }
            return ToSelf();
        }

        private void Refresh(ProgressData data)
        {
            IProgressRepo repo = Get<IProgressRepo>();
            var states = AchievementCatalog.All
                .Select(achievement => (Achievement: achievement, State: repo.StateOf(achievement)))
                .ToArray();
            // 受け取れるもの → 挑戦中 → 受取済みの順に並べる
            CodexLogic.AchievementRowView[] rows = states
                .Select(pair => CodexLogic.ToRow(pair.Achievement, pair.State))
                .OrderBy(row => row.Look switch
                {
                    AchievementLook.Claimable => 0,
                    AchievementLook.InProgress => 1,
                    _ => 2,
                })
                .ToArray();
            int cores = repo.ClaimableAchievements.Sum(achievement => achievement.Cores);
            Output(new CodexLogic.Output.CoresChanged(ProgressText.Cores(data.Cores)));
            Output(new CodexLogic.Output.AchievementsChanged(
                rows,
                $"達成 {states.Count(pair => pair.State.Done)} / {states.Length}",
                cores > 0 ? $"まとめて受け取る  +{ProgressText.Cores(cores)}" : "受け取れる報酬はありません",
                cores > 0));
        }
    }

    /// <summary>
    /// 図鑑を見ている
    /// </summary>
    public record Entries : Open, IGet<CodexLogic.Input.ItemPressed>
    {
        private CodexTab _tab = CodexTab.Enemy;

        private IReadOnlyList<CodexEntry> _entries = Array.Empty<CodexEntry>();

        public Entries()
        {
            this.OnEnter(Refresh);
        }

        /// <summary>
        /// 見せるタブを決める（遷移の前に呼ぶ）
        /// </summary>
        public void Show(CodexTab tab)
        {
            _tab = tab;
            _entries = CodexCatalog.Of(CodexLogic.KindOf(tab));
        }

        /// <summary>
        /// 図鑑どうしの切り替えでは状態が変わらず OnEnter が呼ばれないので、ここで表示し直す
        /// </summary>
        public override Type On(in CodexLogic.Input.TabPressed input)
        {
            Type next = base.On(input);
            if (next == typeof(Entries))
            {
                Refresh();
            }
            return next;
        }

        public Type On(in CodexLogic.Input.ItemPressed input)
        {
            if (input.Index >= 0 && input.Index < _entries.Count)
            {
                Output(new CodexLogic.Output.SelectionChanged(
                    input.Index, new[] { CodexLogic.Describe(_entries[input.Index], Data) }));
            }
            return ToSelf();
        }

        private ProgressData Data => Get<IProgressRepo>().Progress.Value;

        private void Refresh()
        {
            ProgressData data = Data;
            Output(new CodexLogic.Output.EntriesChanged(
                _tab,
                _entries.Select(entry => CodexLogic.ToView(entry, data)).ToArray(),
                $"発見 {_entries.Count(data.IsKnown)} / {_entries.Count}",
                _tab == CodexTab.Boss));
            Output(new CodexLogic.Output.SelectionChanged(CodexLogic.NO_SELECTION, new[] { GuideOf(_tab) }));
        }

        private static InfoEntry GuideOf(CodexTab tab) => tab switch
        {
            CodexTab.Boss => InfoEntry.Guide("ボス", "各ステージの奥で待つ大物。一度会えば載る。"),
            CodexTab.Weapon => InfoEntry.Guide("武器", "船に積める武器。解放すると載る。"),
            CodexTab.Card => InfoEntry.Guide("研究カード", "戦闘中の研究で選べるカード。一度選ぶと載る。"),
            _ => InfoEntry.Guide("敵", "これまでに倒した敵の記録。影の敵は、まだ倒していない。"),
        };
    }

    /// <summary>
    /// 最近の戦歴を見ている
    /// </summary>
    public record History : Open, IGet<CodexLogic.Input.ItemPressed>
    {
        public History()
        {
            this.OnEnter(() =>
            {
                ISaveRepo saveRepo = Get<ISaveRepo>();
                IReadOnlyList<BattleRecord> history = saveRepo.History;
                Output(new CodexLogic.Output.HistoryChanged(
                    history.Select(record => CodexLogic.ToRow(record, saveRepo.Records.BestScore)).ToArray(),
                    $"最近のバトル {history.Count} / {BattleHistory.MAX}"));
                Output(new CodexLogic.Output.SelectionChanged(CodexLogic.NO_SELECTION, new[]
                {
                    history.Count > 0
                        ? InfoEntry.Guide("戦歴", $"最近{BattleHistory.MAX}回のバトルの記録。選ぶと、構成と与ダメージの内訳が見られる。")
                        : InfoEntry.Guide("戦歴", "まだ記録がない。バトルを終えると、ここに残る。"),
                }));
            });
        }

        public Type On(in CodexLogic.Input.ItemPressed input)
        {
            IReadOnlyList<BattleRecord> history = Get<ISaveRepo>().History;
            if (input.Index >= 0 && input.Index < history.Count)
            {
                Output(new CodexLogic.Output.SelectionChanged(input.Index, CodexLogic.Describe(history[input.Index])));
            }
            return ToSelf();
        }
    }
}
