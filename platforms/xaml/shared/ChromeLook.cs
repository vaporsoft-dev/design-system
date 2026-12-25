using System;

namespace Vaporsoft;

/// <summary>What stands in the frame of a window, in the order in which it gives way when there is no room. What comes after the name always stays.</summary>
internal enum ChromeRole
{
    Note, Id, Account, Loom, Snap, FullScreen, Collapse, Windows, Panel, Files, Field, Path, Lock, Alerts, App, Tool, Pin, History, Pages, Menu, Name,
    More, Minimise, Maximise, Close,
    /// <summary>The heading of the page, for a window that shows it itself.</summary>
    Heading,
    /// <summary>Room that is left: what comes after it moves to the end.</summary>
    Space,
    /// <summary>The place of something that belongs to the app: its sidebar, and its status line.</summary>
    Sidebar, Status,
    /// <summary>The parts that this window has no place of its own for.</summary>
    Rest,
    /// <summary>The keys of the window that an app adds, before the others.</summary>
    Extra,
    /// <summary>A small heading, a line between two groups, the name of the app on carmine, and the number of the pane that is the page.</summary>
    Label, Split, Tag, Order,
}

/// <summary>How a window shows a part: each is a component of the design system. The web has the same ones in scripts/windows/parts.js.</summary>
internal enum KeyForm
{
    /// <summary>A square key with an icon.</summary>
    Key,
    /// <summary>An icon and its words without a frame.</summary>
    Plain,
    /// <summary>A small button: an icon and its words in a frame.</summary>
    Button,
    /// <summary>Square keys that share one frame.</summary>
    Joined,
    /// <summary>One of the pages in the middle of a bar.</summary>
    Segment,
    /// <summary>A line of a side panel.</summary>
    Line,
    /// <summary>A place in the launcher, whose edge shows its open windows.</summary>
    Edge,
    /// <summary>A line of the numbered pager.</summary>
    Number,
    /// <summary>A tab that turns to ink.</summary>
    Plate,
    /// <summary>A tab over the page.</summary>
    Tab,
    /// <summary>A tab that shares the whole width with the others.</summary>
    Wide,
    /// <summary>A page at the foot of a small window, its name under its icon.</summary>
    Under,
    /// <summary>A name in a small window, with a line under the current one.</summary>
    Word,
    /// <summary>A few letters in a status line.</summary>
    Small,
    /// <summary>A step of a path, in plain type or in mono.</summary>
    Step, Mono,
    /// <summary>A field to search in.</summary>
    Field,
    /// <summary>The name of the app.</summary>
    Name,
    /// <summary>Work under way: nine squares, a bar, a bar of cells, or one line of facts.</summary>
    Loom, Bar, Cells, Fact,
}

/// <summary>How the minimise, maximise and close keys are drawn: flat, each in a box, or as small squares that show their sign under the pointer.</summary>
internal enum CaptionShape { Flat, Box, Dot }

/// <summary>Where a row or a column of parts stands. The stage of the window gives each its place.</summary>
internal enum Spot { Bar, Lead, Side, Work, Tabs, Row, Head, Facts, Float, Foot, Pages }

/// <summary>One part in a row or a column.</summary>
/// <param name="Role">What it is.</param>
/// <param name="Form">How it shows.</param>
/// <param name="Text">What a label says, or the name on the line of a pane.</param>
/// <param name="Pane">It stands in a box drawn with one line.</param>
/// <param name="Grow">It takes the room that is left.</param>
/// <param name="Before">Room before it, above the usual gap.</param>
/// <param name="Keep">It is the last to leave when there is no room.</param>
internal sealed record Slot(ChromeRole Role, KeyForm Form = KeyForm.Key, string? Text = null, bool Pane = false, bool Grow = false, double Before = 0, bool Keep = false);

/// <summary>A row or a column of parts.</summary>
internal sealed record RowPlan(Spot Spot, params Slot[] Slots)
{
    /// <summary>How high a row is, or how wide a column.</summary>
    public double Size { get; init; } = double.NaN;
    public double Before { get; init; }
    public double After { get; init; }
    public double Gap { get; init; }
    /// <summary>Space beside the parts, across the row or the column.</summary>
    public double Across { get; init; }
    public bool Upright { get; init; }
    /// <summary>What stands between two spaces is in the middle of the whole row, and not of the room that is left.</summary>
    public bool Centred { get; init; }
    /// <summary>Each part covers what is under it: the row stands on a line.</summary>
    public bool OnLine { get; init; }
    public Hue Ground { get; init; } = Hue.None;
    /// <summary>The line round it, and on which sides it is.</summary>
    public Hue Line { get; init; } = Hue.Hair;
    public (double Left, double Top, double Right, double Bottom) Sides { get; init; }
    /// <summary>How round its first corner is.</summary>
    public double Corner { get; init; }
}

