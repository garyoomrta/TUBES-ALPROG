using Camera.MAUI;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PROJEKALPROGDRAFT.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PROJEKALPROGDRAFT;

public partial class CameraPage : ContentPage
{
    private readonly bool isRegistrationMode;

    private string currentUsername = "";
    private string currentPassword = "";
    private string currentRole = "PENGHUNI";

    private bool isCameraStarted = false;

    private IDispatcherTimer? faceTrackingTimer;
    private bool isTrackingBusy = false;

    private readonly FaceTrackingService faceTrackingService = new FaceTrackingService();
    private readonly FaceRecognitionService faceRecognitionService = new FaceRecognitionService();
    private readonly FaceDatabaseService databaseService = new FaceDatabaseService();

    private Rect? smoothFaceRect = null;
    private int missedFaceFrames = 0;

    private const double PreviewSize = 320;

    // Semakin besar = semakin cepat nempel ke posisi wajah.
    private const double TrackingLerpFactor = 0.93;

    // Semakin kecil = semakin cepat update. Jangan terlalu kecil biar kamera tidak berat.
    private const int TrackingIntervalMs = 120;

    // Semakin kecil = kotak lebih cepat hilang saat wajah tidak terdeteksi.
    private const int MaxMissedFramesBeforeHide = 2;

    public CameraPage(string username, string password, string role)
    {
        InitializeComponent();

        isRegistrationMode = true;

        currentUsername = username.Trim();
        currentPassword = password;
        currentRole = string.IsNullOrWhiteSpace(role) ? "PENGHUNI" : role.Trim();

        TitleLabel.Text = "DAFTARKAN WAJAH";
    }

    public CameraPage(string username, string role)
    {
        InitializeComponent();

        isRegistrationMode = false;

        currentUsername = username.Trim();
        currentRole = string.IsNullOrWhiteSpace(role) ? "PENGHUNI" : role.Trim();

        TitleLabel.Text = "VERIFIKASI WAJAH";
    }

    public CameraPage()
    {
        InitializeComponent();

        isRegistrationMode = true;
        TitleLabel.Text = "DAFTARKAN WAJAH";
    }

