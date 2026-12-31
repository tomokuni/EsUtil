using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using EsUtil.Feature.ColumnPacking.WinUI3.Internal;

namespace EsUtil.Feature.ColumnPacking.WinUI3;

/// <summary><b>ItemsSource と直接子要素の両方を管理するパネルベースクラス</b></summary>
public abstract class DualSourceItemsPanel : Panel
{
    /// <summary>ItemsSource と直接の子を管理する（派生クラスから使う）。</summary>
    private readonly DualSourceItemsManager _itemsManager = new();

    /// <summary><see cref="SetItems"/> で渡された項目（null は未設定）。</summary>
    private IReadOnlyList<object?>? _items;

    /// <summary>データから作る子の元になる項目を設定する（Native AOT でも使える入口）。</summary>
    /// <param name="items">項目の並び。 null を指定すると <see cref="ItemsSource"/> 経由へ戻す。</param>
    /// <remarks>
    /// <b>XAML のバインディングが要らない場合はこちらを使う</b>: <see cref="ItemsSource"/> は依存関係プロパティのため、<br/>
    /// Native AOT では managed コレクションを渡せない。 本メソッドは managed のリストをそのまま保持する。<br/>
    /// 要素の生成には <see cref="ItemTemplate"/> を使う（設定順序は問わない）。 呼ぶと子を再構築する<br/>
    /// （直接の子は初回に保存され、以後 <see cref="IsItemsSourceFirst"/> の順序で並ぶ）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> の要素がすべて null ではない場合も含め、例外にはならない。</exception>
    public void SetItems(IEnumerable<object?>? items)
    {
        _items = items?.ToArray();
        RebuildItems();
        InvalidateMeasure();
    }

    /// <summary><b>コンストラクター</b></summary>
    protected DualSourceItemsPanel()
    {
        // Loaded イベントにハンドラを登録し、パネルが UI ツリーに追加されたときに OnPanelLoaded メソッドを呼び出す
        Loaded += (s, e) => OnPanelLoaded();
    }


    /// <summary><b>ItemsSource と ItemTemplate が両方設定されているかどうかを取得します</b></summary>
    /// <remarks>
    /// 【用途】<br/>
    /// ItemsPanel として正しく機能するために必要な条件（ItemsSource と ItemTemplate が設定済み）を確認するために使用します。<br/>
    /// </remarks>
    public bool IsItemsSourceConnected => ItemsSource != null && ItemTemplate != null;


