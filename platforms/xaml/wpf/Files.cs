using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Vaporsoft
{
    static partial class FileText
    {
        private static partial bool Drawn(string icon) => Application.Current?.TryFindResource("Vs.File." + icon["file/".Length..]) != null;
    }

    /// <summary>
    /// A well that takes files by drop or by click, and lists them with their progress:
    /// <c>&lt;vs:FileDrop Accept="Images: .png .svg" MaxSize="50" Added="OnAdded"/&gt;</c>.
    /// Handle <see cref="Added"/>, then set <see cref="DroppedFile.Progress"/> and call <see cref="DroppedFile.Done"/> or <see cref="DroppedFile.Fail"/> on each file.
    /// </summary>
    [TemplatePart(Name = "PART_Well", Type = typeof(Button))]
    [TemplatePart(Name = "PART_Over", Type = typeof(TextBlock))]
    [TemplatePart(Name = "PART_Files", Type = typeof(ItemsControl))]
    public partial class FileDrop : Control
    {
        /// <summary>Defines the <see cref="Accept"/> property.</summary>
        public static readonly DependencyProperty AcceptProperty = DependencyProperty.Register(nameof(Accept), typeof(string), typeof(FileDrop));
        /// <summary>Defines the <see cref="MaxSize"/> property.</summary>
        public static readonly DependencyProperty MaxSizeProperty = DependencyProperty.Register(nameof(MaxSize), typeof(double), typeof(FileDrop), new FrameworkPropertyMetadata(double.NaN));
        /// <summary>Defines the <see cref="Multiple"/> property.</summary>
        public static readonly DependencyProperty MultipleProperty = DependencyProperty.Register(nameof(Multiple), typeof(bool), typeof(FileDrop), new FrameworkPropertyMetadata(true));
        /// <summary>Defines the <see cref="Hint"/> property.</summary>
        public static readonly DependencyProperty HintProperty = DependencyProperty.Register(nameof(Hint), typeof(string), typeof(FileDrop));
        static readonly DependencyPropertyKey IsOverKey = DependencyProperty.RegisterReadOnly(nameof(IsOver), typeof(bool), typeof(FileDrop), new FrameworkPropertyMetadata(false));
        /// <summary>Defines the <see cref="IsOver"/> property.</summary>
        public static readonly DependencyProperty IsOverProperty = IsOverKey.DependencyProperty;

        TextBlock? _over;
        Button? _well;

        static FileDrop() => FocusableProperty.OverrideMetadata(typeof(FileDrop), new FrameworkPropertyMetadata(false));

        /// <summary>Makes a drop area.</summary>
        public FileDrop()
        {
            AllowDrop = true;
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(Clicked));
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
        public bool IsOver { get => (bool)GetValue(IsOverProperty); private set => SetValue(IsOverKey, value); }

        void Clicked(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not Button button) return;
            if (button == _well) _ = Browse();
            else if (button.DataContext is not DroppedFile file) return;
            else if (button.Name == "Retry") Retry(file);
            else { Remove(file); _well?.Focus(); }
            e.Handled = true;
        }

        static string[] Paths(DragEventArgs e) => e.Data.GetData(DataFormats.FileDrop) as string[] ?? [];

        void Over(DragEventArgs e)
        {
            var count = Paths(e).Length;
            e.Effects = count > 0 ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
            IsOver = count > 0;
            if (_over != null) _over.Text = Release(count);
        }

        /// <inheritdoc/>
        protected override void OnDragEnter(DragEventArgs e) => Over(e);
        /// <inheritdoc/>
        protected override void OnDragOver(DragEventArgs e) => Over(e);
        /// <inheritdoc/>
        protected override void OnDragLeave(DragEventArgs e) => IsOver = false;
        /// <inheritdoc/>
        protected override void OnDrop(DragEventArgs e)
        {
            IsOver = false;
            Add(Paths(e));
            e.Handled = true;
        }

        /// <summary>Shows a <see cref="FilePicker"/> and adds what is chosen, as a click on the well does.</summary>
        public async Task Browse() => Add(await FilePicker.ShowAsync(this, new() { Accept = Accept, Multiple = Multiple }));

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _well = GetTemplateChild("PART_Well") as Button;
            _over = GetTemplateChild("PART_Over") as TextBlock;
            if (GetTemplateChild("PART_Files") is ItemsControl files) files.ItemsSource = Files;
        }
    }

    /// <summary>
    /// The files of the computer: places, folders, search, sorting and types, to open, save or choose a folder. From code:
    /// <c>var paths = await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" });</c>, which is empty when the person cancels.
    /// </summary>
    [TemplatePart(Name = "PART_Root", Type = typeof(FrameworkElement))]
    [TemplatePart(Name = "PART_List", Type = typeof(ListBox))]
    [TemplatePart(Name = "PART_Name", Type = typeof(TextBox))]
    public partial class FilePicker : Control
    {
        /// <summary>Defines the <see cref="Mode"/> property.</summary>
        public static readonly DependencyProperty ModeProperty = Register(nameof(Mode), typeof(FilePickerMode), FilePickerMode.Open);
        /// <summary>Defines the <see cref="Path"/> property.</summary>
        public static readonly DependencyProperty PathProperty = Register(nameof(Path), typeof(string), null, twoWay: true);
        /// <summary>Defines the <see cref="Accept"/> property.</summary>
        public static readonly DependencyProperty AcceptProperty = Register(nameof(Accept), typeof(string), null);
        /// <summary>Defines the <see cref="Multiple"/> property.</summary>
        public static readonly DependencyProperty MultipleProperty = Register(nameof(Multiple), typeof(bool), false);
        /// <summary>Defines the <see cref="FileName"/> property.</summary>
        public static readonly DependencyProperty FileNameProperty = Register(nameof(FileName), typeof(string), null, twoWay: true);
        /// <summary>Defines the <see cref="Title"/> property.</summary>
        public static readonly DependencyProperty TitleProperty = Register(nameof(Title), typeof(string), null);

        ListBox? _list;
        TextBox? _name;
        bool _refocus;

        static FilePicker() => FocusableProperty.OverrideMetadata(typeof(FilePicker), new FrameworkPropertyMetadata(false));

        /// <summary>Makes a picker.</summary>
        public FilePicker()
        {
            _browser.PropertyChanged += BrowserChanged;
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(Clicked));
        }

        static DependencyProperty Register(string name, Type type, object? value, bool twoWay = false) =>
            DependencyProperty.Register(name, type, typeof(FilePicker), new FrameworkPropertyMetadata(value, twoWay ? FrameworkPropertyMetadataOptions.BindsTwoWayByDefault : 0, (d, e) => ((FilePicker)d).Set(e.Property)));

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
        /// <param name="near">The window it belongs to, or any control in it.</param>
        /// <param name="picker">What to choose. By default one file that exists.</param>
        /// <returns>The whole paths, or none when the person cancels.</returns>
        public static Task<IReadOnlyList<string>> ShowAsync(DependencyObject near, FilePicker? picker = null)
        {
            picker ??= new();
            IReadOnlyList<string> chosen = [];
            var window = new Window
            {
                Title = picker.WindowTitle, Width = 760, Height = 520, MinWidth = 560, MinHeight = 360,
                ShowInTaskbar = false, Owner = Window.GetWindow(near), WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = picker,
            };
            window.SetResourceReference(StyleProperty, "Vs.Window");
            VsChrome.SetMark(window, null);
            VsChrome.SetShowMinimise(window, false);
            VsChrome.SetShowMaximise(window, false);
            void Take(object? sender, PathsAcceptedEventArgs e) { chosen = e.Paths; window.Close(); }
            void Leave(object? sender, EventArgs e) => window.Close();
            picker.Accepted += Take;
            picker.Cancelled += Leave;
            picker._refocus = true;
            window.ShowDialog();
            window.Content = null;
            picker.Accepted -= Take;
            picker.Cancelled -= Leave;
            return Task.FromResult(chosen);
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (GetTemplateChild("PART_Root") is FrameworkElement root) root.DataContext = _browser;
            _name = GetTemplateChild("PART_Name") as TextBox;
            _list = GetTemplateChild("PART_List") as ListBox;
            if (_list == null) return;
            _list.SelectionChanged += (_, e) => { e.Handled = true; _browser.Select([.. _list.SelectedItems.OfType<FileEntry>()]); };
            _list.MouseDoubleClick += (_, e) => { if (EntryAt(e.OriginalSource) is { } entry) Enter(entry); };
            // Before the list, which would only select the row.
            _list.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter && _browser.Selection.Count > 0) Finish();
                else if (e.Key == Key.Enter && EntryAt(e.OriginalSource) is { } entry) Enter(entry);
                else if (e.Key == Key.Back) _ = _browser.CanGoBack ? _browser.Back() : _browser.Up();
                else return;
                e.Handled = true;
            };
            Show();
        }

        static FileEntry? EntryAt(object? source)
        {
            for (var at = source as DependencyObject; at != null; at = at is Visual ? VisualTreeHelper.GetParent(at) : LogicalTreeHelper.GetParent(at))
                if (at is ListBoxItem row) return row.DataContext as FileEntry;
            return null;
        }

        void Show()
        {
            if (_list == null) return;
            var (path, name) = (Path, FileName);
            _browser.Set(Mode, Accept, Multiple);
            _list.SelectionMode = _browser.Multiple ? SelectionMode.Extended : SelectionMode.Single;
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
            if (e.PropertyName == nameof(FileBrowser.Selection) && _browser.Selection.Count == 0) _list.UnselectAll();
            if (e.PropertyName is null or nameof(FileBrowser.Name)) SetCurrentValue(FileNameProperty, _browser.Name);
            if (e.PropertyName != null) return;
            // Another folder takes the row away that had the keys, so the first new one gets them.
            if (_browser.Path.Length > 0) SetCurrentValue(PathProperty, _browser.Path);
            _refocus |= _list.IsKeyboardFocusWithin;
            if (_refocus && _browser.Entries.Count > 0) Dispatcher.BeginInvoke(FocusFirst, DispatcherPriority.Input);
        }

        void FocusFirst()
        {
            _refocus = false;
            if (Mode == FilePickerMode.Save && _name is { IsKeyboardFocusWithin: false } && !_list!.IsKeyboardFocusWithin)
            {
                _name.Focus();
                _name.Select(0, System.IO.Path.GetFileNameWithoutExtension(_name.Text).Length);
            }
            else (_list!.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? _list).Focus();
        }

        void Clicked(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not Button button) return;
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

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);
            base.OnKeyDown(e);
            if (e.Handled) return;
            if (e.Key == Key.Escape) Cancel();
            else if (e.Key == Key.Enter && _name?.IsKeyboardFocusWithin == true) Finish();
            else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Up) _ = _browser.Up();
            else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.Left) _ = _browser.Back();
            else return;
            e.Handled = true;
        }
    }
}
