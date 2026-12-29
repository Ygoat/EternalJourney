namespace EternalJourney.Cores.Models.Audio;

/// <summary>
/// 鳴らす音（音のファイルと、効果音の基準の音量に足す dB）
/// </summary>
/// <param name="Path">音のファイル</param>
/// <param name="GainDb">足す音量（dB）</param>
public readonly record struct SoundCue(string Path, float GainDb);
