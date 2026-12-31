namespace EternalJourney.Cores.Repositories;

using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using Godot;

/// <summary>
/// セーブデータの読み書き
/// </summary>
public interface ISaveStore
{
    /// <summary>
    /// 読み込む（まだない・壊れている場合は null）
    /// </summary>
    SaveData? Load();

    /// <summary>
    /// 書き込む
    /// </summary>
    void Save(SaveData data);

    /// <summary>
    /// 控えも含めて、ファイルをすべて消す
    /// </summary>
    void Delete();
}

/// <summary>
/// セーブデータを JSON ファイルに読み書きする
/// </summary>
public class SaveStore : ISaveStore
{
    /// <summary>
    /// セーブファイルの既定の場所
    /// </summary>
    public const string DEFAULT_PATH = "user://save.json";

    private const string TEMP_SUFFIX = ".tmp";

    private const string BACKUP_SUFFIX = ".bak";

    /// <summary>
    /// 読めなかったファイルを残しておく名前（上書きで消さないため）
    /// </summary>
    private const string BROKEN_SUFFIX = ".broken";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters =
        {
            // 前の版にあったスキルの名前を読み替える（知らない名前で、セーブ全体が読めなくならないように）
            new NamedEnumConverter<SkillType>(LegacySkills.SkillOf),
            new NamedEnumConverter<SpSkillType>(LegacySkills.SpSkillOf),
            new JsonStringEnumConverter(),
        },
    };

    private readonly string _path;

    public SaveStore(string path = DEFAULT_PATH)
    {
        _path = ProjectSettings.GlobalizePath(path);
    }

    public SaveData? Load()
    {
        if (Read(_path) is SaveData data)
        {
            return data;
        }
        // 本体が読めないときは、1つ前のセーブを使う
        if (File.Exists(_path))
        {
            TryIo(() => File.Copy(_path, _path + BROKEN_SUFFIX, overwrite: true));
        }
        return Read(_path + BACKUP_SUFFIX);
    }

    public void Save(SaveData data) => TryIo(() =>
    {
        // 書き込みの途中で落ちても壊れないよう、別名で書き切ってから入れ替える
        string temp = _path + TEMP_SUFFIX;
        File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
        if (File.Exists(_path))
        {
            File.Replace(temp, _path, _path + BACKUP_SUFFIX);
        }
        else
        {
            File.Move(temp, _path);
        }
    });

    public void Delete()
    {
        foreach (string suffix in new[] { "", BACKUP_SUFFIX, BROKEN_SUFFIX, TEMP_SUFFIX })
        {
            TryIo(() => File.Delete(_path + suffix));
        }
    }

    private static SaveData? Read(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), Options) : null;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"セーブデータを読めませんでした: {path} ({e.Message})");
            return null;
        }
    }

    /// <summary>
    /// 名前で書き、読むときは名前から値を引く
    /// </summary>
    private sealed class NamedEnumConverter<T> : JsonConverter<T> where T : struct, Enum
    {
        private readonly Func<string?, T> _parse;

        public NamedEnumConverter(Func<string?, T> parse)
        {
            _parse = parse;
        }

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                return _parse(reader.GetString());
            }
            reader.Skip();
            return _parse(null);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
    }

    /// <summary>
    /// 保存できなくてもゲームは続ける
    /// </summary>
    private static void TryIo(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"セーブデータを保存できませんでした: {e.Message}");
        }
    }
}
