using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EsUtil.Feature.Marquee.WinForms.Sample.Imaging;

/// <summary>選択対象（背景）の動作確認用テスト画像を生成する。</summary>
/// <remarks>
/// <b>4 UI で同じ画素にする</b>: 画像の生成コードは UI 層ごとに書き分けない（同じ画素・同じ位置のマーカー・同じグリッド）。<br/>
/// 左上から右下へのグラデーションを背景とし、10px グリッド（拡大ピクセル検証用）・50px グリッド（倍率計測用）・<br/>
/// 色付き円マーカー（ズーム確認用）を描画する。 選択枠・暗転・ラベルはコントロール側が描画する。
/// </remarks>
internal static class TestImageFactory
{
    /// <summary>グラデーション＋グリッド＋マーカー付きのテスト画像を生成する。</summary>
    /// <param name="width">画像の幅（ピクセル）。</param>
    /// <param name="height">画像の高さ（ピクセル）。</param>
    /// <returns>生成した画像（呼び出し側が保持して破棄する）。</returns>
    public static Bitmap Create(int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(
            new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buffer = new byte[data.Stride * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    // 左上から右下へのグラデーション背景
                    var t = (x + y) / (double)(width + height);
                    var r = (byte)((t * 200) + 30);
                    var g = (byte)(((1.0 - ((double)x / width)) * 140) + 50);
                    var b = (byte)((((double)y / height) * 180) + 40);

                    // 色付きマーカー（円）: ズーム確認用
                    if (InCircle(x, y, 120, 110, 45))
                    {
                        (r, g, b) = (255, 60, 60);
                    }
                    else if (InCircle(x, y, 660, 160, 55))
                    {
                        (r, g, b) = (80, 255, 80);
                    }
                    else if (InCircle(x, y, 400, 430, 75))
                    {
                        (r, g, b) = (80, 120, 255);
                    }

                    // 10px グリッド（薄く明るく）: 拡大ピクセル検証用
                    if (x % 10 == 0 || y % 10 == 0)
                    {
                        r = (byte)Math.Min(255, r + 60);
                        g = (byte)Math.Min(255, g + 60);
                        b = (byte)Math.Min(255, b + 60);
                    }

                    // 50px グリッド（濃く暗く）: 倍率計測用
                    if (x % 50 == 0 || y % 50 == 0)
                    {
                        r = (byte)Math.Max(0, r - 100);
                        g = (byte)Math.Max(0, g - 100);
                        b = (byte)Math.Max(0, b - 100);
                    }

                    // 画素の並びは BGRA（コアの内部表現と同じ）
                    var index = (y * data.Stride) + (x * 4);
                    buffer[index] = b;
                    buffer[index + 1] = g;
                    buffer[index + 2] = r;
                    buffer[index + 3] = 255;
                }
            }

            Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }

    /// <summary>指定円の内側かどうかを判定する。</summary>
    /// <param name="x">X 座標。</param>
    /// <param name="y">Y 座標。</param>
    /// <param name="cx">円の中心 X。</param>
    /// <param name="cy">円の中心 Y。</param>
    /// <param name="radius">円の半径。</param>
    /// <returns>円の内側の場合は true。</returns>
    private static bool InCircle(int x, int y, int cx, int cy, int radius)
    {
        var dx = x - cx;
        var dy = y - cy;
        return ((dx * dx) + (dy * dy)) <= radius * radius;
    }
}
