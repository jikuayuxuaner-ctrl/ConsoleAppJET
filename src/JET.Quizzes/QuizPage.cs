using JET.Quizzes.Parts;

namespace JET.Quizzes;

// 科目が「ここまでで 1 枚」と決めたまとまり
public sealed record QuizPage(params IReadOnlyList<Section> Sections);
