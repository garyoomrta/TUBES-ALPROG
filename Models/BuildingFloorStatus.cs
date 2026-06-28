using SQLite;

namespace PROJEKALPROGDRAFT.Models;

public class BuildingFloorStatus
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string FloorName { get; set; } = "";

    // =====================================================
    // DATA SENSOR BARU UNTUK HYBRID ANN + FUZZY
    // =====================================================
    // ANN memakai:
    // AccelX, AccelY, AccelZ, Strain, Temperature
    //
    // Fuzzy correction memakai:
    // TiltDegree
    // =====================================================

    public double AccelX { get; set; }
    public double AccelY { get; set; }
    public double AccelZ { get; set; }

    public double Strain { get; set; }
    public double Temperature { get; set; }

    public double TiltDegree { get; set; }

    // =====================================================
    // DATA LAMA / KOMPATIBILITAS
    // =====================================================
    // Ini tetap disimpan supaya kode lama tidak langsung rusak.
    // VibrationG bisa dianggap sebagai representasi besar getaran.
    // CrackWidthMm tetap ada jika nanti ingin dikembangkan lagi.
    // =====================================================

    public double VibrationG { get; set; }
    public double CrackWidthMm { get; set; }

    // =====================================================
    // HASIL ANN
    // =====================================================

    public string AnnBaseStatus { get; set; } = "";
    public double AnnBaseRiskScore { get; set; }
    public double AnnConfidence { get; set; }

    public double SafeProbability { get; set; }
    public double WarningProbability { get; set; }
    public double DangerProbability { get; set; }

    public string AnnExplanation { get; set; } = "";

    // =====================================================
    // HASIL FUZZY TILT CORRECTION
    // =====================================================

    public string TiltCategory { get; set; } = "";
    public double TiltRiskAddition { get; set; }
    public string TiltMembershipText { get; set; } = "";
    public string TiltExplanation { get; set; } = "";

    // =====================================================
    // HASIL AKHIR HYBRID
    // =====================================================

    public double FinalRiskScore { get; set; }
    public string FinalStatus { get; set; } = "";
    public string FinalRiskLevel { get; set; } = "";

    public double AnnContributionPercentage { get; set; }
    public double TiltContributionPercentage { get; set; }

    public string FinalExplanation { get; set; } = "";

    // =====================================================
    // FIELD UMUM YANG DIPAKAI DASHBOARD
    // =====================================================
    // Status, RiskScore, RiskLevel tetap dipakai supaya DashboardPage
    // tidak perlu terlalu banyak diubah dari struktur sebelumnya.
    // Nilainya nanti diisi dari hasil final hybrid.
    // =====================================================

    public double RiskScore { get; set; }
    public double StructuralScore { get; set; }

    public string Status { get; set; } = "";
    public string RiskLevel { get; set; } = "";

    public bool NeedEvacuation { get; set; }

    public string PublicInstruction { get; set; } = "";
    public string StaffAction { get; set; } = "";
    public string TechnicianAction { get; set; } = "";

    public string FieldNote { get; set; } = "";

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // =====================================================
    // FIELD LAMA FUZZY + XAI
    // =====================================================
    // Tetap disimpan agar tidak bentrok dengan kode sebelumnya.
    // Nanti sebagian field ini bisa dipakai sebagai tampilan tambahan.
    // =====================================================

    public string VibrationCategory { get; set; } = "";
    public string CrackCategory { get; set; } = "";

    public double SafeStrength { get; set; }
    public double WarningStrength { get; set; }
    public double DangerStrength { get; set; }

    public double VibrationContributionScore { get; set; }
    public double TiltContributionScore { get; set; }
    public double CrackContributionScore { get; set; }

    public double VibrationPercentage { get; set; }
    public double TiltPercentage { get; set; }
    public double CrackPercentage { get; set; }

    public string DominantFactor { get; set; } = "";
    public string XaiExplanationText { get; set; } = "";
    public string ActiveRulesText { get; set; } = "";

    // =====================================================
    // PROPERTY BANTU UNTUK DISPLAY
    // =====================================================

    [Ignore]
    public string SensorDisplayText =>
        $"Accel X: {AccelX:0.000} m/s² | " +
        $"Accel Y: {AccelY:0.000} m/s² | " +
        $"Accel Z: {AccelZ:0.000} m/s² | " +
        $"Strain: {Strain:0.000} με | " +
        $"Temp: {Temperature:0.00} °C | " +
        $"Tilt: {TiltDegree:0.000}°";

    [Ignore]
    public string AnnDisplayText =>
        $"ANN Base: {AnnBaseStatus} | " +
        $"Risk Score ANN: {AnnBaseRiskScore:0.00} | " +
        $"Confidence: {AnnConfidence:0.00}%";

    [Ignore]
    public string ProbabilityDisplayText =>
        $"AMAN: {SafeProbability:0.00}% | " +
        $"WASPADA: {WarningProbability:0.00}% | " +
        $"BAHAYA: {DangerProbability:0.00}%";

    [Ignore]
    public string TiltDisplayText =>
        $"Tilt Category: {TiltCategory} | " +
        $"Tilt Correction: +{TiltRiskAddition:0.00} | " +
        $"{TiltMembershipText}";

    [Ignore]
    public string FinalStatusDisplayText =>
        $"Final Status: {FinalStatus} | " +
        $"Final Risk Score: {FinalRiskScore:0.00} | " +
        $"Risk Level: {FinalRiskLevel}";

    [Ignore]
    public string HybridContributionDisplayText =>
        $"Kontribusi keputusan: ANN {AnnContributionPercentage:0.00}% | " +
        $"Fuzzy Tilt {TiltContributionPercentage:0.00}%";
}