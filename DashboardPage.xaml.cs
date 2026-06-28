using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using PROJEKALPROGDRAFT.Models;
using PROJEKALPROGDRAFT.Services;
using System.Globalization;

namespace PROJEKALPROGDRAFT;

public partial class DashboardPage : ContentPage
{
    private readonly string currentRole;

    private readonly FaceDatabaseService faceDatabaseService = new FaceDatabaseService();
    private readonly BuildingStatusService buildingStatusService = new BuildingStatusService();

    private BuildingSummary? latestSummary;
    private List<BuildingFloorStatus> latestFloors = new();

    private bool isLoadingFloorInput = false;

    private const string StaffWhatsappNumber = "6285137835622";
    private const string TechnicianWhatsappNumber = "6285137835622";

    public DashboardPage(string userRole)
    {
        InitializeComponent();

        if (string.IsNullOrWhiteSpace(userRole))
            userRole = "PENGHUNI";

        currentRole = userRole.Trim().ToUpperInvariant();

        RoleTitleLabel.Text = $"DASHBOARD {currentRole}";

        StaffSummaryPanel.IsVisible = currentRole == "STAFF";
        StaffDatabasePanel.IsVisible = currentRole == "STAFF";
        TechnicianPanel.IsVisible = currentRole == "TEKNISI";

        ResidentPanel.IsVisible = currentRole == "PENGHUNI" || currentRole == "TEKNISI";

        FloorPicker.SelectedIndexChanged += OnFloorPickerSelectedIndexChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        DashboardContent.TranslationY = 30;
        DashboardContent.Opacity = 0;

        await Task.WhenAll(
            DashboardContent.FadeTo(1, 800, Easing.CubicOut),
            DashboardContent.TranslateTo(0, 0, 800, Easing.CubicOut)
        );

        await LoadBuildingStatusAsync();

        if (currentRole == "STAFF")
            await LoadStaffDatabaseAsync();
    }

    private async Task LoadBuildingStatusAsync()
    {
        BuildingSummary summary = await buildingStatusService.GetSummaryAsync();
        latestSummary = summary;

        List<BuildingFloorStatus> floors = await buildingStatusService.GetAllFloorStatusesAsync();
        latestFloors = floors;

        OverallStatusLabel.Text = summary.OverallStatus;
        OverallConclusionLabel.Text = summary.Conclusion;
        LastUpdatedLabel.Text = $"Update terakhir: {summary.LastUpdated:dd/MM/yyyy HH:mm}";

        if (summary.OverallStatus == "AMAN")
            OverallStatusLabel.TextColor = Color.FromArgb("#10B981");
        else if (summary.OverallStatus == "WASPADA")
            OverallStatusLabel.TextColor = Color.FromArgb("#E6A341");
        else
            OverallStatusLabel.TextColor = Color.FromArgb("#EF4444");

        PublicInstructionLabel.Text = summary.PublicInstruction;
        RiskyFloorsLabel.Text = summary.RiskyFloorsText;

        SafeFloorsLabel.Text = summary.SafeFloors.ToString();
        WarningFloorsLabel.Text = summary.WarningFloors.ToString();
        DangerFloorsLabel.Text = summary.DangerFloors.ToString();

        WarningFloorsDetailLabel.Text = summary.WarningFloorsText;
        DangerFloorsDetailLabel.Text = summary.DangerFloorsText;

        StaffActionLabel.Text = summary.StaffActionText;
        StaffEvacuationGuideLabel.Text = summary.StaffEvacuationGuide;

        StaffConclusionLabel.Text =
            $"{summary.Conclusion}\n\n" +
            $"Faktor dominan keputusan: {summary.DominantFactorSummary}.";

        var floorRows = new List<TechnicianFloorRow>();

        foreach (var floor in floors)
        {
            floorRows.Add(new TechnicianFloorRow
            {
                FloorName = floor.FloorName,

                FinalStatus = floor.Status,
                FinalRiskLevel = floor.RiskLevel,
                FinalRiskScore = floor.RiskScore,

                AccelX = floor.AccelX,
                AccelY = floor.AccelY,
                AccelZ = floor.AccelZ,
                Strain = floor.Strain,
                Temperature = floor.Temperature,
                TiltDegree = floor.TiltDegree,

                AnnBaseStatus = floor.AnnBaseStatus,
                AnnBaseRiskScore = floor.AnnBaseRiskScore,
                AnnConfidence = floor.AnnConfidence,

                SafeProbability = floor.SafeProbability,
                WarningProbability = floor.WarningProbability,
                DangerProbability = floor.DangerProbability,

                TiltCategory = floor.TiltCategory,
                TiltRiskAddition = floor.TiltRiskAddition,
                TiltMembershipText = floor.TiltMembershipText,

                AnnContributionPercentage = floor.AnnContributionPercentage,
                TiltContributionPercentage = floor.TiltContributionPercentage,

                AnnExplanation = floor.AnnExplanation,
                TiltExplanation = floor.TiltExplanation,
                FinalExplanation = floor.FinalExplanation,

                ActiveRulesText = floor.ActiveRulesText,

                TechnicianAction = floor.TechnicianAction,
                FieldNote = floor.FieldNote,
                UpdatedAt = floor.UpdatedAt
            });
        }

        FloorSensorCollectionView.ItemsSource = floorRows;

        FloorPicker.ItemsSource = floors.Select(x => x.FloorName).ToList();

        if (currentRole == "TEKNISI")
        {
            if (FloorPicker.SelectedIndex < 0 && floors.Count > 0)
                FloorPicker.SelectedIndex = 0;

            PopulateFloorInputFieldsFromSelected();
        }
    }

