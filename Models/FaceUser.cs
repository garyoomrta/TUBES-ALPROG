using SQLite;

namespace PROJEKALPROGDRAFT.Models;

public class FaceUser
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string Username { get; set; } = "";

    // Ini bukan password asli.
    // Isinya nanti berbentuk hash, misalnya: salt:hash
    public string Password { get; set; } = "";

    public string Role { get; set; } = "";

    public string Source { get; set; } = "Manual";

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
