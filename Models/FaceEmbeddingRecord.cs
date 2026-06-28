using SQLite;

namespace PROJEKALPROGDRAFT.Models;

public class FaceEmbeddingRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string Username { get; set; } = "";

    public string EmbeddingCsv { get; set; } = "";

    public string ImagePath { get; set; } = "";

    public string Source { get; set; } = "Manual";

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
