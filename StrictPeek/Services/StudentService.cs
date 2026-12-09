using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StrictPeek.Models;
using Supabase.Postgrest;

namespace StrictPeek.Services;

public class StudentService
{
    public async Task<Student> JoinRoomAsync(Guid roomId, string name, string initials, string deviceId, string avatarColor = "#3B82F6")
    {
        var student = new Student
        {
            RoomId = roomId,
            Name = name,
            Initials = initials,
            DeviceId = deviceId,
            AvatarColor = avatarColor,
            Status = "joined",
            IsOnline = true
        };

        var client = SupabaseService.Instance.Client;
        var response = await client.From<Student>().Insert(student);
        return response.Models.FirstOrDefault() ?? student;
    }

    public async Task<Student?> GetStudentAsync(Guid studentId)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Student>()
            .Where(s => s.Id == studentId)
            .Single();
        return response;
    }

    public async Task<List<Student>> GetStudentsInRoomAsync(Guid roomId)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Student>()
            .Where(s => s.RoomId == roomId)
            .Order("joined_at", Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task<List<Student>> GetOnlineStudentsInRoomAsync(Guid roomId)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Student>()
            .Where(s => s.RoomId == roomId && s.IsOnline == true)
            .Order("joined_at", Supabase.Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public async Task UpdateStudentStatusAsync(Guid studentId, string status, bool isOnline)
    {
        try
        {
            var client = SupabaseService.Instance.Client;
            await client
                .From<Student>()
                .Where(s => s.Id == studentId)
                .Set(s => s.Status, status)
                .Set(s => s.IsOnline, isOnline)
                .Set(s => s.LastSeenAt, DateTime.UtcNow)
                .Update();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating status: {ex.Message}");
        }
    }

    public async Task<bool> StudentLeftRoomAsync(Guid studentId)
    {
        var client = SupabaseService.Instance.Client;

        
        var response = await client
            .From<Student>()
            .Where(s => s.Id == studentId)
            .Set(s => s.Status, "left")
            .Set(s => s.IsOnline, false)
            .Set(s => s.LastSeenAt, DateTime.UtcNow)
            .Update(); 

        return response != null && response.Models.Any();
    }

    public async Task<int> GetStudentCountInRoomAsync(Guid roomId)
    {
        var students = await GetStudentsInRoomAsync(roomId);
        return students.Count;
    }

    public async Task<int> GetOnlineStudentCountInRoomAsync(Guid roomId)
    {
        var students = await GetOnlineStudentsInRoomAsync(roomId);
        return students.Count;
    }
}