namespace PROJEKALPROGDRAFT.Services;

public class HybridDecisionService
{
    private readonly AnnPredictionService annPredictionService = new AnnPredictionService();
    private readonly TiltFuzzyCorrectionService tiltFuzzyCorrectionService = new TiltFuzzyCorrectionService();

    public async Task<HybridDecisionResult> EvaluateAsync(
        string floorName,
        double accelX,
        double accelY,
        double accelZ,
        double strain,
        double temperature,
        double tiltDegree,
        string fieldNote = "")
    {
        AnnPredictionResult annResult = await annPredictionService.PredictAsync(
            accelX,
            accelY,
            accelZ,
            strain,
            temperature
        );

        TiltCorrectionResult tiltResult = tiltFuzzyCorrectionService.Evaluate(tiltDegree);

        double finalRiskScore = annResult.BaseRiskScore + tiltResult.RiskAddition;

        // Safety override:
        // Kalau kemiringan sudah miring berat, sistem tidak boleh turun ke aman.
        if (tiltResult.TiltCategory == "Miring Berat" && finalRiskScore < 65)
            finalRiskScore = 65;

        // Kalau ANN sudah membaca bahaya, skor akhir minimal tetap tinggi.
        if (annResult.BaseStatus == "BAHAYA" && finalRiskScore < 70)
            finalRiskScore = 70;

        finalRiskScore = Math.Clamp(finalRiskScore, 0, 100);

        string finalStatus = ConvertScoreToStatus(finalRiskScore);
        string finalRiskLevel = ConvertStatusToRiskLevel(finalStatus);
        bool needEvacuation = finalStatus == "BAHAYA";

        double annContribution = annResult.BaseRiskScore;
        double tiltContribution = tiltResult.RiskAddition;
        double totalContribution = annContribution + tiltContribution;

        double annContributionPercentage = totalContribution <= 0
            ? 0
            : annContribution / totalContribution * 100.0;

        double tiltContributionPercentage = totalContribution <= 0
            ? 0
            : tiltContribution / totalContribution * 100.0;

        string publicInstruction = BuildPublicInstruction(finalStatus);
        string staffAction = BuildStaffAction(finalStatus);
        string technicianAction = BuildTechnicianAction(finalStatus, tiltResult);
        string finalExplanation = BuildFinalExplanation(annResult, tiltResult, finalRiskScore, finalStatus);

        return new HybridDecisionResult
        {
            FloorName = floorName,

            AccelX = Math.Round(accelX, 4),
            AccelY = Math.Round(accelY, 4),
            AccelZ = Math.Round(accelZ, 4),
            Strain = Math.Round(strain, 4),
            Temperature = Math.Round(temperature, 2),
            TiltDegree = Math.Round(tiltDegree, 3),

            AnnBaseStatus = annResult.BaseStatus,
            AnnBaseRiskScore = annResult.BaseRiskScore,
            AnnConfidence = annResult.Confidence,

            SafeProbability = annResult.SafeProbability,
            WarningProbability = annResult.WarningProbability,
            DangerProbability = annResult.DangerProbability,

            TiltCategory = tiltResult.TiltCategory,
            TiltRiskAddition = tiltResult.RiskAddition,
            TiltMembershipText = tiltResult.MembershipText,

            FinalStatus = finalStatus,
            FinalRiskLevel = finalRiskLevel,
            FinalRiskScore = Math.Round(finalRiskScore, 2),
            NeedEvacuation = needEvacuation,

            AnnContributionPercentage = Math.Round(annContributionPercentage, 2),
            TiltContributionPercentage = Math.Round(tiltContributionPercentage, 2),

            PublicInstruction = publicInstruction,
            StaffAction = staffAction,
            TechnicianAction = technicianAction,

            AnnExplanation = annResult.Explanation,
            TiltExplanation = tiltResult.Explanation,
            FinalExplanation = finalExplanation,

            FieldNote = fieldNote,
            UpdatedAt = DateTime.Now
        };
    }

    public async Task<AnnModelInfo> GetAnnModelInfoAsync()
    {
        return await annPredictionService.GetModelInfoAsync();
    }

    private static string ConvertScoreToStatus(double score)
    {
        if (score <= 30)
            return "AMAN";

        if (score <= 60)
            return "WASPADA";

        return "BAHAYA";
    }

    private static string ConvertStatusToRiskLevel(string status)
    {
        return status switch
        {
            "AMAN" => "Rendah",
            "WASPADA" => "Sedang",
            "BAHAYA" => "Tinggi",
            _ => "Tidak diketahui"
        };
    }

