namespace PROJEKALPROGDRAFT.Models;

public class XaiContributionResult
{
    public double VibrationContributionScore { get; set; }

    public double TiltContributionScore { get; set; }

    public double CrackContributionScore { get; set; }

    public double VibrationPercentage { get; set; }

    public double TiltPercentage { get; set; }

    public double CrackPercentage { get; set; }

    public string DominantFactor { get; set; } = "";

    public string ExplanationText { get; set; } = "";
}