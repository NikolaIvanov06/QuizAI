namespace QuizAIModels
{
    public class UserTestResult
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public DateTime TakenAt { get; set; } = DateTime.UtcNow;
        public string Subject { get; set; } = "";
        public int TotalQuestions { get; set; }
        public int CorrectAnswers { get; set; }
        public double Score { get; set; }
        public string Feedback { get; set; } = "";
        public string Difficulty { get; set; } = "";
        public string BadgeEarned { get; set; } = ""; // optional
    }
}
