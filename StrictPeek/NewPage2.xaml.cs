using Microsoft.Maui.Controls;
using System;
using System.Security.Cryptography;

namespace StrictPeek;

public partial class NewPage2 : ContentPage
{
    private string _selectedMode = "Class Mode";
    private string SessionCode { get; set; } = string.Empty;

    public NewPage2()
    {
        InitializeComponent();

        ClassModeRadio.IsChecked = true;
        SelectedModeLabel.Text = "Selected mode: Class Mode";
    }

    private void OnModeCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (sender is RadioButton rb && e.Value)
        {
            if (rb.Content?.ToString() == "Examination Mode")
            {
                _selectedMode = "Examination Mode";
                SelectedModeLabel.Text = "Selected mode: Examination Mode";
            }
            else if (rb.Content?.ToString() == "Class Mode")
            {
                _selectedMode = "Class Mode";
                SelectedModeLabel.Text = "Selected mode: Class Mode";
            }
        }
    }

    private string GenerateRoomCode()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        string part1 = letters[RandomNumberGenerator.GetInt32(letters.Length)].ToString();
        string part2 = RandomNumberGenerator.GetInt32(10).ToString();
        string part3 = letters[RandomNumberGenerator.GetInt32(letters.Length)].ToString();
        string part4 = RandomNumberGenerator.GetInt32(1000).ToString("D3");

        return $"{part1}{part2} {part3}{part4}";
    }


    private async void OnCreateRoomClicked(object? sender, EventArgs e)
    {
        string subject = SubjectEntry.Text?.Trim() ?? string.Empty;
        string section = SectionEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(subject))
        {
            await this.DisplayAlertAsync("Missing Info", "Please enter a subject name.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(section))
        {
            await this.DisplayAlertAsync("Missing Info", "Please enter a section.", "OK");
            return;
        }

        SessionCode = GenerateRoomCode();

        await this.DisplayAlertAsync("Room Created",
            $"Subject: {subject}\nSection: {section}\nMode: {_selectedMode}\nCode: {SessionCode}",
            "OK");

        await Navigation.PushAsync(new NewPage1
        {
            SessionCode = SessionCode,
            Subject = subject,
            Section = section,
            Mode = _selectedMode
        });
    }
}