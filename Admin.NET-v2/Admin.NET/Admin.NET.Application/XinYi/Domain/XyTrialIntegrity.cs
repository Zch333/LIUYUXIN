using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

/// <summary>
/// Trial 上报完整性校验的函数式核心（BLUE.MD 10.7.3 / V1.1 G1）。
///
/// 安全边界（威胁模型）：
/// - sessionToken 由后端下发到浏览器，HMAC 防止无密钥中间层改写与非授权客户端伪造；
/// - 不能防止已持有 sessionToken 的本机被试恶意改数后重签（需服务端流式 trial / 额外可信执行才可进一步收紧）。
/// - 正式运营默认 Strict：缺签、令牌缺失/过期、签名不匹配一律 Fail Fast 拒收。
///
/// 与前端 training-engine/runtime/integrity.ts 保持同构（alg = xy-trial-hmac-v2）。
/// ✅ 纯函数：无副作用、确定性、可单测。
/// </summary>
public static class XyTrialIntegrity
{
    /// <summary>签名不匹配时的审计动作码。</summary>
    public const string ViolationAuditAction = "TrialIntegrityViolation";

    /// <summary>算法/规范化版本（HKDF info 与规范字符串均绑定此版本）。</summary>
    public const string AlgorithmVersion = "xy-trial-hmac-v2";

    /// <summary>
    /// 参与签名的 Trial 摘要（值对象）。
    /// v2 覆盖结果字段 + 质控标记，避免仅改 IsValidTrial/失焦等绕过验签。
    /// </summary>
    public sealed record TrialDigest(
        int TrialIndex,
        double ReactionTimeMs,
        bool IsCorrect,
        bool IsTimeout = false,
        bool IsFocusLost = false,
        bool IsVisibilityHidden = false,
        bool IsFullscreenExit = false,
        bool IsLongFrame = false,
        bool IsValidTrial = true,
        string DifficultyLevel = "");

    /// <summary>
    /// 规范化 Trial 载荷。规则必须与前端 canonicalizeTrials 完全一致。
    /// 反应时：AwayFromZero 取整（与 JS Math.round 在非负 RT 上对齐）。
    /// 格式：sessionId|total|correct|idx:rt:correct:timeout:focus:hidden:fs:long:valid:diff;...
    /// </summary>
    public static string Canonicalize(long sessionId, int totalTrials, int correctTrials, IEnumerable<TrialDigest> trials)
    {
        var body = string.Join(";", trials
            .OrderBy(t => t.TrialIndex)
            .Select(t =>
            {
                var rt = RoundReactionTimeMs(t.ReactionTimeMs);
                var diff = SanitizeDifficulty(t.DifficultyLevel);
                return string.Create(CultureInfo.InvariantCulture,
                    $"{t.TrialIndex}:{rt}:{(t.IsCorrect ? 1 : 0)}:{(t.IsTimeout ? 1 : 0)}:{(t.IsFocusLost ? 1 : 0)}:{(t.IsVisibilityHidden ? 1 : 0)}:{(t.IsFullscreenExit ? 1 : 0)}:{(t.IsLongFrame ? 1 : 0)}:{(t.IsValidTrial ? 1 : 0)}:{diff}");
            }));
        return string.Create(CultureInfo.InvariantCulture, $"{sessionId}|{totalTrials}|{correctTrials}|{body}");
    }

    /// <summary>与 JS Math.round 在非负毫秒 RT 上对齐的取整。</summary>
    public static long RoundReactionTimeMs(double reactionTimeMs) =>
        (long)Math.Round(reactionTimeMs, MidpointRounding.AwayFromZero);

    /// <summary>
    /// 难度字段规范化：分隔符替换为下划线，折叠连续/首尾下划线，限制长度，避免注入 canonical 结构。
    /// 须与前端 training-engine/runtime/integrity.ts 同构。
    /// </summary>
    public static string SanitizeDifficulty(string difficultyLevel)
    {
        if (string.IsNullOrWhiteSpace(difficultyLevel)) return string.Empty;

        var sb = new StringBuilder(difficultyLevel.Length);
        foreach (var ch in difficultyLevel.Trim())
        {
            var c = ch is '|' or ';' or ':' ? '_' : ch;
            // 折叠连续下划线，并跳过开头的下划线
            if (c == '_' && (sb.Length == 0 || sb[^1] == '_'))
                continue;
            sb.Append(c);
        }

        while (sb.Length > 0 && sb[^1] == '_')
            sb.Length--;

        var cleaned = sb.ToString();
        return cleaned.Length <= 32 ? cleaned : cleaned[..32];
    }

    /// <summary>HKDF + HMAC-SHA256，输出小写十六进制。</summary>
    public static string ComputeSignature(
        string sessionToken,
        long sessionId,
        int totalTrials,
        int correctTrials,
        IEnumerable<TrialDigest> trials)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);

        var salt = Encoding.UTF8.GetBytes($"xy-session:{sessionId}");
        var info = Encoding.UTF8.GetBytes(AlgorithmVersion);
        var ikm = Encoding.UTF8.GetBytes(sessionToken);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, salt, info);
        var canonical = Encoding.UTF8.GetBytes(Canonicalize(sessionId, totalTrials, correctTrials, trials));
        var sig = HMACSHA256.HashData(key, canonical);
        return Convert.ToHexString(sig).ToLowerInvariant();
    }

    /// <summary>常量时间比较验签。</summary>
    public static bool Verify(
        string sessionToken,
        long sessionId,
        int totalTrials,
        int correctTrials,
        IEnumerable<TrialDigest> trials,
        string providedSignature)
    {
        if (string.IsNullOrWhiteSpace(providedSignature) || string.IsNullOrWhiteSpace(sessionToken))
            return false;

        try
        {
            var expected = Encoding.UTF8.GetBytes(
                ComputeSignature(sessionToken, sessionId, totalTrials, correctTrials, trials));
            var provided = Encoding.UTF8.GetBytes(providedSignature.Trim().ToLowerInvariant());
            return expected.Length == provided.Length
                && CryptographicOperations.FixedTimeEquals(expected, provided);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
