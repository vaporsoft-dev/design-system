using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

/// <summary>A folder with a few files, gone after the test.</summary>
public sealed class Folder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("vaporsoft-").FullName;

    public Folder()
    {
        Directory.CreateDirectory(this["Drafts"]);
        File.WriteAllBytes(this["Drafts/inside.png"], new byte[10]);
        File.WriteAllBytes(this["scan 10.png"], new byte[1536]);
        File.WriteAllBytes(this["scan 9.PNG"], new byte[3 * 1048576]);
        File.WriteAllBytes(this["notes.pdf"], new byte[20]);
        File.WriteAllBytes(this["setup.exe"], new byte[30]);
    }

    public string this[string name] => System.IO.Path.Combine(Path, name);
    public void Dispose() => Directory.Delete(Path, true);
}

public class FileDropTests
{
    static async System.Threading.Tasks.Task<DataTransfer> Dragged(TopLevel window, params string[] paths)
    {
        var data = new DataTransfer();
        foreach (var path in paths) data.Add(DataTransferItem.CreateFile((await window.StorageProvider.TryGetFileFromPathAsync(path))!));
        return data;
    }

    static string[] Notes(FileDrop drop) => [.. drop.Files.Select(f => $"{f.Name}: {f.Note}")];

    [AvaloniaFact]
    public async System.Threading.Tasks.Task Dropped_files_are_listed_and_only_the_allowed_ones_are_reported()
    {
        using var folder = new Folder();
        var drop = new FileDrop { Accept = "Images: .png; Documents: .pdf", MaxSize = 2 };
        string[] added = [];
        drop.Added += (_, e) => added = [.. e.Files.Select(f => f.Name)];
        using var stage = new Stage(drop, height: 600);
        var data = await Dragged(stage.Window, folder["scan 10.png"], folder["scan 9.PNG"], folder["setup.exe"]);
        var over = stage.Point(stage.Part<Button>(drop, "PART_Well"));
        stage.Window.DragDrop(over, RawDragEventType.DragEnter, data, DragDropEffects.Copy);
        Stage.Run();
        var line = stage.Part<TextBlock>(drop, "PART_Over");
        Assert.True(line.IsEffectivelyVisible);
        Assert.Equal("Release to add 3 files", line.Text);
        stage.Window.DragDrop(over, RawDragEventType.Drop, data, DragDropEffects.Copy);
        Stage.Run();
        Assert.False(line.IsEffectivelyVisible);
        Assert.Equal(["scan 10.png"], added);
        Assert.Equal(["scan 10.png: 1.5 KB", "scan 9.PNG: Larger than 2 MB", "setup.exe: That file type is not allowed"], Notes(drop));
        Assert.Equal("file/png", drop.Files[1].Icon);
    }

    [AvaloniaFact]
    public void A_row_shows_how_far_it_is_and_retry_sends_it_again()
    {
        using var folder = new Folder();
        var drop = new FileDrop();
        var sent = new List<DroppedFile>();
        drop.Added += (_, e) => sent.AddRange(e.Files);
        using var stage = new Stage(drop, height: 600);
        drop.Add([folder["scan 10.png"]]);
        var file = sent.Single();
        file.Progress = .5;
        Stage.Run();
        Assert.Equal("768 B of 1.5 KB", file.Note);
        Assert.True(drop.GetVisualDescendants().OfType<ProgressBar>().Single().IsEffectivelyVisible);
        file.Fail("The server did not answer");
        Stage.Run();
        stage.Click(stage.Part<Button>(drop, "Retry"));
        Assert.Equal(2, sent.Count);
        Assert.Equal("1.5 KB", file.Note);
        file.Done();
        Stage.Run();
        Assert.Equal("Done · 1.5 KB", file.Note);
        Assert.False(stage.Part<Button>(drop, "Retry").IsEffectivelyVisible);
        stage.Click(stage.Part<Button>(drop, "Remove"));
        Assert.Empty(drop.Files);
        Assert.True(file.Cancelled.IsCancellationRequested);
    }

