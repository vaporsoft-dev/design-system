using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

[assembly: XmlnsDefinition("urn:vaporsoft", "Vaporsoft")]
[assembly: XmlnsPrefix("urn:vaporsoft", "vs")]
// The looks of the controls are in Themes/Generic.xaml, also for a class of your own that derives from one.
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]

namespace Vaporsoft
{
    /// <summary>The theme of an app.</summary>
    public enum ThemeChoice
    {
        /// <summary>The theme of the computer.</summary>
        System,
        /// <summary>Always light.</summary>
        Light,
        /// <summary>Always dark.</summary>
        Dark,
    }

    /// <summary>
    /// The whole design system in one line. In App.xaml:
    /// <code>&lt;Application.Resources&gt;&lt;vs:VaporsoftTheme/&gt;&lt;/Application.Resources&gt;</code>
    /// with <c>xmlns:vs="urn:vaporsoft"</c>. It holds the colours, text styles, icons, control styles and window chrome.
    /// Set <see cref="Choice"/> at any time to change the theme of the running app.
    /// </summary>
    public class VaporsoftTheme : ResourceDictionary
    {
        const int Colors = 0, Icons = 1;
        ThemeChoice _choice;
        ResourceDictionary? _contrast;

        /// <summary>Makes the dictionary, in the theme of the computer.</summary>
        public VaporsoftTheme()
        {
            var theme = Current;
            foreach (var name in new[] { $"Colors.{theme}", $"Icons.{theme}", "Tokens", "Glyphs", "Controls", "Base", "Chrome", "Files" })
                MergedDictionaries.Add(new ResourceDictionary { Source = File(name) });
            HighContrast = SystemParameters.HighContrast;
            SystemParameters.StaticPropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SystemParameters.HighContrast)) Application.Current?.Dispatcher.BeginInvoke(() => HighContrast = SystemParameters.HighContrast);
            };
            SystemEvents.UserPreferenceChanged += (_, e) =>
            {
                if (e.Category == UserPreferenceCategory.General && _choice == ThemeChoice.System) Application.Current?.Dispatcher.BeginInvoke(Apply);
            };
        }

        /// <summary>Light, dark or the theme of the computer, which is the default.</summary>
        public ThemeChoice Choice
        {
            get => _choice;
            set { _choice = value; Apply(); }
        }

        /// <summary>Draws lines and quiet text in the main text colour. Follows the high contrast setting of the computer; set it to offer the choice in your app.</summary>
        public bool HighContrast
        {
            get => _contrast != null;
            set
            {
                if (_contrast != null) MergedDictionaries.Remove(_contrast);
                _contrast = null;
                if (!value) return;
                var contrast = new ResourceDictionary();
                foreach (var name in new[] { "Soft", "Mute", "Line", "LineStrong" }) contrast[$"Vs.Brush.{name}"] = MergedDictionaries[Colors]["Vs.Brush.Ink"];
                MergedDictionaries.Add(_contrast = contrast);
            }
        }

        /// <summary>The colours of the app changed.</summary>
        internal static event Action? Recoloured;

        /// <summary>The theme in the resources of the running app, or null.</summary>
        public static VaporsoftTheme? OfApp => Find(Application.Current?.Resources);

        static VaporsoftTheme? Find(ResourceDictionary? resources) =>
            resources as VaporsoftTheme ?? resources?.MergedDictionaries.Select(Find).FirstOrDefault(t => t != null);

        /// <summary>Gives an element made in code a style of the theme.</summary>
        internal static void Dress(FrameworkElement element, string style) => element.SetResourceReference(FrameworkElement.StyleProperty, style);

        string Current => _choice switch
        {
            ThemeChoice.Light => "Light",
            ThemeChoice.Dark => "Dark",
            _ => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0 ? "Dark" : "Light",
        };

        void Apply()
        {
            var colors = File($"Colors.{Current}");
            if (MergedDictionaries[Colors].Source == colors) return;
            MergedDictionaries[Colors] = new ResourceDictionary { Source = colors };
            MergedDictionaries[Icons] = new ResourceDictionary { Source = File($"Icons.{Current}") };
            HighContrast = HighContrast;
            Recoloured?.Invoke();
        }

        /// <summary>The colours of one theme, for a part that keeps them in both.</summary>
        internal static ResourceDictionary ColorsOf(string theme) => new() { Source = File($"Colors.{theme}") };

        static Uri File(string name) => new($"pack://application:,,,/Vaporsoft.DesignSystem.Wpf;component/Vaporsoft.{name}.xaml");
    }

    /// <summary>
    /// An icon by name, in the colour of the text around it: <c>&lt;vs:Icon Kind="search"/&gt;</c>.
    /// File types, folders, places and apps have a prefix: file/pdf, folder/music, place/trash, app/akira-win.
    /// </summary>
    public class Icon : ContentControl
    {
        /// <summary>Defines the <see cref="Kind"/> property.</summary>
        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            nameof(Kind), typeof(string), typeof(Icon), new FrameworkPropertyMetadata(null, (d, _) => ((Icon)d).Load()));

        /// <summary>Defines the <see cref="Size"/> property.</summary>
        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size), typeof(double), typeof(Icon), new FrameworkPropertyMetadata(16.0, (d, _) => ((Icon)d).Load()));

        static Icon()
        {
            FocusableProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(false));
            VerticalAlignmentProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(VerticalAlignment.Center));
        }

        /// <summary>Makes an icon without a name.</summary>
        public Icon()
        {
            Load();
            Loaded += (_, _) => Check();
        }

        /// <summary>The name of the icon, such as search. An unknown name draws a crossed box and writes a message to the trace output.</summary>
        public string? Kind { get => (string?)GetValue(KindProperty); set => SetValue(KindProperty, value); }

        /// <summary>Its width and height. Up to 20 it uses the drawing made for 16 pixels.</summary>
        public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

        /// <summary>Defines the Lead property.</summary>
        public static readonly DependencyProperty LeadProperty = DependencyProperty.RegisterAttached(
            "Lead", typeof(string), typeof(Icon), new FrameworkPropertyMetadata(null, OnLead));
        /// <summary>The name of an icon before the text of a button or in a text field. A button with only an icon is square; its ToolTip is also its accessible name.</summary>
        public static string? GetLead(DependencyObject element) => (string?)element.GetValue(LeadProperty);
        /// <summary>The name of an icon before the text of a button or in a text field. A button with only an icon is square; its ToolTip is also its accessible name.</summary>
        public static void SetLead(DependencyObject element, string? value) => element.SetValue(LeadProperty, value);

        // The template of a button draws it. A field has a place for it.
        static void OnLead(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxBase or PasswordBox)
            {
                var icon = new Icon { Kind = (string?)e.NewValue, Margin = new Thickness(12, 0, 0, 0) };
                icon.SetResourceReference(ForegroundProperty, "Vs.Brush.Mute");
                Vs.SetLeading(d, icon);
            }
            else if (d is ButtonBase button && e.OldValue == null) button.Loaded += (_, _) => Square(button);
        }

        static void Square(ButtonBase button)
        {
            if (button.HasContent || GetLead(button) == null) return;
            button.Padding = new Thickness(0);
            button.SetBinding(WidthProperty, new Binding { Source = button, Path = new PropertyPath(HeightProperty) });
            if (button.ToolTip is string name && string.IsNullOrEmpty(AutomationProperties.GetName(button))) AutomationProperties.SetName(button, name);
        }

        void Load()
        {
            Width = Height = Size;
            if (string.IsNullOrEmpty(Kind)) ClearValue(TemplateProperty);
            else SetResourceReference(TemplateProperty, Key(Kind!, Size));
        }

        static string Key(string kind, double size)
        {
            var slash = kind.IndexOf('/');
            var set = slash < 0 ? "Glyph" : char.ToUpperInvariant(kind[0]) + kind[1..slash];
            var small = size <= 20 ? "-16" : set is "File" or "Folder" or "Place" && size <= 40 ? "-32" : "";
            return $"Vs.{set}.{kind[(slash + 1)..]}{small}";
        }

        void Check()
        {
            if (string.IsNullOrEmpty(Kind) || TryFindResource(Key(Kind!, Size)) != null) return;
            Trace.TraceWarning($"Vaporsoft: there is no icon named \"{Kind}\". The names are in agent/index.json of the package.");
            var box = new FrameworkElementFactory(typeof(Path));
            box.SetValue(Path.DataProperty, Geometry.Parse("M0.5,0.5 H15.5 V15.5 H0.5 Z L15.5,15.5 M15.5,0.5 L0.5,15.5"));
            box.SetValue(Shape.StretchProperty, Stretch.Uniform);
            box.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(ForegroundProperty));
            Template = new ControlTemplate(typeof(Icon)) { VisualTree = box };
        }
    }
}
