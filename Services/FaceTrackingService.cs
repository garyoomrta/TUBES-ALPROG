using FaceAiSharp;
using SixLabors.ImageSharp.PixelFormats;
using ImageSharpImage = SixLabors.ImageSharp.Image;

namespace PROJEKALPROGDRAFT.Services;

public class FaceTrackingResult
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public double Confidence { get; set; }
}

public class FaceTrackingService
{
    private readonly dynamic detector;

    public FaceTrackingService()
    {
        detector = FaceAiSharpBundleFactory.CreateFaceDetectorWithLandmarks();
    }

    public FaceTrackingResult? DetectLargestFaceFromFile(string imagePath)
    {
        byte[] imageBytes = File.ReadAllBytes(imagePath);
        return DetectLargestFaceFromBytes(imageBytes);
    }

    public FaceTrackingResult? DetectLargestFaceFromBytes(byte[] imageBytes)
    {
        using SixLabors.ImageSharp.Image<Rgb24> image = ImageSharpImage.Load<Rgb24>(imageBytes);

        var faces = detector.DetectFaces(image);

        if (faces == null || faces.Count == 0)
            return null;

        dynamic? bestFace = null;
        double bestArea = 0;

        foreach (var face in faces)
        {
            double width = Convert.ToDouble(face.Box.Width);
            double height = Convert.ToDouble(face.Box.Height);
            double area = width * height;

            if (area > bestArea)
            {
                bestArea = area;
                bestFace = face;
            }
        }

        if (bestFace == null)
            return null;

        return new FaceTrackingResult
        {
            X = Convert.ToDouble(bestFace.Box.X),
            Y = Convert.ToDouble(bestFace.Box.Y),
            Width = Convert.ToDouble(bestFace.Box.Width),
            Height = Convert.ToDouble(bestFace.Box.Height),
            ImageWidth = image.Width,
            ImageHeight = image.Height,
            Confidence = Convert.ToDouble(bestFace.Confidence)
        };
    }
}
