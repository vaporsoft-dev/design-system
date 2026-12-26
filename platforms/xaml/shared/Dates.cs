#nullable enable
using System.Globalization;

namespace Vaporsoft;

// The calendar of a month, and the field that opens it.

public partial class MonthCalendar
{
    const double Row = 34;

    readonly Tap[] _days = new Tap[42], _months = new Tap[12];
    readonly TextBlock _title = Ui.Text("", 14, "Ink", "Heading", 500);
    readonly Flex _names = Flex.Row(0);
    Grid? _dayGrid, _monthGrid;
    Element? _dayView;
    Tap? _back, _on, _head;
    // The first day of the month that shows, and the day that has the keys.
    DateTime _month, _at;
    DateTime? _over;
    bool _year, _picks;

    /// <summary>The person has picked a day, or both days of a range.</summary>
    public event EventHandler? Picked;

    static CultureInfo Here => CultureInfo.CurrentCulture;
    static DateTime First(DateTime of) => new(of.Year, of.Month, 1);

    partial void Set(Prop property)
    {
        if (property != DateProperty || _picks || Date is not { } date) return;
        (_at, _month) = (date.Date, First(date));
    }

    private protected override Element Build()
    {
        if (_at == default) (_at, _month) = ((Date ?? DateTime.Today).Date, First(Date ?? DateTime.Today));
        Width = 280;
        (_back, _on) = (Turn("chevron-left", -1), Turn("chevron-right", 1));
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        _head = new Tap(() => { _year = !_year; Redraw(); if (_year) Ui.Later(this, () => Ui.Focus(_months[_month.Month - 1])); }) { Content = _title.Quiet(), Height = 28, Shade = tap => tap.Fill(tap.Over ? "Alt" : null) };
        var top = Flex.Row(8, _back, _head, _on).Grow(_head);
        _dayGrid = Cells(7, 6, _days, i => new Tap(() => Pick(DayAt(i))) { Height = Row, Margin = new(0, 1, 0, 1), Content = Ui.Text("", 12, font: "Mono").Quiet(), Shade = _ => { if (_days[i] is { } day && IsBuilt) Dress(i, day); } });
        for (var i = 0; i < 42; i++) { var at = i; Ui.OnHover(_days[i], on => { if (!IsRange || End != null || Date == null) return; _over = on ? DayAt(at) : null; Refresh(); }); }
        _monthGrid = Cells(3, 4, _months, i => new Tap(() => { _month = new(_month.Year, i + 1, 1); _year = false; Go(new(_month.Year, _month.Month, Math.Min(_at.Day, DateTime.DaysInMonth(_month.Year, _month.Month)))); }) { Height = 53, Margin = new(1), Content = Ui.Text("", 13).Quiet(), Shade = _ => { if (_months[i] is { } month && IsBuilt) DressMonth(i, month); } });
        var names = new (double, Element)[7];
        for (var i = 0; i < 7; i++)
        {
            var name = Ui.Text(Here.DateTimeFormat.ShortestDayNames[((int)Here.DateTimeFormat.FirstDayOfWeek + i) % 7].ToUpper(Here), 10, "Mute", "Mono", 500, 0.06);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            names[i] = (1, name.Quiet());
        }
        var heads = Pieces.Columns(names);
        heads.Height = 24;
        _dayView = Flex.Column(0, heads, _dayGrid);
        Ui.OnKey(_dayView, DayKeys);
        Ui.OnKey(_monthGrid, MonthKeys);
        Ui.Role(this, Role.Group);
        Ui.Speaks(_head);
        var all = Flex.Column(12, top, Pieces.Over(_dayView, _monthGrid));
        all.Margin = new(12);
        return all;
    }

    Tap Turn(string icon, int way)
    {
        var key = new Tap(() => Turn(way)) { Content = new Icon { Kind = icon, Size = 14 }.Ink("Soft"), Width = 28, Height = 28, Shade = tap => tap.Fill(tap.Over ? "Alt" : null).Edge("Line", new(1)) };
        return key;
    }

