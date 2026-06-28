using System.Globalization;

namespace PROJEKALPROGDRAFT.Services;

public class AnnPredictionService
{
    private readonly AnnDatasetService datasetService = new AnnDatasetService();

    private AnnPreparedDataset? preparedDataset;

    private bool isTrained = false;
    private readonly SemaphoreSlim trainingLock = new SemaphoreSlim(1, 1);

    private const int InputCount = 5;
    private const int HiddenCount = 8;
    private const int OutputCount = 3;

    private readonly Random random = new Random(42);

    private double[,] inputToHiddenWeights = new double[InputCount, HiddenCount];
    private double[] hiddenBias = new double[HiddenCount];

    private double[,] hiddenToOutputWeights = new double[HiddenCount, OutputCount];
    private double[] outputBias = new double[OutputCount];

    private double lastTestingAccuracy = 0;
    private string lastTrainingSummary = "";

    public async Task<AnnPredictionResult> PredictAsync(
        double accelX,
        double accelY,
        double accelZ,
        double strain,
        double temperature)
    {
        await TrainIfNeededAsync();

        if (preparedDataset == null)
            throw new Exception("Dataset ANN belum berhasil disiapkan.");

        double[] inputs = preparedDataset.Scaler.Transform(
            accelX,
            accelY,
            accelZ,
            strain,
            temperature
        );

        double[] probabilities = PredictProbabilities(inputs);

        int predictedLabel = GetMaxIndex(probabilities);
        string baseStatus = AnnDatasetService.ConvertLabelToText(predictedLabel);

        double safeProbability = probabilities[0];
        double warningProbability = probabilities[1];
        double dangerProbability = probabilities[2];

        double confidence = probabilities[predictedLabel];

        double baseRiskScore =
            safeProbability * 20 +
            warningProbability * 55 +
            dangerProbability * 85;

        string dominantReason = predictedLabel switch
        {
            0 => "Pola data sensor lebih dekat dengan kondisi AMAN.",
            1 => "Pola data sensor menunjukkan peningkatan risiko sehingga masuk kategori WASPADA.",
            2 => "Pola data sensor menunjukkan indikasi risiko tinggi sehingga masuk kategori BAHAYA.",
            _ => "Status tidak diketahui."
        };

        return new AnnPredictionResult
        {
            BaseStatus = baseStatus,
            BaseLabel = predictedLabel,
            BaseRiskScore = Math.Round(baseRiskScore, 2),
            Confidence = Math.Round(confidence * 100, 2),

            SafeProbability = Math.Round(safeProbability * 100, 2),
            WarningProbability = Math.Round(warningProbability * 100, 2),
            DangerProbability = Math.Round(dangerProbability * 100, 2),

            AccelX = accelX,
            AccelY = accelY,
            AccelZ = accelZ,
            Strain = strain,
            Temperature = temperature,

            TestingAccuracy = Math.Round(lastTestingAccuracy * 100, 2),
            TrainingSummary = lastTrainingSummary,

            Explanation =
                $"ANN memprediksi status dasar: {baseStatus} " +
                $"dengan confidence {confidence * 100:0.00}%. " +
                $"{dominantReason}"
        };
    }

    public async Task<AnnModelInfo> GetModelInfoAsync()
    {
        await TrainIfNeededAsync();

        return new AnnModelInfo
        {
            IsTrained = isTrained,
            TestingAccuracy = Math.Round(lastTestingAccuracy * 100, 2),
            TrainingSummary = lastTrainingSummary,
            Architecture =
                $"Arsitektur ANN: {InputCount}-{HiddenCount}-{OutputCount} " +
                $"(Input: Accel_X, Accel_Y, Accel_Z, Strain, Temperature; Output: AMAN, WASPADA, BAHAYA)"
        };
    }

