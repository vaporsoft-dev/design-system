using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Sample;

public sealed class SignIn : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public bool Remember { get; set; } = true;
    public string? Error { get; private set; }

    public void Submit()
    {
        Error = Email.Contains('@') ? Password.Length > 0 ? null : "Enter your password." : "Enter an email address, such as name@example.com.";
        PropertyChanged?.Invoke(this, new(nameof(Error)));
    }
}

public sealed partial class SignInPage : UserControl
{
    readonly SignIn _form = new();

    public SignInPage()
    {
        DataContext = _form;
        InitializeComponent();
    }

    void Submit(object sender, RoutedEventArgs e) => _form.Submit();
}
