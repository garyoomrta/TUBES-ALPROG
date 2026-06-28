using PROJEKALPROGDRAFT.Models;

namespace PROJEKALPROGDRAFT.Services;

public class XaiExplanationService
{
    private readonly FuzzyLogicService fuzzyLogicService = new FuzzyLogicService();

    public XaiContributionResult Explain(FuzzyInputData input)
    {
        FuzzyResult originalResult = fuzzyLogicService.Evaluate(input);

        double originalScore = originalResult.RiskScore;

        // Nilai normal sebagai baseline.
        // Ini bukan nol mutlak, tapi nilai kondisi aman/normal.
        var baseline = new FuzzyInputData
        {
            FloorName = input.FloorName,
            VibrationG = 0.01,
            TiltDegree = 0.05,
            CrackWidthMm = 0.05,
            FieldNote = input.FieldNote
        };

        double scoreWithoutVibration = fuzzyLogicService.Evaluate(new FuzzyInputData
        {
            FloorName = input.FloorName,
            VibrationG = baseline.VibrationG,
            TiltDegree = input.TiltDegree,
            CrackWidthMm = input.CrackWidthMm,
            FieldNote = input.FieldNote
        }).RiskScore;

        double scoreWithoutTilt = fuzzyLogicService.Evaluate(new FuzzyInputData
        {
            FloorName = input.FloorName,
            VibrationG = input.VibrationG,
            TiltDegree = baseline.TiltDegree,
            CrackWidthMm = input.CrackWidthMm,
            FieldNote = input.FieldNote
        }).RiskScore;

        double scoreWithoutCrack = fuzzyLogicService.Evaluate(new FuzzyInputData
        {
            FloorName = input.FloorName,
            VibrationG = input.VibrationG,
            TiltDegree = input.TiltDegree,
            CrackWidthMm = baseline.CrackWidthMm,
            FieldNote = input.FieldNote
        }).RiskScore;

        double vibrationContribution = Math.Max(0, originalScore - scoreWithoutVibration);
        double tiltContribution = Math.Max(0, originalScore - scoreWithoutTilt);
        double crackContribution = Math.Max(0, originalScore - scoreWithoutCrack);

        double totalContribution =
            vibrationContribution +
            tiltContribution +
            crackContribution;

        double vibrationPercentage;
        double tiltPercentage;
        double crackPercentage;

        if (totalContribution <= 0)
        {
            vibrationPercentage = 0;
            tiltPercentage = 0;
            crackPercentage = 0;
        }
        else
        {
            vibrationPercentage = vibrationContribution / totalContribution * 100;
            tiltPercentage = tiltContribution / totalContribution * 100;
            crackPercentage = crackContribution / totalContribution * 100;
        }

        string dominantFactor = GetDominantFactor(
            vibrationPercentage,
            tiltPercentage,
            crackPercentage
        );

        string explanationText = BuildExplanationText(
            originalResult,
            vibrationPercentage,
            tiltPercentage,
            crackPercentage,
            dominantFactor
        );

        return new XaiContributionResult
        {
            VibrationContributionScore = Math.Round(vibrationContribution, 2),
            TiltContributionScore = Math.Round(tiltContribution, 2),
            CrackContributionScore = Math.Round(crackContribution, 2),
            VibrationPercentage = Math.Round(vibrationPercentage, 1),
            TiltPercentage = Math.Round(tiltPercentage, 1),
            CrackPercentage = Math.Round(crackPercentage, 1),
            DominantFactor = dominantFactor,
            ExplanationText = explanationText
        };
    }

    private static string GetDominantFactor(
        double vibrationPercentage,
        double tiltPercentage,
        double crackPercentage)
    {
        var factors = new List<(string Name, double Value)>
        {
            ("Getaran", vibrationPercentage),
            ("Kemiringan", tiltPercentage),
            ("Retakan", crackPercentage)
        };

        return factors
            .OrderByDescending(x => x.Value)
            .First()
            .Name;
    }

    private static string BuildExplanationText(
        FuzzyResult result,
        double vibrationPercentage,
        double tiltPercentage,
        double crackPercentage,
        string dominantFactor)
    {
        if (result.Status == "AMAN")
        {
            return
                $"Status bangunan berada pada kategori AMAN dengan skor risiko {result.RiskScore:0.00}. " +
                $"Parameter getaran, kemiringan, dan retakan masih berada pada tingkat yang relatif rendah. " +
                $"Kontribusi terbesar berasal dari {dominantFactor}, namun nilainya belum menunjukkan indikasi bahaya.";
        }

        if (result.Status == "WASPADA")
        {
            return
                $"Status bangunan berada pada kategori WASPADA dengan skor risiko {result.RiskScore:0.00}. " +
                $"Faktor yang paling memengaruhi hasil adalah {dominantFactor}. " +
                $"Kontribusi getaran sebesar {vibrationPercentage:0.0}%, kemiringan sebesar {tiltPercentage:0.0}%, " +
                $"dan retakan sebesar {crackPercentage:0.0}%. " +
                $"Kondisi ini memerlukan inspeksi teknisi dan pemantauan lanjutan.";
        }

        return
            $"Status bangunan berada pada kategori BAHAYA dengan skor risiko {result.RiskScore:0.00}. " +
            $"Faktor dominan yang menyebabkan peningkatan risiko adalah {dominantFactor}. " +
            $"Kontribusi getaran sebesar {vibrationPercentage:0.0}%, kemiringan sebesar {tiltPercentage:0.0}%, " +
            $"dan retakan sebesar {crackPercentage:0.0}%. " +
            $"Sistem merekomendasikan pembatasan akses dan evakuasi terarah.";
    }
}