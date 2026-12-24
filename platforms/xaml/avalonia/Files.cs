using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft;

static partial class FileText
{
    private static partial bool Drawn(string icon) => Icons.Exists(icon);
}

[TemplatePart("PART_Well", typeof(Button))]
[TemplatePart("PART_Over", typeof(TextBlock))]
[TemplatePart("PART_Files", typeof(ItemsControl))]
[PseudoClasses(":over")]
public partial class FileDrop
{
    TextBlock? _over;

    static FileDrop() => FocusableProperty.OverrideDefaultValue<FileDrop>(false);

    /// <summary>Makes a drop area.</summary>
    public FileDrop()
    {
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragEnterEvent, (_, e) => Over(e));
        AddHandler(DragDrop.DragOverEvent, (_, e) => Over(e));
        AddHandler(DragDrop.DragLeaveEvent, (_, _) => PseudoClasses.Set(":over", false));
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            PseudoClasses.Set(":over", false);
            Add(Paths(e));
            e.Handled = true;
        });
        AddHandler(Button.ClickEvent, (_, e) =>
        {
            if (e.Source is not Button button) return;
            if (button.Name == "PART_Well") _ = Browse();
            else if (button.DataContext is not DroppedFile file) return;
            else if (button.Name == "Retry") Retry(file);
            else { Remove(file); this.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "PART_Well")?.Focus(); }
            e.Handled = true;
        });
    }

    static string[] Paths(DragEventArgs e) => [.. (e.DataTransfer.TryGetFiles() ?? []).Select(f => f.TryGetLocalPath()).OfType<string>()];

    void Over(DragEventArgs e)
    {
        var count = Paths(e).Length;
        e.DragEffects = count > 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        PseudoClasses.Set(":over", count > 0);
        if (_over != null) _over.Text = Release(count);
    }

    /// <summary>Shows a <see cref="FilePicker"/> and adds what is chosen, as a click on the well does.</summary>
    public async Task Browse()
    {
        if (TopLevel.GetTopLevel(this) is Window) Add(await FilePicker.ShowAsync(this, new() { Accept = Accept, Multiple = Multiple }));
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _over = e.NameScope.Find<TextBlock>("PART_Over");
        if (e.NameScope.Find<ItemsControl>("PART_Files") is { } files) files.ItemsSource = Files;
    }
}

[TemplatePart("PART_Root", typeof(Control))]
[TemplatePart("PART_List", typeof(ListBox))]
[TemplatePart("PART_Name", typeof(TextBox))]
public partial class FilePicker
{
    ListBox? _list;
    TextBox? _name;
    bool _refocus;

    static FilePicker() => FocusableProperty.OverrideDefaultValue<FilePicker>(false);

    /// <summary>Makes a picker.</summary>
    public FilePicker()
    {
        _browser.PropertyChanged += BrowserChanged;
        AddHandler(Button.ClickEvent, Clicked);
        AddHandler(KeyDownEvent, Pressed);
    }

