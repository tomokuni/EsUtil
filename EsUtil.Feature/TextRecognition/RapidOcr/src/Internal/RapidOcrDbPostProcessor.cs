using System.Buffers;
using EsUtil.Platform.Core.Geometry;

namespace EsUtil.Feature.TextRecognition.RapidOcr.Internal;

/// <summary>文字検出（DB）の出力を文字の領域へ変換する（純粋関数）。</summary>
/// <remarks>
/// <b>手順</b>: 確率の地図をしきい値で 2 値化し、8 近傍の連結成分を領域とし、面積と周長から広げる
/// （PaddleOCR の <c>unclip</c> と同じ計算）。 回転は考えない（横書きの画面文字だけを対象にする）。<br/>
/// <b>小さすぎる成分は捨てる</b>: 罫線・点・ノイズは文字ではない。
/// </remarks>
internal static class RapidOcrDbPostProcessor
{
    /// <summary>連結成分の最小の辺（確率の地図のピクセル）を取得する。</summary>
    private const int MinimumComponentSize = 3;

    /// <summary>確率の地図から文字の領域を求める。</summary>
    /// <param name="probability">確率の地図を読む関数（<c>[y, x]</c>）。</param>
    /// <param name="width">地図の幅。</param>
    /// <param name="height">地図の高さ。</param>
    /// <param name="threshold">2 値化のしきい値。</param>
    /// <param name="unclipRatio">領域を広げる比率。</param>
    /// <returns>文字の領域（地図のピクセル。 読み順に並べる）。</returns>
    internal static List<RapidOcrTextBox> FindBoxes(
        Func<int, int, float> probability, int width, int height, double threshold, double unclipRatio)
    {
        ArgumentNullException.ThrowIfNull(probability);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(width, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(height, 0);

        var pixelCount = width * height;
        var mask = ArrayPool<bool>.Shared.Rent(pixelCount);
        var visited = ArrayPool<bool>.Shared.Rent(pixelCount);
        var stack = ArrayPool<int>.Shared.Rent(pixelCount);
        try
        {
            var maskSpan = mask.AsSpan(0, pixelCount);
            var visitedSpan = visited.AsSpan(0, pixelCount);
            visitedSpan.Clear();

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    maskSpan[(y * width) + x] = probability(x, y) > threshold;
                }
            }

            var boxes = new List<RapidOcrTextBox>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var start = (y * width) + x;
                    if (!maskSpan[start] || visitedSpan[start])
                    {
                        continue;
                    }

                    var stackCount = 0;
                    stack[stackCount++] = start;
                    visitedSpan[start] = true;
                    int minX = x, minY = y, maxX = x, maxY = y;
                    double sum = 0;
                    var count = 0;

                    while (stackCount > 0)
                    {
                        var index = stack[--stackCount];
                        var currentY = index / width;
                        var currentX = index - (currentY * width);
                        sum += probability(currentX, currentY);
                        count++;
                        minX = Math.Min(minX, currentX);
                        minY = Math.Min(minY, currentY);
                        maxX = Math.Max(maxX, currentX);
                        maxY = Math.Max(maxY, currentY);

                        for (var offsetY = -1; offsetY <= 1; offsetY++)
                        {
                            for (var offsetX = -1; offsetX <= 1; offsetX++)
                            {
                                var nextX = currentX + offsetX;
                                var nextY = currentY + offsetY;
                                if (nextX < 0 || nextY < 0 || nextX >= width || nextY >= height)
                                {
                                    continue;
                                }

                                var next = (nextY * width) + nextX;
                                if (!maskSpan[next] || visitedSpan[next])
                                {
                                    continue;
                                }

                                visitedSpan[next] = true;
                                stack[stackCount++] = next;
                            }
                        }
                    }

                    if (maxX - minX + 1 < MinimumComponentSize || maxY - minY + 1 < MinimumComponentSize)
                    {
                        continue;
                    }

                    var expanded = Expand(minX, minY, maxX - minX + 1, maxY - minY + 1, unclipRatio, width, height);
                    boxes.Add(new RapidOcrTextBox(expanded, count > 0 ? sum / count : 0));
                }
            }

            return SortReadingOrder(boxes);
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(mask, clearArray: false);
            ArrayPool<bool>.Shared.Return(visited, clearArray: false);
            ArrayPool<int>.Shared.Return(stack, clearArray: false);
        }
    }

    /// <summary>領域を面積と周長から広げる（<c>unclip</c> と同じ計算）。</summary>
    /// <param name="x">左端。</param>
    /// <param name="y">上端。</param>
    /// <param name="width">幅。</param>
    /// <param name="height">高さ。</param>
    /// <param name="ratio">広げる比率。</param>
    /// <param name="limitWidth">地図の幅。</param>
    /// <param name="limitHeight">地図の高さ。</param>
    /// <returns>広げた矩形（地図の内側へ収める）。</returns>
    internal static EsRectInt Expand(
        int x, int y, int width, int height, double ratio, int limitWidth, int limitHeight)
    {
        var perimeter = 2.0 * (width + height);
        var offset = perimeter > 0 ? (width * (double)height * ratio) / perimeter : 0;

        var left = Math.Clamp((int)Math.Floor(x - offset), 0, limitWidth);
        var top = Math.Clamp((int)Math.Floor(y - offset), 0, limitHeight);
        var right = Math.Clamp((int)Math.Ceiling(x + width + offset), left, limitWidth);
        var bottom = Math.Clamp((int)Math.Ceiling(y + height + offset), top, limitHeight);

        return right > left && bottom > top
            ? EsRectInt.FromLTRB(left, top, right, bottom)
            : EsRectInt.Empty;
    }

    /// <summary>領域を読み順（上から下、同じ行は左から右）に並べ替える。</summary>
    /// <param name="boxes">領域。</param>
    /// <returns>並べ替えた領域。</returns>
    /// <remarks>
    /// <b>同じ行の判定は高さの半分まで</b>: 行の中で上下に少しずれた領域（ルビ・強調）を別の行にしない。
    /// </remarks>
    internal static List<RapidOcrTextBox> SortReadingOrder(List<RapidOcrTextBox> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        if (boxes.Count <= 1)
        {
            return boxes;
        }

        boxes.Sort(YThenXComparer.Instance);
        var rowStart = 0;
        var rowTop = boxes[0].Bounds.Y;
        var rowHeight = boxes[0].Bounds.Height;

        for (var i = 1; i < boxes.Count; i++)
        {
            var box = boxes[i];
            var sameRow = Math.Abs(box.Bounds.Y - rowTop) <= Math.Max(1, rowHeight / 2.0);
            if (!sameRow)
            {
                boxes.Sort(rowStart, i - rowStart, XComparer.Instance);
                rowStart = i;
                rowTop = box.Bounds.Y;
                rowHeight = box.Bounds.Height;
            }
            else
            {
                rowHeight = Math.Max(rowHeight, box.Bounds.Height);
            }
        }

        boxes.Sort(rowStart, boxes.Count - rowStart, XComparer.Instance);
        return boxes;
    }

    private sealed class YThenXComparer : IComparer<RapidOcrTextBox>
    {
        internal static readonly YThenXComparer Instance = new();

        public int Compare(RapidOcrTextBox left, RapidOcrTextBox right)
        {
            var y = left.Bounds.Y.CompareTo(right.Bounds.Y);
            return y != 0 ? y : left.Bounds.X.CompareTo(right.Bounds.X);
        }
    }

    private sealed class XComparer : IComparer<RapidOcrTextBox>
    {
        internal static readonly XComparer Instance = new();

        public int Compare(RapidOcrTextBox left, RapidOcrTextBox right)
        {
            return left.Bounds.X.CompareTo(right.Bounds.X);
        }
    }
}