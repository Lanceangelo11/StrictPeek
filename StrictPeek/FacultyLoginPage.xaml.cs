using Microsoft.Maui.Controls;
using StrictPeek.Models;
using StrictPeek.Services;
using System;
using System.Linq;

namespace StrictPeek;

public partial class FacultyLoginPage : ContentPage
{
    public FacultyLoginPage()
    {
        InitializeComponent();
    }

    private async void OnloginClicked(object? sender, EventArgs e)
    {
        try
        {
            var email = UsernameEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                await ShowAlertAsync("Missing Info", "Please enter your email and password.");
                return;
            }

            FacultyAccount? faculty;
            try
            {
                var client = SupabaseService.Instance.Client;
                var response = await client
                    .From<FacultyAccount>()
                    .Where(account => account.Email == email && account.Password == password)
                    .Get();
                var models = response?.Models;
                faculty = models is { Count: > 0 } ? models[0] : null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Faculty Supabase query failed: {ex}");
                await ShowAlertAsync("Connection Error", "Could not verify your account. Check your connection and try again.");
                return;
            }

            if (faculty is null)
            {
                await ShowAlertAsync("Login Failed", "Invalid email or password.");
                return;
            }

            if (string.Equals(faculty.Status, "pending", StringComparison.OrdinalIgnoreCase))
            {
                await ShowAlertAsync("Pending Approval", "Your account is currently waiting for admin approval.");
                return;
            }

            if (string.Equals(faculty.Status, "rejected", StringComparison.OrdinalIgnoreCase))
            {
                await ShowAlertAsync("Account Rejected", "Your registration was rejected by the admin.");
                return;
            }

            if (!string.Equals(faculty.Status, "accepted", StringComparison.OrdinalIgnoreCase))
            {
                await ShowAlertAsync("Login Failed", "This account is not approved.");
                return;
            }

            await ShowAlertAsync("Login Successful", $"Welcome, {faculty.FullName ?? string.Empty}!");
            await MainThread.InvokeOnMainThreadAsync(() => Navigation.PushAsync(new Dashboard(faculty)));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Faculty login failed: {ex}");
            await ShowAlertAsync("Error", $"Connection failed: {ex.Message}");
        }
    }

    private Task ShowAlertAsync(string title, string message) =>
        MainThread.InvokeOnMainThreadAsync(() => DisplayAlertAsync(title, message, "OK"));
}