using System.Collections.Generic;
using Avalonia.Controls;

namespace Sample;

public sealed record InspectorFact(string Component, string Path, string Text);
public sealed record InspectorSection(string Name, IReadOnlyList<InspectorFact> Facts)
{
    public string Caption => $"{Name} ({Facts.Count})";
}

public partial class MetadataInspector : UserControl
{
    public MetadataInspector()
    {
        InitializeComponent();
        Picker.SelectionChanged += (_, _) =>
        {
            Rows.ItemsSource = (Picker.SelectedItem as InspectorSection)?.Facts;
            Scroller.Offset = default;
        };
    }

    // Pass a fresh snapshot when the subject or disclosure scope changes.
    public void ShowSections(IReadOnlyList<InspectorSection> sections)
    {
        Picker.ItemsSource = sections;
        Picker.SelectedIndex = sections.Count > 0 ? 0 : -1;
    }
}
