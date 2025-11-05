using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using QuizAIModels;

namespace QuizAIServices
{
    public class GeminiService
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _endpointBase;

        public GeminiService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _apiKey = config["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? "";
            _endpointBase = config["Gemini:Endpoint"] ?? "https://generativelanguage.googleapis.com/v1beta";
        }

        // --- Generate Test ---
        // Update the GenerateTestAsync method in your GeminiService
        public async Task<List<TestQuestion>> GenerateTestAsync(string subject, int grade, string difficulty, int questionCount)
        {
            // Map grade to appropriate difficulty if not specified
            string effectiveDifficulty = difficulty;
            if (string.IsNullOrEmpty(difficulty))
            {
                if (grade <= 4) effectiveDifficulty = "лесно";
                else if (grade <= 8) effectiveDifficulty = "средно";
                else effectiveDifficulty = "трудно";
            }

            var prompt = $@"
Generate exactly {questionCount} multiple-choice questions about {subject} for {grade}th grade students, difficulty level: {effectiveDifficulty}.
Each question must have 4 answer options and one correct answer.
Make the questions age-appropriate and aligned with what students learn in {grade}th grade.
Return ONLY valid JSON (no markdown, no explanations, no text outside JSON) using this exact structure:
{{
  ""questions"": [
    {{
      ""question"": ""..."",
      ""options"": [""..."", ""..."", ""..."", ""...""],
      ""correctIndex"": 0
    }}
  ]
}}";

            // Rest of the method remains the same...
            var payload = new
            {
                contents = new[]
                {
            new
            {
                parts = new[]
                {
                    new { text = prompt }
                }
            }
        }
            };

            var req = new HttpRequestMessage(
                HttpMethod.Post,
                $"{_endpointBase}/models/gemini-2.5-flash:generateContent?key={_apiKey}")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            var resp = await _http.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Gemini API returned {resp.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            var cleaned = ExtractJson(text ?? "");
            File.WriteAllText("gemini_raw_output.txt", text ?? "");

            try
            {
                var wrapper = JsonSerializer.Deserialize<QuizWrapper>(cleaned,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var list = new List<TestQuestion>();

                if (wrapper?.Questions != null)
                {
                    foreach (var q in wrapper.Questions)
                    {
                        var tq = new TestQuestion
                        {
                            QuestionText = q.Question ?? "",
                            Options = q.Options ?? new List<string>(),
                            CorrectOptionIndex = q.CorrectIndex
                        };
                        list.Add(tq);
                    }
                }

                return list;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[GeminiService] JSON Parse error: " + ex.Message);
                return new List<TestQuestion>();
            }
        }

        // --- Generate feedback ---
        public async Task<string> GenerateFeedbackAsync(double score, string subject)
        {
            var prompt = $@"
Потребител получи {score:F1}% резултат по предмет {subject}.
Напиши кратко окуражаващо съобщение (до 30 думи) и 2 конкретни препоръки за подобрение.
Отговори САМО във формат JSON:
{{ ""message"": ""..."", ""tips"": [""..."", ""...""] }}";

            var payload = new
            {
                contents = new[]
                {
            new
            {
                parts = new[]
                {
                    new { text = prompt }
                }
            }
        }
            };

            var req = new HttpRequestMessage(
                HttpMethod.Post,
                $"{_endpointBase}/models/gemini-2.5-flash:generateContent?key={_apiKey}")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            var resp = await _http.SendAsync(req);
            var content = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Gemini API returned {resp.StatusCode}: {content}");

            using var doc = JsonDocument.Parse(content);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            // Чистим евентуални markdown ограждения
            var cleaned = ExtractJson(text ?? "");
            return cleaned;
        }

        public async Task<List<string>> GenerateExplanationsAsync(List<TestQuestion> questions)
        {
            var prompt = @"
For each of the following quiz questions, provide a short 1-2 sentence explanation (in Bulgarian)
why the correct answer is right. Return ONLY valid JSON:
{ ""explanations"": [ ""...reason1..."", ""...reason2..."", ... ] }

Questions:
" + string.Join("\n", questions.Select((q, i) =>
            $"{i + 1}. {q.QuestionText}\nCorrect answer: {q.Options[q.CorrectOptionIndex]}"));

            var payload = new
            {
                contents = new[]
                {
            new
            {
                parts = new[]
                {
                    new { text = prompt }
                }
            }
        }
            };

            var req = new HttpRequestMessage(
                HttpMethod.Post,
                $"{_endpointBase}/models/gemini-2.5-flash:generateContent?key={_apiKey}")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            var resp = await _http.SendAsync(req);
            var content = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Gemini API returned {resp.StatusCode}: {content}");

            using var doc = JsonDocument.Parse(content);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            var cleaned = ExtractJson(text ?? "");
            var explanations = new List<string>();

            try
            {
                using var json = JsonDocument.Parse(cleaned);
                if (json.RootElement.TryGetProperty("explanations", out var arr))
                {
                    explanations = arr.EnumerateArray()
                        .Select(e => e.GetString() ?? "")
                        .ToList();
                }
            }
            catch
            {
                explanations = Enumerable.Repeat("Няма налично обяснение.", questions.Count).ToList();
            }

            return explanations;
        }


        // --- Helpers ---
        private static string ExtractJson(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "{}";

            raw = raw.Trim();

            if (raw.StartsWith("```"))
            {
                var start = raw.IndexOf('{');
                var end = raw.LastIndexOf('}');
                if (start >= 0 && end > start)
                    raw = raw.Substring(start, end - start + 1);
            }

            if (raw.StartsWith("json", StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(4).Trim();

            var s = raw.IndexOf('{');
            var e = raw.LastIndexOf('}');
            return (s >= 0 && e > s) ? raw.Substring(s, e - s + 1) : "{}";
        }

        private class QuizWrapper
        {
            public List<GeminiQuestion>? Questions { get; set; }
        }

        private class GeminiQuestion
        {
            public string? Question { get; set; }
            public List<string>? Options { get; set; }
            public int CorrectIndex { get; set; }
        }
    }
}