    private static string BuildPublicInstruction(string finalStatus)
    {
        if (finalStatus == "AMAN")
        {
            return
                "AKSI UTAMA:\n" +
                "TETAP TENANG DAN LANJUTKAN AKTIVITAS SECARA NORMAL.\n\n" +
                "Status bangunan berada pada kategori AMAN. Penghuni tetap dapat berada di dalam bangunan, tetapi tetap perlu memantau pembaruan status dari sistem.\n\n" +
                "Alur tindakan penghuni:\n" +
                "1. Tetap tenang dan pantau informasi terbaru dari dashboard.\n" +
                "2. Jangan memasuki area yang diberi tanda pembatas.\n" +
                "3. Laporkan retakan baru, suara struktur tidak normal, bau gas, percikan listrik, atau kerusakan visual kepada staff.\n" +
                "4. Kenali jalur evakuasi dan titik kumpul terdekat.\n" +
                "5. Tetap ikuti arahan petugas apabila status berubah.";
        }

        if (finalStatus == "WASPADA")
        {
            return
                "AKSI UTAMA:\n" +
                "HINDARI LANTAI ATAU AREA RAWAN YANG DITANDAI SISTEM.\n\n" +
                "Status bangunan berada pada kategori WASPADA. Sistem mendeteksi adanya peningkatan risiko, sehingga penghuni perlu meningkatkan kewaspadaan.\n\n" +
                "Alur tindakan penghuni:\n" +
                "1. Tetap tenang dan jangan panik.\n" +
                "2. Hindari lantai atau area rawan yang muncul pada dashboard.\n" +
                "3. Siapkan barang penting seperlunya, jangan membawa barang berat.\n" +
                "4. Ikuti instruksi staff atau petugas lantai.\n" +
                "5. Jangan menggunakan lift apabila ada instruksi evakuasi.\n" +
                "6. Jauhi area retakan, kaca besar, plafon rusak, rak tinggi, dan area yang berpotensi runtuh.\n" +
                "7. Bersiap menuju tangga darurat jika status meningkat menjadi BAHAYA.";
        }

        return
            "AKSI UTAMA:\n" +
            "EVAKUASI SEKARANG MELALUI JALUR AMAN.\n\n" +
            "Status bangunan berada pada kategori BAHAYA. Sistem mendeteksi indikasi risiko struktural tinggi. Penghuni harus segera mengikuti prosedur evakuasi.\n\n" +
            "Alur evakuasi penghuni:\n" +
            "1. Tetap tenang dan ikuti arahan petugas.\n" +
            "2. Lindungi kepala dari benda jatuh.\n" +
            "3. Bergerak menuju tangga darurat terdekat.\n" +
            "4. Jangan menggunakan lift.\n" +
            "5. Jangan berlari, jangan mendorong, dan jangan kembali mengambil barang.\n" +
            "6. Bantu penghuni lain jika aman dilakukan.\n" +
            "7. Bergerak menuju titik kumpul.\n" +
            "8. Jangan masuk kembali ke gedung sebelum ada pernyataan aman dari staff dan teknisi.";
    }

    private static string BuildStaffAction(string finalStatus)
    {
        if (finalStatus == "AMAN")
        {
            return
                "AKSI STAFF:\n" +
                "LANJUTKAN PEMANTAUAN DAN DOKUMENTASIKAN KONDISI NORMAL.\n\n" +
                "Tindakan staff:\n" +
                "1. Pantau dashboard secara berkala.\n" +
                "2. Simpan status AMAN sebagai data baseline.\n" +
                "3. Pastikan jalur evakuasi dan tangga darurat tidak terhalang.\n" +
                "4. Pastikan titik kumpul tetap dapat diakses.\n" +
                "5. Informasikan kepada penghuni bahwa kondisi aman tetapi tetap dipantau.\n" +
                "6. Teruskan laporan kerusakan visual dari penghuni kepada teknisi.";
        }

        if (finalStatus == "WASPADA")
        {
            return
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
        }

        return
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
    }

    private static string BuildTechnicianAction(string finalStatus, TiltCorrectionResult tiltResult)
    {
        string baseAction;

        if (finalStatus == "AMAN")
        {
            baseAction =
                "AKSI TEKNISI:\n" +
                "SIMPAN DATA BASELINE DAN LANJUTKAN PEMANTAUAN.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Simpan nilai sensor sebagai data kondisi normal.\n" +
                "2. Pastikan sensor tetap aktif dan stabil.\n" +
                "3. Periksa kondisi pemasangan sensor secara berkala.\n" +
                "4. Dokumentasikan kondisi struktur yang masih aman.\n" +
                "5. Gunakan data ini sebagai pembanding jika terjadi perubahan status.";
        }
        else if (finalStatus == "WASPADA")
        {
            baseAction =
                "AKSI TEKNISI:\n" +
                "LAKUKAN INSPEKSI LAPANGAN DAN VALIDASI SENSOR.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Validasi ulang nilai sensor pada lantai rawan.\n" +
                "2. Periksa elemen struktur di sekitar titik sensor.\n" +
                "3. Periksa apakah nilai akselerasi, strain, suhu, atau kemiringan meningkat dari baseline.\n" +
                "4. Dokumentasikan perubahan struktur atau getaran abnormal.\n" +
                "5. Perbarui catatan teknisi di dashboard.\n" +
                "6. Rekomendasikan pembatasan area jika terdapat indikasi risiko visual.\n" +
                "7. Laporkan hasil inspeksi kepada staff.";
        }
        else
        {
            baseAction =
                "AKSI TEKNISI:\n" +
                "PERIKSA STRUKTUR UTAMA DAN REKOMENDASIKAN PEMBATASAN AKSES.\n\n" +
                "Tindakan teknisi:\n" +
                "1. Segera periksa lantai yang berstatus BAHAYA.\n" +
                "2. Validasi data akselerasi, strain, suhu, dan kemiringan.\n" +
                "3. Periksa kolom, balok, sambungan utama, dan area retakan/kerusakan visual.\n" +
                "4. Dokumentasikan bukti visual dan nilai pengukuran ulang.\n" +
                "5. Rekomendasikan penutupan area jika ditemukan indikasi bahaya.\n" +
                "6. Koordinasikan hasil inspeksi dengan staff.\n" +
                "7. Jangan izinkan akses kembali sebelum area dinilai aman.\n" +
                "8. Update status bangunan setelah inspeksi selesai.";
        }

        return baseAction + "\n\n" + tiltResult.TechnicianAction;
    }

