using PROJEKALPROGDRAFT.Services;
using System.Collections.ObjectModel;

namespace PROJEKALPROGDRAFT;

public partial class AIAssistantPage : ContentPage
{
    private readonly string currentRole;
    private readonly GeminiBuildSafeChatService aiChatService = new GeminiBuildSafeChatService();

    private readonly ObservableCollection<AiChatBubble> chatMessages = new ObservableCollection<AiChatBubble>();

    private bool isSending = false;

    public AIAssistantPage(string userRole)
    {
        InitializeComponent();

        if (string.IsNullOrWhiteSpace(userRole))
            userRole = "PENGHUNI";

        currentRole = userRole.Trim().ToUpperInvariant();

        RoleInfoLabel.Text =
            $"Role aktif: {currentRole} | AI menjelaskan status berdasarkan data BUILD-SAFE terbaru.";

        ChatCollectionView.ItemsSource = chatMessages;

        AddAiMessage(
            "Halo, saya BUILD-SAFE AI Assistant.\n\n" +
            "Saya bisa membantu menjelaskan status bangunan, lantai rawan, hasil ANN, fuzzy tilt correction, risk score, dan tindakan yang perlu dilakukan.\n\n" +
            "Contoh pertanyaan:\n" +
            "• Kenapa status bangunan bahaya?\n" +
            "• Lantai mana yang paling rawan?\n" +
            "• Apa yang harus penghuni lakukan?\n" +
            "• Apa yang perlu teknisi periksa?"
        );
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        this.Opacity = 0;
        this.TranslationY = 20;

        await Task.WhenAll(
            this.FadeTo(1, 450, Easing.CubicOut),
            this.TranslateTo(0, 0, 450, Easing.CubicOut)
        );
    }

    private async void OnSendClicked(object sender, EventArgs e)
    {
        await SendCurrentQuestionAsync();
    }

    private async void OnQuestionCompleted(object sender, EventArgs e)
    {
        await SendCurrentQuestionAsync();
    }

    private async Task SendCurrentQuestionAsync()
    {
        if (isSending)
            return;

        string question = QuestionEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(question))
        {
            await DisplayAlert("Pertanyaan Kosong", "Tulis pertanyaan terlebih dahulu.", "OK");
            return;
        }

        AddUserMessage(question);

        QuestionEntry.Text = "";

        await AskGeminiAsync(question);
    }

    private async Task AskGeminiAsync(string question)
    {
        isSending = true;
        SendButton.IsEnabled = false;
        SendButton.Text = "...";
        StatusLabel.Text = "AI sedang membaca data BUILD-SAFE terbaru dan menyusun jawaban...";

        try
        {
            string answer = await aiChatService.AskAsync(question, currentRole);
            AddAiMessage(answer);
        }
        finally
        {
            StatusLabel.Text = "";
            SendButton.Text = "KIRIM";
            SendButton.IsEnabled = true;
            isSending = false;
        }
    }

    private async void OnQuickExplainStatusClicked(object sender, EventArgs e)
    {
        await AskQuickQuestionAsync(
            "Jelaskan status bangunan saat ini secara sederhana. Jelaskan juga alasan utama dari ANN dan fuzzy tilt correction."
        );
    }

    private async void OnQuickRiskyFloorsClicked(object sender, EventArgs e)
    {
        await AskQuickQuestionAsync(
            "Lantai mana saja yang rawan, mana yang waspada, dan mana yang bahaya? Jelaskan singkat berdasarkan data sistem."
        );
    }

    private async void OnQuickResidentActionClicked(object sender, EventArgs e)
    {
        await AskQuickQuestionAsync(
            "Apa yang harus dilakukan penghuni berdasarkan status bangunan saat ini? Berikan arahan yang jelas dan tenang."
        );
    }

    private async void OnQuickStaffActionClicked(object sender, EventArgs e)
    {
        await AskQuickQuestionAsync(
            "Apa yang harus dilakukan staff berdasarkan status bangunan saat ini? Jelaskan alur koordinasi dan evakuasi jika diperlukan."
        );
    }

    private async void OnQuickTechnicianActionClicked(object sender, EventArgs e)
    {
        await AskQuickQuestionAsync(
            "Apa yang perlu diperiksa teknisi berdasarkan data sensor, ANN, dan fuzzy tilt correction saat ini?"
        );
    }

    private async Task AskQuickQuestionAsync(string question)
    {
        if (isSending)
            return;

        AddUserMessage(question);
        await AskGeminiAsync(question);
    }

    private void AddUserMessage(string message)
    {
        chatMessages.Add(new AiChatBubble
        {
            Sender = "Kamu",
            Message = message,
            BubbleColor = Color.FromArgb("#D9F0FF"),
            CreatedAt = DateTime.Now
        });

        ScrollToLastMessage();
    }

    private void AddAiMessage(string message)
    {
        chatMessages.Add(new AiChatBubble
        {
            Sender = "BUILD-SAFE AI",
            Message = message,
            BubbleColor = Color.FromArgb("#EFECD1"),
            CreatedAt = DateTime.Now
        });

        ScrollToLastMessage();
    }

    private void ScrollToLastMessage()
    {
        if (chatMessages.Count <= 0)
            return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ChatCollectionView.ScrollTo(
                chatMessages[chatMessages.Count - 1],
                position: ScrollToPosition.End,
                animate: true
            );
        });
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}

public class AiChatBubble
{
    public string Sender { get; set; } = "";
    public string Message { get; set; } = "";
    public Color BubbleColor { get; set; } = Color.FromArgb("#EFECD1");
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string TimeText => CreatedAt.ToString("dd/MM/yyyy HH:mm");
}