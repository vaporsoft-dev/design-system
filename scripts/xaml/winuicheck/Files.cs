// The drop area takes, refuses and sends again; the picker lists, sorts, names, answers and says why it can't.
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Vaporsoft;

namespace WinUiCheck;

public partial class App
{
    static T Part<T>(DependencyObject inside, string name) where T : FrameworkElement => All<T>(inside).First(e => e.Name == name);

    static async Task<bool> Until(Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++) await Task.Delay(30);
        await Settle();
        return done();
    }

    async Task Files()
    {
        var folder = Directory.CreateTempSubdirectory("vaporsoft-").FullName;
        string At(string name) => Path.Combine(folder, name);
        Directory.CreateDirectory(At("Drafts"));
        File.WriteAllBytes(At("Drafts/inside.png"), new byte[10]);
        foreach (var (name, size) in new[] { ("scan 10.png", 1536), ("scan 9.png", 3 * 1048576), ("notes.pdf", 20), ("setup.exe", 30) }) File.WriteAllBytes(At(name), new byte[size]);
        try
        {
            await Drop(At);
            await Pick(folder, At);
            await Ask(folder, At);
        }
        finally { Directory.Delete(folder, true); }
    }

    async Task Drop(Func<string, string> at)
    {
        var drop = new FileDrop { Accept = "Images: .png; Documents: .pdf", MaxSize = 2, Hint = "PNG or PDF, up to 2 MB" };
        var added = new List<DroppedFile>();
        drop.Added += (_, e) => added.AddRange(e.Files);
        await Open(drop, 640, 620);
        await Shoot((UIElement)drop.Parent, "FileDrop-empty");
        drop.Add(new[] { at("scan 10.png"), at("notes.pdf"), at("scan 9.png"), at("setup.exe") });
        var refused = string.Join("; ", drop.Files.Where(f => f.IsFailed).Select(f => f.Note));
        Expect(refused == "Larger than 2 MB; That file type is not allowed", $"the drop area refuses with \"{refused}\"");
        // What sends a file is seldom on the thread of the window.
        await Task.Run(() => { added[0].Progress = .54; added[1].Fail("The server did not answer"); });
        await Settle();
        Expect(All<ProgressBar>(drop).Where(Seen).Select(b => b.Value).SequenceEqual(new[] { .54 }), "a file on its way does not show how far it is");
        Expect(TextsOf(drop).Contains("The server did not answer"), "a failed file does not say why");
        await Shoot((UIElement)drop.Parent, "FileDrop");
        var retry = All<Button>(drop).Where(b => b.Name == "Retry" && Seen(b)).ToArray();
        Expect(retry.Length == 1, $"{retry.Length} files offer Retry instead of 1");
        Press(retry[0]);
        Expect(added.Count == 3, "Retry does not send the file again");
        added[1].Done();
        await Settle();
        Expect(TextsOf(drop).Any(t => t.StartsWith("Done")) && !All<Button>(drop).Any(b => b.Name == "Retry" && Seen(b)), "a file that arrived does not say so");
        Press(All<Button>(drop).First(b => b.Name == "Remove"));
        await Settle();
        Expect(drop.Files.Count == 3 && added[0].Cancelled.IsCancellationRequested, "Remove does not take the file off and cancel it");

        drop.IsEnabled = false;
        await Settle();
        await Shoot((UIElement)drop.Parent, "FileDrop-disabled");

        var one = new FileDrop { Multiple = false };
        one.Add(new[] { at("notes.pdf") });
        one.Add(new[] { at("setup.exe"), at("notes.pdf") });
        Expect(one.Files is [{ Name: "setup.exe" }], "with one file the new one does not replace the last");
        one.Add(new[] { at("Drafts") });
        Expect(one.Files is [{ Note: "A folder can’t be added" }], "a folder is added as a file");
    }

    async Task Pick(string folder, Func<string, string> at)
    {
        IReadOnlyList<string> paths = [];
        var picker = new FilePicker { Path = folder, Accept = "Images: .png; Documents: .pdf", Multiple = true, BorderThickness = new(1) };
        picker.Accepted += (_, e) => paths = e.Paths;
        await Open(picker, 808, 568);
        var list = Part<ListView>(picker, "PART_List");
        Button Key(string name) => Part<Button>(picker, name);
        string Names() => string.Join(", ", list.Items);
        if (!await Until(() => list.Items.Count > 0)) { Fault("the picker lists nothing"); return; }
        Expect(Names() == "Drafts, notes.pdf, scan 9.png, scan 10.png", $"the picker lists {Names()}");
        Expect(Part<ComboBox>(picker, "Type").SelectedIndex == 0, "the picker does not show the type it filters by");
        Expect(!Key("Accept").IsEnabled, "Open can be pressed with nothing chosen");
        Expect(await Until(() => All<Icon>(picker).Any(i => i.Kind == "home")), "the picker has no places");
        Press(Key("BySize"));
        await Settle();
        Expect(Names() == "Drafts, scan 9.png, scan 10.png, notes.pdf", $"sorted by size it lists {Names()}");
        Expect(All<Icon>(Key("BySize")).Any(i => Seen(i) && i.Kind == "chevron-down") && !All<Icon>(Key("ByName")).Any(Seen), "the head of the sorted column does not show it");
        list.SelectedItems.Add(list.Items[1]);
        list.SelectedItems.Add(list.Items[2]);
        await Settle();
        await Shoot((UIElement)picker.Parent, "FilePicker");
        Expect(picker.FileName == "\"scan 9.png\" \"scan 10.png\"", $"two selected files are named {picker.FileName}");
        Press(Key("Accept"));
        Expect(paths.SequenceEqual(new[] { at("scan 9.png"), at("scan 10.png") }), $"Open answers {string.Join(", ", paths)}");

        Part<TextBox>(picker, "PART_Name").Text = "nothing.png";
        await Settle();
        Press(Key("Accept"));
        await Settle();
        Expect(list.SelectedItems.Count == 0 && TextsOf(picker).Contains("There is no “nothing.png” here."), "a name that is not there is not refused");
        await Shoot((UIElement)picker.Parent, "FilePicker-refused");

        Part<ComboBox>(picker, "Type").SelectedIndex = 3;
        await Settle();
        Expect(Names().Contains("setup.exe"), "All files does not show all files");
        Part<TextBox>(picker, "Query").Text = "zzz";
        await Settle();
        Expect(TextsOf(picker).Contains("Nothing found"), "a search that finds nothing does not say so");
        await Shoot((UIElement)picker.Parent, "FilePicker-empty");
        Part<TextBox>(picker, "Query").Text = "";
        await Settle();

        list.SelectedItem = list.Items[0];
        await Settle();
        Press(Key("Accept"));
        Expect(await Until(() => picker.Path == at("Drafts") && Names() == "inside.png" && Key("Back").IsEnabled), "Open on a folder does not go into it");
        Press(Key("Back"));
        Expect(await Until(() => picker.Path == folder && list.Items.Count == 5), "Back does not go back");
        // The keys.
        list.SelectedItem = null;
        ((Control)list.ContainerFromIndex(0)).Focus(FocusState.Keyboard);
        await Settle();
        string? Chosen() => list.SelectedItem?.ToString();
        Input.Key('S');
        Expect(await Until(() => Chosen()?.StartsWith('s') == true), $"the letter s goes to {Chosen()}");
        var first = Chosen();
        Input.Key('S');
        Expect(await Until(() => Chosen() != first && Chosen()?.StartsWith('s') == true), "the letter s a second time does not go on");
        Input.Key('D');
        Expect(await Until(() => Chosen() == "Drafts"), $"the letter d goes to {Chosen()}");
        Input.Key(0x0D);
        Expect(await Until(() => picker.Path == at("Drafts") && list.Items.Count == 1), "Enter does not open the folder");
        Expect(await Until(() => Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(picker.XamlRoot) is ListViewItem), "the keys are lost in another folder");
        Input.Key(0x08);
        Expect(await Until(() => picker.Path == folder && list.Items.Count == 5), "Backspace does not go back");
        var left = false;
        picker.Cancelled += (_, _) => left = true;
        Input.Key(0x1B);
        Expect(await Until(() => left), "Escape does not cancel");
        // The folder above, from the way to this one.
        Press(All<Button>(picker).Last(b => b.DataContext != null && Seen(b) && TextsOf(b).Contains(Path.GetFileName(Path.GetDirectoryName(folder)))));
        Expect(await Until(() => picker.Path == Path.GetDirectoryName(folder)), "a folder on the way does not open");

        picker.Path = at("none");
        Expect(await Until(() => Seen(Key("Again"))), "a folder that is gone does not say so");
        await Shoot((UIElement)picker.Parent, "FilePicker-failed");

        var folders = new FilePicker { Mode = FilePickerMode.Folder, Path = folder };
        folders.Accepted += (_, e) => paths = e.Paths;
        await Open(folders, 808, 568);
        list = Part<ListView>(folders, "PART_List");
        Expect(await Until(() => string.Join(", ", list.Items) == "Drafts"), "a picker for folders shows more than folders");
        Press(Part<Button>(folders, "Accept"));
        Expect(paths.SequenceEqual(new[] { folder }), "Choose does not take the open folder");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool IsWindowEnabled(nint window);

    // ShowAsync waits in a window of its own.
    async Task Ask(string folder, Func<string, string> at)
    {
        var near = new TextBlock { Text = "Owner" };
        await Open(near, 900, 640);
        var picker = new FilePicker { Mode = FilePickerMode.Save, Path = folder, FileName = "notes", Accept = "PDF: .pdf" };
        var answer = FilePicker.ShowAsync(near, picker);
        if (!await Until(() => picker.IsLoaded && All<ListViewItem>(picker).Any())) { Fault("ShowAsync does not open"); return; }
        var root = (FrameworkElement)picker.XamlRoot.Content;
        Expect(root.ActualTheme == near.ActualTheme, "the window of the picker is not in the theme of its owner");
        Expect(All<VsTitleBar>(root).Single().Title == "Save as", "the window of the picker has no title");
        var owner = WinRT.Interop.WindowNative.GetWindowHandle(_last!);
        Expect(!IsWindowEnabled(owner), "the owner still takes input while the picker waits");
        var accept = Part<Button>(picker, "Accept");
        Press(accept);
        await Settle();
        Expect(!answer.IsCompleted && TextsOf(accept).Contains("REPLACE"), "Save replaces a file without asking");
        await Shoot(root, "FilePicker-window", Microsoft.UI.Win32Interop.GetWindowFromWindowId(picker.XamlRoot.ContentIslandEnvironment.AppWindowId));
        picker.FileName = "new";
        await Settle();
        Press(accept);
        Expect((await answer).SequenceEqual(new[] { at("new.pdf") }), $"Save answers {string.Join(", ", await answer)}");

        await Settle();
        Expect(IsWindowEnabled(owner), "the owner takes no input after the answer");

        // The same picker again, and out of it.
        answer = FilePicker.ShowAsync(near, picker);
        Expect(await Until(() => picker.IsLoaded && All<ListViewItem>(picker).Any()), "a picker does not open a second time");
        Press(Part<Button>(picker, "Cancel"));
        Expect((await answer).Count == 0, "Cancel gives a path");
    }
}
