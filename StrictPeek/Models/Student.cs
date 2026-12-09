using System;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace StrictPeek.Models;

[Table("students")]
public class Student : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("room_id")]
    public Guid RoomId { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("initials")]
    public string Initials { get; set; } = string.Empty;

    [Column("device_id")]
    public string? DeviceId { get; set; }

    [Column("avatar_color")]
    public string AvatarColor { get; set; } = "#3B82F6"; 

    [Column("status")]
    public string Status { get; set; } = string.Empty;

    [Column("is_online")]
    public bool IsOnline { get; set; }

    [Column("joined_at")]
    public DateTime JoinedAt { get; set; }

    [Column("last_seen_at")]
    public DateTime? LastSeenAt { get; set; }
}