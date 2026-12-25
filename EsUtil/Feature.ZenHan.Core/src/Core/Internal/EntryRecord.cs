using System.Collections.Concurrent;

using static EsUtil.Feature.ZenHan.Core.Internal.Define;
using static EsUtil.Feature.ZenHan.Core.Internal.Helper;

namespace EsUtil.Feature.ZenHan.Core.Internal;


/// <summary>変換エントリ情報を保持し Unicode デコード済みのレコードとして提供します。</summary>
internal readonly struct EntryRecord(
    string? category,
    string? group,
    string? subGroup,
    string? forward,
    string? inverse,
    string? source,
    string? target,
    string? name,
    string? summary)
{
    /// <summary>変換対象のカテゴリを取得します。</summary>
    public string Category { get; } = category ?? string.Empty;

    /// <summary>変換文字のグループを取得します。</summary>
    public string Group { get; } = group ?? string.Empty;

    /// <summary>変換文字のサブグループを取得します。</summary>
    public string SubGroup { get; } = subGroup ?? string.Empty;

    /// <summary>正変換の識別子を取得します。</summary>
    public string Forward { get; } = forward ?? string.Empty;

    /// <summary>逆変換の識別子を取得します。</summary>
    public string Inverse { get; } = inverse ?? string.Empty;

    /// <summary>変換前の文字列を取得します。</summary>
    public string Source { get; } = DecodeUnicodeNotation(source ?? string.Empty);

    /// <summary>変換後の文字列を取得します。</summary>
    public string Target { get; } = DecodeUnicodeNotation(target ?? string.Empty);

    /// <summary>列挙名として扱う識別子を取得します。</summary>
    public string Name { get; } = name ?? string.Empty;

    /// <summary>ドキュメントや UI に表示する説明を取得します。</summary>
    public string Summary { get; } = summary ?? string.Empty;

    /// <summary>タプル入力を受け取りレコードを初期化します。</summary>
    public EntryRecord(
        (string? Category,
         string? Group,
         string? SubGroup,
         string? Forward,
         string? Inverse,
         string? Source,
         string? Target,
         string? Name,
         string? Summary) t)
        : this(t.Category, t.Group, t.SubGroup, t.Forward, t.Inverse, t.Source, t.Target, t.Name, t.Summary)
    {
    }

    /// <summary>タプルからレコードへの暗黙的変換を提供します。</summary>
    public static implicit operator EntryRecord(
        (string Category,
         string Group,
         string SubGroup,
         string Forward,
         string Inverse,
         string Source,
         string Target,
         string Name,
         string Summary) t)
        => new(t);

    /// <summary>タプルからレコードを生成します。</summary>
    public static EntryRecord ToEntryRecord(
        (string Category,
         string Group,
         string SubGroup,
         string Forward,
         string Inverse,
         string Source,
         string Target,
         string Name,
         string Summary) t)
        => new(t);

    /// <summary>Source と Target を分解します。</summary>
    public void Deconstruct(out string source, out string target)
    {
        source = Source;
        target = Target;
    }

    /// <summary>すべてのプロパティを分解します。</summary>
    public void Deconstruct(
        out string category,
        out string group,
        out string subGroup,
        out string forward,
        out string inverse,
        out string source,
        out string target,
        out string name,
        out string summary)
    {
        category = Category;
        group = Group;
        subGroup = SubGroup;
        forward = Forward;
        inverse = Inverse;
        source = Source;
        target = Target;
        name = Name;
        summary = Summary;
    }

    private static readonly ConcurrentDictionary<string, EntryRecord[]> s_cacheEntryListMap = [];

    /// <summary>カテゴリと名称を指定してエントリの配列を取得します。</summary>
    public static EntryRecord[] GetEntryList(string entryKey)
    {
        ArgumentNullException.ThrowIfNull(entryKey);

        if (s_cacheEntryListMap.TryGetValue(entryKey, out var cached))
        {
            return cached;
        }

        var keys = entryKey.Split('|');
        if (keys.Length == 0 || !string.Equals(keys[0], "ZenHanConverter", StringComparison.Ordinal))
        {
            throw new KeyNotFoundException($"Invalid entry key format: {entryKey}");
        }

        var list = new List<EntryRecord>(AllList.Length);
        foreach (var entry in AllList)
        {
            if (keys.Length >= 2 && !string.Equals(entry.Forward, keys[1], StringComparison.Ordinal))
            {
                continue;
            }
            if (keys.Length >= 3
                && !string.IsNullOrEmpty(keys[2])
                && !string.Equals(entry.Category, keys[2], StringComparison.Ordinal))
            {
                continue;
            }
            if (keys.Length >= 4
                && !string.IsNullOrEmpty(keys[3])
                && !string.Equals(entry.Group, keys[3], StringComparison.Ordinal))
            {
                continue;
            }
            if (keys.Length >= 5
                && !string.IsNullOrEmpty(keys[4])
                && !string.Equals(entry.SubGroup, keys[4], StringComparison.Ordinal))
            {
                continue;
            }
            if (keys.Length >= 6 && !string.Equals(entry.Name, keys[5], StringComparison.Ordinal))
            {
                continue;
            }

            if (keys.Length is 1 or 2 or 3 or 4 or 5 or 6)
            {
                list.Add(entry);
            }
        }

        if (keys.Length is < 1 or > 6)
        {
            throw new KeyNotFoundException($"Invalid entry key format: {entryKey}");
        }

        var result = list.ToArray();
        return s_cacheEntryListMap.GetOrAdd(entryKey, result);
    }

    /// <summary>キーに一致するエントリを 1 件取得します。</summary>
    public static EntryRecord GetEntry(string entryKey)
        => GetEntryList(entryKey)[0];

    /// <summary>正変換のエントリキーを取得します。</summary>
    public static string GetEntryKey(string forward)
        => $"ZenHanConverter|{forward}";

    /// <summary>カテゴリを指定してエントリキーを取得します。</summary>
    public static string GetEntryKey(string forward, string category)
        => $"ZenHanConverter|{forward}|{category}";

    /// <summary>カテゴリとグループを指定してエントリキーを取得します。</summary>
    public static string GetEntryKey(string forward, string category, string group)
        => $"ZenHanConverter|{forward}|{category}|{group}";

    /// <summary>サブグループまで指定してエントリキーを取得します。</summary>
    public static string GetEntryKey(string forward, string category, string group, string subGroup)
        => $"ZenHanConverter|{forward}|{category}|{group}|{subGroup}";

    /// <summary>名称まで指定してエントリキーを取得します。</summary>
    public static string GetEntryKey(
        string forward,
        string category,
        string group,
        string subGroup,
        string name)
        => $"ZenHanConverter|{forward}|{category}|{group}|{subGroup}|{name}";
}
