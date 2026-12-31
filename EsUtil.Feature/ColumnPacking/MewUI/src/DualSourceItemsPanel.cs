using Aprillz.MewUI;
using Aprillz.MewUI.Controls;

using EsUtil.Feature.ColumnPacking.MewUI.Internal;

namespace EsUtil.Feature.ColumnPacking.MewUI;

/// <summary><b>ItemsSource と直接子要素の両方を管理するパネルベースクラス</b></summary>
public abstract class DualSourceItemsPanel : Panel
{
    /// <summary><b>ItemsSource プロパティ</b></summary>
    /// <remarks>
    /// このプロパティへ設定したコレクションから要素を生成します（<see cref="ItemTemplateProperty"/> と両方が必要）。
    /// </remarks>
    public static readonly MewProperty<object?> ItemsSourceProperty =
        MewProperty<object?>.Register<DualSourceItemsPanel>(
            nameof(ItemsSource), null, MewPropertyOptions.AffectsLayout,
            changed: static (panel, oldValue, newValue) => panel.OnItemsSourcePropertyChanged(oldValue, newValue));

    /// <summary><b>ItemTemplate プロパティ</b></summary>
    /// <remarks>
    /// 各アイテムの表示テンプレートを指定します（<see cref="ItemsSourceProperty"/> と両方が必要）。
    /// </remarks>
    public static readonly MewProperty<IDataTemplate?> ItemTemplateProperty =
        MewProperty<IDataTemplate?>.Register<DualSourceItemsPanel>(
            nameof(ItemTemplate), null, MewPropertyOptions.AffectsLayout,
            changed: static (panel, oldValue, newValue) => panel.OnItemTemplatePropertyChanged(oldValue, newValue));

    /// <summary><b>IsItemsSourceFirst プロパティ</b></summary>
    /// <remarks>
    /// ItemsSource から作った要素を先に配置するかどうかを指定します（既定は true）。
    /// </remarks>
    public static readonly MewProperty<bool> IsItemsSourceFirstProperty =
        MewProperty<bool>.Register<DualSourceItemsPanel>(
            nameof(IsItemsSourceFirst), true, MewPropertyOptions.AffectsLayout,
            changed: static (panel, oldValue, newValue) => panel.OnIsItemsSourceFirstPropertyChanged(oldValue, newValue));

    /// <summary><see cref="SetItems"/> で渡された項目（null は未設定）。</summary>
    /// <remarks>
    /// <b>プロパティを介さない経路</b>である: コレクションをそのまま保持するため、<br/>
    /// プロパティ システムの型変換（バインディング）を通さずにデータ駆動の子を並べられる。
    /// </remarks>
    private IReadOnlyList<object?>? _items;

    /// <summary>ItemsSource と直接の子を管理する（派生クラスから使う）。</summary>
    private readonly DualSourceItemsManager _itemsManager = new();

    /// <summary><b>ItemsSource と ItemTemplate が両方設定されているかどうかを取得します</b></summary>
    /// <value>両方が設定されている場合は true。</value>
    /// <remarks>
    /// 【用途】<br/>
    /// ItemsPanel として正しく機能するために必要な条件（ItemsSource と ItemTemplate が設定済み）を確認するために使用します。<br/>
    /// </remarks>
    public bool IsItemsSourceConnected => ItemsSource is not null && ItemTemplate is not null;

    /// <summary><b>ItemsSource プロパティ</b></summary>
    /// <value>アイテムのソースとなるオブジェクト。 null の場合は要素を作らない。</value>
    /// <remarks>
    /// アイテムのソースとなるオブジェクトを取得または設定します。<br/>
    /// <see cref="ItemTemplate"/> と両方が設定されているときだけ要素を作ります。
    /// </remarks>
    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary><b>ItemTemplate プロパティ</b></summary>
    /// <value>アイテムのデータ テンプレート。 null の場合は要素を作らない。</value>
    /// <remarks>
    /// アイテムのデータ テンプレートを取得または設定します。<br/>
    /// <see cref="ItemsSource"/> と両方が設定されているときだけ要素を作ります。
    /// </remarks>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary><b>IsItemsSourceFirst プロパティ</b></summary>
    /// <value>ItemsSource の要素を先に置く場合は true。 既定は true。</value>
    /// <remarks>
    /// ItemsSource を先に配置するか、直接子要素を先に配置するかを取得または設定します。<br/>
    /// <br/>
    /// 【注意】<br/>
    /// このプロパティはプロパティ システムが値を保持し、<see cref="DualSourceItemsManager"/> へは変更通知で伝搬します。<br/>
    /// マネージャーを直接書き換えると並び順が再構築されないため、必ず本プロパティを経由してください。<br/>
    /// </remarks>
    public bool IsItemsSourceFirst
    {
        get => GetValue(IsItemsSourceFirstProperty);
        set => SetValue(IsItemsSourceFirstProperty, value);
    }

