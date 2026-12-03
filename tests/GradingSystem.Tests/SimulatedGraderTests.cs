using GradingSystem.Shared.Grading;
using GradingSystem.Shared.Models;
using Xunit;

namespace GradingSystem.Tests;

public class SimulatedGraderTests
{
    private static Assignment CreateSampleAssignment() => new()
    {
        Id = Guid.NewGuid(),
        Code = "BT01",
        Title = "Tính tổng hai số",
        ExpectedKeywords = "int,Sum,return",
        MinLength = 30,
        MaxScore = 100
    };

    [Fact]
    public void Grade_ValidSubmission_ReturnsFullScore()
    {
        var assignment = CreateSampleAssignment();
        var code = """
            public static class Solution {
                public static int Sum(int a, int b) {
                    return a + b;
                }
            }
            """;

        var result = SimulatedGrader.Grade(assignment, code);

        Assert.Equal(SubmissionStatus.Completed, result.Status);
        Assert.Equal(100, result.Score);
        Assert.Contains("Từ khóa đạt (3/3)", result.Feedback);
    }

    [Fact]
    public void Grade_EmptySubmission_ReturnsZeroScore()
    {
        var assignment = CreateSampleAssignment();

        var result = SimulatedGrader.Grade(assignment, "   ");

        Assert.Equal(SubmissionStatus.Completed, result.Status);
        Assert.Equal(0, result.Score);
        Assert.Contains("Bài nộp trống", result.Feedback);
    }

    [Fact]
    public void Grade_MissingKeywordsAndTodo_DeductsScoreAndMentionsMissing()
    {
        var assignment = CreateSampleAssignment();
        var code = "public static int Sum(int a, int b) { // TODO }";

        var result = SimulatedGrader.Grade(assignment, code);

        Assert.Equal(SubmissionStatus.Completed, result.Status);
        Assert.True(result.Score < 100);
        Assert.Contains("Thiếu từ khóa: return", result.Feedback);
        Assert.Contains("TODO", result.Feedback);
    }
}
