namespace EternalJourney.Cores.Models.Audio;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 研究のファンファーレ一式（流れている BGM と同じ調・テンポ）
/// </summary>
/// <param name="StartPath">研究の始まり</param>
/// <param name="RevealPath">カードが出る</param>
/// <param name="GrandPath">レジェンド以上のカードが出る</param>
/// <param name="ChimePitches">カードをめくる音の高さ（1枚目から順に、主和音を駆け上がる）</param>
/// <param name="AccentPitch">珍しいカードの音の高さ（主音に合わせる）</param>
public record FanfareSet(
    string StartPath, string RevealPath, string GrandPath, IReadOnlyList<float> ChimePitches, float AccentPitch);

/// <summary>
/// BGM ごとの研究のファンファーレ
/// </summary>
public static class FanfareCatalog
{
    private const string DIR = "res://assets/sounds/fanfare/";

    /// <summary>
    /// 曲ごとのファイル名と、主和音の音・主音（もとの音がラなので、ラからの半音の数）
    /// </summary>
    private static readonly Dictionary<BgmTrack, FanfareSet> _sets = new()
    {
        // イ短調: ラ・ド・ミ
        [BgmTrack.Battle] = Create("battle", 0, 3, 7),
        // ホ短調: ミ・ソ・シ
        [BgmTrack.Boss] = Create("boss", -5, -2, 2),
        // イ長調: ラ・ド♯・ミ
        [BgmTrack.Nebula] = Create("nebula", 0, 4, 7),
        // ニ短調: レ・ファ・ラ
        [BgmTrack.Graveyard] = Create("graveyard", -7, -4, 0),
        // ホ短調: ミ・ソ・シ
        [BgmTrack.Fortress] = Create("fortress", -5, -2, 2),
    };

    private static FanfareSet Create(string name, params int[] chord) => new(
        $"{DIR}{name}_start.ogg", $"{DIR}{name}_reveal.ogg", $"{DIR}{name}_grand.ogg",
        chord.Concat(chord.Select(s => s + 12)).Select(PitchOf).ToArray(), PitchOf(chord[0]));

    /// <summary>
    /// 半音の数を再生の速さに直す
    /// </summary>
    public static float PitchOf(int semitones) => MathF.Pow(2f, semitones / 12f);

    /// <summary>
    /// 流れている BGM に合うファンファーレ（専用のものがない曲は、小惑星帯のものを使う）
    /// </summary>
    public static FanfareSet For(BgmTrack track) => _sets.TryGetValue(track, out FanfareSet? set) ? set : _sets[BgmTrack.Battle];
}