/// <summary>
/// A window: its sizes, and where each part stands in it. The web lays the same seven out in scripts/windows/chromes.js
/// and draws them in css/src/70-chrome.css. VsWindowStage places the rows and columns; the parts draw themselves.
/// </summary>
internal sealed record ChromeLook(WindowLook Window)
{
    /// <summary>The keys in its bar.</summary>
    public double KeyWide { get; init; } = 32;
    public double KeyHigh { get; init; } = 32;
    /// <summary>The keys of the window: how wide minimise, maximise and close are, and how wide the others.</summary>
    public double Caption { get; init; } = 46;
    public double Extra { get; init; } = 46;
    public double SmallCaption { get; init; } = 46;
    public CaptionShape Shape { get; init; }
    /// <summary>It shows close alone, unless the app asks for all three.</summary>
    public bool CloseOnly { get; init; }
    /// <summary>All of it is written in mono and in small letters.</summary>
    public bool Mono { get; init; }
    /// <summary>How high a line of its side panel is, and the space at its ends.</summary>
    public double LineHigh { get; init; } = 32;
    public double LinePad { get; init; } = 8;
    public double FieldWide { get; init; } = 320;
    /// <summary>How wide the side panel is, when the app does not say so.</summary>
    public double Side { get; init; } = 208;
    /// <summary>The ground of the window, round the page.</summary>
    public Hue Ground { get; init; } = Hue.Page;
    /// <summary>The rows and columns, for a full and for a small window.</summary>
    public required Func<bool, RowPlan[]> Strips { get; init; }

    static Slot S(ChromeRole role, KeyForm form = KeyForm.Key, double before = 0) => new(role, form, Before: before);
    static readonly Slot Space = new(ChromeRole.Space), Rest = new(ChromeRole.Rest, KeyForm.Plain), More = new(ChromeRole.More), Split = new(ChromeRole.Split), Extras = new(ChromeRole.Extra),
        App = new(ChromeRole.App, KeyForm.Name), Name = new(ChromeRole.Name), Note = new(ChromeRole.Note), Id = new(ChromeRole.Id), Menu = new(ChromeRole.Menu), Windows = new(ChromeRole.Windows), Panel = new(ChromeRole.Panel),
        Minimise = new(ChromeRole.Minimise), Maximise = new(ChromeRole.Maximise), Close = new(ChromeRole.Close), History = new(ChromeRole.History), Alerts = new(ChromeRole.Alerts), Account = new(ChromeRole.Account), Status = new(ChromeRole.Status);

    /// <summary>Every part is a box drawn with one line. The bar stands on the line of the page.</summary>
    public static readonly ChromeLook Lines = new(WindowLook.Lines)
    {
        KeyWide = 28, KeyHigh = 24, Caption = 30, Extra = 30, SmallCaption = 30, Mono = true, LineHigh = 28, FieldWide = 220,
        Strips = small =>
        [
            new(Spot.Side,
                new(ChromeRole.Pages, KeyForm.Line, "Pages", Pane: true), new(ChromeRole.Sidebar, Text: "Pages", Pane: true, Grow: true),
                new(ChromeRole.Files, KeyForm.Line, "Open", Pane: true, Grow: true), new(ChromeRole.Loom, KeyForm.Cells, "Work", Pane: true)) { Upright = true, Before = 8, Gap = 16 },
            new(Spot.Bar, new(ChromeRole.Order), App, Name, new(ChromeRole.Path, KeyForm.Mono, Keep: true), History, Id, Menu, Note, Space, S(ChromeRole.Field, KeyForm.Field), S(ChromeRole.Lock, KeyForm.Plain), Rest, More, Extras, Minimise, Maximise, Close) { Size = 24, OnLine = true },
            new(Spot.Foot, new(ChromeRole.Tag), Status, S(ChromeRole.Alerts, KeyForm.Small), S(ChromeRole.Account, KeyForm.Small)) { Size = 28, After = 12, Gap = 16, Ground = Hue.Frame, Sides = (0, 1, 0, 0) },
        ],
    };

