using SQLite;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PROJEKALPROGDRAFT.Models;

namespace PROJEKALPROGDRAFT.Services;

public class FaceDatabaseService
{
    private SQLiteAsyncConnection? database;

    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite |
        SQLiteOpenFlags.Create |
        SQLiteOpenFlags.SharedCache;

    private static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, "face_local.db3");

    public static string GetDatabasePath()
    {
        return DatabasePath;
    }

    private async Task InitAsync()
    {
        if (database != null)
            return;

        database = new SQLiteAsyncConnection(DatabasePath, Flags);

        await database.CreateTableAsync<FaceUser>();
        await database.CreateTableAsync<FaceEmbeddingRecord>();
    }

    private static string HashPassword(string plainPassword)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);
        byte[] passwordBytes = Encoding.UTF8.GetBytes(plainPassword);

        byte[] combined = new byte[saltBytes.Length + passwordBytes.Length];
        Buffer.BlockCopy(saltBytes, 0, combined, 0, saltBytes.Length);
        Buffer.BlockCopy(passwordBytes, 0, combined, saltBytes.Length, passwordBytes.Length);

        byte[] hashBytes = SHA256.HashData(combined);

        string salt = Convert.ToBase64String(saltBytes);
        string hash = Convert.ToBase64String(hashBytes);

        return $"{salt}:{hash}";
    }

    private static bool VerifyPassword(string plainPassword, string storedPassword)
    {
        if (string.IsNullOrWhiteSpace(storedPassword))
            return false;

        if (!storedPassword.Contains(':'))
            return plainPassword == storedPassword;

        string[] parts = storedPassword.Split(':');

        if (parts.Length != 2)
            return false;

        byte[] saltBytes = Convert.FromBase64String(parts[0]);
        byte[] storedHashBytes = Convert.FromBase64String(parts[1]);
        byte[] passwordBytes = Encoding.UTF8.GetBytes(plainPassword);

        byte[] combined = new byte[saltBytes.Length + passwordBytes.Length];
        Buffer.BlockCopy(saltBytes, 0, combined, 0, saltBytes.Length);
        Buffer.BlockCopy(passwordBytes, 0, combined, saltBytes.Length, passwordBytes.Length);

        byte[] newHashBytes = SHA256.HashData(combined);

        return CryptographicOperations.FixedTimeEquals(newHashBytes, storedHashBytes);
    }

    private static bool LooksHashed(string password)
    {
        return !string.IsNullOrWhiteSpace(password) && password.Contains(':');
    }

    public async Task<bool> UserExistsAsync(string username)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        var existing = await database!
            .Table<FaceUser>()
            .Where(x => x.Username == cleanUsername)
            .FirstOrDefaultAsync();

        return existing != null;
    }

    public async Task<FaceUser?> GetUserAsync(string username)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        return await database!
            .Table<FaceUser>()
            .Where(x => x.Username == cleanUsername)
            .FirstOrDefaultAsync();
    }

    public async Task<List<FaceUser>> GetAllUsersAsync()
    {
        await InitAsync();

        return await database!
            .Table<FaceUser>()
            .OrderBy(x => x.Source)
            .ThenBy(x => x.Username)
            .ToListAsync();
    }

    public async Task<int> CountUsersAsync()
    {
        await InitAsync();

        return await database!.Table<FaceUser>().CountAsync();
    }

    public async Task<int> CountEmbeddingsByUsernameAsync(string username)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        return await database!
            .Table<FaceEmbeddingRecord>()
            .Where(x => x.Username == cleanUsername)
            .CountAsync();
    }

    public async Task SaveUserAsync(FaceUser user)
    {
        await InitAsync();

        user.Username = user.Username.Trim();

        if (!LooksHashed(user.Password))
            user.Password = HashPassword(user.Password);

        var existing = await database!
            .Table<FaceUser>()
            .Where(x => x.Username == user.Username)
            .FirstOrDefaultAsync();

        if (existing == null)
        {
            await database.InsertAsync(user);
        }
        else
        {
            existing.Password = user.Password;
            existing.Role = user.Role;
            existing.Source = user.Source;
            await database.UpdateAsync(existing);
        }
    }

    public async Task RegisterUserWithEmbeddingAsync(
        string username,
        string plainPassword,
        string role,
        float[] embedding,
        string imagePath,
        string source = "Manual")
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        bool exists = await UserExistsAsync(cleanUsername);

        if (exists)
            throw new InvalidOperationException("Username sudah terdaftar. Gunakan username lain.");

        var user = new FaceUser
        {
            Username = cleanUsername,
            Password = HashPassword(plainPassword),
            Role = role.Trim(),
            Source = source,
            CreatedAt = DateTime.Now
        };

        await database!.InsertAsync(user);

        await AddEmbeddingAsync(
            cleanUsername,
            embedding,
            imagePath,
            source
        );
    }

    public async Task<(bool Success, string Message, FaceUser? User)> VerifyLoginAsync(
        string username,
        string plainPassword,
        string selectedRole)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        var user = await GetUserAsync(cleanUsername);

        if (user == null)
            return (false, "Username tidak ditemukan.", null);

        bool passwordCorrect = VerifyPassword(plainPassword, user.Password);

        if (!passwordCorrect)
            return (false, "Password salah.", null);

        if (!string.Equals(user.Role, selectedRole, StringComparison.OrdinalIgnoreCase))
            return (false, $"Role salah. Akun ini terdaftar sebagai {user.Role}.", null);

        return (true, "Login data akun berhasil.", user);
    }

    public async Task<bool> EmbeddingExistsByImagePathAsync(string imagePath)
    {
        await InitAsync();

        if (string.IsNullOrWhiteSpace(imagePath))
            return false;

        string normalizedPath = Path.GetFullPath(imagePath);

        var existing = await database!
            .Table<FaceEmbeddingRecord>()
            .Where(x => x.ImagePath == normalizedPath)
            .FirstOrDefaultAsync();

        return existing != null;
    }

    public async Task AddEmbeddingAsync(
        string username,
        float[] embedding,
        string imagePath,
        string source)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        string normalizedPath = string.IsNullOrWhiteSpace(imagePath)
            ? ""
            : Path.GetFullPath(imagePath);

        if (!string.IsNullOrWhiteSpace(normalizedPath))
        {
            bool alreadyExists = await EmbeddingExistsByImagePathAsync(normalizedPath);

            if (alreadyExists)
                return;
        }

        string csv = string.Join(";", embedding.Select(x => x.ToString(CultureInfo.InvariantCulture)));

        var record = new FaceEmbeddingRecord
        {
            Username = cleanUsername,
            EmbeddingCsv = csv,
            ImagePath = normalizedPath,
            Source = source,
            CreatedAt = DateTime.Now
        };

        await database!.InsertAsync(record);
    }

    public async Task<List<float[]>> GetEmbeddingsAsync(string username)
    {
        await InitAsync();

        string cleanUsername = username.Trim();

        var records = await database!
            .Table<FaceEmbeddingRecord>()
            .Where(x => x.Username == cleanUsername)
            .ToListAsync();

        return records
            .Select(x => x.EmbeddingCsv
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(v => float.Parse(v, CultureInfo.InvariantCulture))
                .ToArray())
            .ToList();
    }

    public async Task<(bool IsMatch, float BestSimilarity)> VerifyFaceAsync(
        string username,
        float[] currentEmbedding)
    {
        var savedEmbeddings = await GetEmbeddingsAsync(username);

        if (savedEmbeddings.Count == 0)
            return (false, 0);

        var faceService = new FaceRecognitionService();

        float bestSimilarity = 0;

        foreach (var savedEmbedding in savedEmbeddings)
        {
            float similarity = faceService.CalculateSimilarity(currentEmbedding, savedEmbedding);

            if (similarity > bestSimilarity)
                bestSimilarity = similarity;
        }

        bool isMatch = faceService.IsMatch(bestSimilarity);

        return (isMatch, bestSimilarity);
    }

    public async Task<int> CountEmbeddingsAsync()
    {
        await InitAsync();

        return await database!.Table<FaceEmbeddingRecord>().CountAsync();
    }

    public async Task<int> CountLfwEmbeddingsAsync()
    {
        await InitAsync();

        return await database!
            .Table<FaceEmbeddingRecord>()
            .Where(x => x.Source == "LFW")
            .CountAsync();
    }

    public async Task ClearLfwDataAsync()
    {
        await InitAsync();

        var lfwUsers = await database!
            .Table<FaceUser>()
            .Where(x => x.Source == "LFW")
            .ToListAsync();

        var lfwEmbeddings = await database!
            .Table<FaceEmbeddingRecord>()
            .Where(x => x.Source == "LFW")
            .ToListAsync();

        foreach (var item in lfwEmbeddings)
            await database.DeleteAsync(item);

        foreach (var user in lfwUsers)
            await database.DeleteAsync(user);
    }
}
