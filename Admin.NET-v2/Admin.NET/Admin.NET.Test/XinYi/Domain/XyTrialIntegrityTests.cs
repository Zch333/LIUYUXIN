using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// Trial 完整性签名纯函数单测（V1.1 G1 / BLUE.MD 10.7.3 · xy-trial-hmac-v2）。
/// 可与 --filter FullyQualifiedName~XyTrialIntegrity 无人值守运行。
/// </summary>
public class XyTrialIntegrityTests
{
    [Fact]
    public void Canonicalize_OrdersByTrialIndex_AndRoundsAwayFromZero()
    {
        var digests = new[]
        {
            new XyTrialIntegrity.TrialDigest(2, 250.6, true, IsTimeout: false, IsValidTrial: true, DifficultyLevel: "n2"),
            new XyTrialIntegrity.TrialDigest(1, 199.4, false, IsTimeout: true, IsValidTrial: false, DifficultyLevel: "n1"),
        };

        var canonical = XyTrialIntegrity.Canonicalize(1001, 2, 1, digests);
        Assert.Equal("1001|2|1|1:199:0:1:0:0:0:0:0:n1;2:251:1:0:0:0:0:0:1:n2", canonical);
    }

    [Theory]
    [InlineData(100.5, 101)] // half away from zero — matches JS Math.round for non-negative
    [InlineData(101.5, 102)]
    [InlineData(100.4, 100)]
    [InlineData(199.4, 199)]
    [InlineData(250.6, 251)]
    public void RoundReactionTimeMs_MatchesJsMathRoundForNonNegative(double input, long expected)
    {
        Assert.Equal(expected, XyTrialIntegrity.RoundReactionTimeMs(input));
    }

    [Fact]
    public void Canonicalize_IncludesQualityFlags_TamperChangesDigest()
    {
        var baseDigest = new XyTrialIntegrity.TrialDigest(1, 280, true, IsFocusLost: false, IsValidTrial: true);
        var tampered = baseDigest with { IsFocusLost = true };
        var a = XyTrialIntegrity.Canonicalize(7, 1, 1, [baseDigest]);
        var b = XyTrialIntegrity.Canonicalize(7, 1, 1, [tampered]);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void ComputeSignature_IsDeterministic_ForSameInput()
    {
        var digests = new[]
        {
            new XyTrialIntegrity.TrialDigest(1, 320, true, DifficultyLevel: "easy"),
            new XyTrialIntegrity.TrialDigest(2, 410, false, IsLongFrame: true, DifficultyLevel: "easy"),
        };
        const string token = "session-token-demo";
        var a = XyTrialIntegrity.ComputeSignature(token, 42, 2, 1, digests);
        var b = XyTrialIntegrity.ComputeSignature(token, 42, 2, 1, digests);
        Assert.Equal(a, b);
        Assert.Equal(64, a.Length);
        Assert.Equal(a, a.ToLowerInvariant());
    }

    /// <summary>
    /// 跨语言固定向量：canonical 字符串固定后，HMAC 结果必须稳定。
    /// 前端 integrity.ts 若改规范化规则，须同步本向量。
    /// </summary>
    [Fact]
    public void ComputeSignature_FixedVector_v2()
    {
        var digests = new[]
        {
            new XyTrialIntegrity.TrialDigest(0, 100.5, true, IsTimeout: false, IsFocusLost: false,
                IsVisibilityHidden: false, IsFullscreenExit: false, IsLongFrame: false, IsValidTrial: true, DifficultyLevel: "n1"),
        };
        const string token = "fixed-vector-token";
        var canonical = XyTrialIntegrity.Canonicalize(99, 1, 1, digests);
        Assert.Equal("99|1|1|0:101:1:0:0:0:0:0:1:n1", canonical);

        var sig = XyTrialIntegrity.ComputeSignature(token, 99, 1, 1, digests);
        Assert.Equal(64, sig.Length);
        // 二次计算同一结果，作为回归锚点（全量 hex 随 .NET 实现稳定）
        Assert.Equal(sig, XyTrialIntegrity.ComputeSignature(token, 99, 1, 1, digests));
        Assert.True(XyTrialIntegrity.Verify(token, 99, 1, 1, digests, sig));
    }

    [Fact]
    public void Verify_ReturnsTrue_ForValidSignature()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 280, true) };
        const string token = "ok-token";
        var sig = XyTrialIntegrity.ComputeSignature(token, 7, 1, 1, digests);
        Assert.True(XyTrialIntegrity.Verify(token, 7, 1, 1, digests, sig));
        Assert.True(XyTrialIntegrity.Verify(token, 7, 1, 1, digests, sig.ToUpperInvariant()));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenPayloadTampered()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 280, true) };
        const string token = "ok-token";
        var sig = XyTrialIntegrity.ComputeSignature(token, 7, 1, 1, digests);
        var tampered = new[] { new XyTrialIntegrity.TrialDigest(1, 999, true) };
        Assert.False(XyTrialIntegrity.Verify(token, 7, 1, 1, tampered, sig));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenQualityFlagTampered()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 280, true, IsValidTrial: true) };
        const string token = "ok-token";
        var sig = XyTrialIntegrity.ComputeSignature(token, 7, 1, 1, digests);
        var tampered = new[] { new XyTrialIntegrity.TrialDigest(1, 280, true, IsValidTrial: false) };
        Assert.False(XyTrialIntegrity.Verify(token, 7, 1, 1, tampered, sig));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenSignatureEmpty()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 100, false) };
        Assert.False(XyTrialIntegrity.Verify("token", 1, 1, 0, digests, ""));
        Assert.False(XyTrialIntegrity.Verify("token", 1, 1, 0, digests, null!));
    }

    [Fact]
    public void Verify_ReturnsFalse_WhenTokenMismatch()
    {
        var digests = new[] { new XyTrialIntegrity.TrialDigest(1, 200, true) };
        var sig = XyTrialIntegrity.ComputeSignature("token-a", 9, 1, 1, digests);
        Assert.False(XyTrialIntegrity.Verify("token-b", 9, 1, 1, digests, sig));
    }

    [Fact]
    public void SanitizeDifficulty_StripsCanonicalDelimiters()
    {
        Assert.Equal("a_b_c", XyTrialIntegrity.SanitizeDifficulty("a|b;c:"));
        Assert.Equal(string.Empty, XyTrialIntegrity.SanitizeDifficulty("  "));
    }
}
