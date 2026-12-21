using Xunit;

namespace EsUtil.Ui.WinForms.CropView.Tests;

/// <summary>ログの接頭辞（プロセス全体の状態）を設定するテストのコレクション定義。</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class CropViewLogPrefixDefinition
{
    /// <summary>コレクション名。</summary>
    public const string Name = "CropViewWinFormsLogPrefix";
}
