using Xunit;

namespace AccessLauncher.Tests;

public sealed class ExpressionEvaluatorTests
{
    [Theory]
    [InlineData("2+3*4", 14)]
    [InlineData("(2+3)*4", 20)]
    [InlineData("10/4", 2.5)]
    [InlineData("2^10", 1024)]
    [InlineData("sqrt(81)", 9)]
    [InlineData("200*10%", 20)]
    [InlineData("-5+5", 0)]
    [InlineData("12x8", 96)]
    public void TryEvaluate_Computes(string expression, double expected)
    {
        Assert.True(ExpressionEvaluator.TryEvaluate(expression, 0, out var result, out _));
        Assert.Equal(expected, result, precision: 10);
    }

    [Fact]
    public void TryEvaluate_AnsUsesLastAnswer()
    {
        Assert.True(ExpressionEvaluator.TryEvaluate("ans+1", 41, out var result, out _));
        Assert.Equal(42, result);
    }

    [Theory]
    [InlineData("1/0")]
    [InlineData("2+")]
    [InlineData("sqrt(-1)")]
    [InlineData("hello")]
    public void TryEvaluate_RejectsBadInput(string expression)
    {
        Assert.False(ExpressionEvaluator.TryEvaluate(expression, 0, out _, out var error));
        Assert.NotEmpty(error);
    }
}
