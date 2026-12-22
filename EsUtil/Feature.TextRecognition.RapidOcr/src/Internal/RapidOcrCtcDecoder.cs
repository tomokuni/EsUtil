using System.Buffers;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>CTC（Connectionist Temporal Classification）の出力を貪欲法で文字列へ復号する（純粋関数）。</summary>
/// <remarks>
/// <b>規則</b>: 時刻ごとに最も確率の高いクラスを選び、<b>空白（0）と直前と同じクラスを読み飛ばす</b>。
/// 同じ文字が連続する場合（「ああ」）は間に空白が入るため、単純な重複除去では消えない。<br/>
/// <b>確信度は残した文字の確率の平均</b>である（時刻の数ではない）。
/// </remarks>
internal static class RapidOcrCtcDecoder
{
    /// <summary>CTC の出力を復号する。</summary>
    /// <param name="logits">出力（<c>[時刻, クラス]</c> の確率。 行は時刻、列はクラス）。</param>
    /// <param name="timeSteps">時刻の数。</param>
    /// <param name="classCount">クラスの数。</param>
    /// <param name="dictionary">クラスの添字を文字へ写す辞書。</param>
    /// <returns>復号した文字列と、残した文字の確率の平均。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dictionary"/> が null の場合。</exception>
    internal static (string Text, double Score) Decode(
        Func<int, int, float> logits, int timeSteps, int classCount, RapidOcrDictionary dictionary)
    {
        ArgumentNullException.ThrowIfNull(logits);
        ArgumentNullException.ThrowIfNull(dictionary);

        var characters = ArrayPool<char>.Shared.Rent(Math.Max(1, timeSteps));
        try
        {
            var previous = -1;
            double score = 0;
            var kept = 0;

            for (var step = 0; step < timeSteps; step++)
            {
                var best = 0;
                var bestValue = float.MinValue;
                for (var index = 0; index < classCount; index++)
                {
                    var value = logits(step, index);
                    if (value > bestValue)
                    {
                        bestValue = value;
                        best = index;
                    }
                }

                if (best != 0 && best != previous)
                {
                    var character = dictionary.Resolve(best);
                    if (character != char.MinValue)
                    {
                        characters[kept++] = character;
                        score += bestValue;
                    }
                }

                previous = best;
            }

            var text = kept == 0
                ? string.Empty
                : string.Create(kept, (Characters: characters, Kept: kept), static (span, state) =>
                    state.Characters.AsSpan(0, state.Kept).CopyTo(span));
            return (text, kept > 0 ? score / kept : 0);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(characters, clearArray: false);
        }
    }
}