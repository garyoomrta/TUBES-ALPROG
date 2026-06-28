using SQLite;
using PROJEKALPROGDRAFT.Models;

namespace PROJEKALPROGDRAFT.Services;

public class BuildingStatusService
{
    private SQLiteAsyncConnection? database;

    private readonly HybridDecisionService hybridDecisionService = new HybridDecisionService();

    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite |
        SQLiteOpenFlags.Create |
        SQLiteOpenFlags.SharedCache;

    private static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, "building_status.db3");

    private async Task InitAsync()
    {
        if (database != null)
            return;

        database = new SQLiteAsyncConnection(DatabasePath, Flags);

        await database.CreateTableAsync<BuildingFloorStatus>();
        await EnsureSchemaAsync();

        int count = await database.Table<BuildingFloorStatus>().CountAsync();

        if (count == 0)
            await SeedDefaultDataAsync();
        else
            await RecalculateExistingDataAsync();
    }

    private async Task EnsureSchemaAsync()
    {
        if (database == null)
            return;

        var columns = new Dictionary<string, string>
        {
            // Sensor hybrid ANN + fuzzy
            { "AccelX", "REAL" },
            { "AccelY", "REAL" },
            { "AccelZ", "REAL" },
            { "Strain", "REAL" },
            { "Temperature", "REAL" },
            { "TiltDegree", "REAL" },

            // Kompatibilitas data lama
            { "VibrationG", "REAL" },
            { "CrackWidthMm", "REAL" },

            // ANN
            { "AnnBaseStatus", "TEXT" },
            { "AnnBaseRiskScore", "REAL" },
            { "AnnConfidence", "REAL" },
            { "SafeProbability", "REAL" },
            { "WarningProbability", "REAL" },
            { "DangerProbability", "REAL" },
            { "AnnExplanation", "TEXT" },

            // Fuzzy tilt
            { "TiltCategory", "TEXT" },
            { "TiltRiskAddition", "REAL" },
            { "TiltMembershipText", "TEXT" },
            { "TiltExplanation", "TEXT" },

            // Hybrid final
            { "FinalRiskScore", "REAL" },
            { "FinalStatus", "TEXT" },
            { "FinalRiskLevel", "TEXT" },
            { "AnnContributionPercentage", "REAL" },
            { "TiltContributionPercentage", "REAL" },
            { "FinalExplanation", "TEXT" },

            // Dashboard umum
            { "RiskScore", "REAL" },
            { "StructuralScore", "REAL" },
            { "Status", "TEXT" },
            { "RiskLevel", "TEXT" },
            { "NeedEvacuation", "INTEGER" },
            { "PublicInstruction", "TEXT" },
            { "StaffAction", "TEXT" },
            { "TechnicianAction", "TEXT" },
            { "FieldNote", "TEXT" },
            { "UpdatedAt", "TEXT" },

            // Field lama fuzzy/XAI agar tidak bentrok dengan kode sebelumnya
            { "VibrationCategory", "TEXT" },
            { "CrackCategory", "TEXT" },
            { "SafeStrength", "REAL" },
            { "WarningStrength", "REAL" },
            { "DangerStrength", "REAL" },
            { "VibrationContributionScore", "REAL" },
            { "TiltContributionScore", "REAL" },
            { "CrackContributionScore", "REAL" },
            { "VibrationPercentage", "REAL" },
            { "TiltPercentage", "REAL" },
            { "CrackPercentage", "REAL" },
            { "DominantFactor", "TEXT" },
            { "XaiExplanationText", "TEXT" },
            { "ActiveRulesText", "TEXT" }
        };

        foreach (var column in columns)
        {
            try
            {
                await database.ExecuteAsync(
                    $"ALTER TABLE BuildingFloorStatus ADD COLUMN {column.Key} {column.Value}"
                );
            }
            catch
            {
                // Kolom sudah ada, aman diabaikan.
            }
        }
    }

    private async Task RecalculateExistingDataAsync()
    {
        if (database == null)
            return;

        var floors = await database.Table<BuildingFloorStatus>().ToListAsync();

        foreach (var floor in floors)
        {
            NormalizeLegacyDataIfNeeded(floor);
            await ApplyHybridDecisionAsync(floor);
            await database.UpdateAsync(floor);
        }
    }

    private void NormalizeLegacyDataIfNeeded(BuildingFloorStatus data)
    {
        bool hasNewAnnSensorData =
            Math.Abs(data.AccelX) > 0.000001 ||
            Math.Abs(data.AccelY) > 0.000001 ||
            Math.Abs(data.AccelZ) > 0.000001 ||
            Math.Abs(data.Strain) > 0.000001 ||
            Math.Abs(data.Temperature) > 0.000001;

        if (hasNewAnnSensorData)
            return;

        // Jika database lama masih memakai data VibrationG, TiltDegree, dan CrackWidthMm,
        // kita buat nilai pendekatan agar sistem hybrid tetap bisa menghitung.
        double vibration = Math.Abs(data.VibrationG);
        double crack = Math.Abs(data.CrackWidthMm);

        if (vibration <= 0)
            vibration = 0.015;

        data.AccelX = vibration * 9.81;
        data.AccelY = vibration * 4.20;
        data.AccelZ = 9.81 + vibration * 2.50;

        // Strain dijadikan pendekatan deformasi dari retakan lama.
        // Ini hanya fallback supaya data lama tidak kosong.
        data.Strain = Math.Max(10, crack * 350);

        if (data.Temperature <= 0)
            data.Temperature = 30;
    }

    private async Task SeedDefaultDataAsync()
    {
        var defaultData = new List<BuildingFloorStatus>
        {
            await CreateFloorAsync(
                floorName: "Lantai 1",
                accelX: 0.090,
                accelY: 0.070,
                accelZ: 9.780,
                strain: 12.0,
                temperature: 29.5,
                tiltDegree: 0.10,
                note: "Kondisi awal stabil. Sensor menunjukkan respons struktur rendah."
            ),

            await CreateFloorAsync(
                floorName: "Lantai 2",
                accelX: 0.140,
                accelY: 0.110,
                accelZ: 9.820,
                strain: 18.0,
                temperature: 30.0,
                tiltDegree: 0.22,
                note: "Kondisi masih aman dengan sedikit perubahan respons sensor."
            ),

            await CreateFloorAsync(
                floorName: "Lantai 3",
                accelX: 0.320,
                accelY: 0.260,
                accelZ: 9.900,
                strain: 47.0,
                temperature: 31.2,
                tiltDegree: 0.62,
                note: "Parameter struktur mulai meningkat dan perlu pemantauan teknisi."
            ),

            await CreateFloorAsync(
                floorName: "Lantai 4",
                accelX: 0.520,
                accelY: 0.410,
                accelZ: 10.120,
                strain: 83.0,
                temperature: 32.0,
                tiltDegree: 0.88,
                note: "Area perlu diperiksa karena nilai strain dan kemiringan mulai signifikan."
            ),

            await CreateFloorAsync(
                floorName: "Lantai 5",
                accelX: 0.860,
                accelY: 0.730,
                accelZ: 10.460,
                strain: 135.0,
                temperature: 33.5,
                tiltDegree: 1.45,
                note: "Area rawan dan memerlukan pengecekan langsung oleh teknisi."
            )
        };

        foreach (var item in defaultData)
            await database!.InsertAsync(item);
    }

    private async Task<BuildingFloorStatus> CreateFloorAsync(
        string floorName,
        double accelX,
        double accelY,
        double accelZ,
        double strain,
        double temperature,
        double tiltDegree,
        string note)
    {
        var data = new BuildingFloorStatus
        {
            FloorName = floorName,

            AccelX = accelX,
            AccelY = accelY,
            AccelZ = accelZ,
            Strain = strain,
            Temperature = temperature,
            TiltDegree = tiltDegree,

            VibrationG = CalculateVibrationMagnitudeG(accelX, accelY, accelZ),
            CrackWidthMm = 0,

            FieldNote = note,
            UpdatedAt = DateTime.Now
        };

        await ApplyHybridDecisionAsync(data);

        return data;
    }

    private async Task ApplyHybridDecisionAsync(BuildingFloorStatus data)
    {
        HybridDecisionResult result = await hybridDecisionService.EvaluateAsync(
            floorName: data.FloorName,
            accelX: data.AccelX,
            accelY: data.AccelY,
            accelZ: data.AccelZ,
            strain: data.Strain,
            temperature: data.Temperature,
            tiltDegree: data.TiltDegree,
            fieldNote: data.FieldNote
        );

        data.AccelX = result.AccelX;
        data.AccelY = result.AccelY;
        data.AccelZ = result.AccelZ;
        data.Strain = result.Strain;
        data.Temperature = result.Temperature;
        data.TiltDegree = result.TiltDegree;

        data.VibrationG = CalculateVibrationMagnitudeG(
            result.AccelX,
            result.AccelY,
            result.AccelZ
        );

        data.AnnBaseStatus = result.AnnBaseStatus;
        data.AnnBaseRiskScore = result.AnnBaseRiskScore;
        data.AnnConfidence = result.AnnConfidence;

        data.SafeProbability = result.SafeProbability;
        data.WarningProbability = result.WarningProbability;
        data.DangerProbability = result.DangerProbability;

        data.AnnExplanation = result.AnnExplanation;

        data.TiltCategory = result.TiltCategory;
        data.TiltRiskAddition = result.TiltRiskAddition;
        data.TiltMembershipText = result.TiltMembershipText;
        data.TiltExplanation = result.TiltExplanation;

        data.FinalRiskScore = result.FinalRiskScore;
        data.FinalStatus = result.FinalStatus;
        data.FinalRiskLevel = result.FinalRiskLevel;

        data.AnnContributionPercentage = result.AnnContributionPercentage;
        data.TiltContributionPercentage = result.TiltContributionPercentage;

        data.FinalExplanation = result.FinalExplanation;

        data.RiskScore = result.FinalRiskScore;
        data.StructuralScore = result.FinalRiskScore;
        data.Status = result.FinalStatus;
        data.RiskLevel = result.FinalRiskLevel;
        data.NeedEvacuation = result.NeedEvacuation;

        data.PublicInstruction = result.PublicInstruction;
        data.StaffAction = result.StaffAction;
        data.TechnicianAction = result.TechnicianAction;

        data.FieldNote = result.FieldNote;
        data.UpdatedAt = result.UpdatedAt;

        // Field lama fuzzy/XAI diisi ulang agar tampilan dashboard lama tetap tidak error.
        data.VibrationCategory = ConvertAnnStatusToSensorCategory(result.AnnBaseStatus);
        data.CrackCategory = "Tidak digunakan pada ANN dataset";
        data.SafeStrength = result.SafeProbability / 100.0;
        data.WarningStrength = result.WarningProbability / 100.0;
        data.DangerStrength = result.DangerProbability / 100.0;

        data.VibrationContributionScore = result.AnnBaseRiskScore;
        data.TiltContributionScore = result.TiltRiskAddition;
        data.CrackContributionScore = 0;

        data.VibrationPercentage = result.AnnContributionPercentage;
        data.TiltPercentage = result.TiltContributionPercentage;
        data.CrackPercentage = 0;

        data.DominantFactor =
            result.TiltContributionPercentage > result.AnnContributionPercentage
                ? "Kemiringan"
                : "ANN Sensor";

        data.XaiExplanationText = result.FinalExplanation;

        data.ActiveRulesText =
            $"ANN Probability: {result.ProbabilityText}\n" +
            $"Tilt Membership: {result.TiltMembershipText}\n" +
            $"Hybrid Contribution: {result.HybridContributionText}";
    }

    private static double CalculateVibrationMagnitudeG(
        double accelX,
        double accelY,
        double accelZ)
    {
        double magnitude = Math.Sqrt(
            accelX * accelX +
            accelY * accelY +
            accelZ * accelZ
        );

        return Math.Round(magnitude / 9.81, 4);
    }

    private static string ConvertAnnStatusToSensorCategory(string annStatus)
    {
        return annStatus switch
        {
            "AMAN" => "Rendah",
            "WASPADA" => "Sedang",
            "BAHAYA" => "Tinggi",
            _ => "Tidak diketahui"
        };
    }

    public async Task<List<BuildingFloorStatus>> GetAllFloorStatusesAsync()
    {
        await InitAsync();

        return await database!
            .Table<BuildingFloorStatus>()
            .OrderBy(x => x.FloorName)
            .ToListAsync();
    }

    public async Task<BuildingFloorStatus?> GetFloorByNameAsync(string floorName)
    {
        await InitAsync();

        return await database!
            .Table<BuildingFloorStatus>()
            .Where(x => x.FloorName == floorName)
            .FirstOrDefaultAsync();
    }

    public async Task UpdateFloorStatusAsync(BuildingFloorStatus data)
    {
        await InitAsync();

        await ApplyHybridDecisionAsync(data);

        data.UpdatedAt = DateTime.Now;

        var existing = await database!
            .Table<BuildingFloorStatus>()
            .Where(x => x.FloorName == data.FloorName)
            .FirstOrDefaultAsync();

        if (existing == null)
        {
            await database.InsertAsync(data);
        }
        else
        {
            existing.AccelX = data.AccelX;
            existing.AccelY = data.AccelY;
            existing.AccelZ = data.AccelZ;
            existing.Strain = data.Strain;
            existing.Temperature = data.Temperature;
            existing.TiltDegree = data.TiltDegree;

            existing.VibrationG = data.VibrationG;
            existing.CrackWidthMm = data.CrackWidthMm;

            existing.AnnBaseStatus = data.AnnBaseStatus;
            existing.AnnBaseRiskScore = data.AnnBaseRiskScore;
            existing.AnnConfidence = data.AnnConfidence;

            existing.SafeProbability = data.SafeProbability;
            existing.WarningProbability = data.WarningProbability;
            existing.DangerProbability = data.DangerProbability;

            existing.AnnExplanation = data.AnnExplanation;

            existing.TiltCategory = data.TiltCategory;
            existing.TiltRiskAddition = data.TiltRiskAddition;
            existing.TiltMembershipText = data.TiltMembershipText;
            existing.TiltExplanation = data.TiltExplanation;

            existing.FinalRiskScore = data.FinalRiskScore;
            existing.FinalStatus = data.FinalStatus;
            existing.FinalRiskLevel = data.FinalRiskLevel;

            existing.AnnContributionPercentage = data.AnnContributionPercentage;
            existing.TiltContributionPercentage = data.TiltContributionPercentage;

            existing.FinalExplanation = data.FinalExplanation;

            existing.RiskScore = data.RiskScore;
            existing.StructuralScore = data.StructuralScore;
            existing.Status = data.Status;
            existing.RiskLevel = data.RiskLevel;
            existing.NeedEvacuation = data.NeedEvacuation;

            existing.PublicInstruction = data.PublicInstruction;
            existing.StaffAction = data.StaffAction;
            existing.TechnicianAction = data.TechnicianAction;

            existing.FieldNote = data.FieldNote;
            existing.UpdatedAt = data.UpdatedAt;

            existing.VibrationCategory = data.VibrationCategory;
            existing.CrackCategory = data.CrackCategory;

            existing.SafeStrength = data.SafeStrength;
            existing.WarningStrength = data.WarningStrength;
            existing.DangerStrength = data.DangerStrength;

            existing.VibrationContributionScore = data.VibrationContributionScore;
            existing.TiltContributionScore = data.TiltContributionScore;
            existing.CrackContributionScore = data.CrackContributionScore;

            existing.VibrationPercentage = data.VibrationPercentage;
            existing.TiltPercentage = data.TiltPercentage;
            existing.CrackPercentage = data.CrackPercentage;

            existing.DominantFactor = data.DominantFactor;
            existing.XaiExplanationText = data.XaiExplanationText;
            existing.ActiveRulesText = data.ActiveRulesText;

            await database.UpdateAsync(existing);
        }
    }

    public async Task<BuildingSummary> GetSummaryAsync()
    {
        var floors = await GetAllFloorStatusesAsync();

        if (floors.Count == 0)
        {
            return new BuildingSummary
            {
                OverallStatus = "BELUM ADA DATA",
                OverallRisk = "Tidak diketahui",
                Conclusion = "Data sensor belum tersedia. Staff perlu meminta teknisi melakukan input data awal.",
                PublicInstruction = "Silakan tunggu pembaruan data dari teknisi.",
                RiskyFloorsText = "-",
                WarningFloorsText = "-",
                DangerFloorsText = "-",
                DominantFactorSummary = "-",
                StaffActionText =
                    "AKSI STAFF:\n" +
                    "MINTA TEKNISI MELAKUKAN INPUT DATA AWAL.\n\n" +
                    "Dashboard belum memiliki data sensor. Staff perlu memastikan teknisi melakukan input data akselerasi, strain, temperatur, dan kemiringan pada setiap lantai.",
                StaffEvacuationGuide =
                    "PANDUAN STAFF:\n" +
                    "Belum ada panduan evakuasi otomatis karena data sensor belum tersedia. Pastikan jalur evakuasi tetap terbuka dan teknisi segera melakukan input data.",
                LastUpdated = DateTime.Now
            };
        }

        var dangerFloors = floors
            .Where(x => x.Status == "BAHAYA")
            .OrderByDescending(x => x.RiskScore)
            .ToList();

        var warningFloors = floors
            .Where(x => x.Status == "WASPADA")
            .OrderByDescending(x => x.RiskScore)
            .ToList();

        string overallStatus;
        string overallRisk;
        string conclusion;
        string publicInstruction;
        string staffAction;
        string evacuationGuide;

        if (dangerFloors.Count > 0)
        {
            overallStatus = "BAHAYA";
            overallRisk = "Tinggi";

            conclusion =
                "Terdapat indikasi risiko struktural tinggi pada satu atau beberapa lantai. " +
                "Status ini diperoleh dari gabungan prediksi ANN berdasarkan data akselerasi, strain, dan temperatur, serta koreksi fuzzy dari parameter kemiringan.";

            publicInstruction =
                "AKSI UTAMA:\n" +
                "EVAKUASI SEKARANG MELALUI JALUR AMAN.\n\n" +
                "Gunakan tangga darurat terdekat, jangan menggunakan lift, lindungi kepala selama proses evakuasi, dan bergerak menuju titik kumpul sesuai arahan petugas.";

            staffAction =
                "AKSI STAFF:\n" +
                "AKTIFKAN EVAKUASI GEDUNG DAN HUBUNGI TEKNISI SEKARANG.\n\n" +
                "Tindakan staff:\n" +
                "1. Umumkan status BAHAYA kepada seluruh penghuni.\n" +
                "2. Sampaikan lantai yang masuk kategori BAHAYA dan WASPADA.\n" +
                "3. Instruksikan penghuni menggunakan tangga darurat.\n" +
                "4. Pastikan lift tidak digunakan untuk evakuasi.\n" +
                "5. Tutup akses menuju lantai bahaya dan area rawan.\n" +
                "6. Koordinasikan petugas lantai untuk mengarahkan penghuni.\n" +
                "7. Prioritaskan bantuan untuk lansia, anak-anak, difabel, dan penghuni yang membutuhkan bantuan.\n" +
                "8. Hubungi teknisi untuk validasi sensor dan inspeksi struktur.\n" +
                "9. Lakukan pendataan penghuni di titik kumpul.\n" +
                "10. Jangan izinkan penghuni masuk kembali sebelum teknisi menyatakan area aman.";

            evacuationGuide =
                "PANDUAN EVAKUASI STAFF:\n" +
                "1. Aktifkan pengumuman evakuasi melalui pengeras suara, aplikasi, atau komunikasi petugas lantai.\n" +
                "2. Arahkan penghuni menuju tangga darurat terdekat.\n" +
                "3. Pastikan penghuni tidak menggunakan lift.\n" +
                "4. Pastikan penghuni tidak berlari, tidak saling mendorong, dan tidak kembali mengambil barang.\n" +
                "5. Arahkan penghuni menuju titik kumpul.\n" +
                "6. Lakukan pendataan penghuni setelah sampai di titik kumpul.\n" +
                "7. Tutup akses kembali ke gedung sampai teknisi menyelesaikan inspeksi.\n" +
                "8. Gunakan tombol HUBUNGI TEKNISI SEKARANG untuk koordinasi cepat.";
        }
        else if (warningFloors.Count > 0)
        {
            overallStatus = "WASPADA";
            overallRisk = "Sedang";

            conclusion =
                "Bangunan masih dapat dipantau, namun terdapat satu atau beberapa lantai dengan peningkatan parameter risiko. " +
                "Staff perlu membatasi akses area rawan, menyiapkan evakuasi terarah, dan meminta teknisi melakukan validasi lapangan.";

            publicInstruction =
                "AKSI UTAMA:\n" +
                "HINDARI AREA RAWAN DAN IKUTI ARAHAN STAFF.\n\n" +
                "Penghuni diminta tetap tenang, menjauhi lantai rawan, tidak menggunakan lift jika ada instruksi evakuasi, dan bersiap menuju tangga darurat apabila status meningkat.";

            staffAction =
                "AKSI STAFF:\n" +
                "BATASI AKSES KE LANTAI RAWAN DAN SIAPKAN EVAKUASI TERARAH.\n\n" +
                "Tindakan staff:\n" +
                "1. Informasikan status WASPADA kepada penghuni.\n" +
                "2. Sampaikan lantai yang masuk kategori WASPADA.\n" +
                "3. Batasi akses menuju lantai atau area rawan.\n" +
                "4. Pastikan tangga darurat, pintu keluar, dan titik kumpul siap digunakan.\n" +
                "5. Tugaskan petugas lantai untuk membantu pengarahan penghuni.\n" +
                "6. Hubungi teknisi untuk validasi data sensor dan inspeksi lapangan.\n" +
                "7. Pantau dashboard secara berkala.\n" +
                "8. Siapkan prosedur evakuasi jika status meningkat menjadi BAHAYA.";

            evacuationGuide =
                "PANDUAN STAFF SAAT WASPADA:\n" +
                "1. Jangan langsung membuat kepanikan, tetapi informasikan status secara jelas.\n" +
                "2. Arahkan penghuni menjauhi lantai rawan.\n" +
                "3. Pastikan jalur evakuasi tidak terhalang.\n" +
                "4. Pastikan petugas lantai siap membantu jika diperlukan evakuasi.\n" +
                "5. Minta teknisi memeriksa sensor dan kondisi visual struktur.\n" +
                "6. Gunakan tombol HUBUNGI TEKNISI SEKARANG jika perlu koordinasi cepat.\n" +
                "7. Siapkan template notifikasi penghuni apabila status meningkat.";
        }
        else
        {
            overallStatus = "AMAN";
            overallRisk = "Rendah";

            conclusion =
                "Seluruh data sensor berada pada batas aman berdasarkan evaluasi hybrid ANN dan fuzzy tilt correction. " +
                "Staff tetap perlu melanjutkan pemantauan berkala dan memastikan kesiapan jalur evakuasi.";

            publicInstruction =
                "AKSI UTAMA:\n" +
                "TETAP TENANG DAN LANJUTKAN AKTIVITAS SECARA NORMAL.\n\n" +
                "Bangunan berada dalam kondisi aman. Penghuni tetap diminta memantau pembaruan informasi dan melaporkan kerusakan visual jika ditemukan.";

            staffAction =
                "AKSI STAFF:\n" +
                "LANJUTKAN PEMANTAUAN DAN DOKUMENTASIKAN KONDISI NORMAL.\n\n" +
                "Tindakan staff:\n" +
                "1. Pantau dashboard secara berkala.\n" +
                "2. Simpan status AMAN sebagai data baseline.\n" +
                "3. Pastikan jalur evakuasi dan tangga darurat tidak terhalang.\n" +
                "4. Pastikan titik kumpul tetap dapat diakses.\n" +
                "5. Informasikan kepada penghuni bahwa kondisi aman tetapi tetap dipantau.\n" +
                "6. Teruskan laporan kerusakan visual dari penghuni kepada teknisi.";

            evacuationGuide =
                "PANDUAN STAFF SAAT AMAN:\n" +
                "1. Tidak perlu melakukan evakuasi.\n" +
                "2. Tetap pastikan jalur evakuasi siap digunakan.\n" +
                "3. Pastikan penghuni mengetahui jalur evakuasi dan titik kumpul.\n" +
                "4. Dokumentasikan kondisi aman sebagai baseline sistem.\n" +
                "5. Lakukan koordinasi dengan teknisi jika ada laporan retakan atau kerusakan visual.";
        }

        string riskyFloorsText = BuildRiskyFloorsText(floors);
        string warningFloorsText = BuildFloorDetailText(warningFloors, "Tidak ada lantai waspada.");
        string dangerFloorsText = BuildFloorDetailText(dangerFloors, "Tidak ada lantai bahaya.");
        string dominantFactorSummary = BuildDominantFactorSummary(floors);

        return new BuildingSummary
        {
            OverallStatus = overallStatus,
            OverallRisk = overallRisk,
            Conclusion = conclusion,
            PublicInstruction = publicInstruction,

            RiskyFloorsText = riskyFloorsText,
            WarningFloorsText = warningFloorsText,
            DangerFloorsText = dangerFloorsText,

            TotalFloors = floors.Count,
            SafeFloors = floors.Count(x => x.Status == "AMAN"),
            WarningFloors = floors.Count(x => x.Status == "WASPADA"),
            DangerFloors = floors.Count(x => x.Status == "BAHAYA"),

            DominantFactorSummary = dominantFactorSummary,
            StaffActionText = staffAction,
            StaffEvacuationGuide = evacuationGuide,

            LastUpdated = floors.Max(x => x.UpdatedAt)
        };
    }

    private static string BuildRiskyFloorsText(List<BuildingFloorStatus> floors)
    {
        var riskyFloors = floors
            .Where(x => x.Status == "WASPADA" || x.Status == "BAHAYA")
            .OrderByDescending(x => x.RiskScore)
            .Select(x =>
                $"{x.FloorName} ({x.Status}, skor {x.RiskScore:0.00})"
            )
            .ToList();

        return riskyFloors.Count == 0
            ? "Tidak ada lantai rawan."
            : string.Join(", ", riskyFloors);
    }

    private static string BuildFloorDetailText(
        List<BuildingFloorStatus> floors,
        string emptyText)
    {
        if (floors.Count == 0)
            return emptyText;

        return string.Join("\n", floors.Select(x =>
            $"{x.FloorName} | Final Score: {x.RiskScore:0.00} | " +
            $"ANN: {x.AnnBaseStatus} ({x.AnnConfidence:0.00}%) | " +
            $"Tilt: {x.TiltCategory} (+{x.TiltRiskAddition:0.00})"
        ));
    }

    private static string BuildDominantFactorSummary(List<BuildingFloorStatus> floors)
    {
        if (floors.Count == 0)
            return "-";

        var dominant = floors
            .Where(x => !string.IsNullOrWhiteSpace(x.DominantFactor))
            .GroupBy(x => x.DominantFactor)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault();

        return dominant ?? "-";
    }

    public async Task<AnnModelInfo> GetAnnModelInfoAsync()
    {
        return await hybridDecisionService.GetAnnModelInfoAsync();
    }
}

public class BuildingSummary
{
    public string OverallStatus { get; set; } = "";
    public string OverallRisk { get; set; } = "";
    public string Conclusion { get; set; } = "";
    public string PublicInstruction { get; set; } = "";
    public string RiskyFloorsText { get; set; } = "";

    public string WarningFloorsText { get; set; } = "";
    public string DangerFloorsText { get; set; } = "";

    public int TotalFloors { get; set; }
    public int SafeFloors { get; set; }
    public int WarningFloors { get; set; }
    public int DangerFloors { get; set; }

    public string DominantFactorSummary { get; set; } = "";

    public string StaffActionText { get; set; } = "";
    public string StaffEvacuationGuide { get; set; } = "";

    public DateTime LastUpdated { get; set; }
}