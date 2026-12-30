using Xunit;

// UI 操作テストは MewUI のヘッドレス実行時を必要とするため、既定の検証（Category!=UI）から除く。
[assembly: Trait("Category", "UI")]
