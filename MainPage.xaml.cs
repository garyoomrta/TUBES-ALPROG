using Microsoft.Maui.Controls;
using PROJEKALPROGDRAFT.Services;
using Microsoft.Maui.ApplicationModel;
using System;
using System.Threading.Tasks;

namespace PROJEKALPROGDRAFT;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        MainContent.TranslationY = 30;
        MainContent.Opacity = 0;

        await Task.WhenAll(
            MainContent.FadeTo(1, 800, Easing.CubicOut),
            MainContent.TranslateTo(0, 0, 800, Easing.CubicOut)
        );
    }

    private void OnTogglePasswordTapped(object sender, TappedEventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
    }

    private async void OnInstagramTapped(object sender, EventArgs e)
    {
        try
        {
            await Launcher.Default.OpenAsync("https://www.instagram.com/ryoomrta/");
        }
        catch
        {
            await DisplayAlertAsync("Gagal Membuka Instagram", "Link Instagram tidak dapat dibuka.", "OK");
        }
    }

    private async void OnWhatsappTapped(object sender, EventArgs e)
    {
        try
        {
            await Launcher.Default.OpenAsync("https://wa.me/6285137835622");
        }
        catch
        {
            await DisplayAlertAsync("Gagal Membuka WhatsApp", "Link WhatsApp tidak dapat dibuka.", "OK");
        }
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        string username = UsernameEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(username))
        {
            await DisplayAlertAsync("Peringatan", "Username wajib diisi.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlertAsync("Peringatan", "Password wajib diisi.", "OK");
            return;
        }

        if (RolePicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Peringatan", "Silakan pilih role terlebih dahulu.", "OK");
            return;
        }

        string selectedRole = RolePicker.SelectedItem.ToString() ?? "PENGHUNI";

        var databaseService = new FaceDatabaseService();

        var loginResult = await databaseService.VerifyLoginAsync(
            username,
            password,
            selectedRole
        );

        if (!loginResult.Success)
        {
            await DisplayAlertAsync("Login Gagal", loginResult.Message, "OK");
            return;
        }

        await Navigation.PushModalAsync(new CameraPage(username, loginResult.User!.Role));
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        await Navigation.PushModalAsync(new RegisterPage());
    }

    private async void OnImportLfwClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        btn.IsEnabled = false;
        btn.Text = "IMPORTING...";

        try
        {
            string lfwFolder = @"C:\Users\Ryo\Documents\COOLYEAH BOSS\SEM 2\Algoritma Pemrograman\PROJEK TEMATIK ALPROG\DATASET ALPROG\lfw-deepfunneled\lfw-deepfunneled";

            var databaseService = new FaceDatabaseService();
            var faceService = new FaceRecognitionService();
            var importer = new LfwImportService(databaseService, faceService);

            var result = await importer.ImportAsync(
                lfwFolder,
                maxPeople: 50,
                maxImagesPerPerson: 3
            );

            int totalInDatabase = await databaseService.CountEmbeddingsAsync();
            int totalLfwInDatabase = await databaseService.CountLfwEmbeddingsAsync();

            await DisplayAlertAsync(
                "Import Selesai",
                $"Folder yang dipakai:\n{result.UsedFolder}\n\n" +
                $"Folder orang terbaca: {result.TotalPersonFolders}\n" +
                $"Gambar ditemukan: {result.TotalImagesFound}\n" +
                $"Berhasil import baru: {result.ImportedCount}\n" +
                $"Diskip karena sudah ada: {result.SkippedCount}\n" +
                $"Gagal diproses: {result.FailedCount}\n" +
                $"Total embedding LFW di database: {totalLfwInDatabase}\n" +
                $"Total semua embedding di database: {totalInDatabase}\n\n" +
                $"Error terakhir:\n{result.LastError}",
                "OK"
            );
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Import Gagal", ex.Message, "OK");
        }
        finally
        {
            btn.IsEnabled = true;
            btn.Text = "IMPORT DATASET LFW";
        }
    }
}
