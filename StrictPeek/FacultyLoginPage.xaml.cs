namespace StrictPeek;

public partial class FacultyLoginPage : ContentPage
{
	public FacultyLoginPage()
	{
		InitializeComponent();
	}

	private async void OnloginClicked(object? sender, EventArgs e)
    {
        string username = UsernameEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(username))
        {
            await this.DisplayAlertAsync("Missing Info", "Please enter a username.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(password))
        {
            await this.DisplayAlertAsync("Missing Info", "Please enter a password.", "OK");
            return;
        }
        await this.DisplayAlertAsync("Login Successful",
            $"Username: {username}\nPassword: {password}",
            "OK");
        await Navigation.PushAsync(new Dashboard());
    }
}