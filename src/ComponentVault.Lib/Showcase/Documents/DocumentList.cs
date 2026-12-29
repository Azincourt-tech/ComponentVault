using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.documentlist
/// <summary>
/// Um documento de qualquer tamanho: só o que está à vista fica montado, e cada linha da lista é um bloco. Quem
/// precisa do texto inteiro (busca, sumário, voz) olha os blocos; a lista só vai até o lugar e pinta.
/// </summary>
public class DocumentList : CollectionView
{
    private const double Column = 720; // largura máxima do texto

    private readonly DocRenderer _renderer;
    private readonly List<WeakReference<Cell>> _cells = []; // as da tela e as que esperam para ser reusadas
    private readonly Row[] _rows;
    private string? _term;
    private (int Block, int Nth) _current = (-1, -1);
    private (int Block, int Piece) _spoken = (-1, -1);
    private int _going;

    public DocumentList(IReadOnlyList<DocBlock> blocks, DocLook look)
    {
        _renderer = new DocRenderer(this) { Look = look };
        _rows = [.. blocks.Select((block, index) => new Row(index, block))];
        Blocks = blocks;
        Headings = [.. DocText.Headings(blocks)];
        SelectionMode = SelectionMode.None;
        // No celular, a linha de progresso no alto já diz onde a leitura está.
        VerticalScrollBarVisibility = DeviceInfo.Idiom == DeviceIdiom.Desktop ? ScrollBarVisibility.Default : ScrollBarVisibility.Never;
        ItemTemplate = new Templates(this);
        ItemsSource = _rows;
        SizeChanged += (_, _) => Dispatcher.Dispatch(Fit); // no meio do layout, o Android ignora o espaço novo
    }

    public IReadOnlyList<DocBlock> Blocks { get; }

    public IReadOnlyList<(DocHeading Heading, int Block)> Headings { get; }

    public event Action<string>? LinkTapped { add => _renderer.LinkTapped += value; remove => _renderer.LinkTapped -= value; }

    /// <summary>Outra letra, tamanho ou papel: redesenha o que está montado, sem sair do lugar.</summary>
    public void Restyle(DocLook look)
    {
        _renderer.Look = look;
        foreach (var cell in Cells()) cell.Draw();
    }

    /// <summary>Pinta o termo em todo o documento e destaca um dos resultados.</summary>
    public void Mark(string? term, int block = -1, int nth = -1)
    {
        (_term, _current) = (string.IsNullOrEmpty(term) ? null : term, (block, nth));
        foreach (var cell in Cells()) cell.Paint();
    }

    /// <summary>Marca o trecho que está sendo lido em voz alta. Sem parâmetros, tira a marca.</summary>
    public void Speak(int block = -1, int piece = -1)
    {
        _spoken = (block, piece);
        foreach (var cell in Cells()) cell.PaintSpoken();
    }

    // ----- Onde a leitura está -----

    /// <summary>Quanto já passou, de 0 a 1, contado em blocos: a altura do que ainda não foi montado não é conhecida.</summary>
    public double Progress
    {
        get
        {
            if (Ends() is not { } ends) return 0;
            var (above, below) = (Start(ends.First), 1 - End(ends.Last));
            return above + below < 0.0001 ? 0 : above / (above + below);
        }
    }

    /// <summary>O ponto no alto da tela, de 0 a 1. Devolvido a <see cref="ReturnToAsync"/>, volta ao mesmo lugar.</summary>
    public double Place => Ends() is { } ends ? Start(ends.First) : 0;

    public bool IsAtEnd => Ends() is { } ends && End(ends.Last) > 0.99999;

    /// <summary>O bloco que está a essa distância do alto da tela.</summary>
    public int BlockAt(double y) => Visible() is { Count: > 0 } spots ? spots.LastOrDefault(s => s.Top <= y, spots[0]).Index : 0;

    /// <summary>O primeiro bloco que começa na tela: a leitura em voz alta não parte do meio de um parágrafo.</summary>
    public int FirstWhole => Visible() is { Count: > 0 } spots ? spots.FirstOrDefault(s => s.Top >= -4, spots[0]).Index : 0;

    private double Start(Spot first) => (first.Index + Math.Clamp(-first.Top / first.Height, 0, 1)) / _rows.Length;

    private double End(Spot last) => (last.Index + Math.Clamp((Height + 1 - last.Top) / last.Height, 0, 1)) / _rows.Length;