    private void OnFloorPickerSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (isLoadingFloorInput)
            return;

        if (currentRole != "TEKNISI")
            return;

        PopulateFloorInputFieldsFromSelected();
    }

    private void PopulateFloorInputFieldsFromSelected()
    {
        if (FloorPicker.SelectedItem == null)
            return;

        string floorName = FloorPicker.SelectedItem.ToString() ?? "";

        BuildingFloorStatus? floor = latestFloors
            .FirstOrDefault(x => x.FloorName == floorName);

        if (floor == null)
            return;

        isLoadingFloorInput = true;

        try
        {
            AccelXEntry.Text = floor.AccelX.ToString("0.000", CultureInfo.InvariantCulture);
            AccelYEntry.Text = floor.AccelY.ToString("0.000", CultureInfo.InvariantCulture);
            AccelZEntry.Text = floor.AccelZ.ToString("0.000", CultureInfo.InvariantCulture);

            StrainEntry.Text = floor.Strain.ToString("0.000", CultureInfo.InvariantCulture);
            TemperatureEntry.Text = floor.Temperature.ToString("0.00", CultureInfo.InvariantCulture);
            TiltEntry.Text = floor.TiltDegree.ToString("0.000", CultureInfo.InvariantCulture);

            FieldNoteEditor.Text = floor.FieldNote;
        }
        finally
        {
            isLoadingFloorInput = false;
        }
    }

    private async void OnSaveTechnicianDataClicked(object sender, EventArgs e)
    {
        if (currentRole != "TEKNISI")
        {
            await DisplayAlert("Akses Ditolak", "Fitur input data hanya tersedia untuk teknisi.", "OK");
            return;
        }

        if (FloorPicker.SelectedItem == null)
        {
            await DisplayAlert("Peringatan", "Pilih lantai terlebih dahulu.", "OK");
            return;
        }

        string floorName = FloorPicker.SelectedItem.ToString() ?? "";

        if (!TryParseDouble(AccelXEntry.Text, out double accelX))
        {
            await DisplayAlert("Peringatan", "Nilai Accel X tidak valid.", "OK");
            return;
        }

        if (!TryParseDouble(AccelYEntry.Text, out double accelY))
        {
            await DisplayAlert("Peringatan", "Nilai Accel Y tidak valid.", "OK");
            return;
        }

        if (!TryParseDouble(AccelZEntry.Text, out double accelZ))
        {
            await DisplayAlert("Peringatan", "Nilai Accel Z tidak valid.", "OK");
            return;
        }

        if (!TryParseDouble(StrainEntry.Text, out double strain))
        {
            await DisplayAlert("Peringatan", "Nilai strain tidak valid.", "OK");
            return;
        }

        if (!TryParseDouble(TemperatureEntry.Text, out double temperature))
        {
            await DisplayAlert("Peringatan", "Nilai temperatur tidak valid.", "OK");
            return;
        }

        if (!TryParseDouble(TiltEntry.Text, out double tilt))
        {
            await DisplayAlert("Peringatan", "Nilai kemiringan tidak valid.", "OK");
            return;
        }

        string note = FieldNoteEditor.Text?.Trim() ?? "";

        BuildingFloorStatus? existing = await buildingStatusService.GetFloorByNameAsync(floorName);

        BuildingFloorStatus updatedData = existing ?? new BuildingFloorStatus
        {
            FloorName = floorName
        };

        updatedData.AccelX = accelX;
        updatedData.AccelY = accelY;
        updatedData.AccelZ = accelZ;

        updatedData.Strain = strain;
        updatedData.Temperature = temperature;
        updatedData.TiltDegree = tilt;

        updatedData.FieldNote = string.IsNullOrWhiteSpace(note)
            ? "Data diperbarui oleh teknisi berdasarkan input manual sensor hybrid ANN dan fuzzy tilt."
            : note;

        await buildingStatusService.UpdateFloorStatusAsync(updatedData);

        await DisplayAlert(
            "Berhasil",
            "Data sensor berhasil disimpan. Sistem telah menghitung status menggunakan Hybrid ANN + Fuzzy Tilt Correction.",
            "OK"
        );

        await LoadBuildingStatusAsync();
    }

    private bool TryParseDouble(string? text, out double value)
    {
        value = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        text = text.Replace(',', '.');

        return double.TryParse(
            text,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out value
        );
    }

    private async Task LoadStaffDatabaseAsync(Button? button = null)
    {
        if (currentRole != "STAFF")
            return;

        if (button != null)
        {
            button.IsEnabled = false;
            button.Text = "LOADING...";
        }

        try
        {
            List<FaceUser> allUsers = await faceDatabaseService.GetAllUsersAsync();

            var allowedRoles = new HashSet<string>
            {
                "STAFF",
                "PENGHUNI",
                "TEKNISI"
            };

            var appUsers = allUsers
                .Where(user =>
                    !string.IsNullOrWhiteSpace(user.Role) &&
                    allowedRoles.Contains(user.Role.Trim().ToUpperInvariant()) &&
                    !string.Equals(user.Source?.Trim(), "LFW", StringComparison.OrdinalIgnoreCase)
                )
                .OrderBy(user => user.Role)
                .ThenBy(user => user.Username)
                .ToList();

            var rows = new List<StaffDatabaseRow>();

            int totalAppEmbeddings = 0;

            foreach (var user in appUsers)
            {
                int faceCount = await faceDatabaseService.CountEmbeddingsByUsernameAsync(user.Username);
                totalAppEmbeddings += faceCount;

                rows.Add(new StaffDatabaseRow
                {
                    Username = user.Username,
                    Role = user.Role,
                    Source = user.Source,
                    FaceCount = faceCount,
                    PasswordStored = user.Password,
                    CreatedAt = user.CreatedAt
                });
            }

            DbUsersCollectionView.ItemsSource = rows;

            DbSummaryLabel.Text =
                $"Total akun aplikasi: {appUsers.Count}\n" +
                $"Total data wajah akun aplikasi: {totalAppEmbeddings}\n" +
                $"Data yang ditampilkan: STAFF, PENGHUNI, dan TEKNISI\n" +
                $"Path DB: {FaceDatabaseService.GetDatabasePath()}";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Gagal Membaca Database", ex.Message, "OK");
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
                button.Text = "REFRESH DATABASE";
            }
        }
    }

    private async void OnLoadDatabaseClicked(object sender, EventArgs e)
    {
        await LoadStaffDatabaseAsync(sender as Button);
    }

    private async void OnCopyDatabasePathClicked(object sender, EventArgs e)
    {
        if (currentRole != "STAFF")
        {
            await DisplayAlert("Akses Ditolak", "Database hanya dapat diakses oleh STAFF.", "OK");
            return;
        }

        string dbPath = FaceDatabaseService.GetDatabasePath();

        await Clipboard.Default.SetTextAsync(dbPath);

        await DisplayAlert(
            "Path Database",
            $"Path database sudah disalin:\n\n{dbPath}",
            "OK"
        );
    }

    private async Task OpenWhatsappNumberAsync(string phoneNumber, string message)
    {
        try
        {
            string encodedMessage = Uri.EscapeDataString(message);
            string url = $"https://wa.me/{phoneNumber}?text={encodedMessage}";

            await Launcher.Default.OpenAsync(url);
        }
        catch
        {
            await DisplayAlert("Gagal Membuka WhatsApp", "Link WhatsApp tidak dapat dibuka.", "OK");
        }
    }

    private async Task OpenWhatsappShareAsync(string message)
    {
        try
        {
            string encodedMessage = Uri.EscapeDataString(message);
            string url = $"https://api.whatsapp.com/send?text={encodedMessage}";

            await Launcher.Default.OpenAsync(url);
        }
        catch
        {
            await DisplayAlert("Gagal Membuka WhatsApp", "Template notifikasi tidak dapat dibuka.", "OK");
        }
    }

    private async void OnContactStaffClicked(object sender, EventArgs e)
    {
        string status = latestSummary?.OverallStatus ?? "BELUM ADA DATA";
        string riskyFloors = latestSummary?.RiskyFloorsText ?? "-";

        string message =
            "Halo Staff BUILD-SAFE,\n\n" +
            "Saya membutuhkan bantuan terkait status kelayakan bangunan.\n" +
            $"Status saat ini: {status}\n" +
            $"Lantai rawan: {riskyFloors}\n\n" +
            "Mohon arahan lebih lanjut mengenai tindakan yang harus saya lakukan.";

        await OpenWhatsappNumberAsync(StaffWhatsappNumber, message);
    }

    private async void OnContactTechnicianClicked(object sender, EventArgs e)
    {
        string status = latestSummary?.OverallStatus ?? "BELUM ADA DATA";
        string dangerFloors = latestSummary?.DangerFloorsText ?? "-";
        string warningFloors = latestSummary?.WarningFloorsText ?? "-";
        string dominantFactor = latestSummary?.DominantFactorSummary ?? "-";

        string message =
            "Halo Teknisi BUILD-SAFE,\n\n" +
            "Mohon segera melakukan validasi sensor dan inspeksi lapangan.\n\n" +
            $"Status bangunan: {status}\n" +
            $"Lantai bahaya:\n{dangerFloors}\n\n" +
            $"Lantai waspada:\n{warningFloors}\n\n" +
            $"Faktor dominan keputusan: {dominantFactor}\n\n" +
            "Tindakan yang dibutuhkan:\n" +
            "1. Validasi data sensor pada lantai rawan.\n" +
            "2. Periksa kondisi struktur secara visual.\n" +
            "3. Update hasil inspeksi pada dashboard teknisi.\n" +
            "4. Berikan rekomendasi apakah area perlu dibatasi atau dievakuasi.";

        await OpenWhatsappNumberAsync(TechnicianWhatsappNumber, message);
    }

    private async void OnNotifyResidentsClicked(object sender, EventArgs e)
    {
        string status = latestSummary?.OverallStatus ?? "BELUM ADA DATA";
        string riskyFloors = latestSummary?.RiskyFloorsText ?? "-";

        string message;

        if (status == "BAHAYA")
        {
            message =
                "PERINGATAN BUILD-SAFE\n\n" +
                "STATUS BANGUNAN: BAHAYA\n\n" +
                $"Lantai/area rawan: {riskyFloors}\n\n" +
                "ARAHAN UTAMA:\n" +
                "EVAKUASI SEKARANG MELALUI JALUR AMAN.\n\n" +
                "Instruksi:\n" +
                "1. Tetap tenang dan ikuti arahan petugas.\n" +
                "2. Gunakan tangga darurat terdekat.\n" +
                "3. Jangan menggunakan lift.\n" +
                "4. Lindungi kepala selama proses evakuasi.\n" +
                "5. Jangan kembali mengambil barang.\n" +
                "6. Bergerak menuju titik kumpul.\n" +
                "7. Jangan masuk kembali sebelum ada arahan resmi dari staff dan teknisi.";
        }
        else if (status == "WASPADA")
        {
            message =
                "PERINGATAN BUILD-SAFE\n\n" +
                "STATUS BANGUNAN: WASPADA\n\n" +
                $"Lantai/area rawan: {riskyFloors}\n\n" +
                "ARAHAN UTAMA:\n" +
                "HINDARI AREA RAWAN DAN IKUTI ARAHAN STAFF.\n\n" +
                "Instruksi:\n" +
                "1. Tetap tenang dan jangan panik.\n" +
                "2. Hindari lantai atau area rawan.\n" +
                "3. Jangan menggunakan lift jika ada instruksi evakuasi.\n" +
                "4. Siapkan barang penting seperlunya.\n" +
                "5. Bersiap menuju tangga darurat jika status meningkat.";
        }
        else if (status == "AMAN")
        {
            message =
                "INFORMASI BUILD-SAFE\n\n" +
                "STATUS BANGUNAN: AMAN\n\n" +
                "Bangunan berada dalam kondisi aman berdasarkan evaluasi sistem.\n\n" +
                "Arahan:\n" +
                "1. Tetap tenang dan lanjutkan aktivitas secara normal.\n" +
                "2. Pantau pembaruan informasi dari dashboard.\n" +
                "3. Laporkan retakan, kerusakan visual, bau gas, atau gangguan listrik kepada staff.\n" +
                "4. Tetap ketahui jalur evakuasi dan titik kumpul terdekat.";
        }
        else
        {
            message =
                "INFORMASI BUILD-SAFE\n\n" +
                "Status bangunan belum tersedia.\n" +
                "Staff sedang menunggu pembaruan data dari teknisi.";
        }

        await OpenWhatsappShareAsync(message);
    }

    private async void OnTechnicianContactStaffClicked(object sender, EventArgs e)
    {
        string status = latestSummary?.OverallStatus ?? "BELUM ADA DATA";
        string dangerFloors = latestSummary?.DangerFloorsText ?? "-";
        string warningFloors = latestSummary?.WarningFloorsText ?? "-";

        string message =
            "Halo Staff BUILD-SAFE,\n\n" +
            "Saya dari teknisi ingin melakukan koordinasi terkait hasil inspeksi bangunan.\n\n" +
            $"Status bangunan saat ini: {status}\n" +
            $"Lantai bahaya:\n{dangerFloors}\n\n" +
            $"Lantai waspada:\n{warningFloors}\n\n" +
            "Mohon koordinasi terkait pembatasan akses, arahan penghuni, dan tindak lanjut operasional.";

        await OpenWhatsappNumberAsync(StaffWhatsappNumber, message);
    }
    private async void OnOpenAiAssistantClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;

        await btn.ScaleTo(0.97, 90);
        await btn.ScaleTo(1, 90);

        await Navigation.PushModalAsync(new AIAssistantPage(currentRole));
    }
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;

        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        bool answer = await DisplayAlert(
            "Konfirmasi",
            "Apakah Anda yakin ingin keluar?",
            "Ya",
            "Tidak"
        );

        if (answer && Application.Current != null)
        {
            Application.Current.MainPage = new MainPage();
        }
    }
}

