namespace PROJEKALPROGDRAFT.Models;

public class FuzzyResult
{
    public double RiskScore { get; set; }

    public string Status { get; set; } = "AMAN";

    public string RiskLevel { get; set; } = "Rendah";

    public bool NeedEvacuation { get; set; }

    public string PublicInstruction { get; set; } = "";

    public string TechnicianAction { get; set; } = "";

    public string VibrationCategory { get; set; } = "";

    public string TiltCategory { get; set; } = "";

    public string CrackCategory { get; set; } = "";

    public double SafeStrength { get; set; }

    public double WarningStrength { get; set; }

    public double DangerStrength { get; set; }

    public List<string> ActiveRules { get; set; } = new();
}