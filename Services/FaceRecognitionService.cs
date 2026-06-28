using FaceAiSharp;
using FaceAiSharp.Extensions;
using SixLabors.ImageSharp.PixelFormats;
using ImageSharpImage = SixLabors.ImageSharp.Image;

namespace PROJEKALPROGDRAFT.Services;

public class FaceRecognitionService
{
    private readonly IFaceDetector detector;
    private readonly IFaceEmbeddingsGenerator recognizer;

    public const float MatchThreshold = 0.42f;

    public FaceRecognitionService()
    {
        detector = FaceAiSharpBundleFactory.CreateFaceDetectorWithLandmarks();
        recognizer = FaceAiSharpBundleFactory.CreateFaceEmbeddingsGenerator();
    }

    public float[] GenerateEmbeddingFromFile(string imagePath)
    {
        byte[] bytes = File.ReadAllBytes(imagePath);
        return GenerateEmbeddingFromBytes(bytes);
    }

    public float[] GenerateEmbeddingFromBytes(byte[] imageBytes)
    {
        using SixLabors.ImageSharp.Image<Rgb24> image = ImageSharpImage.Load<Rgb24>(imageBytes);

        var faces = detector.DetectFaces(image);

        if (faces.Count == 0)
            throw new InvalidOperationException("Tidak ada wajah yang terdeteksi.");

        if (faces.Count > 1)
            throw new InvalidOperationException("Terdeteksi lebih dari satu wajah. Gunakan gambar dengan satu wajah saja.");

        var face = faces.First();

        if (face.Landmarks == null)
            throw new InvalidOperationException("Landmark wajah tidak terdeteksi.");

        using SixLabors.ImageSharp.Image<Rgb24> alignedImage = image.Clone();

        recognizer.AlignFaceUsingLandmarks(alignedImage, face.Landmarks);

        var embedding = recognizer.GenerateEmbedding(alignedImage);

        return embedding.ToArray();
    }

    public float CalculateSimilarity(float[] first, float[] second)
    {
        if (first.Length != second.Length)
            return 0;

        float dot = 0;

        for (int i = 0; i < first.Length; i++)
        {
            dot += first[i] * second[i];
        }

        return dot;
    }

    public bool IsMatch(float similarity)
    {
        return similarity >= MatchThreshold;
    }
}
