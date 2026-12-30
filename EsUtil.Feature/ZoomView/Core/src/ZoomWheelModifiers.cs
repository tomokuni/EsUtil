namespace EsUtil.Feature.ZoomView;

/// <summary>ホイール操作に併用された修飾キー。</summary>
[Flags]
public enum ZoomWheelModifiers
{
    /// <summary>修飾キーなし。</summary>
    None = 0,

    /// <summary>Control キーが押されている。</summary>
    Control = 1,

    /// <summary>Shift キーが押されている。</summary>
    Shift = 2,
}
