using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;

namespace StrictPeek;

public partial class NewPage1 : ContentPage
{
    public string SessionCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;

    public ObservableCollection<Student> Students { get; } = new();

    public NewPage1()
    {
        InitializeComponent();
        SessionCode = GenerateRoomCode();
        SessionCodeLabel.Text = SessionCode;
        BindingContext = this;
      
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (!string.IsNullOrWhiteSpace(SessionCode))
        {
            SessionCodeLabel.Text = SessionCode;
        }

        if (!string.IsNullOrWhiteSpace(Subject) && !string.IsNullOrWhiteSpace(Section))
        {
            SubjectLabel.Text = Subject;
            SectionLabel.Text = Section;
            SectionLabel.IsVisible = true;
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

    public class Student
    {
        public string Initials { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public Color AvatarColor { get; set; } = Colors.Transparent;
        public Color StatusColor { get; set; } = Colors.Transparent;
    }

   


    private async void OnCopyCodeClicked(object? sender, EventArgs e)
    {
        await Clipboard.Default.SetTextAsync(SessionCode);
        await this.DisplayAlertAsync("Copied", "Session code copied successfully!", "OK");
    }

    private async void OnLobbyToggled(object? sender, ToggledEventArgs e)
    {
        string status = e.Value ? "open" : "closed";
        await this.DisplayAlertAsync("Lobby Status", $"The class lobby is now {status}.", "OK");
    }

    private async void OnStartClassClicked(object? sender, EventArgs e)
    {
        bool answer = await this.DisplayAlertAsync("Start Class", "Are you sure you want to start this class session?", "Start", "Cancel");

        if (answer)
        {
            await this.DisplayAlertAsync("Class Started", "Your class session has started!", "OK");
        }
    }
}