    private async Task TrainIfNeededAsync()
    {
        if (isTrained)
            return;

        await trainingLock.WaitAsync();

        try
        {
            if (isTrained)
                return;

            preparedDataset = await datasetService.LoadPreparedDatasetAsync();

            InitializeWeights();

            TrainModel(preparedDataset);

            lastTestingAccuracy = EvaluateAccuracy(preparedDataset.TestingSamples);

            lastTrainingSummary =
                preparedDataset.Summary.SummaryText + "\n" +
                $"Akurasi testing ANN: {lastTestingAccuracy * 100:0.00}%\n" +
                $"Arsitektur: {InputCount}-{HiddenCount}-{OutputCount}\n" +
                "Metode training: feedforward neural network dengan backpropagation sederhana.";

            isTrained = true;
        }
        finally
        {
            trainingLock.Release();
        }
    }

    private void InitializeWeights()
    {
        for (int i = 0; i < InputCount; i++)
        {
            for (int h = 0; h < HiddenCount; h++)
            {
                inputToHiddenWeights[i, h] = RandomWeight();
            }
        }

        for (int h = 0; h < HiddenCount; h++)
        {
            hiddenBias[h] = RandomWeight();
        }

        for (int h = 0; h < HiddenCount; h++)
        {
            for (int o = 0; o < OutputCount; o++)
            {
                hiddenToOutputWeights[h, o] = RandomWeight();
            }
        }

        for (int o = 0; o < OutputCount; o++)
        {
            outputBias[o] = RandomWeight();
        }
    }

    private double RandomWeight()
    {
        return (random.NextDouble() * 2.0 - 1.0) * 0.5;
    }

    private void TrainModel(AnnPreparedDataset dataset)
    {
        int epochs = 700;
        double learningRate = 0.045;

        var classWeights = BuildClassWeights(dataset.TrainingSamples);

        for (int epoch = 0; epoch < epochs; epoch++)
        {
            foreach (AnnTrainingSample sample in dataset.TrainingSamples)
            {
                TrainSingleSample(sample, learningRate, classWeights);
            }

            // Learning rate dibuat sedikit turun supaya training lebih stabil.
            if ((epoch + 1) % 200 == 0)
            {
                learningRate *= 0.85;
            }
        }
    }

    private Dictionary<int, double> BuildClassWeights(List<AnnTrainingSample> samples)
    {
        int total = samples.Count;

        int safeCount = samples.Count(x => x.Label == 0);
        int warningCount = samples.Count(x => x.Label == 1);
        int dangerCount = samples.Count(x => x.Label == 2);

        return new Dictionary<int, double>
        {
            { 0, safeCount == 0 ? 1.0 : total / (3.0 * safeCount) },
            { 1, warningCount == 0 ? 1.0 : total / (3.0 * warningCount) },
            { 2, dangerCount == 0 ? 1.0 : total / (3.0 * dangerCount) }
        };
    }

    private void TrainSingleSample(
        AnnTrainingSample sample,
        double learningRate,
        Dictionary<int, double> classWeights)
    {
        double[] inputs = sample.Inputs;
        double[] target = sample.Target;

        ForwardPass(inputs, out double[] hiddenOutputs, out double[] outputProbabilities);

        double sampleWeight = classWeights.TryGetValue(sample.Label, out double weight)
            ? weight
            : 1.0;

        double[] outputErrors = new double[OutputCount];

        for (int o = 0; o < OutputCount; o++)
        {
            // Gradient softmax + cross entropy.
            outputErrors[o] = (outputProbabilities[o] - target[o]) * sampleWeight;
        }

        double[] hiddenErrors = new double[HiddenCount];

        for (int h = 0; h < HiddenCount; h++)
        {
            double errorSum = 0;

            for (int o = 0; o < OutputCount; o++)
            {
                errorSum += outputErrors[o] * hiddenToOutputWeights[h, o];
            }

            hiddenErrors[h] = errorSum * SigmoidDerivative(hiddenOutputs[h]);
        }

        for (int h = 0; h < HiddenCount; h++)
        {
            for (int o = 0; o < OutputCount; o++)
            {
                hiddenToOutputWeights[h, o] -= learningRate * outputErrors[o] * hiddenOutputs[h];
            }
        }

        for (int o = 0; o < OutputCount; o++)
        {
            outputBias[o] -= learningRate * outputErrors[o];
        }

        for (int i = 0; i < InputCount; i++)
        {
            for (int h = 0; h < HiddenCount; h++)
            {
                inputToHiddenWeights[i, h] -= learningRate * hiddenErrors[h] * inputs[i];
            }
        }

        for (int h = 0; h < HiddenCount; h++)
        {
            hiddenBias[h] -= learningRate * hiddenErrors[h];
        }
    }

