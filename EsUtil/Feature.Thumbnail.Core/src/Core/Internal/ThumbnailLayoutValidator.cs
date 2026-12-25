namespace EsUtil.Feature.Thumbnail.Core.Internal;

internal static class ThumbnailLayoutValidator
{
    internal static void ThrowIfNegative(ReadOnlySpan<double> imageHeights)
    {
        for (var i = 0; i < imageHeights.Length; i++)
        {
            var height = imageHeights[i];
            if (height < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(imageHeights), height, "画像の高さは 0 以上である必要があります。");
            }
        }
    }
}
