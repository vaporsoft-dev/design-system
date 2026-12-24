using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using VirtualKey = Windows.System.VirtualKey;
using SystemWindow = Microsoft.UI.Windowing.AppWindow;

namespace Vaporsoft;

static partial class FileText
{
    private static partial bool Drawn(string icon) => VaporsoftTheme.Drawing("Vs.File." + icon["file/".Length..], ElementTheme.Light) != null;
}

/// <summary>A button in the template of a <see cref="FileDrop"/> or a <see cref="FilePicker"/>, which hears of every click. Used by them: a click of WinUI does not travel up by itself.</summary>
public sealed partial class FileButton : Button
{
    internal interface IOwner
    {
        void Clicked(FileButton button);
    }

    /// <summary>Makes a button.</summary>
    public FileButton() => Click += (_, _) => Kit.Above<IOwner>(this)?.Clicked(this);
}

/// <summary>
/// A well that takes files by drop or by click, and lists them with their progress:
/// <c>&lt;vs:FileDrop Accept="Images: .png .svg" MaxSize="50" Added="OnAdded"/&gt;</c>.
/// Handle <see cref="Added"/>, then set <see cref="DroppedFile.Progress"/> and call <see cref="DroppedFile.Done"/> or <see cref="DroppedFile.Fail"/> on each file.
/// </summary>
[TemplatePart(Name = "PART_Well", Type = typeof(FileButton))]
[TemplatePart(Name = "PART_Over", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_Files", Type = typeof(ItemsControl))]
public partial class FileDrop : Control, FileButton.IOwner
{
    /// <summary>Defines the <see cref="Accept"/> property.</summary>
    public static readonly DependencyProperty AcceptProperty = DependencyProperty.Register(nameof(Accept), typeof(string), typeof(FileDrop), new PropertyMetadata(null));
    /// <summary>Defines the <see cref="MaxSize"/> property.</summary>
    public static readonly DependencyProperty MaxSizeProperty = DependencyProperty.Register(nameof(MaxSize), typeof(double), typeof(FileDrop), new PropertyMetadata(double.NaN));
    /// <summary>Defines the <see cref="Multiple"/> property.</summary>
    public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(nameof(Multiple), typeof(bool), typeof(FileDrop), new PropertyMetadata(true));
    /// <summary>Defines the <see cref="Hint"/> property.</summary>
    public static readonly DependencyProperty HintProperty = DependencyProperty.Register(nameof(Hint), typeof(string), typeof(FileDrop), new PropertyMetadata(null));
    /// <summary>Defines the <see cref="IsOver"/> property.</summary>
    public static readonly DependencyProperty IsOverProperty = Kit.State<FileDrop>(nameof(IsOver));

    TextBlock? _over;
    FileButton? _well;

    /// <summary>Makes a drop area.</summary>
    public FileDrop()
    {
        DefaultStyleKey = typeof(FileDrop);
        IsTabStop = false;
        AllowDrop = true;
    }

    /// <summary>The types it takes, such as Images: .png .jpg; Archives: .zip. All when it is not set.</summary>
    public string? Accept { get => (string?)GetValue(AcceptProperty); set => SetValue(AcceptProperty, value); }
    /// <summary>The largest file, in megabytes.</summary>
    public double MaxSize { get => (double)GetValue(MaxSizeProperty); set => SetValue(MaxSizeProperty, value); }
    /// <summary>Takes more than one file. Without it a new file replaces the last one.</summary>
    public bool Multiple { get => (bool)GetValue(MultipleProperty); set => SetValue(MultipleProperty, value); }
    /// <summary>A line below, such as PNG, SVG or ZIP, up to 50 MB.</summary>
    public string? Hint { get => (string?)GetValue(HintProperty); set => SetValue(HintProperty, value); }
    /// <summary>Whether files are held over it.</summary>
    public bool IsOver { get => (bool)GetValue(IsOverProperty); private set => SetValue(IsOverProperty, value); }

    void FileButton.IOwner.Clicked(FileButton button)
    {
        if (button == _well) _ = Browse();
        else if (button.DataContext is not DroppedFile file) return;
        else if (button.Name == "Retry") Retry(file);
        else { Remove(file); _well?.Focus(FocusState.Programmatic); }
    }

    // What has no path, such as a file inside an archive, cannot be read.
    static async Task<string[]> Paths(DataPackageView data) =>
        data.Contains(StandardDataFormats.StorageItems) ? [.. (await data.GetStorageItemsAsync()).Select(i => i.Path).Where(p => !string.IsNullOrEmpty(p))] : [];

    void Over(DragEventArgs e)
    {
        IsOver = e.DataView.Contains(StandardDataFormats.StorageItems);
        e.AcceptedOperation = IsOver ? DataPackageOperation.Copy : DataPackageOperation.None;
        // The well says it.
        if (e.DragUIOverride is { } shown) shown.IsCaptionVisible = false;
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override async void OnDragEnter(DragEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Over(e);
        if (!IsOver || _over == null) return;
        _over.Text = Release(0);
        var reading = e.GetDeferral();
        try { _over.Text = Release((await Paths(e.DataView)).Length); }
        // The drag ended before its files were counted.
        catch (COMException) { }
        finally { reading.Complete(); }
    }

    /// <inheritdoc/>
    protected override void OnDragOver(DragEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Over(e);
    }

    /// <inheritdoc/>
    protected override void OnDragLeave(DragEventArgs e) => IsOver = false;

    /// <inheritdoc/>
    protected override async void OnDrop(DragEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        IsOver = false;
        e.Handled = true;
        var reading = e.GetDeferral();
        string[] paths = [];
        try { paths = await Paths(e.DataView); }
        // What was dragged is gone.
        catch (COMException) { }
        finally { reading.Complete(); }
        Add(paths);
    }

    /// <summary>Shows a <see cref="FilePicker"/> and adds what is chosen, as a click on the well does.</summary>
    public async Task Browse() => Add(await FilePicker.ShowAsync(this, new() { Accept = Accept, Multiple = Multiple }));

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _well = GetTemplateChild("PART_Well") as FileButton;
        _over = GetTemplateChild("PART_Over") as TextBlock;
        if (GetTemplateChild("PART_Files") is ItemsControl files) files.ItemsSource = Files;
    }
}

/// <summary>
/// The files of the computer: places, folders, search, sorting and types, to open, save or choose a folder. From code:
/// <c>var paths = await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" });</c>, which is empty when the person cancels.
/// </summary>
[TemplatePart(Name = "PART_Root", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_List", Type = typeof(ListView))]
[TemplatePart(Name = "PART_Name", Type = typeof(TextBox))]
public partial class FilePicker : Control, FileButton.IOwner
{
    /// <summary>Defines the <see cref="Mode"/> property.</summary>
    public static readonly DependencyProperty ModeProperty = Register(nameof(Mode), typeof(FilePickerMode), FilePickerMode.Open);
    /// <summary>Defines the <see cref="Path"/> property.</summary>
    public static readonly DependencyProperty PathProperty = Register(nameof(Path), typeof(string), null);
    /// <summary>Defines the <see cref="Accept"/> property.</summary>
    public static readonly DependencyProperty AcceptProperty = Register(nameof(Accept), typeof(string), null);
    /// <summary>Defines the <see cref="Multiple"/> property.</summary>
    public static readonly DependencyProperty MultipleProperty = Register(nameof(Multiple), typeof(bool), false);
    /// <summary>Defines the <see cref="FileName"/> property.</summary>
    public static readonly DependencyProperty FileNameProperty = Register(nameof(FileName), typeof(string), null);
    /// <summary>Defines the <see cref="Title"/> property.</summary>
    public static readonly DependencyProperty TitleProperty = Register(nameof(Title), typeof(string), null);

    ListView? _list;
    TextBox? _name;
    bool _refocus;

    /// <summary>Makes a picker.</summary>
    public FilePicker()
    {
        DefaultStyleKey = typeof(FilePicker);
        IsTabStop = false;
        _browser.PropertyChanged += BrowserChanged;
        Loaded += (_, _) => { if (_refocus) Refocus(); };
    }

    static DependencyProperty Register(string name, Type type, object? value) =>
        DependencyProperty.Register(name, type, typeof(FilePicker), new PropertyMetadata(value, (d, e) => ((FilePicker)d).Set(e.Property)));

    /// <summary>What it is for.</summary>
    public FilePickerMode Mode { get => (FilePickerMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    /// <summary>The folder it is in. Starts in the home folder.</summary>
    public string? Path { get => (string?)GetValue(PathProperty); set => SetValue(PathProperty, value); }
    /// <summary>The types to choose from, such as Images: .png .jpg; Documents: .pdf. In Save the first one is added to a name without it.</summary>
    public string? Accept { get => (string?)GetValue(AcceptProperty); set => SetValue(AcceptProperty, value); }
    /// <summary>Whether more than one file can be opened.</summary>
    public bool Multiple { get => (bool)GetValue(MultipleProperty); set => SetValue(MultipleProperty, value); }
    /// <summary>The name in the field: what to save as.</summary>
    public string? FileName { get => (string?)GetValue(FileNameProperty); set => SetValue(FileNameProperty, value); }
    /// <summary>The title of the window that ShowAsync opens, when Open file, Save as or Choose a folder does not say enough.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Opens a picker in a window of its own and waits for the answer.</summary>
    /// <param name="owner">The window it belongs to. It takes no input until the answer is there.</param>
    /// <param name="picker">What to choose. By default one file that exists.</param>
    /// <returns>The whole paths, or none when the person cancels.</returns>
    public static Task<IReadOnlyList<string>> ShowAsync(Window owner, FilePicker? picker = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return ShowAsync(owner.Content, picker);
    }

    /// <summary>Opens a picker in a window of its own and waits for the answer.</summary>
    /// <param name="near">Any control in the window it belongs to. That window takes no input until the answer is there.</param>
    /// <param name="picker">What to choose. By default one file that exists.</param>
    /// <returns>The whole paths, or none when the person cancels.</returns>
    public static Task<IReadOnlyList<string>> ShowAsync(UIElement near, FilePicker? picker = null)
    {
        ArgumentNullException.ThrowIfNull(near);
        if (near.XamlRoot is not { } place) throw new InvalidOperationException("The control is not in a window yet.");
        picker ??= new();
        var bar = new VsTitleBar { Title = picker.WindowTitle, Mark = "", ShowMinimise = false, ShowMaximise = false };
        var frame = new WindowFrame { Bar = bar, Content = picker, RequestedTheme = ((near as FrameworkElement) ?? (FrameworkElement)place.Content).ActualTheme };
        var window = new Window { Title = picker.WindowTitle, Content = frame };
        var owner = place.ContentIslandEnvironment.AppWindowId;
        var presenter = (OverlappedPresenter)window.AppWindow.Presenter;
        Place(window, owner, presenter, place.RasterizationScale);
        VsChrome.Attach(window, bar);

        IReadOnlyList<string> chosen = [];
        var answer = new TaskCompletionSource<IReadOnlyList<string>>();
        void Take(object? sender, PathsAcceptedEventArgs e) { chosen = e.Paths; window.Close(); }
        void Leave(object? sender, EventArgs e) => window.Close();
        picker.Accepted += Take;
        picker.Cancelled += Leave;
        window.Closed += (_, _) =>
        {
            picker.Accepted -= Take;
            picker.Cancelled -= Leave;
            // Free for the next window, and the owner in front again before this one goes.
            frame.Content = null;
            presenter.IsModal = false;
            SetActiveWindow(Win32Interop.GetWindowFromWindowId(owner));
            answer.TrySetResult(chosen);
        };
        picker._refocus = true;
        window.Activate();
        // Only a window that shows makes its owner wait.
        presenter.IsModal = true;
        return answer.Task;
    }

    // Gives a window its owner, and puts it over the middle of it.
    static void Place(Window window, WindowId owner, OverlappedPresenter presenter, double scale)
    {
        const int GWLP_HWNDPARENT = -8;
        var (self, parent) = (Win32Interop.GetWindowFromWindowId(window.AppWindow.Id), Win32Interop.GetWindowFromWindowId(owner));
        if (Environment.Is64BitProcess) SetWindowLongPtr(self, GWLP_HWNDPARENT, parent); else SetWindowLong(self, GWLP_HWNDPARENT, (int)parent);
        presenter.IsMinimizable = presenter.IsMaximizable = false;
        presenter.PreferredMinimumWidth = (int)(560 * scale);
        presenter.PreferredMinimumHeight = (int)(360 * scale);
        window.AppWindow.IsShownInSwitchers = false;
        var (size, below) = (new SizeInt32((int)(760 * scale), (int)(520 * scale)), SystemWindow.GetFromWindowId(owner));
        window.AppWindow.MoveAndResize(new(below.Position.X + (below.Size.Width - size.Width) / 2, below.Position.Y + (below.Size.Height - size.Height) / 2, size.Width, size.Height));
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    static extern nint SetWindowLongPtr(nint window, int index, nint value);
    // The name of it in a 32-bit process.
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    static extern int SetWindowLong(nint window, int index, int value);
    [DllImport("user32.dll")]
    static extern nint SetActiveWindow(nint window);

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("PART_Root") is FrameworkElement root) root.DataContext = _browser;
        _name = GetTemplateChild("PART_Name") as TextBox;
        _list = GetTemplateChild("PART_List") as ListView;
        if (_list == null) return;
        _list.SelectionChanged += (_, _) => _browser.Select(_list.SelectedItems.OfType<FileEntry>().ToArray());
        _list.DoubleTapped += (_, e) => { if (EntryAt(e.OriginalSource) is { } entry) Enter(entry); };
        // Before the list, which would only select the row.
        _list.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Enter && _browser.Selection.Count > 0) Finish();
            else if (e.Key == VirtualKey.Enter && EntryAt(e.OriginalSource) is { } entry) Enter(entry);
            else if (e.Key == VirtualKey.Back) _ = _browser.CanGoBack ? _browser.Back() : _browser.Up();
            else return;
            e.Handled = true;
        };
        _list.CharacterReceived += (_, e) => e.Handled = Find(e.Character);
        Show();
    }

    FileEntry? EntryAt(object? source)
    {
        var row = source as ListViewItem ?? Kit.Above<ListViewItem>(source as DependencyObject);
        return row == null ? null : _list!.ItemFromContainer(row) as FileEntry;
    }

    // A letter goes to the next name that starts with it. A list of WinUI does not do this by itself.
    bool Find(char letter)
    {
        if (char.IsControl(letter) || char.IsWhiteSpace(letter)) return false;
        var entries = _browser.Entries;
        var at = FocusManager.GetFocusedElement(XamlRoot) is ListViewItem row ? _list!.IndexFromContainer(row) : _list!.SelectedIndex;
        for (var i = 1; i <= entries.Count; i++)
        {
            var next = (Math.Max(at, -1) + i) % entries.Count;
            if (!entries[next].Name.StartsWith(letter.ToString(), StringComparison.CurrentCultureIgnoreCase)) continue;
            _list.SelectedIndex = next;
            FocusRow(next);
            return true;
        }
        return false;
    }

    void FocusRow(int index)
    {
        if (index < _list!.Items.Count) _list.ScrollIntoView(_list.Items[index]);
        _list.UpdateLayout();
        (_list.ContainerFromIndex(index) as Control ?? _list).Focus(FocusState.Programmatic);
    }

    bool HasFocus(DependencyObject part)
    {
        if (XamlRoot == null) return false;
        for (var at = FocusManager.GetFocusedElement(XamlRoot) as DependencyObject; at != null; at = VisualTreeHelper.GetParent(at)) if (at == part) return true;
        return false;
    }

    void Show()
    {
        if (_list == null) return;
        var (path, name) = (Path, FileName);
        _browser.Set(Mode, Accept, Multiple);
        _list.SelectionMode = _browser.Multiple ? ListViewSelectionMode.Extended : ListViewSelectionMode.Single;
        _browser.Name = name ?? "";
        if (_browser.Path.Length == 0 || (path != null && path != _browser.Path)) _ = _browser.Go(path ?? "");
    }

    void Set(DependencyProperty property)
    {
        if (property == ModeProperty || property == AcceptProperty || property == MultipleProperty || (property == PathProperty && Path is { Length: > 0 } && Path != _browser.Path)) Show();
        else if (property == FileNameProperty) _browser.Name = FileName ?? "";
    }

    void BrowserChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_list == null) return;
        if (e.PropertyName == nameof(FileBrowser.Selection) && _browser.Selection.Count == 0) _list.SelectedItem = null;
        if (e.PropertyName is null or nameof(FileBrowser.Name)) Kit.Write(this, FileNameProperty, _browser.Name);
        if (e.PropertyName != null) return;
        // Another folder takes the row away that had the keys, so the first new one gets them.
        if (_browser.Path.Length > 0) Kit.Write(this, PathProperty, _browser.Path);
        _refocus |= HasFocus(_list);
        if (_refocus) Refocus();
    }

    void Refocus()
    {
        if (_browser.Entries.Count > 0) DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusFirst);
    }

    void FocusFirst()
    {
        if (!_refocus || !IsLoaded || _list == null) return;
        _refocus = false;
        if (Mode == FilePickerMode.Save && _name != null && !HasFocus(_name) && !HasFocus(_list))
        {
            _name.Focus(FocusState.Programmatic);
            _name.Select(0, System.IO.Path.GetFileNameWithoutExtension(_name.Text).Length);
        }
        else FocusRow(0);
    }

    void FileButton.IOwner.Clicked(FileButton button)
    {
        switch (button.Name)
        {
            case "Back": _ = _browser.Back(); break;
            case "Up": _ = _browser.Up(); break;
            case "Again": _ = _browser.Again(); break;
            case "ByName": _browser.SortBy(FileSort.Name); break;
            case "ByModified": _browser.SortBy(FileSort.Modified); break;
            case "BySize": _browser.SortBy(FileSort.Size); break;
            case "Accept": Finish(); break;
            case "Cancel": Cancel(); break;
            default: if (button.DataContext is FilePlace place) _ = _browser.Go(place.Path); break;
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled) return;
        if (e.Key == VirtualKey.Escape) Cancel();
        else if (e.Key == VirtualKey.Enter && _name != null && HasFocus(_name)) Finish();
        else if (e.Key == VirtualKey.Up && e.KeyStatus.IsMenuKeyDown) _ = _browser.Up();
        else if (e.Key == VirtualKey.Left && e.KeyStatus.IsMenuKeyDown) _ = _browser.Back();
        else return;
        e.Handled = true;
    }
}
