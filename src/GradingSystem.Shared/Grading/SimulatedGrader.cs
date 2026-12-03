using GradingSystem.Shared.Models;

namespace GradingSystem.Shared.Grading;

public record GradingResult(double Score, string Feedback, SubmissionStatus Status);

/// <summary>
/// Bộ chấm tự động giả lập dựa trên quy tắc từ khóa, độ dài tối thiểu và cấu trúc bài làm.
/// </summary>
public static class SimulatedGrader
{
    public static GradingResult Grade(Assignment assignment, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new GradingResult(
                0,
                "Bài nộp trống. Vui lòng kiểm tra lại nội dung trước khi nộp.",
                SubmissionStatus.Completed);
        }

        var trimmed = content.Trim();
        var maxScore = assignment.MaxScore > 0 ? assignment.MaxScore : 100;

        // 1. Chấm theo từ khóa bắt buộc (60% điểm)
        var keywords = assignment.ExpectedKeywords
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var matchedKeywords = new List<string>();
        var missingKeywords = new List<string>();

        foreach (var keyword in keywords)
        {
            if (trimmed.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                matchedKeywords.Add(keyword);
            }
            else
            {
                missingKeywords.Add(keyword);
            }
        }

        var keywordRatio = keywords.Length == 0
            ? 1.0
            : (double)matchedKeywords.Count / keywords.Length;
        var keywordScore = maxScore * 0.60 * keywordRatio;

        // 2. Chấm theo độ dài tối thiểu (25% điểm)
        var minLen = Math.Max(1, assignment.MinLength);
        var lengthRatio = Math.Min(1.0, (double)trimmed.Length / minLen);
        var lengthScore = maxScore * 0.25 * lengthRatio;

        // 3. Chấm cấu trúc & kiểm tra placeholder (15% điểm)
        var hasStructure = trimmed.Contains('\n') || trimmed.Contains(';') || trimmed.Contains('{');
        var hasTodoPenalty = trimmed.Contains("TODO", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("NotImplementedException", StringComparison.OrdinalIgnoreCase);

        var structureScore = hasStructure ? maxScore * 0.15 : maxScore * 0.05;
        if (hasTodoPenalty)
        {
            structureScore = 0;
        }

        var totalScore = Math.Round(Math.Clamp(keywordScore + lengthScore + structureScore, 0, maxScore), 1);

        var feedbackParts = new List<string>
        {
            $"Điểm đạt được: {totalScore}/{maxScore}."
        };

        if (keywords.Length > 0)
        {
            feedbackParts.Add($"Từ khóa đạt ({matchedKeywords.Count}/{keywords.Length}): {(matchedKeywords.Count > 0 ? string.Join(", ", matchedKeywords) : "không có")}.");
            if (missingKeywords.Count > 0)
            {
                feedbackParts.Add($"Thiếu từ khóa: {string.Join(", ", missingKeywords)}.");
            }
        }

        if (trimmed.Length < minLen)
        {
            feedbackParts.Add($"Độ dài bài làm ({trimmed.Length} ký tự) ngắn hơn mức khuyến nghị ({minLen} ký tự).");
        }

        if (hasTodoPenalty)
        {
            feedbackParts.Add("Phát hiện mã chưa hoàn thiện (TODO / NotImplementedException).");
        }
        else if (totalScore >= maxScore * 0.8)
        {
            feedbackParts.Add("Bài làm đạt yêu cầu tốt.");
        }

        return new GradingResult(totalScore, string.Join(" ", feedbackParts), SubmissionStatus.Completed);
    }
}