    static Grid Cells(int columns, int rows, Tap[] all, Func<int, Tap> make)
    {
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < columns; i++) grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        for (var i = 0; i < rows; i++) grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        for (var i = 0; i < all.Length; i++)
        {
            all[i] = make(i);
            Grid.SetColumn(all[i], i % columns);
            Grid.SetRow(all[i], i / columns);
            grid.Children.Add(all[i]);
        }
        return grid;
    }

    // Six weeks always, so that nothing jumps from one month to the next.
    DateTime Start => _month.AddDays(-((7 + (int)_month.DayOfWeek - (int)Here.DateTimeFormat.FirstDayOfWeek) % 7));
    DateTime DayAt(int index) => Start.AddDays(index);
    bool Fits(DateTime day) => (Minimum is not { } least || day >= least.Date) && (Maximum is not { } most || day <= most.Date);

    void Turn(int way)
    {
        _month = _year ? _month.AddYears(way) : _month.AddMonths(way);
        _at = new(_month.Year, _month.Month, Math.Min(_at.Day, DateTime.DaysInMonth(_month.Year, _month.Month)));
        Redraw();
        Moves.Enter(_year ? _monthGrid! : _dayGrid!, x: 12 * way, time: Moves.Quick);
    }

    // Takes the keys to a day, and the month with it.
    void Go(DateTime day)
    {
        if (Minimum is { } least && day < least.Date) day = least.Date;
        if (Maximum is { } most && day > most.Date) day = most.Date;
        var before = _month;
        (_at, _month) = (day, First(day));
        Redraw();
        if (before != _month) Moves.Enter(_dayGrid!, x: _month > before ? 12 : -12, time: Moves.Quick);
        FocusDay();
    }

    /// <summary>Gives the keys to the day that is picked, or to today.</summary>
    internal void FocusDay()
    {
        var index = (_at - Start).Days;
        if (IsBuilt && index is >= 0 and < 42) Ui.Focus(_days[index]);
    }

    bool DayKeys(Stroke key)
    {
        if (!key.Plain) return false;
        var week = (7 + (int)_at.DayOfWeek - (int)Here.DateTimeFormat.FirstDayOfWeek) % 7;
        DateTime? to = key.Key switch
        {
            "Left" => _at.AddDays(-1), "Right" => _at.AddDays(1), "Up" => _at.AddDays(-7), "Down" => _at.AddDays(7), "Home" => _at.AddDays(-week), "End" => _at.AddDays(6 - week),
            "PageUp" => key.Shift ? _at.AddYears(-1) : _at.AddMonths(-1), "PageDown" => key.Shift ? _at.AddYears(1) : _at.AddMonths(1), _ => null,
        };
        if (to is not { } day) return false;
        Go(day);
        return true;
    }

    bool MonthKeys(Stroke key)
    {
        if (!key.Plain) return false;
        int? by = key.Key switch { "Left" => -1, "Right" => 1, "Up" => -3, "Down" => 3, "PageUp" => -12, "PageDown" => 12, _ => null };
        if (key.Key == "Escape") { _year = false; Go(_at); return true; }
        if (by is not { } months) return false;
        _month = _month.AddMonths(months);
        Redraw();
        Ui.Focus(_months[_month.Month - 1]);
        return true;
    }

    void Pick(DateTime day)
    {
        if (!Fits(day)) return;
        _picks = true;
        _over = null;
        (_at, _month) = (day, First(day));
        var both = false;
        if (!IsRange) { Chrome.Set(this, DateProperty, Date is { } old ? day + old.TimeOfDay : day); both = true; }
        else if (Date is not { } first || End != null) { Chrome.Set(this, EndProperty, null); Chrome.Set(this, DateProperty, day); }
        else
        {
            both = true;
            // The two days can come in any order.
            if (day < first) { Chrome.Set(this, EndProperty, first.Date); Chrome.Set(this, DateProperty, day); }
            else Chrome.Set(this, EndProperty, day);
        }
        _picks = false;
        Redraw();
        FocusDay();
        if (both) Picked?.Invoke(this, EventArgs.Empty);
    }

    (DateTime From, DateTime To)? Range => !IsRange || Date is not { } from ? null : (End ?? _over ?? from) is var to && to < from ? (to.Date, from.Date) : (from.Date, to.Date);

    void Dress(int index, Tap cell)
    {
        var day = DayAt(index);
        var inside = Range is { } range && day >= range.From && day <= range.To;
        var picked = IsRange ? Range is { } ends && (day == ends.From || day == ends.To) : day == Date?.Date;
        var (other, fits) = (day.Month != _month.Month, Fits(day));
        var text = (TextBlock)cell.Content!;
        text.Text = day.Day.ToString(Here);
        text.Ink(picked ? "OnCarmine" : other ? "Mute" : "Ink");
        text.Opacity = !fits ? 0.35 : other && !picked ? 0.7 : 1;
        cell.Fill(picked ? "CarmineFill" : inside ? "CarmineTint" : cell.Over && fits ? "Alt" : null);
        cell.Edge("Carmine", new(day == DateTime.Today && !picked ? 1 : 0));
        cell.IsEnabled = fits;
        Ui.TabStop(cell, day == _at);
        Chrome.Name(cell, day.ToString("D", Here) + (day == DateTime.Today ? ", today" : "") + (picked ? ", picked" : inside ? ", in the range" : ""), tip: false);
    }

    void DressMonth(int index, Tap cell)
    {
        var month = new DateTime(_month.Year, index + 1, 1);
        var picked = Date is { } date && First(date) == month;
        var text = (TextBlock)cell.Content!;
        text.Text = Here.DateTimeFormat.AbbreviatedMonthNames[index];
        text.Ink(picked ? "OnCarmine" : "Ink");
        cell.Fill(picked ? "CarmineFill" : cell.Over ? "Alt" : null).Edge("Carmine", new(month == First(DateTime.Today) && !picked ? 1 : 0));
        cell.IsEnabled = Fits(month.AddMonths(1).AddDays(-1)) || Fits(month);
        Ui.TabStop(cell, index == _month.Month - 1);
        Chrome.Name(cell, month.ToString("Y", Here) + (picked ? ", picked" : ""), tip: false);
    }

    private protected override void Redraw()
    {
        this.Fill("Panel").Edge("LineStrong", new(Bare ? 0 : 1));
        _title.Text = _year ? _month.Year.ToString(Here) : _month.ToString("Y", Here);
        Chrome.Show(_dayView!, !_year);
        Chrome.Show(_monthGrid!, _year);
        if (_year) for (var i = 0; i < 12; i++) DressMonth(i, _months[i]);
        else for (var i = 0; i < 42; i++) Dress(i, _days[i]);
        Chrome.Name(_back!, _year ? "Previous year" : "Previous month");
        Chrome.Name(_on!, _year ? "Next year" : "Next month");
        Chrome.Name(_head!, _year ? $"{_title.Text}, back to the days" : $"{_title.Text}, pick a month", tip: false);
        Say(IsRange ? "Calendar, pick the first and the last day" : "Calendar");
    }

    /// <summary>It stands in a box already.</summary>
    internal bool Bare { get; init; }
}