    [AvaloniaFact]
    public void With_one_file_the_new_one_replaces_the_last()
    {
        using var folder = new Folder();
        var drop = new FileDrop { Multiple = false };
        drop.Add([folder["notes.pdf"]]);
        drop.Add([folder["setup.exe"], folder["notes.pdf"]]);
        Assert.Equal("setup.exe", Assert.Single(drop.Files).Name);
        drop.Add([folder["Drafts"]]);
        Assert.Equal(["Drafts: A folder can’t be added"], Notes(drop));
    }
}

public class FilePickerTests
{
    static async System.Threading.Tasks.Task<(Stage, ListBox)> Show(FilePicker picker, string theme = "Light")
    {
        var stage = new Stage(picker, theme, 800, 520);
        var list = stage.Part<ListBox>(picker, "PART_List");
        await Until(() => list.ItemCount > 0);
        return (stage, list);
    }

    internal static async System.Threading.Tasks.Task Until(Func<bool> done)
    {
        for (var i = 0; i < 200 && !done(); i++) { await System.Threading.Tasks.Task.Delay(10); Stage.Run(); }
        Assert.True(done());
    }

    static string[] Names(ListBox list) => [.. list.Items.Select(i => i!.ToString()!)];
    static ListBoxItem Row(ListBox list, string name) => (ListBoxItem)list.ContainerFromIndex(Array.IndexOf(Names(list), name))!;

