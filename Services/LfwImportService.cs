using PROJEKALPROGDRAFT.Models;

namespace PROJEKALPROGDRAFT.Services;

public class LfwImportResult
{
    public string UsedFolder { get; set; } = "";
    public int TotalPersonFolders { get; set; }
    public int TotalImagesFound { get; set; }
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
    public int FailedCount { get; set; }
    public string LastError { get; set; } = "";
}

public class LfwImportService
{
    private readonly FaceDatabaseService databaseService;
    private readonly FaceRecognitionService faceService;

    public LfwImportService(FaceDatabaseService databaseService, FaceRecognitionService faceService)
    {
        this.databaseService = databaseService;
        this.faceService = faceService;
    }

    public async Task<LfwImportResult> ImportAsync(string lfwDeepfunneledFolder, int maxPeople = 50, int maxImagesPerPerson = 3)
    {
        if (!Directory.Exists(lfwDeepfunneledFolder))
        {
            throw new DirectoryNotFoundException($"Folder tidak ditemukan:\n{lfwDeepfunneledFolder}");
        }

        var result = new LfwImportResult
        {
            UsedFolder = lfwDeepfunneledFolder
        };

        var personFolders = Directory
            .GetDirectories(lfwDeepfunneledFolder)
            .OrderBy(x => Path.GetFileName(x))
            .Take(maxPeople)
            .ToList();

        result.TotalPersonFolders = personFolders.Count;

        foreach (var personFolder in personFolders)
        {
            string username = Path.GetFileName(personFolder);

            var images = Directory
                .GetFiles(personFolder)
                .Where(file =>
                    file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x)
                .Take(maxImagesPerPerson)
                .ToList();

            result.TotalImagesFound += images.Count;

            if (images.Count == 0)
                continue;

            await databaseService.SaveUserAsync(new FaceUser
            {
                Username = username,
                Password = "lfw-demo",
                Role = "LFW",
                Source = "LFW",
                CreatedAt = DateTime.Now
            });

            foreach (var imagePath in images)
            {
                string normalizedPath = Path.GetFullPath(imagePath);

                bool alreadyImported = await databaseService.EmbeddingExistsByImagePathAsync(normalizedPath);

                if (alreadyImported)
                {
                    result.SkippedCount++;
                    continue;
                }

                try
                {
                    float[] embedding = faceService.GenerateEmbeddingFromFile(normalizedPath);

                    await databaseService.AddEmbeddingAsync(
                        username,
                        embedding,
                        normalizedPath,
                        "LFW"
                    );

                    result.ImportedCount++;
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    result.LastError = $"{Path.GetFileName(normalizedPath)}: {ex.Message}";
                }
            }
        }

        return result;
    }
}