public class TechnicianFloorRow
{
    public string FloorName { get; set; } = "";

    public string FinalStatus { get; set; } = "";
    public string FinalRiskLevel { get; set; } = "";
    public double FinalRiskScore { get; set; }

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

    public double AnnContributionPercentage { get; set; }
    public double TiltContributionPercentage { get; set; }

    public string AnnExplanation { get; set; } = "";
    public string TiltExplanation { get; set; } = "";
    public string FinalExplanation { get; set; } = "";

    public string ActiveRulesText { get; set; } = "";

    public string TechnicianAction { get; set; } = "";
    public string FieldNote { get; set; } = "";
    public DateTime UpdatedAt { get; set; }

    public string StatusText =>
        $"Final Status: {FinalStatus} | Risk Level: {FinalRiskLevel} | Final Score: {FinalRiskScore:0.00}";

    public string SensorText =>
        $"Accel X: {AccelX:0.000} m/s² | " +
        $"Accel Y: {AccelY:0.000} m/s² | " +
        $"Accel Z: {AccelZ:0.000} m/s² | " +
        $"Strain: {Strain:0.000} με | " +
        $"Temp: {Temperature:0.00} °C | " +
        $"Tilt: {TiltDegree:0.000}°";

    public string AnnText =>
        $"ANN Base: {AnnBaseStatus} | " +
        $"ANN Score: {AnnBaseRiskScore:0.00} | " +
        $"Confidence: {AnnConfidence:0.00}%";