    /// <summary><b>ItemsSource 依存関係プロパティ</b></summary>
    /// <remarks>
    /// このプロパティにバインドされたコレクションからアイテムを生成します。
    /// </remarks>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(object), typeof(DualSourceItemsPanel),
        new PropertyMetadata(null, OnItemsSourceChanged));

    /// <summary><b>ItemTemplate 依存関係プロパティ</b></summary>
    /// <remarks>
    /// 各アイテムの表示テンプレートを指定します。
    /// </remarks>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(DualSourceItemsPanel),
        new PropertyMetadata(null, OnItemTemplateChanged));

    /// <summary><b>IsItemsSourceFirst 依存関係プロパティ</b></summary>
    /// <remarks>
    /// ItemsSource を先に配置するかどうかを指定します。
    /// </remarks>
    public static readonly DependencyProperty IsItemsSourceFirstProperty = DependencyProperty.Register(
        nameof(IsItemsSourceFirst), typeof(bool), typeof(DualSourceItemsPanel),
        new PropertyMetadata(true, OnIsItemsSourceFirstChanged));

    /// <summary><b>ItemsSource プロパティ</b></summary>
    /// <remarks>
    /// アイテムのソースとなるオブジェクトを取得または設定します。<br/>
    /// </remarks>
    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary><b>ItemTemplate プロパティ</b></summary>
    /// <remarks>
    /// アイテムのデータテンプレートを取得または設定します。<br/>
    /// </remarks>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary><b>IsItemsSourceFirst プロパティ</b></summary>
    /// <remarks>
    /// ItemsSource を先に配置するか、直接子要素を先に配置するかを取得または設定します。<br/>
    /// 【注意】<br/>
    /// このプロパティは DependencyProperty です（値を保持するのは依存関係プロパティであり、
    /// <see cref="DualSourceItemsManager"/> へは変更通知で伝搬します）。
    /// マネージャーを直接書き換えると並び順が再構築されないため、必ず本プロパティを経由してください。<br/>
    /// </remarks>
    public bool IsItemsSourceFirst
    {
        get => (bool)GetValue(IsItemsSourceFirstProperty);
        set => SetValue(IsItemsSourceFirstProperty, value);
    }


    /// <summary><b>ItemsSource が変更されたときに呼び出されます</b></summary>
    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (DualSourceItemsPanel)d;

        // 初めて ItemsSource が設定された場合（OldValue が null で NewValue が null でない場合）、現在の子要素コレクションを保存する
        // これにより、ItemsSource と直接子要素の両方を管理できるようになる
        if (e.OldValue == null && e.NewValue != null)
        {
            panel._itemsManager.SaveDirectChildItems(panel.Children);
        }

        // 派生クラスがプロパティ変更を処理するための拡張ポイントを呼び出す
        panel.OnDependencyPropertyChangedInternal(e);
        // ItemsSource 変更専用の内部メソッドを呼び出し、アイテム再構築を行う
        panel.OnItemsSourceChangedInternal();
        // レイアウトを無効化して再計算をトリガーする
        panel.InvalidateMeasure();
    }

    /// <summary><b>ItemTemplate が変更されたときに呼び出されます</b></summary>
    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (DualSourceItemsPanel)d;

        // 派生クラスがプロパティ変更を処理するための拡張ポイントを呼び出す
        panel.OnDependencyPropertyChangedInternal(e);
        // ItemTemplate 変更専用の内部メソッドを呼び出し、アイテム再構築を行う
        panel.OnItemTemplateChangedInternal();
        // レイアウトを無効化して再計算をトリガーする
        panel.InvalidateMeasure();
    }

    /// <summary><b>IsItemsSourceFirst が変更されたときに呼び出されます</b></summary>
    private static void OnIsItemsSourceFirstChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (DualSourceItemsPanel)d;

        // ItemsManager の IsItemsSourceFirst プロパティを新しい値に更新する
        panel._itemsManager.IsItemsSourceFirst = (bool)e.NewValue;

        // 派生クラスがプロパティ変更を処理するための拡張ポイントを呼び出す
        panel.OnDependencyPropertyChangedInternal(e);
        // IsItemsSourceFirst 変更専用の内部メソッドを呼び出し、アイテム再構築を行う
        panel.OnIsItemsSourceFirstChangedInternal();
        // レイアウトを無効化して再計算をトリガーする
        panel.InvalidateMeasure();
    }

    /// <summary><b>DependencyProperty が変更されたときに呼び出される内部メソッド</b></summary>
    protected virtual void OnDependencyPropertyChangedInternal(DependencyPropertyChangedEventArgs e)
    {
        // 派生クラスがオーバーライド可能
    }

    /// <summary><b>ItemsSource が変更されたときに呼び出される内部メソッド</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能<br/>
    /// </remarks>
    protected virtual void OnItemsSourceChangedInternal()
    {
        // RebuildItems メソッドを呼び出して、ItemsSource と直接子要素を再構築する
        RebuildItems();
    }

    /// <summary><b>ItemTemplate が変更されたときに呼び出される内部メソッド</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能<br/>
    /// </remarks>
    protected virtual void OnItemTemplateChangedInternal()
    {
        // RebuildItems メソッドを呼び出して、ItemsSource と直接子要素を再構築する
        RebuildItems();
    }

    /// <summary><b>IsItemsSourceFirst が変更されたときに呼び出される内部メソッド</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能<br/>
    /// </remarks>
    protected virtual void OnIsItemsSourceFirstChangedInternal()
    {
        // RebuildItems メソッドを呼び出して、ItemsSource と直接子要素を再構築する
        RebuildItems();
    }

    /// <summary>項目を再構築します</summary>
    /// <remarks>
    /// <see cref="SetItems"/> で渡された項目がある場合はそちらを使います（AOT でも動く経路）。<br/>
    /// 無い場合は <c>ItemsSource</c>（依存関係プロパティ）から作ります。
    /// </remarks>
    protected void RebuildItems()
    {
        if (_items is { } items)
        {
            // 依存関係プロパティを経由せず、managed のリストから要素を作る（Native AOT でも安全）
            _itemsManager.SaveDirectChildItems(Children);
            _itemsManager.RebuildChildren(Children, DualSourceItemsManager.GenerateElements(items, ItemTemplate));
            return;
        }

        // ItemsSource から要素を生成し、直接子要素を結合して子要素を再構築
        _itemsManager.RebuildChildren(Children, ItemsSource, ItemTemplate);
    }

    /// <summary><b>パネルが UIツリーに追加されたときに呼び出されます</b></summary>
    private void OnPanelLoaded()
    {
        // 直接子要素が保存済みの場合、初回レイアウト計算をトリガー
        if (_itemsManager.HasDirectChildItemsStored)
        {
            RebuildItems();
        }
    }
}
