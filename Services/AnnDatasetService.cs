using System.Globalization;
using Microsoft.Maui.Storage;

namespace PROJEKALPROGDRAFT.Services;

public class AnnDatasetService
{
    private const string DatasetFileName = "building_health_monitoring_dataset.csv";

    public async Task<AnnPreparedDataset> LoadPreparedDatasetAsync()
    {
        List<AnnDatasetRow> rows = await LoadRawDatasetAsync();

        if (rows.Count == 0)
            throw new Exception("Dataset ANN kosong atau tidak ada data valid yang berhasil dibaca.");

        AnnFeatureScaler scaler = AnnFeatureScaler.Create(rows);

        List<AnnTrainingSample> samples = rows
            .Select(row => new AnnTrainingSample
            {
                RawData = row,
                Inputs = scaler.Transform(row),
                Target = CreateOneHotTarget(row.ConditionLabel),
                Label = row.ConditionLabel,
                LabelText = ConvertLabelToText(row.ConditionLabel)
            })
            .ToList();

        Random random = new Random(42);

        List<AnnTrainingSample> shuffledSamples = samples
            .OrderBy(_ => random.Next())
            .ToList();

        int trainCount = (int)(shuffledSamples.Count * 0.8);

        List<AnnTrainingSample> trainingSamples = shuffledSamples
            .Take(trainCount)
            .ToList();

        List<AnnTrainingSample> testingSamples = shuffledSamples
            .Skip(trainCount)
            .ToList();

        return new AnnPreparedDataset
        {
            AllRows = rows,
            AllSamples = samples,
            TrainingSamples = trainingSamples,
            TestingSamples = testingSamples,
            Scaler = scaler,
            Summary = BuildSummary(rows, trainingSamples, testingSamples)
        };
    }

    public async Task<List<AnnDatasetRow>> LoadRawDatasetAsync()
    {
        var rows = new List<AnnDatasetRow>();

        using Stream stream = await FileSystem.OpenAppPackageFileAsync(DatasetFileName);
        using StreamReader reader = new StreamReader(stream);

        string? header = await reader.ReadLineAsync();

        if (string.IsNullOrWhiteSpace(header))
            throw new Exception("Header dataset tidak ditemukan.");

        int lineNumber = 1;

        while (!reader.EndOfStream)
        {
            lineNumber++;

            string? line = await reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split(',');

            if (parts.Length < 7)
                continue;

            DateTime timestamp = DateTime.MinValue;
            double accelX = 0;
            double accelY = 0;
            double accelZ = 0;
            double strain = 0;
            double temp = 0;
            int label = -1;

            bool valid =
                TryParseDateTime(parts[0], out timestamp) &&
                TryParseDouble(parts[1], out accelX) &&
                TryParseDouble(parts[2], out accelY) &&
                TryParseDouble(parts[3], out accelZ) &&
                TryParseDouble(parts[4], out strain) &&
                TryParseDouble(parts[5], out temp) &&
                TryParseInt(parts[6], out label);

            if (!valid)
                continue;

            if (label < 0 || label > 2)
                continue;

            rows.Add(new AnnDatasetRow
            {
                Timestamp = timestamp,
                AccelX = accelX,
                AccelY = accelY,
                AccelZ = accelZ,
                Strain = strain,
                Temperature = temp,
                ConditionLabel = label,
                ConditionText = ConvertLabelToText(label)
            });
        }

        return rows;
    }

    private static AnnDatasetSummary BuildSummary(
        List<AnnDatasetRow> rows,
        List<AnnTrainingSample> trainingSamples,
        List<AnnTrainingSample> testingSamples)
    {
        int safeCount = rows.Count(x => x.ConditionLabel == 0);
        int warningCount = rows.Count(x => x.ConditionLabel == 1);
        int dangerCount = rows.Count(x => x.ConditionLabel == 2);

        return new AnnDatasetSummary
        {
            TotalRows = rows.Count,
            TrainingRows = trainingSamples.Count,
            TestingRows = testingSamples.Count,
            SafeRows = safeCount,
            WarningRows = warningCount,
            DangerRows = dangerCount,
            SummaryText =
                $"Dataset ANN berhasil dibaca.\n" +
                $"Total data valid: {rows.Count}\n" +
                $"Data training: {trainingSamples.Count}\n" +
                $"Data testing: {testingSamples.Count}\n" +
                $"AMAN: {safeCount}\n" +
                $"WASPADA: {warningCount}\n" +
                $"BAHAYA: {dangerCount}"
        };
    }

