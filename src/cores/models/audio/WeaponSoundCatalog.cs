namespace EternalJourney.Cores.Models.Audio;

using System;
using System.Collections.Generic;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 武器ごとの音。弾を撃つ武器は1発ごとの射撃音、照射する武器は出だしの音と、照射中に鳴り続ける音を持つ
/// </summary>
public static class WeaponSoundCatalog
{
    private const string SETS = "res://assets/sounds/sets/";
    private const string SYNTH = "res://assets/sounds/synth/";

    /// <summary>
    /// 出だしの音の音量（dB）
    /// </summary>
    private const float START_GAIN_DB = -5f;

    // 音量は、1挺で撃ち続けたときに同じ大きさに聞こえるよう揃えてある（測り方は tools/sound/loudness.py）
    private static readonly Dictionary<WeaponType, SoundCue> _shots = new()
    {
        [WeaponType.Normal] = new(SETS + "shot_normal.tres", -10f),
        [WeaponType.Penetrate] = new(SETS + "shot_penetrate.tres", -11f),
        [WeaponType.Explosion] = new(SETS + "shot_explosion.tres", -8f),
        [WeaponType.Scatter] = new(SETS + "shot_scatter.tres", -8f),

        // 増えた武器は、近い武器の音の高さを変えて使い分ける。音量は撃つ間隔に合わせてある（速く撃つものほど小さい）
        [WeaponType.Gatling] = new(SETS + "shot_normal.tres", -9.5f, 1.15f),
        [WeaponType.Sniper] = new(SETS + "shot_explosion.tres", -6f, 1.35f),
        [WeaponType.Homing] = new(SETS + "shot_normal.tres", -7.5f, 1.3f),
        [WeaponType.Boomerang] = new(SETS + "shot_penetrate.tres", -5f, 0.75f),
        [WeaponType.Wave] = new(SETS + "shot_penetrate.tres", -9f, 0.85f),
        [WeaponType.Ricochet] = new(SETS + "shot_normal.tres", -7.5f, 0.85f),
        [WeaponType.Virus] = new(SETS + "shot_penetrate.tres", -10f, 0.7f),
        [WeaponType.Leech] = new(SETS + "shot_normal.tres", -9f, 0.75f),
        [WeaponType.Thunder] = new(SETS + "shot_scatter.tres", -7f, 1.35f),
        [WeaponType.Missile] = new(SETS + "shot_explosion.tres", -8f, 1.15f),
        [WeaponType.SwarmMissile] = new(SETS + "shot_scatter.tres", -5f, 0.8f),
        [WeaponType.Mine] = new(SETS + "shot_explosion.tres", -8f, 0.75f),
        [WeaponType.Cluster] = new(SETS + "shot_explosion.tres", -8f, 0.9f),
        [WeaponType.Napalm] = new(SETS + "shot_explosion.tres", -8f, 0.8f),
        [WeaponType.CryoBomb] = new(SETS + "shot_explosion.tres", -7f, 1.25f),
        [WeaponType.PlasmaOrb] = new(SETS + "shot_explosion.tres", -8.5f, 0.65f),
    };

    private static readonly Dictionary<WeaponType, (SoundCue Start, SoundCue Loop)> _beams = new()
    {
        [WeaponType.Laser] = Beam("laser", -8.5f),
        [WeaponType.PiercingLaser] = Beam("piercing", -9.5f),
        [WeaponType.Flame] = Beam("flame", -10f),
        [WeaponType.Cold] = Beam("cold", -11.5f),
        [WeaponType.FreezeLaser] = Beam("piercing", -9.5f, 1.2f),
        [WeaponType.CorrosionLaser] = Beam("laser", -8.5f, 0.8f),
        [WeaponType.Tesla] = Beam("laser", -8.5f, 1.25f),
        [WeaponType.MegaBeam] = Beam("piercing", -8.5f, 0.65f),
        [WeaponType.Toxic] = Beam("cold", -11f, 0.75f),
        [WeaponType.PlasmaTorch] = Beam("flame", -10f, 1.3f),
    };

    private static (SoundCue Start, SoundCue Loop) Beam(string name, float loopGainDb, float pitch = 1f) =>
        (new(SYNTH + $"start_{name}.wav", START_GAIN_DB, pitch), new(SYNTH + $"beam_{name}.wav", loopGainDb, pitch));

    /// <summary>
    /// 照射し続ける武器か
    /// </summary>
    public static bool IsBeam(WeaponType type) => _beams.ContainsKey(type);

    /// <summary>
    /// 1発ごとの射撃音
    /// </summary>
    public static SoundCue Shot(WeaponType type) => _shots.TryGetValue(type, out SoundCue cue)
        ? cue
        : throw new ArgumentOutOfRangeException(nameof(type), type, "弾を撃つ武器ではありません");

    /// <summary>
    /// 照射の出だしの音
    /// </summary>
    public static SoundCue BeamStart(WeaponType type) => BeamOf(type).Start;

    /// <summary>
    /// 照射している間、鳴り続ける音
    /// </summary>
    public static SoundCue BeamLoop(WeaponType type) => BeamOf(type).Loop;

    private static (SoundCue Start, SoundCue Loop) BeamOf(WeaponType type) => _beams.TryGetValue(type, out var beam)
        ? beam
        : throw new ArgumentOutOfRangeException(nameof(type), type, "照射する武器ではありません");
}
