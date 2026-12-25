using Xunit;

// UI 操作テストは WinForms のハンドル・描画・選択・クリップボードを必要とするため、既定の検証（Category!=UI）から除く。
// 実行は verify.ps1 -UiTests だけが行う（.github/テスト規約.md §1）。
[assembly: Trait("Category", "UI")]
