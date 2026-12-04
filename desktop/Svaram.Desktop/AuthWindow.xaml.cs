using System.Windows;
using Svaram.Transcription;

namespace Svaram.Desktop;

public partial class AuthWindow : Window
{
    private readonly ISvaramAuthClient _authClient;

    public AuthWindow(ISvaramAuthClient authClient)
    {
        InitializeComponent();
        _authClient = authClient;
    }

    private async void OnSignIn(object sender, RoutedEventArgs e)
    {
        await RunAuthAsync(signUp: false);
    }

    private async void OnSignUp(object sender, RoutedEventArgs e)
    {
        await RunAuthAsync(signUp: true);
    }

    private async Task RunAuthAsync(bool signUp)
    {
        StatusText.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(EmailInput.Text) ||
            string.IsNullOrWhiteSpace(PasswordInput.Password))
        {
            StatusText.Text = "Enter your email and password.";
            return;
        }

        try
        {
            if (signUp)
            {
                if (string.IsNullOrWhiteSpace(NameInput.Text))
                {
                    StatusText.Text = "Enter your name to create an account.";
                    return;
                }
                await _authClient.SignUpAsync(
                    NameInput.Text.Trim(),
                    EmailInput.Text.Trim(),
                    PasswordInput.Password);
            }
            else
            {
                await _authClient.SignInAsync(
                    EmailInput.Text.Trim(),
                    PasswordInput.Password);
            }
            DialogResult = true;
        }
        catch (Exception exception)
        {
            StatusText.Text = exception.Message;
        }
    }
}