    private static bool TryParseDateTime(string text, out DateTime value)
    {
        text = text.Trim();

        return DateTime.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out value
        );
    }

    private static bool TryParseDouble(string text, out double value)
    {
        value = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        text = text.Trim();

        if (string.Equals(text, "nan", StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.Equals(text, "null", StringComparison.OrdinalIgnoreCase))
            return false;

        return double.TryParse(
            text,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out value
        );
    }

    private static bool TryParseInt(string text, out int value)
    {
        value = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        text = text.Trim();

        return int.TryParse(
            text,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out value
        );
    }

    public static string ConvertLabelToText(int label)
    {
        return label switch
        {
            0 => "AMAN",
            1 => "WASPADA",
            2 => "BAHAYA",
            _ => "TIDAK DIKETAHUI"
        };
    }

    private static double[] CreateOneHotTarget(int label)
    {
        return label switch
        {
            0 => new double[] { 1, 0, 0 },
            1 => new double[] { 0, 1, 0 },
            2 => new double[] { 0, 0, 1 },
            _ => new double[] { 0, 0, 0 }
        };
    }
}

public class AnnDatasetRow
{
    public DateTime Timestamp { get; set; }

    public double AccelX { get; set; }
    public double AccelY { get; set; }
    public double AccelZ { get; set; }

    public double Strain { get; set; }
    public double Temperature { get; set; }

    public int ConditionLabel { get; set; }
    public string ConditionText { get; set; } = "";
}

public class AnnTrainingSample
{
    public AnnDatasetRow RawData { get; set; } = new AnnDatasetRow();

    public double[] Inputs { get; set; } = Array.Empty<double>();

    public double[] Target { get; set; } = Array.Empty<double>();

    public int Label { get; set; }
    public string LabelText { get; set; } = "";
}

public class AnnPreparedDataset
{
    public List<AnnDatasetRow> AllRows { get; set; } = new();
    public List<AnnTrainingSample> AllSamples { get; set; } = new();
    public List<AnnTrainingSample> TrainingSamples { get; set; } = new();
    public List<AnnTrainingSample> TestingSamples { get; set; } = new();

    public AnnFeatureScaler Scaler { get; set; } = new AnnFeatureScaler();

    public AnnDatasetSummary Summary { get; set; } = new AnnDatasetSummary();
}

public class AnnDatasetSummary
{
    public int TotalRows { get; set; }
    public int TrainingRows { get; set; }
    public int TestingRows { get; set; }

    public int SafeRows { get; set; }
    public int WarningRows { get; set; }
    public int DangerRows { get; set; }

    public string SummaryText { get; set; } = "";
}

public class AnnFeatureScaler
{
    public double AccelXMin { get; set; }
    public double AccelXMax { get; set; }

    public double AccelYMin { get; set; }
    public double AccelYMax { get; set; }

    public double AccelZMin { get; set; }
    public double AccelZMax { get; set; }

    public double StrainMin { get; set; }
    public double StrainMax { get; set; }

    public double TempMin { get; set; }
    public double TempMax { get; set; }

    public static AnnFeatureScaler Create(List<AnnDatasetRow> rows)
    {
        return new AnnFeatureScaler
        {
            AccelXMin = rows.Min(x => x.AccelX),
            AccelXMax = rows.Max(x => x.AccelX),

            AccelYMin = rows.Min(x => x.AccelY),
            AccelYMax = rows.Max(x => x.AccelY),

            AccelZMin = rows.Min(x => x.AccelZ),
            AccelZMax = rows.Max(x => x.AccelZ),

            StrainMin = rows.Min(x => x.Strain),
            StrainMax = rows.Max(x => x.Strain),

            TempMin = rows.Min(x => x.Temperature),
            TempMax = rows.Max(x => x.Temperature)
        };
    }

    public double[] Transform(AnnDatasetRow row)
    {
        return new double[]
        {
            Normalize(row.AccelX, AccelXMin, AccelXMax),
            Normalize(row.AccelY, AccelYMin, AccelYMax),
            Normalize(row.AccelZ, AccelZMin, AccelZMax),
            Normalize(row.Strain, StrainMin, StrainMax),
            Normalize(row.Temperature, TempMin, TempMax)
        };
    }

    public double[] Transform(
        double accelX,
        double accelY,
        double accelZ,
        double strain,
        double temperature)
    {
        return new double[]
        {
            Normalize(accelX, AccelXMin, AccelXMax),
            Normalize(accelY, AccelYMin, AccelYMax),
            Normalize(accelZ, AccelZMin, AccelZMax),
            Normalize(strain, StrainMin, StrainMax),
            Normalize(temperature, TempMin, TempMax)
        };
    }

    private static double Normalize(double value, double min, double max)
    {
        if (Math.Abs(max - min) < 0.0000001)
            return 0;

        double result = (value - min) / (max - min);

        return Math.Clamp(result, 0, 1);
    }
}