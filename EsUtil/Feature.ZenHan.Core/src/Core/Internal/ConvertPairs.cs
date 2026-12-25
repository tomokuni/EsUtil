using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;

namespace EsUtil.Feature.ZenHan.Core.Internal;


/// <summary>変換のペア集合を保持し列挙可能な形式で提供します。</summary>
internal sealed class ConvertPairs : IReadOnlyList<(string Source, string Target)>
{
    private readonly (string Source, string Target)[] _pairs;
    private readonly ConvertPlan? _plan;

    /// <summary>即時初期化用コンストラクタ</summary>
    public ConvertPairs(IEnumerable<(string Source, string Target)> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);

        if (pairs is ConvertPairs convertPairs)
        {
            _pairs = convertPairs._pairs;
            _plan = convertPairs._plan;
            return;
        }

        _pairs = pairs is (string Source, string Target)[] array
            ? array
            : [.. pairs];
        _plan = ConvertPlan.Create(_pairs);
    }

    private ConvertPairs((string Source, string Target)[] pairs)
    {
        _pairs = pairs;
        _plan = ConvertPlan.Create(pairs);
    }

    /// <summary>ペアの件数を取得します。</summary>
    public int Count => _pairs.Length;

    /// <summary>指定した位置のペアを取得します。</summary>
    public (string Source, string Target) this[int index] => _pairs[index];

    /// <summary>列挙子を取得します。</summary>
    public IEnumerator<(string Source, string Target)> GetEnumerator()
    {
        foreach (var pair in _pairs)
        {
            yield return pair;
        }
    }

    /// <summary>列挙子を取得します。</summary>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>空の変換リスト（全スレッドで共有する 1 つのインスタンス）。</summary>
    private static readonly Lazy<ConvertPairs> s_empty = new(static () => new ConvertPairs([]));

    /// <summary>空の変換リストを取得します。</summary>
    public static ConvertPairs Empty => s_empty.Value;

    /// <summary>エントリから正順変換のペア集合を生成します。</summary>
    public static ConvertPairs FromForward(EntryRecord entry)
        => new([(entry.Source, entry.Target)]);

    /// <summary>エントリから逆順変換のペア集合を生成します。</summary>
    public static ConvertPairs FromInverse(EntryRecord entry)
        => new([(entry.Target, entry.Source)]);

    /// <summary>キーで識別されるペア集合を取得します。</summary>
    public static ConvertPairs FromFunc(string key, Func<IEnumerable<(string Source, string Target)>> func)
        => s_cachePairsFuncDictionary.GetOrAdd(key, _ => new ConvertPairs(func()));

    private static readonly ConcurrentDictionary<string, ConvertPairs> s_cachePairsFuncDictionary = [];

    /// <summary>キーで識別される正順変換のペア集合を取得します。</summary>
    public static ConvertPairs FromForward(string key)
        => s_cachePairsForwardDictionary.GetOrAdd(key, _ =>
        {
            var entries = EntryRecord.GetEntryList(key);
            var pairs = new (string Source, string Target)[entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                pairs[index] = (entries[index].Source, entries[index].Target);
            }

            return new ConvertPairs(pairs);
        });

    private static readonly ConcurrentDictionary<string, ConvertPairs> s_cachePairsForwardDictionary = [];

    /// <summary>キーで識別される逆順変換のペア集合を取得します。</summary>
    public static ConvertPairs FromInverse(string key)
        => s_cachePairsInverseDictionary.GetOrAdd(key, _ =>
        {
            var entries = EntryRecord.GetEntryList(key);
            var pairs = new (string Source, string Target)[entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                pairs[index] = (entries[index].Target, entries[index].Source);
            }

            return new ConvertPairs(pairs);
        });

    private static readonly ConcurrentDictionary<string, ConvertPairs> s_cachePairsInverseDictionary = [];

    /// <summary>複数のペア集合を平坦化します。</summary>
    public static ConvertPairs Concat(params IEnumerable<(string Source, string Target)>[] pairs)
    {
        if (pairs.Length == 0)
        {
            return Empty;
        }

        var capacity = 0;
        foreach (var set in pairs)
        {
            if (set is IReadOnlyCollection<(string Source, string Target)> collection)
            {
                capacity += collection.Count;
            }
        }

        var combined = new List<(string Source, string Target)>(capacity);
        foreach (var set in pairs)
        {
            foreach (var pair in set)
            {
                combined.Add(pair);
            }
        }

        return combined.Count == 0
            ? Empty
            : new ConvertPairs(combined);
    }

    /// <summary>引数が 2 集合の場合の配列割当を避けて結合します。</summary>
    public static ConvertPairs Concat(
        IEnumerable<(string Source, string Target)> left,
        IEnumerable<(string Source, string Target)> right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var combined = new List<(string Source, string Target)>();
        foreach (var pair in left)
        {
            combined.Add(pair);
        }
        foreach (var pair in right)
        {
            combined.Add(pair);
        }

        return combined.Count == 0
            ? Empty
            : new ConvertPairs(combined);
    }

    /// <summary>引数が 2 つの変換ペア集合の場合の配列割当を避けて結合します。</summary>
    public static ConvertPairs Concat(ConvertPairs left, ConvertPairs right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return Add(left, right);
    }

    /// <summary>2 つのペア集合を結合した新しいペア集合を生成します。</summary>
    public static ConvertPairs Add(ConvertPairs left, ConvertPairs right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Count == 0)
        {
            return right;
        }
        if (right.Count == 0)
        {
            return left;
        }

        var combined = new (string Source, string Target)[left.Count + right.Count];
        left._pairs.CopyTo(combined, 0);
        right._pairs.CopyTo(combined, left.Count);
        return new ConvertPairs(combined);
    }

    /// <summary>2 つのペア集合を結合演算子で結合します。</summary>
    public static ConvertPairs operator +(ConvertPairs left, ConvertPairs right)
        => Add(left, right);

    /// <summary>2 つのペア集合を連鎖変換させます。</summary>
    public ConvertPairs Chain(
        ConvertPairs second,
        bool includeUnmatchedFirst,
        bool includeUnmatchedSecond)
    {
        ArgumentNullException.ThrowIfNull(second);

        var lookup = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (source, target) in second._pairs)
        {
            if (!lookup.TryGetValue(source, out var targets))
            {
                targets = [];
                lookup[source] = targets;
            }

            targets.Add(target);
        }

        var chained = new List<(string Source, string Target)>(_pairs.Length);
        foreach (var entry in _pairs)
        {
            if (lookup.TryGetValue(entry.Target, out var targets))
            {
                foreach (var to in targets)
                {
                    chained.Add((entry.Source, to));
                }
            }
            else if (includeUnmatchedFirst)
            {
                chained.Add(entry);
            }
        }

        if (!includeUnmatchedSecond)
        {
            return new ConvertPairs(chained);
        }

        var firstTargets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in _pairs)
        {
            firstTargets.Add(entry.Target);
        }

        foreach (var entry in second._pairs)
        {
            if (!firstTargets.Contains(entry.Source))
            {
                chained.Add(entry);
            }
        }

        return new ConvertPairs(chained);
    }

    /// <summary>重ならない要素を切り捨てて連鎖変換します。</summary>
    public ConvertPairs Chain(ConvertPairs second)
        => Chain(second, includeUnmatchedFirst: false, includeUnmatchedSecond: false);

    /// <summary>未マッチの要素を含めて連鎖変換します。</summary>
    public ConvertPairs ChainMerge(ConvertPairs second)
        => Chain(second, includeUnmatchedFirst: true, includeUnmatchedSecond: true);

    /// <summary>登録された変換表に従い文字列を置換します。</summary>
    public string Convert(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        return _plan?.Apply(text) ?? text;
    }

    /// <summary>変換の手順（文字対応表または文字列トライ）を表します。</summary>
    private sealed class ConvertPlan
    {
        private readonly Dictionary<char, string>? _chars;
        private readonly TrieNode? _trie;
        private readonly SearchValues<char>? _trieStarts;

        private ConvertPlan(
            Dictionary<char, string>? chars,
            TrieNode? trie,
            SearchValues<char>? trieStarts)
        {
            _chars = chars;
            _trie = trie;
            _trieStarts = trieStarts;
        }

        /// <summary>変換ペアから変換手順を生成します。</summary>
        public static ConvertPlan? Create((string Source, string Target)[] pairs)
        {
            if (pairs.Length == 0)
            {
                return null;
            }

            var singleChars = true;
            foreach (var (source, _) in pairs)
            {
                if (!string.IsNullOrEmpty(source) && source.Length != 1)
                {
                    singleChars = false;
                    break;
                }
            }

            if (singleChars)
            {
                var chars = new Dictionary<char, string>(pairs.Length);
                foreach (var (source, target) in pairs)
                {
                    if (string.IsNullOrEmpty(source))
                    {
                        continue;
                    }

                    chars.TryAdd(source[0], target ?? string.Empty);
                }

                return chars.Count == 0 ? null : new ConvertPlan(chars, null, null);
            }

            var mixedChars = new Dictionary<char, string>(pairs.Length);
            var trie = new TrieNode();
            foreach (var (source, target) in pairs)
            {
                if (string.IsNullOrEmpty(source))
                {
                    continue;
                }

                if (source.Length == 1)
                {
                    mixedChars.TryAdd(source[0], target ?? string.Empty);
                    continue;
                }

                var node = trie;
                foreach (var c in source)
                {
                    node = node.GetOrAdd(c);
                }

                node.Replacement ??= target ?? string.Empty;
            }

            if (mixedChars.Count == 0 && trie.Children is null)
            {
                return null;
            }

            SearchValues<char>? trieStarts = null;
            if (trie.Children is not null)
            {
                var starts = new char[trie.Children.Count];
                var index = 0;
                foreach (var start in trie.Children.Keys)
                {
                    starts[index++] = start;
                }
                trieStarts = SearchValues.Create(starts);
            }

            return new ConvertPlan(
                mixedChars.Count == 0 ? null : mixedChars,
                trie.Children is null ? null : trie,
                trieStarts);
        }

        /// <summary>変換を適用します。</summary>
        public string Apply(string text)
            => (_chars, _trie, _trieStarts) switch
            {
                ({ } chars, null, _) => ApplyChars(text, chars),
                (null, { } trie, _) => ApplyTrie(text, trie),
                ({ } chars, { } trie, { } trieStarts) => ApplyMixed(text, chars, trie, trieStarts),
                _ => text,
            };

        private static string ApplyChars(string text, Dictionary<char, string> chars)
        {
            var outputLength = text.Length;
            var changed = false;
            for (var index = 0; index < text.Length; index++)
            {
                if (chars.TryGetValue(text[index], out var replacement))
                {
                    if (replacement.Length != 1 || replacement[0] != text[index])
                    {
                        changed = true;
                    }

                    outputLength += replacement.Length - 1;
                }
            }

            if (!changed)
            {
                return text;
            }

            return string.Create(
                outputLength,
                (Text: text, Chars: chars),
                static (span, state) =>
                {
                    var position = 0;
                    foreach (var c in state.Text)
                    {
                        if (state.Chars.TryGetValue(c, out var replacement))
                        {
                            replacement.AsSpan().CopyTo(span[position..]);
                            position += replacement.Length;
                        }
                        else
                        {
                            span[position++] = c;
                        }
                    }
                });
        }

        private static string ApplyTrie(string text, TrieNode trie)
        {
            var outputLength = text.Length;
            var changed = false;
            var position = 0;
            while (position < text.Length)
            {
                if (TryMatch(text, position, trie, out var replacement, out var matchLength))
                {
                    changed = true;
                    outputLength += replacement.Length - matchLength;
                    position += matchLength;
                }
                else
                {
                    position++;
                }
            }

            if (!changed)
            {
                return text;
            }

            return string.Create(
                outputLength,
                (Text: text, Trie: trie),
                static (span, state) =>
                {
                    var position = 0;
                    var textPosition = 0;
                    while (textPosition < state.Text.Length)
                    {
                        if (TryMatch(state.Text, textPosition, state.Trie, out var replacement, out var matchLength))
                        {
                            replacement.AsSpan().CopyTo(span[position..]);
                            position += replacement.Length;
                            textPosition += matchLength;
                        }
                        else
                        {
                            span[position++] = state.Text[textPosition++];
                        }
                    }
                });
        }

        private static string ApplyMixed(
            string text,
            Dictionary<char, string> chars,
            TrieNode trie,
            SearchValues<char> trieStarts)
        {
            var outputLength = text.Length;
            var changed = false;
            var position = 0;
            while (position < text.Length)
            {
                if (trieStarts.Contains(text[position])
                    && TryMatchMixed(text, position, trie, out var replacement, out var matchLength))
                {
                    changed = true;
                    outputLength += replacement.Length - matchLength;
                    position += matchLength;
                }
                else if (chars.TryGetValue(text[position], out replacement))
                {
                    if (replacement.Length != 1 || replacement[0] != text[position])
                    {
                        changed = true;
                    }

                    outputLength += replacement.Length - 1;
                    position++;
                }
                else
                {
                    position++;
                }
            }

            if (!changed)
            {
                return text;
            }

            return string.Create(
                outputLength,
                (Text: text, Chars: chars, Trie: trie, TrieStarts: trieStarts),
                static (span, state) =>
                {
                    var position = 0;
                    var textPosition = 0;
                    while (textPosition < state.Text.Length)
                    {
                        if (state.TrieStarts.Contains(state.Text[textPosition])
                            && TryMatchMixed(
                                state.Text,
                                textPosition,
                                state.Trie,
                                out var replacement,
                                out var matchLength))
                        {
                            replacement.AsSpan().CopyTo(span[position..]);
                            position += replacement.Length;
                            textPosition += matchLength;
                        }
                        else if (state.Chars.TryGetValue(state.Text[textPosition], out replacement))
                        {
                            replacement.AsSpan().CopyTo(span[position..]);
                            position += replacement.Length;
                            textPosition++;
                        }
                        else
                        {
                            span[position++] = state.Text[textPosition++];
                        }
                    }
                });
        }

        private static bool TryMatchMixed(
            string text,
            int position,
            TrieNode trie,
            out string replacement,
            out int matchLength)
        {
            replacement = string.Empty;
            matchLength = 0;
            if (trie.Children is null
                || !trie.Children.TryGetValue(text[position], out var node))
            {
                return false;
            }

            for (var index = position + 1; index < text.Length; index++)
            {
                if (node.Children is null || !node.Children.TryGetValue(text[index], out var next))
                {
                    break;
                }

                node = next;
                if (node.Replacement is not null)
                {
                    replacement = node.Replacement;
                    matchLength = index - position + 1;
                }
            }

            return matchLength > 0;
        }

        private static bool TryMatch(
            string text,
            int position,
            TrieNode trie,
            out string replacement,
            out int matchLength)
        {
            var node = trie;
            replacement = string.Empty;
            matchLength = 0;
            for (var index = position; index < text.Length; index++)
            {
                if (node.Children is null || !node.Children.TryGetValue(text[index], out var next))
                {
                    break;
                }

                node = next;
                if (node.Replacement is not null)
                {
                    replacement = node.Replacement;
                    matchLength = index - position + 1;
                }
            }

            return matchLength > 0;
        }

        private sealed class TrieNode
        {
            public Dictionary<char, TrieNode>? Children { get; private set; }

            public string? Replacement { get; set; }

            public TrieNode GetOrAdd(char c)
            {
                Children ??= new Dictionary<char, TrieNode>();
                if (!Children.TryGetValue(c, out var node))
                {
                    node = new TrieNode();
                    Children[c] = node;
                }

                return node;
            }
        }
    }
}