public partial class DateField
{
    static CultureInfo Here => CultureInfo.CurrentCulture;

    TextBox? _field;
    Tap? _key;
    Drop? _drop;
    MonthCalendar? _month;
    RowList? _times;
    Border? _line;
    bool _sets, _wrong;

    bool HasDay => Shows != DateParts.Time;
    bool HasTime => Shows != DateParts.Date && !IsRange;

    partial void Set(Prop property) { if (property == IsOpenProperty) Turn(); }

    private protected override Element Build()
    {
        _field = Ui.Field(Called("Date"));
        Chrome.Mono(_field, 13);
        (_field.Padding, _field.MinWidth) = (new(12, 0, 34, 0), IsRange ? 240 : HasDay && HasTime ? 200 : 144);
        _field.TextChanged += (_, _) => { if (!_sets && _wrong) { _wrong = false; Frame(); } };
        Ui.OnFocus(_field, on => { if (!on) Take(); });
        Ui.OnKey(_field, Pressed);
        _key = new Tap(() => { Take(); Chrome.Set(this, IsOpenProperty, !IsOpen); }) { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(1), Content = new Icon(), Shade = tap => { ((Icon)tap.Content!).Ink(tap.Over ? "Ink" : "Soft"); } };
        Ui.TabStop(_key, false);
        var place = Pieces.Over(_field, _key);
        _month = new() { Bare = true };
        _month.Picked += (_, _) => { if (_sets) return; Chrome.Set(this, DateProperty, Date is { } old && !IsRange ? _month.Date!.Value.Date + old.TimeOfDay : _month.Date); if (IsRange) Chrome.Set(this, EndProperty, _month.End); if (HasTime) FocusTimes(); else Leave(); };
        _times = Ui.List("Time");
        (_times.Width, _times.Height) = (104, 320);
        Ui.OnRow(_times, Choose);
        Ui.OnKey(_times, key => { if (key.Key is not ("Enter" or "Space") || _times.SelectedItem is not RowItem row) return false; Choose(row); return true; });
        _line = new Border { Width = 1 }.Fill("Line");
        var inside = Flex.Row(0, _month, _line, _times);
        Ui.OnKey(inside, key => { if (key.Key != "Escape") return false; Leave(); return true; });
        _drop = new(this, Ui.Card(inside), host: place);
        _drop.Closed += () => { if (IsOpen) Chrome.Set(this, IsOpenProperty, false); };
        Ui.Role(this, Role.Group);
        if (IsOpen) Ui.Later(this, Turn);
        return place;
    }

