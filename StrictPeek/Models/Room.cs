using System;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace StrictPeek.Models;

[Table("rooms")]
public class Room : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("subject")]
    public string Subject { get; set; } = string.Empty;

    [Column("section")]
    public string Section { get; set; } = string.Empty;

    [Column("mode")]
    public string Mode { get; set; } = "Class Mode";

    [Column("host_id")]
    public Guid HostId { get; set; }

    [Column("status")]
    public string Status { get; set; } = "scheduled";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("started_at")]
    public DateTime? StartedAt { get; set; }

    [Column("ended_at")]
    public DateTime? EndedAt { get; set; }

    [Column("max_students")]
    public int MaxStudents { get; set; } = 50;
}