    private void CameraView_CamerasLoaded(object sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (cameraView.Cameras == null || cameraView.Cameras.Count == 0)
                {
                    await this.DisplayAlertAsync("Kamera Tidak Ditemukan", "Tidak ada kamera yang terdeteksi pada perangkat ini.", "OK");
                    BtnMulaiKenali.IsEnabled = false;
                    TrackingStatusLabel.Text = "KAMERA TIDAK DITEMUKAN";
                    return;
                }

                var frontCamera = cameraView.Cameras.FirstOrDefault(c => c.Position == CameraPosition.Front);
                cameraView.Camera = frontCamera ?? cameraView.Cameras.First();

                cameraView.MirroredImage = false;

                var result = await cameraView.StartCameraAsync();

                if (result == CameraResult.Success)
                {
                    isCameraStarted = true;
                    TrackingStatusLabel.Text = "MENUNGGU WAJAH...";
                    StartFaceTracking();
                    StartScanLineAnimation();
                }
                else
                {
                    await this.DisplayAlertAsync("Error Kamera", "Kamera gagal dibuka.", "OK");
                    BtnMulaiKenali.IsEnabled = false;
                    TrackingStatusLabel.Text = "KAMERA GAGAL DIBUKA";
                }
            }
            catch (Exception ex)
            {
                await this.DisplayAlertAsync("Error Kamera", $"Kamera gagal dibuka: {ex.Message}", "OK");
                BtnMulaiKenali.IsEnabled = false;
                TrackingStatusLabel.Text = "KAMERA ERROR";
            }
        });
    }

    private void StartFaceTracking()
    {
        StopFaceTracking();

        faceTrackingTimer = Dispatcher.CreateTimer();
        faceTrackingTimer.Interval = TimeSpan.FromMilliseconds(TrackingIntervalMs);

        faceTrackingTimer.Tick += async (s, e) =>
        {
            if (isTrackingBusy || !isCameraStarted)
                return;

            isTrackingBusy = true;

            try
            {
                await DetectAndMoveFaceBoxAsync();
            }
            catch
            {
                missedFaceFrames++;

                if (missedFaceFrames >= MaxMissedFramesBeforeHide)
                    HideFaceBox();
            }
            finally
            {
                isTrackingBusy = false;
            }
        };

        faceTrackingTimer.Start();
    }

    private async Task DetectAndMoveFaceBoxAsync()
    {
        string snapshotPath = Path.Combine(
            FileSystem.CacheDirectory,
            $"face_track_{Guid.NewGuid():N}.png"
        );

        FaceTrackingResult? detectionResult = null;

        try
        {
            bool saved = await cameraView.SaveSnapShot(Camera.MAUI.ImageFormat.PNG, snapshotPath);

            if (!saved || !File.Exists(snapshotPath))
            {
                missedFaceFrames++;

                if (missedFaceFrames >= MaxMissedFramesBeforeHide)
                    HideFaceBox();

                return;
            }

            detectionResult = await Task.Run(() =>
                faceTrackingService.DetectLargestFaceFromFile(snapshotPath)
            );
        }
        finally
        {
            try
            {
                if (File.Exists(snapshotPath))
                    File.Delete(snapshotPath);
            }
            catch
            {
            }
        }

        if (detectionResult == null)
        {
            missedFaceFrames++;

            if (missedFaceFrames >= MaxMissedFramesBeforeHide)
                HideFaceBox();

            return;
        }

        missedFaceFrames = 0;
        MoveFaceBox(detectionResult);
    }

    private void MoveFaceBox(FaceTrackingResult face)
    {
        double previewWidth = CameraSurface.Width > 0 ? CameraSurface.Width : PreviewSize;
        double previewHeight = CameraSurface.Height > 0 ? CameraSurface.Height : PreviewSize;

        if (face.ImageWidth <= 0 || face.ImageHeight <= 0)
        {
            HideFaceBox();
            return;
        }

        double scale = Math.Max(
            previewWidth / face.ImageWidth,
            previewHeight / face.ImageHeight
        );

        double displayedWidth = face.ImageWidth * scale;
        double displayedHeight = face.ImageHeight * scale;

        double offsetX = (previewWidth - displayedWidth) / 2;
        double offsetY = (previewHeight - displayedHeight) / 2;

        double rawX = face.X * scale + offsetX;
        double rawY = face.Y * scale + offsetY;
        double rawWidth = face.Width * scale;
        double rawHeight = face.Height * scale;

        /*
         * Persegi 1:1.
         * Ukuran memakai sisi terbesar dari wajah, lalu dikecilkan sedikit.
         * Kalau wajah dekat, box membesar.
         * Kalau wajah jauh, box mengecil.
         */
        double squareFactor = 0.76;
        double squareSize = Math.Max(rawWidth, rawHeight) * squareFactor;

        double centerX = rawX + rawWidth / 2;
        double centerY = rawY + rawHeight / 2;

        double targetX = centerX - squareSize / 2;
        double targetY = centerY - squareSize / 2;

        squareSize = Math.Clamp(squareSize, 36, Math.Min(previewWidth, previewHeight));

        targetX = Math.Clamp(targetX, 0, previewWidth - squareSize);
        targetY = Math.Clamp(targetY, 0, previewHeight - squareSize);

        Rect targetRect = new Rect(targetX, targetY, squareSize, squareSize);

        if (smoothFaceRect == null)
        {
            smoothFaceRect = targetRect;
        }
        else
        {
            Rect current = smoothFaceRect.Value;

            smoothFaceRect = new Rect(
                Lerp(current.X, targetRect.X, TrackingLerpFactor),
                Lerp(current.Y, targetRect.Y, TrackingLerpFactor),
                Lerp(current.Width, targetRect.Width, TrackingLerpFactor),
                Lerp(current.Height, targetRect.Height, TrackingLerpFactor)
            );
        }

        Rect finalRect = smoothFaceRect.Value;

        AbsoluteLayout.SetLayoutBounds(FaceBox, finalRect);

        FaceBox.IsVisible = true;
        ScanLine.IsVisible = true;

        TrackingStatusLabel.Text = "WAJAH TERDETEKSI";
        TrackingStatusLabel.TextColor = Color.FromArgb("#64F27A");
    }

    private double Lerp(double start, double end, double amount)
    {
        return start + (end - start) * amount;
    }

    private void HideFaceBox()
    {
        FaceBox.IsVisible = false;
        smoothFaceRect = null;

        TrackingStatusLabel.Text = "MENUNGGU WAJAH...";
        TrackingStatusLabel.TextColor = Color.FromArgb("#E8ECEF");
    }

    private async Task<byte[]> CaptureCurrentFaceBytesAsync()
    {
        string snapshotPath = Path.Combine(
            FileSystem.CacheDirectory,
            $"face_capture_{Guid.NewGuid():N}.png"
        );

        try
        {
            bool saved = await cameraView.SaveSnapShot(Camera.MAUI.ImageFormat.PNG, snapshotPath);

            if (!saved || !File.Exists(snapshotPath))
                throw new InvalidOperationException("Gagal mengambil gambar dari kamera.");

            return await File.ReadAllBytesAsync(snapshotPath);
        }
        finally
        {
            try
            {
                if (File.Exists(snapshotPath))
                    File.Delete(snapshotPath);
            }
            catch
            {
            }
        }
    }

    private async void StartScanLineAnimation()
    {
        ScanLine.IsVisible = true;

        while (isCameraStarted)
        {
            try
            {
                AbsoluteLayout.SetLayoutBounds(ScanLine, new Rect(40, 35, 240, 2));
                await ScanLine.TranslateTo(0, 245, 900, Easing.CubicInOut);
                await ScanLine.TranslateTo(0, 0, 900, Easing.CubicInOut);
            }
            catch
            {
                break;
            }
        }

        ScanLine.IsVisible = false;
    }

    private async void OnMulaiKenaliClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        BtnMulaiKenali.Text = "MEMINDAI WAJAH...";
        BtnMulaiKenali.IsEnabled = false;

        try
        {
            if (!FaceBox.IsVisible)
            {
                await this.DisplayAlertAsync("Wajah Belum Terdeteksi", "Arahkan wajah ke kamera sampai kotak hijau muncul.", "OK");

                BtnMulaiKenali.Text = "MULAI KENALI";
                BtnMulaiKenali.IsEnabled = true;
                return;
            }

            byte[] faceBytes = await CaptureCurrentFaceBytesAsync();

            float[] currentEmbedding = await Task.Run(() =>
                faceRecognitionService.GenerateEmbeddingFromBytes(faceBytes)
            );

            if (isRegistrationMode)
            {
                string uniqueImageKey = $"camera://{currentUsername}/{DateTime.Now:yyyyMMddHHmmssfff}";

                await databaseService.RegisterUserWithEmbeddingAsync(
                    currentUsername,
                    currentPassword,
                    currentRole,
                    currentEmbedding,
                    uniqueImageKey,
                    "Manual"
                );

                SuccessBox.IsVisible = true;
                SuccessLabel.Text = "AKUN DAN WAJAH TERDAFTAR!\nKAMU AKAN DIKEMBALIKAN KE HALAMAN DAFTAR";

                RegisterPage.FaceRegistrationCompleted = true;

                await Task.Delay(2200);
                await StopCameraSafely();
                await Navigation.PopModalAsync();
            }
            else
            {
                var verifyResult = await databaseService.VerifyFaceAsync(
                    currentUsername,
                    currentEmbedding
                );

                if (!verifyResult.IsMatch)
                {
                    await this.DisplayAlertAsync(
                        "Verifikasi Gagal",
                        $"Wajah tidak cocok dengan akun {currentUsername}.\nSimilarity: {verifyResult.BestSimilarity:0.000}",
                        "OK"
                    );

                    BtnMulaiKenali.Text = "COBA LAGI";
                    BtnMulaiKenali.IsEnabled = true;
                    return;
                }

                SuccessBox.IsVisible = true;
                SuccessLabel.Text = $"WAJAH COCOK!\nSIMILARITY: {verifyResult.BestSimilarity:0.000}\nMENYIAPKAN DASHBOARD...";

                await Task.Delay(2200);
                await StopCameraSafely();
                await Navigation.PushModalAsync(new DashboardPage(currentRole));
            }
        }
        catch (Exception ex)
        {
            await this.DisplayAlertAsync("Proses Gagal", ex.Message, "OK");

            BtnMulaiKenali.Text = "COBA LAGI";
            BtnMulaiKenali.IsEnabled = true;
        }
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();

        await StopCameraSafely();
    }

    private void StopFaceTracking()
    {
        faceTrackingTimer?.Stop();
        faceTrackingTimer = null;
        isTrackingBusy = false;

        FaceBox.IsVisible = false;
        ScanLine.IsVisible = false;
        smoothFaceRect = null;
        missedFaceFrames = 0;
    }

    private async Task StopCameraSafely()
    {
        try
        {
            StopFaceTracking();

            if (isCameraStarted)
            {
                await cameraView.StopCameraAsync();
                isCameraStarted = false;
            }
        }
        catch
        {
        }
    }
}