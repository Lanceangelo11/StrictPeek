using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StrictPeek.Models;
using Supabase.Postgrest; 
namespace StrictPeek.Services;

public class RoomService
{
    public async Task<Room> CreateRoomAsync(string subject, string section, string mode, Guid hostId, string code = "")
    {
        var room = new Room
        {
            Subject = subject,
            Section = section,
            Mode = mode,
            HostId = hostId,
            Code = string.IsNullOrWhiteSpace(code) ? GenerateRoomCode() : code,
            Status = "scheduled"
        };

        var client = SupabaseService.Instance.Client;
        var response = await client.From<Room>().Insert(room);
        return response.Models.FirstOrDefault() ?? room;
    }

    public async Task<Room?> GetRoomByCodeAsync(string code)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Room>()
            .Where(r => r.Code == code)
            .Single();
        return response;
    }

    public async Task<List<Room>> GetRoomsByHostAsync(Guid hostId)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Room>()
            .Where(r => r.HostId == hostId)
            .Order("created_at", Supabase.Postgrest.Constants.Ordering.Descending)
            .Get();
        return response.Models;
    }

    public async Task<Room?> UpdateRoomStatusAsync(Guid roomId, string status)
    {
        var client = SupabaseService.Instance.Client;

       
        var query = client
            .From<Room>()
            .Where(r => r.Id == roomId)
            .Set(r => r.Status, status);

        // Kung "active", i-set ang started_at
        if (status == "active")
        {
            query = query.Set(r => r.StartedAt, DateTime.UtcNow);
        }
        // Kung "ended", i-set ang ended_at
        else if (status == "ended")
        {
            query = query.Set(r => r.EndedAt, DateTime.UtcNow);
        }

        var response = await query.Update();
        return response.Models.FirstOrDefault();
    }

    public async Task<bool> DeleteRoomAsync(Guid roomId)
    {
        var client = SupabaseService.Instance.Client;
        var response = await client
            .From<Room>()
            .Where(r => r.Id == roomId)
            .Delete();

        return response != null;
    }

    private string GenerateRoomCode()
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var bytes = new byte[4];
        rng.GetBytes(bytes);

   
        var part1 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"[bytes[0] % 26].ToString();
        var part2 = (bytes[1] % 10).ToString();
        var part3 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"[bytes[2] % 26].ToString();
        var part4 = (bytes[3] % 1000).ToString("D3");

        return $"{part1}{part2} {part3}{part4}";
    }
}