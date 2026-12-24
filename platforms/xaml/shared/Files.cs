// What FileDrop and FilePicker do, for WPF, WinUI 3 and Avalonia alike: names, sizes and types of files,
// the state of a dropped file, and the folder a picker is in. The looks are with each package.
#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace Vaporsoft
{
    /// <summary>What a <see cref="FilePicker"/> is for.</summary>
    public enum FilePickerMode
    {
        /// <summary>Choosing files that exist.</summary>
        Open,
        /// <summary>Saying where to save a file, and under which name.</summary>
        Save,
        /// <summary>Choosing a folder.</summary>
        Folder,
    }

    /// <summary>Says which files were added to a <see cref="FileDrop"/>, or sent again with Retry.</summary>
    /// <param name="files">The files.</param>
    public sealed class FilesAddedEventArgs(IReadOnlyList<DroppedFile> files) : EventArgs
    {
        /// <summary>The files. Those of a wrong type or size are not among them.</summary>
        public IReadOnlyList<DroppedFile> Files => files;
    }

    /// <summary>Says what was chosen in a <see cref="FilePicker"/>.</summary>
    /// <param name="paths">The paths.</param>
    public sealed class PathsAcceptedEventArgs(IReadOnlyList<string> paths) : EventArgs
    {
        /// <summary>The whole paths of the files, or of the folder. One, unless Multiple is set.</summary>
        public IReadOnlyList<string> Paths => paths;
    }

    /// <summary>One file in a <see cref="FileDrop"/>, and how far your app is with it. Its members work from any thread.</summary>
    public sealed partial class DroppedFile : INotifyPropertyChanged
    {
        readonly CancellationTokenSource _stop = new();
        double _progress;
#if WINUI
        // A binding of WinUI may only hear of a change on the thread of its window.
        readonly Microsoft.UI.Dispatching.DispatcherQueue? _window = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
#endif

        internal DroppedFile(string path)
        {
            Path = path;
            Name = System.IO.Path.GetFileName(path);
            Icon = FileText.Icon(Name);
            var info = new FileInfo(path);
            Exists = info.Exists;
            Size = Exists ? info.Length : 0;
            Note = FileText.Size(Size);
        }

        internal bool Exists { get; }

        /// <summary>Raised when a value below changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Where the file is.</summary>
        public string Path { get; }
        /// <summary>Its name, with the extension.</summary>
        public string Name { get; }
        /// <summary>Its size in bytes.</summary>
        public long Size { get; }
        /// <summary>The name of its icon, such as file/pdf.</summary>
        public string Icon { get; }
        /// <summary>The line under the name: the size, how much was sent, or why it failed.</summary>
        public string Note { get; private set; }
        /// <summary>Whether a progress bar shows.</summary>
        public bool IsSending { get; private set; }
        /// <summary>Whether <see cref="Done"/> was called.</summary>
        public bool IsDone { get; private set; }
        /// <summary>Whether the file was refused, or <see cref="Fail"/> was called.</summary>
        public bool IsFailed { get; private set; }
        /// <summary>Whether a Retry button shows.</summary>
        public bool CanRetry { get; private set; }
        /// <summary>Set when the person cancels or removes the file. Pass it to what sends the file.</summary>
        public CancellationToken Cancelled => _stop.Token;
        /// <summary>How much was sent, from 0 to 1. Setting it shows the progress bar.</summary>
        public double Progress
        {
            get => _progress;
            set
            {
                _progress = double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);
                Show($"{FileText.Size((long)(Size * _progress))} of {FileText.Size(Size)}", sending: true);
            }
        }

        /// <summary>Says that the file arrived.</summary>
        /// <param name="note">A line in place of "Done".</param>
        public void Done(string? note = null) => Show(note ?? $"Done · {FileText.Size(Size)}", done: true);

        /// <summary>Says that the file did not arrive, and offers Retry, which raises <see cref="FileDrop.Added"/> again.</summary>
        /// <param name="reason">Why, in one short sentence.</param>
        public void Fail(string reason) => Show(reason, failed: true, retry: true);

        internal void Refuse(string reason) => Show(reason, failed: true);
        internal void Again() => Show(FileText.Size(Size));
        internal void Cancel() => _stop.Cancel();

        void Show(string note, bool sending = false, bool done = false, bool failed = false, bool retry = false)
        {
            (Note, IsSending, IsDone, IsFailed, CanRetry) = (note, sending, done, failed, retry);
#if WINUI
            if (_window is { HasThreadAccess: false }) { _window.TryEnqueue(() => PropertyChanged?.Invoke(this, new(null))); return; }
#endif
            PropertyChanged?.Invoke(this, new(null));
        }
    }

    public partial class FileDrop
    {
        readonly ObservableCollection<DroppedFile> _files = [];

        /// <summary>The files in the list, with those that were refused.</summary>
        public ReadOnlyObservableCollection<DroppedFile> Files => field ??= new(_files);

        /// <summary>Files were added, or Retry was pressed on one.</summary>
        public event EventHandler<FilesAddedEventArgs>? Added;

        /// <summary>Adds files as if they were dropped.</summary>
        /// <param name="paths">Where they are.</param>
        public void Add(IEnumerable<string> paths)
        {
            var types = FileType.Parse(Accept);
            var added = paths.Take(Multiple ? int.MaxValue : 1).Select(p => new DroppedFile(p)).ToArray();
            if (added.Length == 0) return;
            if (!Multiple) while (_files.Count > 0) Remove(_files[0]);
            foreach (var file in added)
            {
                if (!file.Exists) file.Refuse(Directory.Exists(file.Path) ? "A folder can’t be added" : "The file is not there");
                else if (types.Count > 0 && !types.Exists(t => t.Has(file.Name))) file.Refuse("That file type is not allowed");
                else if (file.Size > MaxSize * 1048576) file.Refuse($"Larger than {MaxSize:0.##} MB");
                _files.Add(file);
            }
            if (added.Where(f => !f.IsFailed).ToArray() is { Length: > 0 } good) Added?.Invoke(this, new(good));
        }

        /// <summary>Takes a file off the list and cancels it.</summary>
        /// <param name="file">The file.</param>
        public void Remove(DroppedFile file)
        {
            file.Cancel();
            _files.Remove(file);
        }

        void Retry(DroppedFile file)
        {
            file.Again();
            Added?.Invoke(this, new(new[] { file }));
        }

        string Release(int count) => count > 1 && Multiple ? $"Release to add {count} files" : "Release to add the file";
    }

    public partial class FilePicker
    {
        readonly FileBrowser _browser = new();

        /// <summary>Open, Save or Choose was pressed, and there is something to give.</summary>
        public event EventHandler<PathsAcceptedEventArgs>? Accepted;

        /// <summary>Cancel or Esc was pressed.</summary>
        public event EventHandler? Cancelled;

        string WindowTitle => Title ?? Mode switch { FilePickerMode.Save => "Save as", FilePickerMode.Folder => "Choose a folder", _ => Multiple ? "Open files" : "Open file" };

        void Finish() { if (_browser.Accept() is { } paths) Accepted?.Invoke(this, new(paths)); }

        void Cancel() => Cancelled?.Invoke(this, EventArgs.Empty);

        // Opens a folder, or takes the file.
        void Enter(FileEntry entry) { if (entry.IsFolder) _ = _browser.Go(entry.Path); else Finish(); }
    }

    // Names, sizes and types as text.
    static partial class FileText
    {
        static readonly string[] Units = ["B", "KB", "MB", "GB", "TB"];
        // Extensions that are another one by a second name.
        static readonly Dictionary<string, string> Same = new()
        {
            ["jpeg"] = "jpg", ["htm"] = "html", ["tif"] = "tiff", ["doc"] = "docx", ["xls"] = "xlsx", ["ppt"] = "pptx", ["mjs"] = "js", ["cjs"] = "js", ["woff2"] = "woff", ["appimage"] = "appimg",
        };

        // Whether the package has an icon of this name.
        private static partial bool Drawn(string icon);

        public static string Extension(string name) => System.IO.Path.GetExtension(name).TrimStart('.').ToLowerInvariant();

        public static string Icon(string name)
        {
            var type = Extension(name);
            var icon = $"file/{Same.GetValueOrDefault(type, type)}";
            return type.Length > 0 && Drawn(icon) ? icon : "file";
        }

        public static string Size(long bytes)
        {
            double size = bytes;
            var unit = 0;
            for (; size >= 1024 && unit < Units.Length - 1; unit++) size /= 1024;
            return $"{Math.Round(size, unit > 0 && size < 10 ? 1 : 0).ToString(CultureInfo.CurrentCulture)} {Units[unit]}";
        }
    }

    // A named set of file types. Without any it stands for all files.
    sealed record FileType(string Name, IReadOnlyList<string> Types)
    {
        // "Images: .png .jpg; Documents: .pdf". A set without a name is named after its types.
        public static List<FileType> Parse(string? accept) =>
        [
            .. from part in (accept ?? "").Split(';')
               let at = part.IndexOf(':')
               let types = part[(at + 1)..].ToLowerInvariant().Split([' ', ',', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(t => t.TrimStart('*', '.')).ToArray()
               where types.Length > 0
               select new FileType(at > 0 ? part[..at].Trim() : string.Join(", ", types).ToUpperInvariant(), types),
        ];

        public bool Has(string name) => Types.Count == 0 || Types.Contains(FileText.Extension(name));
        public override string ToString() => Name;
    }

    // A folder to go to: at the side, or on the way to the open one.
    sealed record FilePlace(string Name, string Path, string Icon = "folder")
    {
        public override string ToString() => Name;
    }

    // A file or folder in the list.
    sealed class FileEntry(FileSystemInfo info)
    {
        public string Name { get; } = info.Name;
        public string Path { get; } = info.FullName;
        public bool IsFolder { get; } = info is DirectoryInfo;
        public DateTime Modified { get; } = info.LastWriteTime;
        // A link to nothing has no length.
        public long Size { get; } = info is FileInfo { Exists: true } file ? file.Length : 0;
        public string Icon => IsFolder ? "folder" : FileText.Icon(Name);
        public string SizeText => IsFolder ? "" : FileText.Size(Size);
        public string ModifiedText => Modified.ToString("d MMM yyyy", CultureInfo.CurrentCulture);
        public override string ToString() => Name;
    }

    enum FileSort { Name, Modified, Size }

    // The folder a picker is in, what its list shows and what it says.
    sealed partial class FileBrowser : INotifyPropertyChanged
    {
        static readonly StringComparer Names = StringComparer.Create(CultureInfo.CurrentCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
        static readonly StringComparison PathCase = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        readonly Stack<string> _back = new();
        CancellationTokenSource _reading = new();
        FileEntry[] _all = [];
        FileType? _type;
        string _name = "", _query = "";
        bool _replace;

        public event PropertyChangedEventHandler? PropertyChanged;

        // ---------- what the picker is for ----------

        public FilePickerMode Mode { get; private set; }
        public bool Multiple { get; private set; }
        public IReadOnlyList<FileType> Types { get; private set; } = [];
        public bool HasTypes => Types.Count > 0;

        public void Set(FilePickerMode mode, string? accept, bool multiple)
        {
            var types = mode == FilePickerMode.Folder ? [] : FileType.Parse(accept);
            if (types.Count > 0 && mode == FilePickerMode.Open)
            {
                if (types.Count > 1) types.Insert(0, new("All of these types", types.SelectMany(t => t.Types).ToArray()));
                types.Add(new("All files", []));
            }
            (Mode, Types, Multiple, _type) = (mode, types, multiple && mode == FilePickerMode.Open, types.FirstOrDefault());
            Show();
        }

        // ---------- where it is ----------

        public string Path { get; private set; } = "";
        public IReadOnlyList<FilePlace> Places { get; private set; } = [];
        public IReadOnlyList<FilePlace> Way { get; private set; } = [];
        public string Here { get; private set; } = "";
        public bool CanGoBack => _back.Count > 0;
        public bool CanGoUp => System.IO.Path.GetDirectoryName(Path) != null;

        // The place at the side that is open. Setting it goes there.
        public FilePlace? Place
        {
            get => Places.FirstOrDefault(p => p.Path.Equals(Path, PathCase));
            set { if (value != null && !value.Path.Equals(Path, PathCase)) _ = Go(value.Path); }
        }

        public Task Back() => CanGoBack ? Go(_back.Pop(), remember: false) : Task.CompletedTask;
        public Task Up() => System.IO.Path.GetDirectoryName(Path) is { } up ? Go(up) : Task.CompletedTask;
        public Task Again() => Go(Path, remember: false);

        public async Task Go(string path, bool remember = true)
        {
            path = path.Length == 0 ? Home : System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path));
            _reading.Cancel();
            var stop = (_reading = new()).Token;
            if (remember && Path.Length > 0 && Path != path) _back.Push(Path);
            (Path, _all, _query, Selection) = (path, [], "", []);
            if (Mode != FilePickerMode.Save) _name = "";
            FindWay();
            Show(read: false);
            if (Places.Count == 0) _ = FindPlaces();
            try
            {
                var reading = Task.Run(() => Read(path), stop);
                if (await Task.WhenAny(reading, Task.Delay(400, stop)) != reading && !stop.IsCancellationRequested) Say("Reading the folder", null, reading: true);
                var all = await reading;
                if (stop.IsCancellationRequested) return;
                _all = all;
                Show();
            }
            catch (OperationCanceledException) { }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
            {
                if (!stop.IsCancellationRequested) Say("This folder does not open", e is UnauthorizedAccessException ? "You are not allowed to look into it." : e.Message, failed: true);
            }
        }

        static FileEntry[] Read(string path) =>
            [.. new DirectoryInfo(path).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false }).Select(i => new FileEntry(i))];

        // The folders above, from home or the drive on, and the last two of them when there are many.
        void FindWay()
        {
            var way = new List<FilePlace>();
            Here = NameOf(Path);
            for (var up = Path; !up.Equals(Home, PathCase) && System.IO.Path.GetDirectoryName(up) is { } parent; up = parent) way.Insert(0, new(NameOf(parent), parent));
            if (way.Count > 3) way = [way[0], new("…", way[^3].Path), .. way[^2..]];
            Way = way;
        }

        static string NameOf(string path) =>
            path.Equals(Home, PathCase) ? "Home" : path == "/" ? "Computer" : System.IO.Path.GetFileName(path.TrimEnd('/')) is { Length: > 0 } name ? name : path.TrimEnd('\\');

        // The drives come after the folders, because one that is off answers late.
        async Task FindPlaces()
        {
            Places = await Task.Run(Folders);
            Changed(nameof(Places));
            Changed(nameof(Place));
            try { Places = Places.Concat(await Task.Run(Drives)).ToArray(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }
            Changed(nameof(Places));
            Changed(nameof(Place));
        }

        static FilePlace[] Folders()
        {
            static FilePlace Of(string name, Environment.SpecialFolder folder, string icon) => new(name, Environment.GetFolderPath(folder), icon);
            var all = new[]
            {
                new FilePlace("Home", Home, "home"),
                Of("Desktop", Environment.SpecialFolder.DesktopDirectory, "monitor"),
                Of("Documents", Environment.SpecialFolder.MyDocuments, "file-text"),
                new FilePlace("Downloads", System.IO.Path.Combine(Home, "Downloads"), "download"),
                Of("Pictures", Environment.SpecialFolder.MyPictures, "image"),
                Of("Music", Environment.SpecialFolder.MyMusic, "headphones"),
                Of("Videos", Environment.SpecialFolder.MyVideos, "film"),
            };
            return [.. all.Where(f => Directory.Exists(f.Path)).DistinctBy(f => f.Path)];
        }

        // Outside Windows many drives are the system's own, so only those people make are listed.
        static FilePlace[] Drives()
        {
            var windows = OperatingSystem.IsWindows();
            return
            [
                .. from drive in DriveInfo.GetDrives()
                   let path = drive.Name
                   where windows || path == "/" || path.StartsWith("/media/") || path.StartsWith("/run/media/") || path.StartsWith("/mnt/") || path.StartsWith("/Volumes/")
                   where drive.IsReady
                   select new FilePlace(windows ? $"{(drive.VolumeLabel is { Length: > 0 } label ? label : "Disk")} ({path.TrimEnd('\\')})" : NameOf(path), path, "hard-drive"),
            ];
        }

        // ---------- what the list shows ----------

        public IReadOnlyList<FileEntry> Entries { get; private set; } = [];
        public FileSort Sort { get; private set; }
        public bool Descending { get; private set; }
        public bool IsByName => Sort == FileSort.Name;
        public bool IsByModified => Sort == FileSort.Modified;
        public bool IsBySize => Sort == FileSort.Size;
        public string? Title { get; private set; }
        public string? Message { get; private set; }
        public bool IsReading { get; private set; }
        public bool HasFailed { get; private set; }

        public string Query { get => _query; set { if (_query == (value ?? "")) return; _query = value ?? ""; Show(); } }
        public FileType? Type { get => _type; set { if (value == null || _type == value) return; _type = value; Show(); } }

        // A second time turns the order. Dates and sizes begin with the newest and the largest.
        public void SortBy(FileSort sort)
        {
            (Descending, Sort) = (Sort == sort ? !Descending : sort != FileSort.Name, sort);
            Show();
        }

        void Show(bool read = true)
        {
            var query = _query.Trim();
            var shown = _all.Where(f => (f.IsFolder || (Mode != FilePickerMode.Folder && _type?.Has(f.Name) != false)) && f.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase));
            var ordered = shown.OrderByDescending(f => f.IsFolder);
            ordered = (Sort, Descending) switch
            {
                (FileSort.Modified, false) => ordered.ThenBy(f => f.Modified),
                (FileSort.Modified, true) => ordered.ThenByDescending(f => f.Modified),
                (FileSort.Size, false) => ordered.ThenBy(f => f.Size),
                (FileSort.Size, true) => ordered.ThenByDescending(f => f.Size),
                (_, true) => ordered.ThenByDescending(f => f.Name, Names),
                _ => ordered,
            };
            Entries = ordered.ThenBy(f => f.Name, Names).ToArray();
            Selection = [];
            Ask(null);
            if (!read || Entries.Count > 0) Say(null, null);
            else if (query.Length > 0) Say("Nothing found", $"No name here has “{query}” in it.");
            else if (_all.Length == 0) Say("This folder is empty", null);
            else if (Mode == FilePickerMode.Folder) Say("No folders here", "Choose takes the folder you are in.");
            else Say($"No {_type?.Name} here", "Pick another type to see the other files.");
            PropertyChanged?.Invoke(this, new(null));
        }

        void Say(string? title, string? message, bool reading = false, bool failed = false)
        {
            (Title, Message, IsReading, HasFailed) = (title, message, reading, failed);
            foreach (var name in new[] { nameof(Title), nameof(Message), nameof(IsReading), nameof(HasFailed) }) Changed(name);
        }

        // ---------- what is chosen ----------

        public IReadOnlyList<FileEntry> Selection { get; private set; } = [];
        public string? Note { get; private set; }
        public string AcceptText => Mode switch { FilePickerMode.Folder => "Choose", FilePickerMode.Save => _replace ? "Replace" : "Save", _ => "Open" };
        public bool CanAccept => Mode == FilePickerMode.Folder || Selection.Count > 0 || _name.Trim().Length > 0;

        // The name as typed. Typing takes the selection off.
        public string Name
        {
            get => _name;
            set
            {
                if (_name == (value ?? "")) return;
                _name = value ?? "";
                Selection = [];
                Changed(nameof(Selection));
                Ask(null);
            }
        }

        public void Select(IReadOnlyList<FileEntry> entries)
        {
            if (entries.SequenceEqual(Selection)) return;
            Selection = entries;
            var named = entries.Where(e => e.IsFolder == (Mode == FilePickerMode.Folder)).Select(e => e.Name).ToArray();
            if (named.Length > 0 || Mode != FilePickerMode.Save) _name = named.Length > 1 ? string.Join(" ", named.Select(n => $"\"{n}\"")) : named.FirstOrDefault() ?? "";
            Changed(nameof(Name));
            Ask(null);
        }

        // A sentence above the name, and for a file that is there whether the next press replaces it.
        void Ask(string? note, bool replace = false)
        {
            (Note, _replace) = (note, replace);
            foreach (var name in new[] { nameof(Note), nameof(AcceptText), nameof(CanAccept) }) Changed(name);
        }

        // The chosen paths, or null when it opened a folder or has to ask first.
        public IReadOnlyList<string>? Accept()
        {
            if (Mode != FilePickerMode.Folder && Selection is [{ IsFolder: true } folder]) { _ = Go(folder.Path); return null; }
            var chosen = Selection.Where(e => e.IsFolder == (Mode == FilePickerMode.Folder)).Select(e => e.Path).ToArray();
            if (chosen.Length > 0 && Mode != FilePickerMode.Save) return chosen;

            var name = _name.Trim();
            if (name.Length == 0) return Mode == FilePickerMode.Folder ? new[] { Path } : null;
            // A whole path works too.
            var path = System.IO.Path.GetFullPath(name.Replace("\0", ""), Path);
            if (Directory.Exists(path))
            {
                if (Mode == FilePickerMode.Folder) return new[] { path };
                _ = Go(path);
                return null;
            }
            if (Mode == FilePickerMode.Folder) { Ask($"There is no folder “{name}” here."); return null; }
            if (Mode == FilePickerMode.Open)
            {
                if (File.Exists(path)) return new[] { path };
                Ask($"There is no “{name}” here.");
                return null;
            }

            var file = System.IO.Path.GetFileName(path);
            if (file.Length == 0 || file.AsSpan().IndexOfAny("\\/:*?\"<>|") >= 0) { Ask("A name can’t have any of these: \\ / : * ? \" < > |"); return null; }
            if (!Directory.Exists(System.IO.Path.GetDirectoryName(path))) { Ask($"There is no folder “{System.IO.Path.GetDirectoryName(path)}”."); return null; }
            if (_type is { Types: [var first, ..] } && !_type.Has(file)) path += "." + first;
            if (!File.Exists(path) || _replace) return new[] { path };
            Ask($"{System.IO.Path.GetFileName(path)} is already here. Replace it?", replace: true);
            return null;
        }

        void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    }
}
