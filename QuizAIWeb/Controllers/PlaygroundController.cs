using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizAIServices;
using QuizAIModels;
using System.Text.Json;

namespace QuizAIWeb.Controllers
{
    [Authorize]
    public class PlaygroundController : Controller
    {
        private readonly GeminiService _gemini;

        public PlaygroundController(GeminiService gemini)
        {
            _gemini = gemini;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> StartTest(string subject, int grade, string difficulty, int questionCount = 10)
        {
            var questions = await _gemini.GenerateTestAsync(subject, grade, difficulty, questionCount);

            if (questions == null || questions.Count == 0)
            {
                TempData["Error"] = "Gemini не успя да генерира валидни въпроси.";
                return RedirectToAction("Index");
            }

            ViewBag.Subject = subject;
            ViewBag.Grade = grade;
            ViewBag.Difficulty = difficulty;
            return View("TakeTest", questions);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitTest(List<TestQuestion> questions, Dictionary<int, int> userAnswers, string subject, int grade, string difficulty)
        {
            int correct = 0;

            for (int i = 0; i < questions.Count; i++)
            {
                if (userAnswers.ContainsKey(i) && userAnswers[i] == questions[i].CorrectOptionIndex)
                    correct++;
            }

            double score = (double)correct / questions.Count * 100;
            double gradeResult = ConvertScoreToGrade(score);

            // Generate explanations for correct answers
            var explanations = await _gemini.GenerateExplanationsAsync(questions);
            ViewBag.Explanations = explanations;

            // Generate AI feedback
            string feedbackText = await _gemini.GenerateFeedbackAsync(score, subject);
            string message = "Неуспешно зареждане на препоръки.";
            List<string> tips = new() { "Опитайте отново по-късно." };

            try
            {
                using var doc = JsonDocument.Parse(feedbackText);
                var root = doc.RootElement;

                if (root.TryGetProperty("message", out var msg))
                    message = msg.GetString() ?? message;

                if (root.TryGetProperty("tips", out var tipsJson) && tipsJson.ValueKind == JsonValueKind.Array)
                    tips = tipsJson.EnumerateArray().Select(t => t.GetString() ?? "").ToList();
            }
            catch { }

            // Pass everything to the view
            ViewBag.Score = score;
            ViewBag.Grade = gradeResult;
            ViewBag.Subject = subject;
            ViewBag.Message = message;
            ViewBag.Tips = tips;
            ViewBag.Correct = correct;
            ViewBag.Total = questions.Count;
            ViewBag.UserAnswers = userAnswers;
            ViewBag.Questions = questions;

            return View("Result");
        }

        private static double ConvertScoreToGrade(double score)
        {
            if (score < 50) return 2.00;
            if (score < 60) return 3.00;
            if (score < 70) return 4.00;
            if (score < 85) return 5.00;
            return 6.00;
        }
    }
}