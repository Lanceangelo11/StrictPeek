using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;

namespace StrictPeek.Models;

[Table("FacultyAccount")]
public class FacultyAccount : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("password")]
    public string Password { get; set; } = string.Empty;

    
    [Column("status")]
    public string Status { get; set; } = "pending";
}