    private double[] PredictProbabilities(double[] inputs)
    {
        ForwardPass(inputs, out _, out double[] outputProbabilities);
        return outputProbabilities;
    }

    private void ForwardPass(
        double[] inputs,
        out double[] hiddenOutputs,
        out double[] outputProbabilities)
    {
        hiddenOutputs = new double[HiddenCount];

        for (int h = 0; h < HiddenCount; h++)
        {
            double sum = hiddenBias[h];

            for (int i = 0; i < InputCount; i++)
            {
                sum += inputs[i] * inputToHiddenWeights[i, h];
            }

            hiddenOutputs[h] = Sigmoid(sum);
        }

        double[] outputLogits = new double[OutputCount];

        for (int o = 0; o < OutputCount; o++)
        {
            double sum = outputBias[o];

            for (int h = 0; h < HiddenCount; h++)
            {
                sum += hiddenOutputs[h] * hiddenToOutputWeights[h, o];
            }

            outputLogits[o] = sum;
        }

        outputProbabilities = Softmax(outputLogits);
    }

    private double EvaluateAccuracy(List<AnnTrainingSample> samples)
    {
        if (samples.Count == 0)
            return 0;

        int correct = 0;

        foreach (AnnTrainingSample sample in samples)
        {
            double[] probabilities = PredictProbabilities(sample.Inputs);

            int predictedLabel = GetMaxIndex(probabilities);

            if (predictedLabel == sample.Label)
                correct++;
        }

        return correct / (double)samples.Count;
    }

    private static double Sigmoid(double value)
    {
        if (value < -45.0)
            return 0.0;

        if (value > 45.0)
            return 1.0;

        return 1.0 / (1.0 + Math.Exp(-value));
    }

    private static double SigmoidDerivative(double sigmoidOutput)
    {
        return sigmoidOutput * (1.0 - sigmoidOutput);
    }

    private static double[] Softmax(double[] logits)
    {
        double max = logits.Max();

        double[] expValues = logits
            .Select(x => Math.Exp(x - max))
            .ToArray();

        double sum = expValues.Sum();

        if (sum <= 0)
            return new double[] { 1.0 / 3.0, 1.0 / 3.0, 1.0 / 3.0 };

        return expValues
            .Select(x => x / sum)
            .ToArray();
    }

    private static int GetMaxIndex(double[] values)
    {
        int maxIndex = 0;
        double maxValue = values[0];

        for (int i = 1; i < values.Length; i++)
        {
            if (values[i] > maxValue)
            {
                maxValue = values[i];
                maxIndex = i;
            }
        }

        return maxIndex;
    }
}

public class AnnPredictionResult
{
    public int BaseLabel { get; set; }
    public string BaseStatus { get; set; } = "";

    public double BaseRiskScore { get; set; }
    public double Confidence { get; set; }

    public double SafeProbability { get; set; }
    public double WarningProbability { get; set; }
    public double DangerProbability { get; set; }

    public double AccelX { get; set; }
    public double AccelY { get; set; }
    public double AccelZ { get; set; }
    public double Strain { get; set; }
    public double Temperature { get; set; }

    public double TestingAccuracy { get; set; }

    public string TrainingSummary { get; set; } = "";
    public string Explanation { get; set; } = "";

    public string ProbabilityText =>
        $"AMAN: {SafeProbability:0.00}% | WASPADA: {WarningProbability:0.00}% | BAHAYA: {DangerProbability:0.00}%";

    public string SensorText =>
        $"Accel X: {AccelX:0.000} m/s² | Accel Y: {AccelY:0.000} m/s² | Accel Z: {AccelZ:0.000} m/s² | " +
        $"Strain: {Strain:0.000} με | Temp: {Temperature:0.00} °C";
}

public class AnnModelInfo
{
    public bool IsTrained { get; set; }
    public double TestingAccuracy { get; set; }

    public string Architecture { get; set; } = "";
    public string TrainingSummary { get; set; } = "";
}