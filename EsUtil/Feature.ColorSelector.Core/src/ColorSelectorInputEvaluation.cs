using EsUtil.Platform.Core.Palette;

namespace EsUtil.Feature.ColorSelector;

/// <summary>入力された色文字列の正規化結果と検証状態。</summary>
/// <param name="Normalized">正規化した保存値（<c>#AARRGGBB</c>。 解析できない場合は入力をそのまま返す）。</param>
/// <param name="IsValid">有効な色として解析できたかどうか（空文字は <see langword="false"/>）。</param>
/// <param name="Validation">エラーの有無とメッセージ。</param>
/// <remarks>
/// <b>正規化と検証を 1 か所で決める</b>: 入力欄へ打ち込まれた値の解釈が UI ごとにずれないよう、
/// 3 UI のコントロールは本結果を使う。 カスタム タブに登録した色名も入力として受け付ける。
/// </remarks>
public readonly record struct ColorSelectorInputEvaluation(string Normalized, bool IsValid, ColorValidationState Validation);