    void Turn()
    {
        if (_drop == null || _drop.IsOpen == IsOpen) return;
        if (!IsOpen) { _drop.Close(); return; }
        Chrome.Show(_month!, HasDay);
        Chrome.Show(_line!, HasDay && HasTime);
        Chrome.Show(_times!, HasTime);
        if (HasTime) List();
        _drop.Open();
        Ui.Later(this, () => { if (!IsOpen) return; if (HasDay) _month!.FocusDay(); else FocusTimes(); if (HasTime && _times!.SelectedItem is { } row) _times.ScrollIntoView(row); });
    }

    void Leave()
    {
        Chrome.Set(this, IsOpenProperty, false);
        Ui.Focus(_field!);
    }

    // ---------- times ----------

    void List()
    {
        _times!.Items.Clear();
        var step = Math.Clamp(MinuteStep, 1, 720);
        RowItem? nearest = null;
        var now = Date?.TimeOfDay ?? new TimeSpan(9, 0, 0);
        for (var at = 0; at < 1440; at += step)
        {
            var time = DateTime.Today.AddMinutes(at);
            var row = Ui.Row(Ui.Text(time.ToString("t", Here), 12, "Soft", "Mono"), 34, time.ToString("t", Here));
            row.Tag = at;
            _times.Items.Add(row);
            if (at <= now.TotalMinutes) nearest = row;
        }
        _times.SelectedItem = nearest;
    }

    void FocusTimes() { if (_times?.SelectedItem is RowItem row) { _times.ScrollIntoView(row); Ui.Later(this, () => Ui.Focus(row)); } }

    void Choose(RowItem row)
    {
        if (row.Tag is not int minutes) return;
        Chrome.Set(this, DateProperty, (Date ?? Bounded(DateTime.Today)).Date.AddMinutes(minutes));
        Leave();
    }

    DateTime Bounded(DateTime day) => Minimum is { } least && day < least ? least.Date : Maximum is { } most && day > most ? most.Date : day;

    // ---------- typing ----------