    /// <summary>One calm bar with the pages in the middle, and the open files under it at full width.</summary>
    public static readonly ChromeLook Bench = new(WindowLook.Bench)
    {
        Caption = 28, Extra = 28, SmallCaption = 28, Shape = CaptionShape.Box, CloseOnly = true, Ground = Hue.Frame,
        Strips = small =>
        [
            new(Spot.Bar, [S(ChromeRole.History, KeyForm.Joined), S(ChromeRole.Path, KeyForm.Step, 8), Name, new(ChromeRole.Id, Before: 8), new(ChromeRole.Menu, Before: 8), Note, Space, .. small ? Array.Empty<Slot>() : [S(ChromeRole.Pages, KeyForm.Segment), Space],
                S(ChromeRole.Field), Alerts, Windows, Panel, S(ChromeRole.App), Account, Rest, More, Extras, Minimise, Maximise, Close]) { Size = small ? 52 : 56, Before = small ? 8 : 12, After = small ? 8 : 12, Gap = 4, Centred = true },
            new(Spot.Tabs, S(ChromeRole.Files, KeyForm.Wide)) { Size = 36, Before = 12, After = 12, Sides = (0, 0, 0, 1), Line = Hue.Line },
            new(Spot.Side, new Slot(ChromeRole.Sidebar, Grow: true)) { Upright = true, Ground = Hue.Frame, Sides = (0, 0, 1, 0) },
            new(Spot.Float, Status, S(ChromeRole.Loom, KeyForm.Loom), S(ChromeRole.Lock, KeyForm.Plain)) { Size = 40, Before = 14, After = 4, Gap = 12, Ground = Hue.Sheet, Line = Hue.Line, Sides = (1, 1, 1, 1) },
            .. small ? new RowPlan[] { new(Spot.Pages, S(ChromeRole.Pages, KeyForm.Under)) { Size = 56, Before = 4, After = 4, Sides = (0, 1, 0, 0), Line = Hue.Line } } : [],
        ],
    };

    /// <summary>The page is one sheet in a tray, with the open files as tabs on it and the pages down the left.</summary>
    public static readonly ChromeLook Tray = new(WindowLook.Tray)
    {
        Extra = 36, SmallCaption = 36, LineHigh = 36, LinePad = 10, Ground = Hue.Frame,
        Strips = small =>
        [
            new(Spot.Bar, App, Name, Id, Menu, Note, Space, S(ChromeRole.Field, KeyForm.Field), Space, S(ChromeRole.Lock, KeyForm.Button), Windows, Panel, Rest, More, Extras, Minimise, Maximise, Close) { Size = small ? 44 : 48, Before = 16, Gap = 8 },
            new(Spot.Side, S(ChromeRole.Pages, KeyForm.Line), new(ChromeRole.Sidebar, Grow: true), Space, S(ChromeRole.Alerts, KeyForm.Line), S(ChromeRole.Account, KeyForm.Line)) { Upright = true, Size = small ? 48 : double.NaN, Before = 4, After = small ? 4 : 12, Across = small ? 4 : 8, Gap = 4 },
            new(Spot.Tabs, S(ChromeRole.Files, KeyForm.Tab)) { Size = 40, Ground = Hue.Frame, Sides = (0, 0, 0, 1), Corner = 7 },
            new(Spot.Row, History, S(ChromeRole.Path, KeyForm.Step), Space, S(ChromeRole.Loom, KeyForm.Loom)) { Size = 48, Before = small ? 6 : 12, After = small ? 16 : 24, Gap = 8 },
        ],
    };

    /// <summary>A side panel that floats inside the window and holds its keys.</summary>
    public static readonly ChromeLook Chamber = new(WindowLook.Chamber)
    {
        Caption = 26, Extra = 24, SmallCaption = 26, Shape = CaptionShape.Dot, FieldWide = 180, Side = 232,
        Strips = small =>
        [
            new(Spot.Lead, [Close, Minimise, Maximise, Space, .. small ? Array.Empty<Slot>() : [Extras, Panel]]) { Size = small ? 52 : 50, Before = small ? 9 : 13, After = 6 },
            new(Spot.Side, S(ChromeRole.Pages, KeyForm.Line), new(ChromeRole.Sidebar, Grow: true), new(ChromeRole.Label, Text: "Open"), S(ChromeRole.Files, KeyForm.Line), Space) { Upright = true, Before = 4, After = 4, Across = 8, Gap = 1 },
            new(Spot.Work, S(ChromeRole.Loom, KeyForm.Bar)) { Upright = true },
            new(Spot.Row, new(ChromeRole.Account, KeyForm.Line, Grow: true), Alerts) { Size = 36 },
            new(Spot.Bar, [S(ChromeRole.History, KeyForm.Joined), new(ChromeRole.Heading), S(ChromeRole.Path, KeyForm.Step), Id, Menu, Space, S(ChromeRole.Lock, KeyForm.Joined), S(ChromeRole.Windows, KeyForm.Joined), S(ChromeRole.App, KeyForm.Joined), Rest, .. small ? [Extras] : Array.Empty<Slot>(), More, S(ChromeRole.Field, KeyForm.Field)])
                { Size = 52, Before = 12, After = 8, Gap = 12 },
        ],
    };

