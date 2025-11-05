namespace QuizAIModels
{
    public class TestQuestion
    {
        public string QuestionText { get; set; }
        public List<string> Options { get; set; } = new();
        public int CorrectOptionIndex { get; set; }
    }
}
