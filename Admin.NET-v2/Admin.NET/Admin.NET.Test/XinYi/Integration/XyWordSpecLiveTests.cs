using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Admin.NET.Core;
using Xunit;

namespace Admin.NET.Test.XinYi.Integration;

/// <summary>
/// Word 规格补齐能力的真实 HTTP 端到端集成校验：
/// 星尘兑换目录、匿名探索者排行榜、《个人信息处理报告》、教师端班级焦虑热力图与越权隔离。
/// </summary>
public class XyWordSpecLiveTests
{
    private const string DefaultSm2PublicKey =
        "0484C7466D950E120E5ECE5DD85D0C90EAA85081A3A2BD7C57AE6DC822EFCCBD66620C67B0103FC8DD280E36C3B282977B722AAEC3C56518EDCEBAFB72C5A05312";

    private const long PilotClassId = 1320200000101L;

    private static bool LiveEnabled =>
        string.Equals(Environment.GetEnvironmentVariable("XINYI_HTTP_IT"), "1", StringComparison.Ordinal);

    private static string? ApiBase => Environment.GetEnvironmentVariable("XINYI_API_BASE")?.TrimEnd('/');

    private static string DefaultPassword =>
        Environment.GetEnvironmentVariable("XINYI_TEST_PASSWORD") ?? "Admin.NET++010101";

    [Fact]
    public async Task WordSpec_NewEndpoints_ShouldReturnValidResponses_AndEnforceRoleIsolation()
    {
        Assert.SkipUnless(LiveEnabled && !string.IsNullOrWhiteSpace(ApiBase),
            "Set XINYI_HTTP_IT=1 and XINYI_API_BASE=http://127.0.0.1:5005");

        var ct = TestContext.Current.CancellationToken;
        using var studentClient = await CreateAuthedClientAsync("xinyi_student_ready", ct);
        using var teacherClient = await CreateAuthedClientAsync("xinyi_teacher", ct);

        // 0. 今日待办接口包含动态负荷安全阀字段
        var today = await GetResultAsync(studentClient, "/api/xinyi/client/today", ct);
        Assert.True(today.TryGetProperty("restDayRecommended", out _), "Missing restDayRecommended property");
        Assert.True(today.TryGetProperty("restDayMessage", out _), "Missing restDayMessage property");

        // 1. 星尘兑换目录（含确定性商品 ID）
        var rewards = await GetResultAsync(studentClient, "/api/xinyi/client/stardust/rewards", ct);
        Assert.True(rewards.TryGetProperty("balance", out _), "Missing balance property");
        var rewardList = rewards.GetProperty("items");
        Assert.True(rewardList.GetArrayLength() >= 4, "Expected at least 4 stardust rewards");
        var rewardCodes = rewardList.EnumerateArray().Select(r => r.GetProperty("code").GetString()).ToHashSet();
        Assert.Contains("skin-nebula", rewardCodes);
        Assert.Contains("frame-constellation", rewardCodes);
        Assert.Contains("merch-bookmark", rewardCodes);
        Assert.Contains("merch-notebook", rewardCodes);

        // 2. 《个人信息处理报告》
        var privacyReport = await GetResultAsync(studentClient, "/api/xinyi/client/privacy-report", ct);
        Assert.Equal("SDNU2025-011-PSY", privacyReport.GetProperty("ethicsApprovalNo").GetString());
        Assert.Equal("0531-86180038", privacyReport.GetProperty("supportHotline").GetString());
        Assert.Contains("90", privacyReport.GetProperty("retentionPolicy").GetString() ?? string.Empty);
        Assert.Contains("48", privacyReport.GetProperty("erasureRightsSummary").GetString() ?? string.Empty);

        // 3. 匿名探索者排行榜
        var ranking = await GetResultAsync(studentClient, "/api/xinyi/client/ranking", ct);
        Assert.Equal(JsonValueKind.Array, ranking.ValueKind);
        if (ranking.GetArrayLength() > 0)
        {
            var displayName = ranking[0].GetProperty("displayName").GetString() ?? string.Empty;
            Assert.Contains("探索者", displayName);
        }

        // 4. 教师端班级焦虑热力图（正常访问 + 无真实姓名泄露）
        var heatmap = await GetResultAsync(teacherClient, $"/api/xinyi/teacher/class/{PilotClassId}/anxiety-heatmap", ct);
        var classIdEl = heatmap.GetProperty("classId");
        var actualClassId = classIdEl.ValueKind == JsonValueKind.String ? long.Parse(classIdEl.GetString()!) : classIdEl.GetInt64();
        Assert.Equal(PilotClassId, actualClassId);
        Assert.Equal(JsonValueKind.Array, heatmap.GetProperty("weeks").ValueKind);
        Assert.Equal(JsonValueKind.Array, heatmap.GetProperty("matrix").ValueKind);
        Assert.Equal(JsonValueKind.Array, heatmap.GetProperty("weeklyAverages").ValueKind);
        var heatmapJson = heatmap.GetRawText();
        Assert.DoesNotContain("realName", heatmapJson, StringComparison.OrdinalIgnoreCase);

        // 5. 学生越权访问教师端热力图必须被拒绝
        using var forbiddenResp = await studentClient.GetAsync($"/api/xinyi/teacher/class/{PilotClassId}/anxiety-heatmap", ct);
        var forbiddenBody = await forbiddenResp.Content.ReadAsStringAsync(ct);
        var rejected = !forbiddenResp.IsSuccessStatusCode ||
                       forbiddenBody.Contains("\"code\":403") ||
                       forbiddenBody.Contains("\"code\":401") ||
                       forbiddenBody.Contains("\"code\":400");
        Assert.True(rejected, $"Student must not access teacher heatmap, got {(int)forbiddenResp.StatusCode}: {forbiddenBody}");
    }

    private static async Task<HttpClient> CreateAuthedClientAsync(string account, CancellationToken ct)
    {
        var client = new HttpClient { BaseAddress = new Uri(ApiBase!) };
        var cipher = GMUtil.SM2Encrypt(DefaultSm2PublicKey, DefaultPassword);
        using var resp = await client.PostAsJsonAsync("/api/sysAuth/login", new
        {
            account,
            password = cipher,
            codeId = 0L,
            code = string.Empty
        }, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        Assert.True(resp.IsSuccessStatusCode, $"Login failed for {account}: {body}");
        using var doc = JsonDocument.Parse(body);
        var token = doc.RootElement.GetProperty("result").GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<JsonElement> GetResultAsync(HttpClient client, string url, CancellationToken ct)
    {
        using var resp = await client.GetAsync(url, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        Assert.True(resp.IsSuccessStatusCode, $"GET {url} HTTP {(int)resp.StatusCode}: {body}");
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("code", out var codeEl))
            Assert.True(codeEl.GetInt32() == 200, $"GET {url} returned code {codeEl.GetInt32()}: {body}");
        return root.GetProperty("result").Clone();
    }
}