    /// <summary>Opens a picker in a window of its own and waits for the answer.</summary>
    /// <param name="near">The window it belongs to, or any control in it.</param>
    /// <param name="picker">What to choose. By default one file that exists.</param>
    /// <returns>The whole paths, or none when the person cancels.</returns>
    public static async Task<IReadOnlyList<string>> ShowAsync(Visual near, FilePicker? picker = null)
    {
        if (TopLevel.GetTopLevel(near) is not Window owner) throw new InvalidOperationException("A FilePicker needs a window. In a browser or on a phone use the StorageProvider.");
        picker ??= new();
        var window = new Window
        {
            Title = picker.WindowTitle, Width = 760, Height = 520, MinWidth = 480, MinHeight = 320,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Icon = owner.Icon, RequestedThemeVariant = owner.ActualThemeVariant,
        };
        window.Content = new VsWindowFrame { Title = picker.WindowTitle, Mark = null, ShowMinimise = false, ShowMaximise = false, DrivesWindow = true, Content = picker };
        void Take(object? sender, PathsAcceptedEventArgs e) => window.Close(e.Paths);
        void Leave(object? sender, EventArgs e) => window.Close();
        picker.Accepted += Take;
        picker.Cancelled += Leave;
        picker._refocus = true;
        try { return await window.ShowDialog<IReadOnlyList<string>?>(owner) ?? []; }
        finally
        {
            picker.Accepted -= Take;
            picker.Cancelled -= Leave;
        }
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        if (e.NameScope.Find<Control>("PART_Root") is { } root) root.DataContext = _browser;
        _name = e.NameScope.Find<TextBox>("PART_Name");
        _list = e.NameScope.Find<ListBox>("PART_List");
        if (_list == null) return;
        _list.SelectionChanged += (_, _) => _browser.Select([.. _list.SelectedItems!.OfType<FileEntry>()]);
        _list.DoubleTapped += (_, e) => { if (EntryAt(e.Source) is { } entry) Enter(entry); };
        // Before the list, which would only select the row.
        _list.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter && _browser.Selection.Count > 0) Finish();
            else if (e.Key == Key.Enter && EntryAt(e.Source) is { } entry) Enter(entry);
            else if (e.Key == Key.Back) _ = _browser.CanGoBack ? _browser.Back() : _browser.Up();
            else return;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        Show();
    }

    static FileEntry? EntryAt(object? source) => (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as FileEntry;

    void Show()
    {
        if (_list == null) return;
        var (path, name) = (Path, FileName);
        _browser.Set(Mode, Accept, Multiple);
        _list.SelectionMode = _browser.Multiple ? SelectionMode.Multiple : SelectionMode.Single;
        _browser.Name = name ?? "";
        if (_browser.Path.Length == 0 || (path != null && path != _browser.Path)) _ = _browser.Go(path ?? "");
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == ModeProperty || change.Property == AcceptProperty || change.Property == MultipleProperty || (change.Property == PathProperty && Path is { Length: > 0 } && Path != _browser.Path)) Show();
        else if (change.Property == FileNameProperty) _browser.Name = FileName ?? "";
    }

    void BrowserChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_list == null) return;
        if (e.PropertyName == nameof(FileBrowser.Selection) && _browser.Selection.Count == 0) _list.SelectedItems!.Clear();
        if (e.PropertyName is null or nameof(FileBrowser.Name)) SetCurrentValue(FileNameProperty, _browser.Name);
        if (e.PropertyName != null) return;
        // Another folder takes the row away that had the keys, so the first new one gets them.
        if (_browser.Path.Length > 0) SetCurrentValue(PathProperty, _browser.Path);
        _refocus |= _list.IsKeyboardFocusWithin;
        if (_refocus && _browser.Entries.Count > 0) Dispatcher.UIThread.Post(FocusFirst, DispatcherPriority.Loaded);
    }

    void FocusFirst()
    {
        _refocus = false;
        if (Mode == FilePickerMode.Save && _name is { IsKeyboardFocusWithin: false } && !_list!.IsKeyboardFocusWithin)
        {
            _name.Focus();
            _name.SelectionStart = 0;
            _name.SelectionEnd = System.IO.Path.GetFileNameWithoutExtension(_name.Text ?? "").Length;
        }
        else (_list!.ContainerFromIndex(0) ?? _list).Focus();
    }

    void Clicked(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button button) return;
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
            default:
                if (button.DataContext is not FilePlace place) return;
                _ = _browser.Go(place.Path);
                break;
        }
        e.Handled = true;
    }

    void Pressed(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) Cancel();
        else if (e.Key == Key.Enter && _name?.IsKeyboardFocusWithin == true) Finish();
        else if (e is { Key: Key.Up, KeyModifiers: KeyModifiers.Alt }) _ = _browser.Up();
        else if (e is { Key: Key.Left, KeyModifiers: KeyModifiers.Alt }) _ = _browser.Back();
        else return;
        e.Handled = true;
    }
}