    bool Pressed(Stroke key)
    {
        if (key is { Key: "F4", Alt: false } || key is { Key: "Down", Ctrl: false, Shift: false })
        {
            Take();
            if (!IsOpen) Chrome.Set(this, IsOpenProperty, true);
            else if (HasDay) _month!.FocusDay();
            else FocusTimes();
            return true;
        }
        if (key.Key == "Escape" && IsOpen) { Leave(); return true; }
        // The dialog or form around it also wants to know about Enter.
        if (key.Key == "Enter") Take();
        return false;
    }

    string Pattern => Shows switch { DateParts.Time => "t", DateParts.DateAndTime when !IsRange => "g", _ => "d" };
    string Written => Date is not { } date ? "" : !IsRange ? date.ToString(Pattern, Here) : $"{date.ToString("d", Here)} – {End?.ToString("d", Here)}".TrimEnd();

    void Take()
    {
        var text = _field!.Text?.Trim() ?? "";
        if (text == Written) { if (_wrong) { _wrong = false; Frame(); } return; }
        if (text.Length == 0) { Chrome.Set(this, EndProperty, null); Chrome.Set(this, DateProperty, null); return; }
        if (Read(text) is not { } found) { _wrong = true; Frame(); return; }
        _wrong = false;
        if (IsRange) Chrome.Set(this, EndProperty, found.To);
        Chrome.Set(this, DateProperty, found.From);
        Redraw();
    }

    (DateTime From, DateTime? To)? Read(string text)
    {
        if (!IsRange) return One(text) is { } day ? (day, null) : null;
        var parts = text.Split([" – ", "–", " - ", " to ", ".."], 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || One(parts[0]) is not { } from) return null;
        if (parts.Length == 1) return (from, null);
        return One(parts[1]) is not { } to ? null : to < from ? (to, from) : (from, to);
    }

    DateTime? One(string text)
    {
        if (Shows == DateParts.Time)
        {
            // 9 is 09:00, and 930 is 09:30.
            if (text.Length <= 4 && int.TryParse(text, NumberStyles.None, Here, out var number)) text = number < 24 && text.Length <= 2 ? $"{number}:00" : $"{number / 100}:{number % 100:00}";
            return DateTime.TryParse(text, Here, DateTimeStyles.NoCurrentDateDefault, out var time) ? (Date ?? DateTime.Today).Date + time.TimeOfDay : null;
        }
        if (!DateTime.TryParse(text, Here, DateTimeStyles.None, out var day)) return null;
        // A day alone keeps the time that was there.
        if (HasTime && day.TimeOfDay == default && !text.Contains(Here.DateTimeFormat.TimeSeparator, StringComparison.Ordinal) && Date is { } old) day += old.TimeOfDay;
        return day.Date < Minimum?.Date || day.Date > Maximum?.Date ? null : day;
    }

    void Frame()
    {
        if (_wrong) _field!.Edge("Danger", new(1)); else Ui.Unedge(_field!);
        var name = Called(Shows == DateParts.Time ? "Time" : IsRange ? "First and last day" : "Date");
        Chrome.Name(_field!, _wrong ? $"{name}, this can't be read" : name, tip: false);
    }

    private protected override void Redraw()
    {
        _sets = true;
        if (!_wrong || !Ui.HasFocus(_field!)) { _field!.Text = Written; _wrong = false; }
        (_month!.IsRange, _month.Minimum, _month.Maximum) = (IsRange, Minimum, Maximum);
        (_month.End, _month.Date) = (End, Date);
        _sets = false;
        Ui.Hint(_field!, Hint ?? (Shows == DateParts.Time ? Here.DateTimeFormat.ShortTimePattern : IsRange ? $"{Here.DateTimeFormat.ShortDatePattern} – {Here.DateTimeFormat.ShortDatePattern}" : Here.DateTimeFormat.ShortDatePattern + (HasTime ? " " + Here.DateTimeFormat.ShortTimePattern : "")).ToLowerInvariant());
        ((Icon)_key!.Content!).Kind = Shows == DateParts.Time ? "clock" : "calendar";
        Chrome.Name(_key, Shows == DateParts.Time ? "Pick a time" : "Open the calendar");
        Frame();
    }
}
