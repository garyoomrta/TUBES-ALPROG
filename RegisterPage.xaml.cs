using Microsoft.Maui.Controls;
using PROJEKALPROGDRAFT.Services;
using System;
using System.Threading.Tasks;

namespace PROJEKALPROGDRAFT;

public partial class RegisterPage : ContentPage
{
    public static bool FaceRegistrationCompleted = false;

    private bool isFaceRegistered = false;

    public RegisterPage()
    {
        InitializeComponent();

        FaceRegistrationCompleted = false;
        isFaceRegistered = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        RegisterContent.TranslationY = 30;
        RegisterContent.Opacity = 0;

        await Task.WhenAll(
            RegisterContent.FadeTo(1, 800, Easing.CubicOut),
            RegisterContent.TranslateTo(0, 0, 800, Easing.CubicOut)
        );

        if (FaceRegistrationCompleted)
        {
            isFaceRegistered = true;
            BtnDaftarFinal.IsEnabled = true;
        }
    }

    private async void OnDaftarkanWajahClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        string username = RegUsernameEntry.Text?.Trim() ?? "";
        string password = RegPasswordEntry.Text ?? "";
        string confirmPassword = RegConfirmPasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(username))
        {
            await DisplayAlertAsync("Peringatan", "Username wajib diisi sebelum daftar wajah.", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(confirmPassword))
        {
            await DisplayAlertAsync("Peringatan", "Password dan konfirmasi password wajib diisi.", "OK");
            return;
        }

        if (password != confirmPassword)
        {
            await DisplayAlertAsync("Peringatan", "Password dan konfirmasi password tidak sama.", "OK");
            return;
        }

        if (RegRolePicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Peringatan", "Silakan pilih role akses terlebih dahulu.", "OK");
            return;
        }

        string role = RegRolePicker.SelectedItem.ToString() ?? "PENGHUNI";

        var databaseService = new FaceDatabaseService();
        bool usernameExists = await databaseService.UserExistsAsync(username);

        if (usernameExists)
        {
            await DisplayAlertAsync("Peringatan", "Username sudah terdaftar. Gunakan username lain.", "OK");
            return;
        }

        await Navigation.PushModalAsync(new CameraPage(username, password, role));
    }

    private async void OnRegisterFinalClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        if (!isFaceRegistered)
        {
            await DisplayAlertAsync("Peringatan", "Silakan daftarkan wajah terlebih dahulu.", "OK");
            return;
        }

        await DisplayAlertAsync("Sukses", "Pendaftaran berhasil! Silakan login kembali.", "OK");
        await Navigation.PopModalAsync();
    }

    private async void OnBatalClicked(object sender, EventArgs e)
    {
        var btn = (Button)sender;
        await btn.ScaleTo(0.97, 100);
        await btn.ScaleTo(1, 100);

        await Navigation.PopModalAsync();
    }
}
