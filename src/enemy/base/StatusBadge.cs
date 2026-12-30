namespace EternalJourney.Enemy.Base;

using EternalJourney.Cores.Models.Status;

/// <summary>
/// 敵に掛かっている状態異常の表示（属性ごとに1つ）
/// </summary>
/// <param name="Element">属性</param>
/// <param name="Level">段階（1〜3）</param>
/// <param name="Text">添える文字（Lv1 は空）</param>
public readonly record struct StatusBadge(StatusElement Element, int Level, string Text);
