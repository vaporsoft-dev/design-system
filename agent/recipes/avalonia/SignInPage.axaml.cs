using System.ComponentModel;
using Avalonia.Controls;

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

public partial class SignInPage : UserControl
{
    public SignInPage()
    {
        DataContext = new SignIn();
        InitializeComponent();
    }
}