    // A primeira e a última linha à vista, a cada passo da rolagem: no Android, a própria lista sabe quais são.
    private (Spot First, Spot Last)? Ends()
    {
#if ANDROID
        if (Handler?.PlatformView is AndroidX.RecyclerView.Widget.RecyclerView view && view.GetLayoutManager() is AndroidX.RecyclerView.Widget.LinearLayoutManager layout)
            return At(layout.FindFirstVisibleItemPosition()) is { } first && At(layout.FindLastVisibleItemPosition()) is { } last ? (first, last) : null;
        return null;

        Spot? At(int index)
        {
            var density = view.Resources?.DisplayMetrics?.Density ?? 1;
            return index >= 0 && layout.FindViewByPosition(index) is { Height: > 0 } row ? new Spot(index, row.Top / density, row.Height / density) : null;
        }
#else
        return Visible() is { Count: > 0 } spots ? (spots[0], spots[^1]) : null;
#endif
    }

    private List<Spot> Visible()
    {
        var spots = new List<Spot>();
        foreach (var cell in Cells())
            if (NativeList.Place(cell, this) is { } place && place.Height > 0 && place.Top < Height && place.Top + place.Height > 0)
                spots.Add(new Spot(cell.Index, place.Top, place.Height));
        spots.Sort((a, b) => a.Index.CompareTo(b.Index));
        return spots;
    }

    // ----- Ir até um lugar -----

    public Task ReturnToAsync(double place)
    {
        var at = Math.Clamp(place, 0, 1) * _rows.Length;
        var block = Math.Clamp((int)at, 0, Math.Max(0, _rows.Length - 1));
        return GoToAsync(block, 0, cell => (cell, at - block), animated: false);
    }

    public Task GoToBlockAsync(int block, double lead = 12) => GoToAsync(block, lead, cell => (cell, 0));

    public Task GoToHitAsync(int block, int nth, double lead) => GoToAsync(block, lead, cell => cell.HitPlace(nth));

    public Task GoToPieceAsync(int block, int piece, double lead) => GoToAsync(block, lead, cell => (cell.Piece(piece)?.Label ?? (View)cell, 0));

    // O que já está montado desliza até o lugar. O resto aparece direto: passar por centenas de blocos montaria todos.
    private async Task GoToAsync(int block, double lead, Func<Cell, (View View, double Part)> target, bool animated = true)
    {
        if (block < 0 || block >= _rows.Length) return;
        var going = ++_going;
        var near = Find(block) is not null;
        if (near) await Task.Delay(16); // o que acabou de mudar no bloco ainda vai ser medido
        for (var wait = 0; !near && wait < 60; wait++)
        {
            if (wait % 15 == 0) NativeList.Jump(this, block, lead);
            await Task.Delay(16);
            if (going != _going) return;
            if (Find(block) is not null) break;
        }

        // Depois de um salto, confere de novo: a altura do bloco pode mudar no primeiro layout.
        for (var pass = 0; pass < (near ? 1 : 3); pass++)
        {
            if (going != _going || Find(block) is not { } cell) return;
            var (view, part) = target(cell);
            if (NativeList.Place(view, this) is { Height: > 0 } place)
            {
                var delta = place.Top + part * place.Height - lead;
                if (Math.Abs(delta) > 1) NativeList.ScrollBy(this, delta, near && animated && !ReducedMotion.IsOn);
            }
            if (!near) await Task.Delay(40);
        }
    }

    private Cell? Find(int block) => Cells().FirstOrDefault(c => c.Index == block && NativeList.Place(c, this) is { Height: > 0 });

    // ----- Linhas -----

    private IEnumerable<Cell> Cells()
    {
        foreach (var reference in _cells)
            if (reference.TryGetTarget(out var cell) && NativeList.IsAlive(cell)) yield return cell;
    }

    private void Fit()
    {
        if (Width <= 0) return;
        var side = Math.Max(20, (Width - Column) / 2);
        if (Math.Abs(Width - 2 * side - _renderer.Width) < 0.5) return;
        _renderer.Width = Width - 2 * side;
        foreach (var cell in Cells()) cell.Fit();
    }

    private sealed record Spot(int Index, double Top, double Height);

    private sealed class Row(int index, DocBlock block)
    {
        public int Index { get; } = index;

        public DocBlock Block { get; } = block;
    }