    /// <summary>データから作る子の元になる項目を設定する（コレクションをそのまま渡す入口）。</summary>
    /// <param name="items">項目の並び。 null を指定すると <see cref="ItemsSource"/> 経由へ戻す。</param>
    /// <remarks>
    /// <b>バインディングが要らない場合はこちらを使う</b>: <see cref="ItemsSource"/> はプロパティ システムの値であり、<br/>
    /// 値を書き換えるたびに子を作り直します。 本メソッドは managed のリストをそのまま保持し、呼んだときにだけ作り直します。<br/>
    /// 要素の生成には <see cref="ItemTemplate"/> を使います（設定順序は問いません）。 呼ぶと子を再構築する<br/>
    /// （直接の子は初回に保存され、以後 <see cref="IsItemsSourceFirst"/> の順序で並びます）。
    /// </remarks>
    public void SetItems(IEnumerable<object?>? items)
    {
        _items = items is null ? null : [.. items];
        RebuildItems();
        InvalidateMeasure();
    }

    /// <summary>子を作り直した直後に呼ばれる（派生クラスが計算結果のキャッシュを捨てる）。</summary>
    /// <remarks>
    /// <b><see cref="SetItems"/> と <see cref="ItemsSource"/> の両方から呼ばれる</b>: 経路によって
    /// 派生クラスの後始末が変わらないようにする（片方だけ忘れると、項目を差し替えても
    /// 配置が古いまま残る。 実測）。
    /// </remarks>
    protected virtual void OnChildrenRebuilt()
    {
    }

    /// <summary>項目を再構築します</summary>
    /// <remarks>
    /// <see cref="SetItems"/> で渡された項目がある場合はそちらを使います。<br/>
    /// 無い場合は <c>ItemsSource</c>（プロパティ）から作ります。
    /// </remarks>
    protected void RebuildItems()
    {
        if (_items is { } items)
        {
            // プロパティを経由せず、保持しているリストから要素を作る
            _itemsManager.SaveDirectChildItems(Children);
            _itemsManager.RebuildChildren(this, _itemsManager.GenerateElements(items, ItemTemplate));
            OnChildrenRebuilt();
            return;
        }

        // ItemsSource から要素を生成し、直接子要素を結合して子要素を再構築する
        _itemsManager.RebuildChildren(this, ItemsSource, ItemTemplate);
        OnChildrenRebuilt();
    }

    /// <summary><b>プロパティが変更されたときに呼び出されます</b></summary>
    /// <param name="changedProperty">変更されたプロパティ。</param>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    /// <remarks>
    /// 派生クラスがオーバーライド可能です。<br/>
    /// MewUI のプロパティ変更通知は変更引数の型を持たないため、プロパティと前後の値で渡します。
    /// </remarks>
    protected virtual void OnPropertyChangedInternal(MewProperty changedProperty, object? oldValue, object? newValue)
    {
        // 派生クラスがオーバーライド可能
    }

    /// <summary><b>ItemsSource が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能です。
    /// </remarks>
    protected virtual void OnItemsSourceChangedInternal()
    {
        // ItemsSource と直接子要素を再構築する
        RebuildItems();
    }

    /// <summary><b>ItemTemplate が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能です。
    /// </remarks>
    protected virtual void OnItemTemplateChangedInternal()
    {
        // ItemsSource と直接子要素を再構築する
        RebuildItems();
    }

    /// <summary><b>IsItemsSourceFirst が変更されたときに呼び出されます</b></summary>
    /// <remarks>
    /// 派生クラスでオーバーライド可能です。
    /// </remarks>
    protected virtual void OnIsItemsSourceFirstChangedInternal()
    {
        // 並び順を変えて子要素を再構築する
        RebuildItems();
    }

    /// <summary>ItemsSource の変更を処理する。</summary>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    private void OnItemsSourcePropertyChanged(object? oldValue, object? newValue)
    {
        // 初めて ItemsSource が設定されたとき、その時点の子を「直接の子」として保存する
        // （以降、ItemsSource から作る要素と直接の子を並べて管理する）
        if (oldValue is null && newValue is not null)
        {
            _itemsManager.SaveDirectChildItems(Children);
        }

        OnPropertyChangedInternal(ItemsSourceProperty, oldValue, newValue);
        OnItemsSourceChangedInternal();
        InvalidateMeasure();
    }

    /// <summary>ItemTemplate の変更を処理する。</summary>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    private void OnItemTemplatePropertyChanged(IDataTemplate? oldValue, IDataTemplate? newValue)
    {
        OnPropertyChangedInternal(ItemTemplateProperty, oldValue, newValue);
        OnItemTemplateChangedInternal();
        InvalidateMeasure();
    }

    /// <summary>IsItemsSourceFirst の変更を処理する。</summary>
    /// <param name="oldValue">変更前の値。</param>
    /// <param name="newValue">変更後の値。</param>
    private void OnIsItemsSourceFirstPropertyChanged(bool oldValue, bool newValue)
    {
        // マネージャーの並び順を新しい値へ更新してから作り直す
        _itemsManager.IsItemsSourceFirst = newValue;
        OnPropertyChangedInternal(IsItemsSourceFirstProperty, oldValue, newValue);
        OnIsItemsSourceFirstChangedInternal();
        InvalidateMeasure();
    }
}
