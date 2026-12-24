using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data.Converters;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Styling;

namespace Vaporsoft;

public partial class Icon
{
    /// <summary>Defines the <see cref="Foreground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<Icon>();

    /// <summary>The colour of the lines. By default the colour of the text around the icon.</summary>
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <summary>Defines the Lead property.</summary>
    public static readonly AttachedProperty<string?> LeadProperty = AvaloniaProperty.RegisterAttached<Icon, Control, string?>("Lead");
    /// <summary>The name of an icon before the text of a Button or in front of a TextBox.</summary>
    public static string? GetLead(Control control) => control.GetValue(LeadProperty);
    /// <summary>Sets the icon before the text of a Button or in front of a TextBox: <c>vs:Icon.Lead="plus"</c>. A button without a text becomes square, and takes its accessible name from its tooltip.</summary>
    public static void SetLead(Control control, string? value) => control.SetValue(LeadProperty, value);

    /// <summary>Makes an icon out of its name, for a template of your own. Anything but text stays as it is.</summary>
    public static readonly IValueConverter FromName = new FuncValueConverter<object?, object?>(v => v is string name ? new Icon { Kind = name } : v);

    // The exact drawing, for the old resource keys. Wins over Kind.
    internal string? Key { get; init; }

    static readonly Geometry Unknown = Geometry.Parse("M2.5,2.5 H21.5 V21.5 H2.5 Z M2.5,2.5 L21.5,21.5 M21.5,2.5 L2.5,21.5");

    static Icon()
    {
        AffectsRender<Icon>(ForegroundProperty, KindProperty, SizeProperty);
        AffectsMeasure<Icon>(SizeProperty);
        FocusableProperty.OverrideDefaultValue<Icon>(false);
        // The text beside it says it already.
        AutomationProperties.AccessibilityViewProperty.OverrideDefaultValue<Icon>(AccessibilityView.Raw);
        KindProperty.Changed.AddClassHandler<Icon>((i, _) => i.Check());
        LeadProperty.Changed.AddClassHandler<Button>((b, _) => MarkIconOnly(b));
        ContentControl.ContentProperty.Changed.AddClassHandler<Button>((b, _) => MarkIconOnly(b));
        ToolTip.TipProperty.Changed.AddClassHandler<Button>((b, _) => MarkIconOnly(b));
    }

    /// <summary>Makes an icon.</summary>
    public Icon() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    static void MarkIconOnly(Button button)
    {
        var alone = button.Content == null && !string.IsNullOrEmpty(GetLead(button));
        ((IPseudoClasses)button.Classes).Set(":icon-only", alone);
        if (alone && ToolTip.GetTip(button) is string tip && !button.IsSet(AutomationProperties.NameProperty)) AutomationProperties.SetName(button, tip);
    }

    void Check()
    {
        if (string.IsNullOrEmpty(Kind) || Icons.Exists(Kind)) return;
        Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, "Vaporsoft: there is no icon named \"{Name}\". Did you mean \"{Closest}\"? All names: Icons.Names.", Kind, Icons.Closest(Kind));
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size available)
    {
        if (!double.IsNaN(Size)) return new(Size, Size);
        var side = Math.Min(available.Width, available.Height);
        return double.IsInfinity(side) ? new(24, 24) : new(side, side);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var (w, h) = (Bounds.Width, Bounds.Height);
        var dark = ActualThemeVariant == ThemeVariant.Dark;
        if (Key == null && string.IsNullOrEmpty(Kind)) return;
        if ((Key != null ? Icons.Load(Key, dark) : Icons.Find(Kind!, Math.Min(w, h), dark)) is not { } icon)
        {
            using (context.PushTransform(Matrix.CreateScale(w / 24, h / 24)))
                context.DrawGeometry(null, new Pen(Foreground, 24 / Math.Max(1, w)), Unknown);
            return;
        }
        var scale = Math.Min(w / icon.Width, h / icon.Height);
        var at = new Vector((w - icon.Width * scale) / 2, (h - icon.Height * scale) / 2);
        using var _ = context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(at));
        foreach (var shape in icon.Shapes)
        {
            using DrawingContext.PushedState clip = shape.Clip is { } c ? context.PushClip(c) : default, opacity = shape.Opacity < 1 ? context.PushOpacity(shape.Opacity) : default;
            context.DrawGeometry(shape.Fill(Foreground, dark), shape.Stroke(Foreground, dark), shape.Geometry);
        }
    }
}