    /// <summary>A launcher flush with the left edge, under a thin panel.</summary>
    public static readonly ChromeLook Rack = new(WindowLook.Rack)
    {
        KeyWide = 28, KeyHigh = 28, Caption = 28, Extra = 28, SmallCaption = 28, LineHigh = 48, LinePad = 16, Side = 52,
        Strips = small =>
        [
            new(Spot.Bar, Close, Minimise, Maximise, App, new(ChromeRole.Name, Before: 6), Id, Menu, Note, Space, S(ChromeRole.Loom, KeyForm.Loom), Alerts, Windows, Panel, Rest, More, Extras, Account) { Size = 36, Before = 4, After = 6, Gap = 6, Ground = Hue.Frame, Line = Hue.Line, Sides = (0, 0, 0, 1) },
            new(Spot.Side, S(ChromeRole.Field, KeyForm.Edge), S(ChromeRole.Pages, KeyForm.Edge), new(ChromeRole.Sidebar, Grow: true), Split, S(ChromeRole.Files, KeyForm.Edge)) { Upright = true, Ground = Hue.Frame, Line = Hue.Line, Sides = (0, 0, 1, 0) },
            new(Spot.Row, History, S(ChromeRole.Path, KeyForm.Mono), Space, S(ChromeRole.Lock, KeyForm.Button)) { Size = 52, Before = 12, After = 16, Gap = 10 },
        ],
    };

    /// <summary>The window opens like a section of vaporsoft.dev: kanji, a big title, and the pages as a numbered pager.</summary>
    public static readonly ChromeLook Section = new(WindowLook.Section)
    {
        Extra = 36, SmallCaption = 36, LinePad = 0, Side = 200,
        Strips = small =>
        [
            new(Spot.Bar, App, Name, Id, new(ChromeRole.Heading, Before: 8), History, S(ChromeRole.Path, KeyForm.Step, 8), Menu, Space, S(ChromeRole.Field), Alerts, S(ChromeRole.Lock), Windows, Panel, Account, Rest, More, Extras, Minimise, Maximise, Close)
                { Size = small ? 48 : 52, Before = small ? 16 : 32, Gap = small ? 0 : 6 },
            new(Spot.Head, new Slot(ChromeRole.Heading)) { Upright = true },
            new(Spot.Facts, Status, S(ChromeRole.Loom, KeyForm.Fact)) { Upright = true, Size = 172, Gap = 8 },
            small ? new(Spot.Side, S(ChromeRole.Pages, KeyForm.Word), new(ChromeRole.Sidebar, Grow: true)) { Size = 37, Sides = (0, 0, 0, 1) }
                : new(Spot.Side, S(ChromeRole.Pages, KeyForm.Number), new(ChromeRole.Sidebar, Grow: true), Space, new(ChromeRole.Label, Text: "Open"), S(ChromeRole.Files, KeyForm.Line)) { Upright = true, Before = 20, After = 24, Gap = 2 },
        ],
    };

    /// <summary>The page between four crop marks, and one instrument over it with every control on it.</summary>
    public static readonly ChromeLook Slide = new(WindowLook.Slide)
    {
        Extra = 36, SmallCaption = 36, Ground = Hue.Frame,
        Strips = small =>
        [
            new(Spot.Bar, App, Name, Id, Menu, Note, Space, S(ChromeRole.Path, KeyForm.Mono), Space, Windows, Panel, Rest, More, Extras, Minimise, Maximise, Close) { Size = 48, Before = small ? 16 : 20, Gap = 12 },
            new(Spot.Side, new Slot(ChromeRole.Sidebar, Grow: true)) { Upright = true, Sides = (0, 0, 1, 0) },
            new(Spot.Float, History, Split, S(ChromeRole.Pages, KeyForm.Plate), Split, S(ChromeRole.Files), Split, S(ChromeRole.Loom, KeyForm.Loom), Split, S(ChromeRole.Field), S(ChromeRole.Lock), Alerts, Account)
                { Size = 48, Before = 8, After = 8, Gap = 4, Ground = Hue.Sheet, Line = Hue.Strong, Sides = (1, 1, 1, 1) },
        ],
    };

    public static ChromeLook For(WindowLook look) => look switch
    {
        WindowLook.Lines => Lines,
        WindowLook.Bench => Bench,
        WindowLook.Chamber => Chamber,
        WindowLook.Rack => Rack,
        WindowLook.Section => Section,
        WindowLook.Slide => Slide,
        WindowLook.System => For(Natural),
        _ => Tray,
    };

    /// <summary>The window of the computer that the app runs on.</summary>
    public static WindowLook Natural => OperatingSystem.IsMacOS() ? WindowLook.Chamber : OperatingSystem.IsWindows() ? WindowLook.Tray : WindowLook.Bench;
}