    [AvaloniaFact]
    public async System.Threading.Tasks.Task It_lists_sorts_filters_and_opens_files()
    {
        using var folder = new Folder();
        IReadOnlyList<string> paths = [];
        var picker = new FilePicker { Path = folder.Path, Accept = "Images: .png; Documents: .pdf", Multiple = true };
        picker.Accepted += (_, e) => paths = e.Paths;
        var (stage, list) = await Show(picker);
        using var _ = stage;
        Assert.Equal(["Drafts", "notes.pdf", "scan 9.PNG", "scan 10.png"], Names(list));
        stage.Click(stage.Part<Button>(picker, "BySize"));
        Assert.Equal(["Drafts", "scan 9.PNG", "scan 10.png", "notes.pdf"], Names(list));
        stage.Part<ComboBox>(picker, "Type").SelectedIndex = 3;
        Stage.Run();
        Assert.Contains("setup.exe", Names(list));

        Assert.False(stage.Part<Button>(picker, "Accept").IsEffectivelyEnabled);
        stage.Click(Row(list, "scan 9.PNG"));
        Assert.Equal("scan 9.PNG", picker.FileName);
        stage.Press(Key.Down, RawInputModifiers.Shift);
        Assert.Equal("\"scan 9.PNG\" \"scan 10.png\"", picker.FileName);
        stage.Click(stage.Part<Button>(picker, "Accept"));
        Assert.Equal([folder["scan 9.PNG"], folder["scan 10.png"]], paths);

        picker.FileName = "nothing.png";
        Stage.Run();
        Assert.Empty(list.SelectedItems!);
        stage.Click(stage.Part<Button>(picker, "Accept"));
        Assert.Equal("There is no “nothing.png” here.", stage.Part<TextBlock>(picker, "Note").Text);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task The_keys_go_into_a_folder_and_back()
    {
        using var folder = new Folder();
        IReadOnlyList<string> paths = [];
        var cancelled = false;
        var picker = new FilePicker { Path = folder.Path };
        picker.Accepted += (_, e) => paths = e.Paths;
        picker.Cancelled += (_, _) => cancelled = true;
        var (stage, list) = await Show(picker);
        using var _ = stage;
        stage.Focus(Row(list, "Drafts"));
        stage.Press(Key.Enter);
        await Until(() => Names(list) is ["inside.png"] && Row(list, "inside.png").IsFocused);
        Assert.Equal(folder["Drafts"], picker.Path);
        stage.Press(Key.Back);
        await Until(() => Names(list).Length == 5);
        await Until(() => Row(list, "Drafts").IsFocused);
        stage.Window.KeyTextInput("n");
        Stage.Run();
        Assert.Equal("notes.pdf", picker.FileName);
        stage.Press(Key.Enter);
        Assert.Equal([folder["notes.pdf"]], paths);
        stage.Press(Key.Escape);
        Assert.True(cancelled);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task Saving_adds_the_type_and_asks_before_it_replaces()
    {
        using var folder = new Folder();
        IReadOnlyList<string> paths = [];
        var picker = new FilePicker { Mode = FilePickerMode.Save, Path = folder.Path, FileName = "notes", Accept = "PDF: .pdf" };
        picker.Accepted += (_, e) => paths = e.Paths;
        var (stage, list) = await Show(picker);
        using var _ = stage;
        var accept = stage.Part<Button>(picker, "Accept");
        stage.Click(accept);
        Assert.Empty(paths);
        Assert.Equal("Replace", accept.Content);
        picker.FileName = "a?b";
        Stage.Run();
        Assert.Equal("Save", accept.Content);
        stage.Click(accept);
        Assert.Empty(paths);
        picker.FileName = "new";
        Stage.Run();
        stage.Click(accept);
        Assert.Equal([folder["new.pdf"]], paths);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task A_folder_picker_shows_folders_and_takes_the_one_it_is_in()
    {
        using var folder = new Folder();
        IReadOnlyList<string> paths = [];
        var picker = new FilePicker { Mode = FilePickerMode.Folder, Path = folder.Path };
        picker.Accepted += (_, e) => paths = e.Paths;
        var (stage, list) = await Show(picker);
        using var _ = stage;
        Assert.Equal(["Drafts"], Names(list));
        stage.Click(stage.Part<Button>(picker, "Accept"));
        Assert.Equal([folder.Path], paths);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task A_folder_that_is_gone_says_so()
    {
        var picker = new FilePicker { Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vaporsoft-none") };
        using var stage = new Stage(picker, width: 800, height: 520);
        await Until(() => stage.Part<Button>(picker, "Again").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task ShowAsync_answers_with_the_paths_or_none()
    {
        using var folder = new Folder();
        using var stage = new Stage(new TextBlock());
        var picker = new FilePicker { Path = folder.Path };
        var answer = FilePicker.ShowAsync(stage.Window, picker);
        await Until(() => picker.GetVisualDescendants().OfType<ListBoxItem>().Any(i => i.IsFocused));
        var window = (Window)TopLevel.GetTopLevel(picker)!;
        Assert.Equal("Open file", window.Title);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, null);
        Assert.Empty(await answer);
    }
}

public class FileLookTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async System.Threading.Tasks.Task Both_open_without_a_complaint(string theme)
    {
        using var folder = new Folder();
        using var complaints = new RecipeTests.Complaints();
        var drop = new FileDrop { Accept = "Images: .png; Documents: .pdf", Hint = "PNG or PDF, up to 2 MB" };
        drop.Add([folder["scan 10.png"], folder["notes.pdf"], folder["setup.exe"]]);
        drop.Files[0].Progress = .54;
        drop.Files[1].Done();
        using var stage = new Stage(drop, theme, 640, 460);
        stage.Window.Background = Avalonia.Media.Brushes.Transparent;
        RecipeTests.Keep(stage.Window, $"drop-{theme}");
        var picker = new FilePicker { Path = folder.Path, Accept = "Images: .png; Documents: .pdf", Multiple = true };
        var answer = FilePicker.ShowAsync(stage.Window, picker);
        await FilePickerTests.Until(() => picker.GetVisualDescendants().OfType<ListBoxItem>().Any(i => i.IsFocused));
        picker.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "PART_List").SelectedIndex = 2;
        Stage.Run();
        var window = (Window)TopLevel.GetTopLevel(picker)!;
        RecipeTests.Keep(window, $"picker-{theme}");
        window.Close();
        Assert.Empty(await answer);
        Assert.Empty(complaints.All);
    }
}