    private static string BuildFinalExplanation(
        AnnPredictionResult annResult,
        TiltCorrectionResult tiltResult,
        double finalRiskScore,
        string finalStatus)
    {
        return
            "PENJELASAN HYBRID ANN + FUZZY:\n\n" +
            $"1. ANN membaca pola sensor akselerasi, strain, dan suhu, lalu menghasilkan status dasar {annResult.BaseStatus} dengan risk score {annResult.BaseRiskScore:0.00}.\n" +
            $"2. Probabilitas ANN: {annResult.ProbabilityText}.\n" +
            $"3. Confidence prediksi ANN sebesar {annResult.Confidence:0.00}%.\n" +
            $"4. Parameter kemiringan diproses menggunakan fuzzy correction karena data kemiringan tidak tersedia di dataset ANN.\n" +
            $"5. Kemiringan masuk kategori {tiltResult.TiltCategory} dengan tambahan risiko +{tiltResult.RiskAddition:0.00}.\n" +
            $"6. Risk score akhir menjadi {finalRiskScore:0.00}, sehingga status akhir sistem adalah {finalStatus}.\n\n" +
            $"Alasan ANN: {annResult.Explanation}\n\n" +
            $"Alasan koreksi kemiringan: {tiltResult.Explanation}";
    }
}

public class HybridDecisionResult
{
    public string FloorName { get; set; } = "";

    public double AccelX { get; set; }
    public double AccelY { get; set; }
    public double AccelZ { get; set; }

    public double Strain { get; set; }
    public double Temperature { get; set; }
    public double TiltDegree { get; set; }

    public string AnnBaseStatus { get; set; } = "";
    public double AnnBaseRiskScore { get; set; }
    public double AnnConfidence { get; set; }

    public double SafeProbability { get; set; }
    public double WarningProbability { get; set; }
    public double DangerProbability { get; set; }

    public string TiltCategory { get; set; } = "";
    public double TiltRiskAddition { get; set; }
    public string TiltMembershipText { get; set; } = "";

    public string FinalStatus { get; set; } = "";
    public string FinalRiskLevel { get; set; } = "";
    public double FinalRiskScore { get; set; }

    public bool NeedEvacuation { get; set; }

    public double AnnContributionPercentage { get; set; }
    public double TiltContributionPercentage { get; set; }

    public string PublicInstruction { get; set; } = "";
    public string StaffAction { get; set; } = "";
    public string TechnicianAction { get; set; } = "";

    public string AnnExplanation { get; set; } = "";
    public string TiltExplanation { get; set; } = "";
    public string FinalExplanation { get; set; } = "";

    public string FieldNote { get; set; } = "";
    public DateTime UpdatedAt { get; set; }

    public string SensorText =>
        $"Accel X: {AccelX:0.000} m/s² | " +
        $"Accel Y: {AccelY:0.000} m/s² | " +
        $"Accel Z: {AccelZ:0.000} m/s² | " +
        $"Strain: {Strain:0.000} με | " +
        $"Temp: {Temperature:0.00} °C | " +
        $"Tilt: {TiltDegree:0.000}°";

    public string AnnText =>
        $"ANN Base: {AnnBaseStatus} | " +
        $"Risk Score ANN: {AnnBaseRiskScore:0.00} | " +
        $"Confidence: {AnnConfidence:0.00}%";

    public string ProbabilityText =>
        $"AMAN: {SafeProbability:0.00}% | " +
        $"WASPADA: {WarningProbability:0.00}% | " +
        $"BAHAYA: {DangerProbability:0.00}%";

    public string TiltText =>
        $"Tilt Category: {TiltCategory} | " +
        $"Tilt Correction: +{TiltRiskAddition:0.00} | " +
        $"{TiltMembershipText}";

    public string FinalStatusText =>
        $"Final Status: {FinalStatus} | " +
        $"Final Risk Score: {FinalRiskScore:0.00} | " +
        $"Risk Level: {FinalRiskLevel}";

    public string HybridContributionText =>
        $"Kontribusi keputusan: ANN {AnnContributionPercentage:0.00}% | " +
        $"Fuzzy Tilt {TiltContributionPercentage:0.00}%";
}