    // Um molde por tipo de bloco: a linha que sai da tela volta com um bloco igual e aproveita os controles.
    private sealed class Templates(DocumentList list) : DataTemplateSelector
    {
        private readonly DataTemplate _text = new(() => new Cell(list)), _heading = new(() => new Cell(list)), _item = new(() => new Cell(list)), _other = new(() => new Cell(list));

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => ((Row)item).Block switch
        {
            DocParagraph => _text,
            DocHeading => _heading,
            DocItem { Checked: null } => _item,
            _ => _other,
        };
    }

    // Uma linha da lista. Ao ser reusada, troca o desenho pelo do bloco que chegou.
    private sealed class Cell : ContentView
    {
        private readonly DocumentList _list;
        private readonly VerticalStackLayout _stack = new() { Spacing = 12, SafeAreaEdges = SafeAreaEdges.None };
        private readonly HashSet<TextPiece> _painted = [];
        private DocDrawing _drawing = new();
        private Row? _row;
        private TextPiece? _spoken;

        public Cell(DocumentList list)
        {
            _list = list;
            Content = _stack;
            list._cells.RemoveAll(c => !c.TryGetTarget(out var cell) || !NativeList.IsAlive(cell));
            list._cells.Add(new WeakReference<Cell>(this));
        }

        public int Index => _row?.Index ?? -1;

        protected override void OnBindingContextChanged()
        {
            base.OnBindingContextChanged();
            if (BindingContext is not Row row || row == _row) return;
            _list._renderer.Remember(_drawing);
            _drawing = new DocDrawing(); // o que havia aqui era de outro bloco
            var before = _row?.Block;
            _row = row;
            ClearSpoken(); // o Label pode ser reusado
            if (before is null || !_list._renderer.TryReuse(before, row.Block, _stack, _drawing, first: Index == 0)) { Draw(); return; }
            _painted.Clear();
            Fit();
            Paint();
            PaintSpoken();
        }

        public void Draw()
        {
            if (_row is null) return;
            _list._renderer.Remember(_drawing);
            _drawing = new DocDrawing();
            _painted.Clear();
            _spoken = null;
            Fit();
            _stack.Clear();
            _list._renderer.Render([_row.Block], _stack, _drawing, first: Index == 0);
            foreach (var (_, code) in _drawing.Codes)
            {
                code.PiecesChanged += (_, _) => Paint();
                code.Grown += (_, _) => Paint();
            }
            Paint();
            PaintSpoken();
        }

        public void Fit()
        {
            if (_row is null) return;
            var side = _list._renderer.Width > 0 ? (_list.Width - _list._renderer.Width) / 2 : 20;
            // Itens da mesma lista ficam mais juntos que os parágrafos.
            var top = Index == 0 ? 20 : _row.Block is DocItem && _list._rows[Index - 1].Block is DocItem ? 8 : 12;
            _stack.Padding = new Thickness(side, top, side, Index == _list._rows.Length - 1 ? 48 : 0);
        }

        // Só refaz os trechos que têm o termo e os que tinham o anterior.
        public void Paint()
        {
            var before = _painted.ToList();
            _painted.Clear();
            if (_list._term is { } term)
            {
                var nth = 0;
                foreach (var piece in Pieces())
                {
                    var count = piece.Find(term).Count;
                    if (count == 0) continue;
                    var current = _list._current.Block == Index ? _list._current.Nth - nth : -1;
                    piece.Paint(term, current >= 0 && current < count ? current : -1);
                    _painted.Add(piece);
                    nth += count;
                }
            }
            foreach (var piece in before) if (!_painted.Contains(piece)) piece.Paint();
        }

        public void PaintSpoken()
        {
            var piece = _list._spoken.Block == Index ? Piece(_list._spoken.Piece) : null;
            if (piece == _spoken) return;
            ClearSpoken();
            _spoken = piece;
            piece?.Label.SetThemeColor(BackgroundColorProperty, "AccentTint");
        }

        private void ClearSpoken()
        {
            if (_spoken is { Fill: { } fill } cell) cell.Label.SetThemeColor(BackgroundColorProperty, fill);
            else if (_spoken is { } old)
            {
                old.Label.RemoveDynamicResource(BackgroundColorProperty);
                old.Label.BackgroundColor = Colors.Transparent;
            }
            _spoken = null;
        }

        public TextPiece? Piece(int index) => index < 0 ? null : Pieces().ElementAtOrDefault(index);

