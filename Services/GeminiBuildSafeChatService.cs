using PROJEKALPROGDRAFT.Models;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace PROJEKALPROGDRAFT.Services;

public class GeminiBuildSafeChatService
{
    private readonly BuildingStatusService buildingStatusService = new BuildingStatusService();
    private readonly HttpClient httpClient = new HttpClient();

    private const string ApiKeyEnvironmentName = "GEMINI_API_KEY";
    private const string GeminiModel = "gemini-2.5-flash-lite";

    public async Task<string> AskAsync(string userQuestion, string currentRole)
    {
        if (string.IsNullOrWhiteSpace(userQuestion))
            return "Silakan tuliskan pertanyaan terlebih dahulu.";

        string? apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentName);

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return
                "API key Gemini belum ditemukan.\n\n" +
                "Pastikan kamu sudah membuat Environment Variable dengan nama:\n" +
                "GEMINI_API_KEY\n\n" +
                "Setelah itu restart Visual Studio, lalu jalankan aplikasi lagi.";
        }

        try
        {
            BuildingSummary summary = await buildingStatusService.GetSummaryAsync();
            List<BuildingFloorStatus> floors = await buildingStatusService.GetAllFloorStatusesAsync();

            string systemInstruction = BuildSystemInstruction(currentRole);
            string buildSafeContext = BuildBuildSafeContext(summary, floors);
            string prompt = BuildPrompt(userQuestion, currentRole, buildSafeContext);

            string endpoint =
                $"https://generativelanguage.googleapis.com/v1beta/models/{GeminiModel}:generateContent";

            var requestPayload = new
            {
                system_instruction = new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = systemInstruction
                        }
                    }
                },
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new
                            {
                                text = prompt
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.25,
                    topP = 0.85,
                    maxOutputTokens = 700
                }
            };

            string jsonPayload = JsonSerializer.Serialize(requestPayload);

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await httpClient.SendAsync(request);
            string responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return
                    "Gemini API gagal memberikan respons.\n\n" +
                    $"Status: {(int)response.StatusCode} {response.ReasonPhrase}\n\n" +
                    "Kemungkinan penyebab:\n" +
                    "1. API key salah atau belum aktif.\n" +
                    "2. Free tier sedang terkena limit.\n" +
                    "3. Internet tidak stabil.\n" +
                    "4. Model tidak tersedia di akunmu.\n\n" +
                    $"Detail teknis:\n{responseBody}";
            }

            string answer = ExtractAnswerFromGeminiResponse(responseBody);

            if (string.IsNullOrWhiteSpace(answer))
            {
                return
                    "Gemini API berhasil dipanggil, tetapi jawaban tidak terbaca oleh aplikasi. " +
                    "Coba ulangi pertanyaan dengan kalimat yang lebih sederhana.";
            }

            return answer.Trim();
        }
        catch (Exception ex)
        {
            return
                "Terjadi error saat menghubungi AI Assistant.\n\n" +
                "Kemungkinan penyebab:\n" +
                "1. Internet tidak tersambung.\n" +
                "2. API key belum terbaca.\n" +
                "3. Gemini API sedang limit.\n" +
                "4. Format respons API berubah.\n\n" +
                $"Detail error:\n{ex.Message}";
        }
    }

    private static string BuildSystemInstruction(string currentRole)
    {
        return
            "You are BUILD-SAFE AI Assistant, an embedded assistant inside a building feasibility and safety monitoring application.\n\n" +

            "Your task:\n" +
            "- Explain BUILD-SAFE sensor readings in simple Indonesian.\n" +
            "- Explain ANN prediction, fuzzy tilt correction, final risk score, and building status.\n" +
            "- Help residents, staff, and technicians understand what to do.\n" +
            "- Use the latest BUILD-SAFE context provided by the application.\n\n" +

            "Strict safety rules:\n" +
            "- Do not invent new sensor values.\n" +
            "- Do not create a new building status outside the system result.\n" +
            "- Do not say the building is absolutely safe.\n" +
            "- Do not say the building will definitely collapse.\n" +
            "- If the status is BAHAYA, tell the user to follow evacuation instructions and contact staff/technician.\n" +
            "- If data is unclear, say that technician validation is required.\n" +
            "- Keep the answer practical, calm, and not panic-inducing.\n\n" +

            "User role currently using the dashboard: " + currentRole + ".\n\n" +

            "Answer style:\n" +
            "- Use Indonesian.\n" +
            "- Be concise but clear.\n" +
            "- Use short paragraphs.\n" +
            "- Use bold text for important actions when appropriate.\n" +
            "- If asked by penghuni, focus on what residents should do.\n" +
            "- If asked by staff, focus on coordination, notification, and evacuation management.\n" +
            "- If asked by teknisi, focus on sensor validation, inspection, and repair priorities.";
    }

    private static string BuildPrompt(
        string userQuestion,
        string currentRole,
        string buildSafeContext)
    {
        return
            "BUILD-SAFE SYSTEM CONTEXT:\n" +
            buildSafeContext +
            "\n\n" +
            "CURRENT USER ROLE:\n" +
            currentRole +
            "\n\n" +
            "USER QUESTION:\n" +
            userQuestion +
            "\n\n" +
            "Answer based only on the BUILD-SAFE system context above. " +
            "Do not add unsupported claims.";
    }

    private static string BuildBuildSafeContext(
        BuildingSummary summary,
        List<BuildingFloorStatus> floors)
    {
        var builder = new StringBuilder();

        builder.AppendLine("GENERAL BUILDING SUMMARY");
        builder.AppendLine($"Overall Status: {summary.OverallStatus}");
        builder.AppendLine($"Overall Risk: {summary.OverallRisk}");
        builder.AppendLine($"Conclusion: {summary.Conclusion}");
        builder.AppendLine($"Risky Floors: {summary.RiskyFloorsText}");
        builder.AppendLine($"Warning Floors: {summary.WarningFloorsText}");
        builder.AppendLine($"Danger Floors: {summary.DangerFloorsText}");
        builder.AppendLine($"Dominant Factor: {summary.DominantFactorSummary}");
        builder.AppendLine($"Last Updated: {summary.LastUpdated:dd/MM/yyyy HH:mm}");
        builder.AppendLine();

        builder.AppendLine("PUBLIC INSTRUCTION");
        builder.AppendLine(summary.PublicInstruction);
        builder.AppendLine();

        builder.AppendLine("STAFF ACTION");
        builder.AppendLine(summary.StaffActionText);
        builder.AppendLine();

        builder.AppendLine("STAFF EVACUATION GUIDE");
        builder.AppendLine(summary.StaffEvacuationGuide);
        builder.AppendLine();

        builder.AppendLine("FLOOR DETAILS");

        foreach (BuildingFloorStatus floor in floors.OrderBy(x => x.FloorName))
        {
            builder.AppendLine("----------------------------------------");
            builder.AppendLine($"Floor: {floor.FloorName}");
            builder.AppendLine($"Final Status: {floor.Status}");
            builder.AppendLine($"Final Risk Level: {floor.RiskLevel}");
            builder.AppendLine($"Final Risk Score: {floor.RiskScore:0.00}");
            builder.AppendLine($"Need Evacuation: {floor.NeedEvacuation}");

            builder.AppendLine($"Accel X: {floor.AccelX:0.000} m/s2");
            builder.AppendLine($"Accel Y: {floor.AccelY:0.000} m/s2");
            builder.AppendLine($"Accel Z: {floor.AccelZ:0.000} m/s2");
            builder.AppendLine($"Strain: {floor.Strain:0.000} microstrain");
            builder.AppendLine($"Temperature: {floor.Temperature:0.00} C");
            builder.AppendLine($"Tilt: {floor.TiltDegree:0.000} degree");

            builder.AppendLine($"ANN Base Status: {floor.AnnBaseStatus}");
            builder.AppendLine($"ANN Base Risk Score: {floor.AnnBaseRiskScore:0.00}");
            builder.AppendLine($"ANN Confidence: {floor.AnnConfidence:0.00}%");
            builder.AppendLine($"ANN Probability Safe: {floor.SafeProbability:0.00}%");
            builder.AppendLine($"ANN Probability Warning: {floor.WarningProbability:0.00}%");
            builder.AppendLine($"ANN Probability Danger: {floor.DangerProbability:0.00}%");

            builder.AppendLine($"Tilt Category: {floor.TiltCategory}");
            builder.AppendLine($"Tilt Risk Addition: {floor.TiltRiskAddition:0.00}");
            builder.AppendLine($"Tilt Membership: {floor.TiltMembershipText}");

            builder.AppendLine($"ANN Contribution: {floor.AnnContributionPercentage:0.00}%");
            builder.AppendLine($"Fuzzy Tilt Contribution: {floor.TiltContributionPercentage:0.00}%");

            if (!string.IsNullOrWhiteSpace(floor.FieldNote))
                builder.AppendLine($"Field Note: {floor.FieldNote}");

            if (!string.IsNullOrWhiteSpace(floor.FinalExplanation))
                builder.AppendLine($"Hybrid Explanation: {floor.FinalExplanation}");

            if (!string.IsNullOrWhiteSpace(floor.TechnicianAction))
                builder.AppendLine($"Technician Action: {floor.TechnicianAction}");
        }

        return builder.ToString();
    }

    private static string ExtractAnswerFromGeminiResponse(string responseBody)
    {
        using JsonDocument document = JsonDocument.Parse(responseBody);

        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("candidates", out JsonElement candidates))
            return "";

        if (candidates.GetArrayLength() == 0)
            return "";

        JsonElement firstCandidate = candidates[0];

        if (!firstCandidate.TryGetProperty("content", out JsonElement content))
            return "";

        if (!content.TryGetProperty("parts", out JsonElement parts))
            return "";

        if (parts.GetArrayLength() == 0)
            return "";

        JsonElement firstPart = parts[0];

        if (!firstPart.TryGetProperty("text", out JsonElement textElement))
            return "";

        return textElement.GetString() ?? "";
    }
}