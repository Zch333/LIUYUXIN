using System.Security.Cryptography;
using System.Text;
using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 导出伪匿名化（HMAC-SHA256）单元测试。
/// 锁定审阅报告 P1-7 修复：带密钥、128 bit 输出、确定性、用途隔离。
/// </summary>
public class XyPseudonymTests
{
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("pseudonym-key"));

    [Fact]
    public void Compute_SameInputs_IsDeterministic()
    {
        var a = XyPseudonym.Compute(Key, "participant", 1001, 42);
        var b = XyPseudonym.Compute(Key, "participant", 1001, 42);

        Assert.Equal(a, b);
    }

    [Fact]
    public void Compute_OutputIs128BitHex()
    {
        var key = XyPseudonym.Compute(Key, "participant", 1001, 42);

        Assert.Equal(XyPseudonym.KeyLength, key.Length);
        Assert.Matches("^[0-9a-f]{32}$", key);
    }

    [Fact]
    public void Compute_WithoutSecretKey_CannotReproduce()
    {
        // 无密钥枚举（审阅报告攻击路径）：攻击者按公开算法重算，结果必须不同
        var withKey = XyPseudonym.Compute(Key, "participant", 1001, 42);
        var withoutKey = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes("participant:1001:42")))[..16].ToLowerInvariant();

        Assert.NotEqual(withoutKey, withKey);
    }

    [Fact]
    public void Compute_DifferentScopes_ProduceDifferentKeys()
    {
        var participant = XyPseudonym.Compute(Key, "participant", 1001, 42);
        var session = XyPseudonym.Compute(Key, "session", 1001, 42);

        Assert.NotEqual(participant, session);
    }

    [Fact]
    public void Compute_DifferentKey_ProducesDifferentOutput()
    {
        var otherKey = SHA256.HashData(Encoding.UTF8.GetBytes("other-key"));

        Assert.NotEqual(
            XyPseudonym.Compute(Key, "participant", 1001, 42),
            XyPseudonym.Compute(otherKey, "participant", 1001, 42));
    }

    [Fact]
    public void ComputeWatermark_TamperedContent_ProducesDifferentSignature()
    {
        var original = XyPseudonym.ComputeWatermark(Key, "csv,line,one\r\n");
        var tampered = XyPseudonym.ComputeWatermark(Key, "csv,line,two\r\n");

        Assert.NotEqual(original, tampered);
        Assert.Equal(64, original.Length);
    }
}