        /// <summary>Onde está o resultado dentro do bloco. Num código longo, abre as linhas que faltam até ele.</summary>
        public (View View, double Part) HitPlace(int nth)
        {
            if (_list._term is not { } term) return (this, 0);
            foreach (var drawn in _drawing.Pieces)
            {
                var skipped = 0;
                do
                {
                    skipped = 0;
                    foreach (var piece in PiecesOf(drawn))
                    {
                        var found = piece.Find(term);
                        if (nth - skipped < found.Count) return (piece.Label, Part(piece.Text, found[nth - skipped].Start));
                        skipped += found.Count;
                    }
                }
                while (drawn is CodeBlock code && Grow(code));
                nth -= skipped;
            }
            return (this, 0);

            bool Grow(CodeBlock code)
            {
                if (!code.ShowMore()) return false;
                Paint();
                return true;
            }

            // No código, um Label tem várias linhas: a altura sai da linha do resultado.
            static double Part(string text, int start)
            {
                var lines = text.AsSpan().Count('\n');
                return lines > 0 ? (double)text.AsSpan(0, start).Count('\n') / (lines + 1) : (double)start / Math.Max(1, text.Length);
            }
        }

        private IEnumerable<TextPiece> Pieces() => _drawing.Pieces.SelectMany(PiecesOf);

        private static IReadOnlyList<TextPiece> PiecesOf(object drawn) => drawn is CodeBlock code ? code.Pieces : [(TextPiece)drawn];
    }
}

/// <summary>O que o CollectionView não oferece: onde cada linha está na tela e rolar por uma distância.</summary>
internal static class NativeList
{
    /// <summary>Falso para uma linha que o Android já jogou fora: a view do MAUI continua, mas tocar na nativa derruba o app.</summary>
    public static bool IsAlive(View view) =>
#if ANDROID
        view.Handler?.PlatformView is not Android.Views.View inner || inner.Handle != IntPtr.Zero;
#else
        true;
#endif

    /// <summary>Alto e altura de um elemento, medidos a partir do alto da lista. Nulo quando ele não está na tela.</summary>
    public static (double Top, double Height)? Place(View view, View list)
    {
#if ANDROID
        if (!IsAlive(view) || view.Handler?.PlatformView is not Android.Views.View { IsAttachedToWindow: true } inner || list.Handler?.PlatformView is not Android.Views.View outer) return null;
        var (a, b) = (new int[2], new int[2]);
        inner.GetLocationInWindow(a);
        outer.GetLocationInWindow(b);
        var density = outer.Resources?.DisplayMetrics?.Density ?? 1;
        return ((a[1] - b[1]) / density, inner.Height / density);
#elif WINDOWS
        if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement { IsLoaded: true } inner || list.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement outer) return null;
        try { return (inner.TransformToVisual(outer).TransformPoint(default).Y, inner.ActualHeight); }
        catch (ArgumentException) { return null; } // saiu da árvore entre uma linha e outra
#else
        return null;
#endif
    }

    /// <summary>Vai direto a uma linha, que fica a <paramref name="lead"/> do alto.</summary>
    public static void Jump(CollectionView list, int index, double lead)
    {
#if ANDROID
        if (list.Handler?.PlatformView is AndroidX.RecyclerView.Widget.RecyclerView view && view.GetLayoutManager() is AndroidX.RecyclerView.Widget.LinearLayoutManager layout)
        {
            view.StopScroll();
            layout.ScrollToPositionWithOffset(index, (int)(lead * (view.Resources?.DisplayMetrics?.Density ?? 1)));
        }
#else
        list.ScrollTo(index, position: ScrollToPosition.Start, animate: false);
#endif
    }

    public static void ScrollBy(CollectionView list, double distance, bool animated)
    {
#if ANDROID
        if (list.Handler?.PlatformView is not AndroidX.RecyclerView.Widget.RecyclerView view) return;
        var pixels = (int)Math.Round(distance * (view.Resources?.DisplayMetrics?.Density ?? 1));
        if (animated) view.SmoothScrollBy(0, pixels);
        else view.ScrollBy(0, pixels);
#elif WINDOWS
        if (Viewer(list.Handler?.PlatformView as Microsoft.UI.Xaml.DependencyObject) is { } viewer) viewer.ChangeView(null, viewer.VerticalOffset + distance, null, !animated);

        static Microsoft.UI.Xaml.Controls.ScrollViewer? Viewer(Microsoft.UI.Xaml.DependencyObject? parent)
        {
            if (parent is null or Microsoft.UI.Xaml.Controls.ScrollViewer) return parent as Microsoft.UI.Xaml.Controls.ScrollViewer;
            for (var i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
                if (Viewer(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i)) is { } found) return found;
            return null;
        }
#endif
    }
}
// /snippet:control.documentlist