    public string ProbabilityText =>
        $"Probabilitas ANN: AMAN {SafeProbability:0.00}% | " +
        $"WASPADA {WarningProbability:0.00}% | " +
        $"BAHAYA {DangerProbability:0.00}%";

    public string TiltText =>
        $"Fuzzy Tilt: {TiltCategory} | " +
        $"Correction: +{TiltRiskAddition:0.00} | " +
        $"{TiltMembershipText}";

    public string HybridContributionText =>
        $"Kontribusi keputusan: ANN {AnnContributionPercentage:0.00}% | " +
        $"Fuzzy Tilt {TiltContributionPercentage:0.00}%";

    public string ExplanationDisplay =>
        $"Penjelasan Hybrid:\n{FinalExplanation}";

    public string ActiveRulesDisplay =>
        $"Detail aktivasi:\n{ActiveRulesText}";

    public string TechnicianActionText =>
        $"Tindakan teknisi:\n{TechnicianAction}";

    public string FieldNoteText =>
        $"Catatan: {FieldNote} | Update: {UpdatedAt:dd/MM/yyyy HH:mm}";
}

public class StaffDatabaseRow
{
    public string Username { get; set; } = "";
    public string Role { get; set; } = "";
    public string Source { get; set; } = "";
    public int FaceCount { get; set; }
    public string PasswordStored { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public string UsernameText => $"Username: {Username}";
    public string RoleText => $"Role: {Role}";
    public string SourceText => $"Source: {Source}";
    public string EmbeddingText => $"Jumlah data wajah: {FaceCount}";
    public string CreatedText => $"Dibuat: {CreatedAt:dd/MM/yyyy HH:mm}";

    public string PasswordText
    {
        get
        {
            if (string.IsNullOrWhiteSpace(PasswordStored))
                return "Password/Hash tersimpan: -";

            return $"Password/Hash tersimpan: {PasswordStored}";
        }
    }
}