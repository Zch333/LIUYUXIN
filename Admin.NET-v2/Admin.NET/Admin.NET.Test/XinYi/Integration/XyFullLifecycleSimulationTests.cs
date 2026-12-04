using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Admin.NET.Application;
using Admin.NET.Core;
using Xunit;

namespace Admin.NET.Test.XinYi.Integration;

/// <summary>
/// 心忆轻训全角色、全功能、全流程自动化仿真模拟测试（真实 HTTP 端到端）。
/// <para>
/// 启用条件：<c>XINYI_HTTP_IT=1</c> 且 <c>XINYI_API_BASE=http://127.0.0.1:5005</c>。
/// 覆盖全部 12 个业务角色、14 个种子账号与 6 大业务域（学生端/教师端/科研端/管理端/合规端/运营端）跨角色闭环。
/// </para>
/// </summary>
[TestCaseOrderer(typeof(XySimulationOrderer))]
public class XyFullLifecycleSimulationTests
{
    private const string DefaultSm2PublicKey =
        "0484C7466D950E120E5ECE5DD85D0C90EAA85081A3A2BD7C57AE6DC822EFCCBD66620C67B0103FC8DD280E36C3B282977B722AAEC3C56518EDCEBAFB72C5A05312";

    private const long PilotSchoolId = 1320200000001L;
    private const long PilotClassId = 1320200000101L;
    private const long PilotProjectId = 1320200000201L;
    private const long ReadyParticipantId = 1320200001001L;
    private const long PendingParticipantId = 1320200001002L;
    private const long BaselineParticipantId = 1320200001003L;

    private static bool LiveEnabled =>
        string.Equals(Environment.GetEnvironmentVariable("XINYI_HTTP_IT"), "1", StringComparison.Ordinal);

    private static string? ApiBase => Environment.GetEnvironmentVariable("XINYI_API_BASE")?.TrimEnd('/');

    private static string DefaultPassword =>
        Environment.GetEnvironmentVariable("XINYI_TEST_PASSWORD") ?? "Admin.NET++010101";

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    [Fact, XySimulationOrder(1)]
    public async Task Simulation_Full_Roles_Features_And_Lifecycle()
    {
        Assert.SkipUnless(LiveEnabled && !string.IsNullOrWhiteSpace(ApiBase),
            "Set XINYI_HTTP_IT=1 and XINYI_API_BASE=http://127.0.0.1:5005");

        var ct = TestContext.Current.CancellationToken;
        var failures = new List<string>();
        var passedSteps = 0;

        async Task Step(string name, Func<Task> action)
        {
            try
            {
                await action();
                passedSteps++;
            }
            catch (Exception ex)
            {
                failures.Add($"[FAIL] {name}: {ex.Message}");
            }
        }

        // ====================================================================
        // 1. 全 12 角色 + 14 种子账号登录验证
        // ====================================================================
        var accounts = new[]
        {
            "xinyi_student_ready",
            "xinyi_student_pending",
            "xinyi_student_baseline",
            "xinyi_teacher",
            "xinyi_class_advisor",
            "xinyi_psychological_commissioner",
            "xinyi_project_owner",
            "xinyi_pi",
            "xinyi_data_analyst",
            "xinyi_school_admin",
            "xinyi_system_admin",
            "xinyi_compliance_officer",
            "xinyi_demo_viewer",
            "xinyi_operation_manager",
        };

        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var anonClient = CreateClient();

        foreach (var acc in accounts)
        {
            await Step($"Auth.Login({acc})", async () =>
            {
                var token = await LoginAsync(anonClient, acc, DefaultPassword, ct);
                Assert.False(string.IsNullOrWhiteSpace(token), $"Empty token for {acc}");
                tokens[acc] = token;
            });
        }

        // Helper to create authenticated HttpClient for any role account
        HttpClient ClientFor(string acc)
        {
            var c = CreateClient();
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens[acc]);
            return c;
        }

        // ====================================================================
        // 2. 跨角色 RBAC 越权矩阵验证（全角色负向权限检查）
        // ====================================================================
        await Step("RBAC.CrossRole_Denied_Matrix", async () =>
        {
            var matrix = new (string Account, HttpMethod Method, string Path, object? Body)[]
            {
                // Student cannot access Teacher/Research/Admin/Compliance/Operation
                ("xinyi_student_ready", HttpMethod.Get, "/api/xinyi/teacher/dashboard", null),
                ("xinyi_student_ready", HttpMethod.Post, "/api/xinyi/research/project/page", new { page = 1, pageSize = 10 }),
                ("xinyi_student_ready", HttpMethod.Post, "/api/xinyi/admin/school/page", new { page = 1, pageSize = 10 }),
                ("xinyi_student_ready", HttpMethod.Post, "/api/xinyi/compliance/audit/page", new { page = 1, pageSize = 10 }),
                ("xinyi_student_ready", HttpMethod.Get, "/api/xinyi/operation/dashboard", null),

                // Teacher cannot access Student/Research/Admin/Compliance/Operation
                ("xinyi_teacher", HttpMethod.Get, "/api/xinyi/client/me", null),
                ("xinyi_teacher", HttpMethod.Post, "/api/xinyi/research/project/page", new { page = 1, pageSize = 10 }),
                ("xinyi_teacher", HttpMethod.Post, "/api/xinyi/admin/school/page", new { page = 1, pageSize = 10 }),
                ("xinyi_teacher", HttpMethod.Post, "/api/xinyi/compliance/export/page", new { page = 1, pageSize = 10 }),
                ("xinyi_teacher", HttpMethod.Get, "/api/xinyi/operation/dashboard", null),

                // DataAnalyst is read-only in Research: denied on ResearchManager write endpoints
                ("xinyi_data_analyst", HttpMethod.Post, "/api/xinyi/research/project", new { projectName = "Denied", projectCode = "DENY-1", sampleTarget = 10 }),
                ("xinyi_data_analyst", HttpMethod.Post, "/api/xinyi/research/data-lock", new { projectId = PilotProjectId, lockReason = "denied" }),
                ("xinyi_data_analyst", HttpMethod.Post, "/api/xinyi/admin/school/page", new { page = 1, pageSize = 10 }),

                // Compliance cannot call Student/Admin/Operation write
                ("xinyi_compliance_officer", HttpMethod.Get, "/api/xinyi/client/me", null),
                ("xinyi_compliance_officer", HttpMethod.Post, "/api/xinyi/admin/school", new { name = "Denied", code = "DENY" }),
                ("xinyi_compliance_officer", HttpMethod.Get, "/api/xinyi/operation/dashboard", null),

                // Operation cannot call Student/Compliance/Research
                ("xinyi_operation_manager", HttpMethod.Get, "/api/xinyi/client/me", null),
                ("xinyi_operation_manager", HttpMethod.Post, "/api/xinyi/compliance/audit/page", new { page = 1, pageSize = 10 }),
                ("xinyi_operation_manager", HttpMethod.Post, "/api/xinyi/research/project/page", new { page = 1, pageSize = 10 }),

                // DemoViewer denied on operational/private endpoints
                ("xinyi_demo_viewer", HttpMethod.Get, "/api/xinyi/client/me", null),
                ("xinyi_demo_viewer", HttpMethod.Post, "/api/xinyi/admin/school", new { name = "DemoDenied", code = "DD" }),
                ("xinyi_demo_viewer", HttpMethod.Post, "/api/xinyi/compliance/export/approve", new { id = 1L, approved = true }),
            };

            var rbacErrors = new List<string>();
            foreach (var (acc, method, path, body) in matrix)
            {
                using var c = ClientFor(acc);
                using var req = new HttpRequestMessage(method, path);
                if (body is not null) req.Content = JsonContent.Create(body);
                using var resp = await c.SendAsync(req, ct);
                if (!IsDenied(resp, await resp.Content.ReadAsStringAsync(ct)))
                {
                    rbacErrors.Add($"{acc} unexpectedly allowed on {method} {path} (HTTP {(int)resp.StatusCode})");
                }
            }
            Assert.True(rbacErrors.Count == 0, string.Join("; ", rbacErrors));
        });

        // ====================================================================
        // 3. 学生端（已就绪 XY-001）全流程：信息/今日任务/设备检测/训练Session/上传Trial/完成/成长/报告/排行榜/消息/数据申请
        // ====================================================================
        long readySessionId = 0;
        long studentDataRequestId = 0;
        long importedDeleteReqId = 0;

        using (var stuReady = ClientFor("xinyi_student_ready"))
        {
            await Step("Client.Ready.Me", async () =>
            {
                var res = await GetResultAsync(stuReady, "/api/xinyi/client/me", ct);
                Assert.Equal("xinyi_student_ready", res.GetProperty("account").GetString());
            });

            long firstTaskId = 1320200000301L;
            await Step("Client.Ready.Today_And_TodayPlan", async () =>
            {
                var today = await GetResultAsync(stuReady, "/api/xinyi/client/today", ct);
                var plan = await GetResultAsync(stuReady, "/api/xinyi/client/training/today-plan", ct);
                if (plan.TryGetProperty("tasks", out var tasks) && tasks.ValueKind == JsonValueKind.Array && tasks.GetArrayLength() > 0)
                {
                    firstTaskId = ReadInt64(tasks[0].GetProperty("taskId"));
                }
                Assert.True(today.ValueKind == JsonValueKind.Object);
            });

            await Step("Client.Ready.DeviceCheck_Config_And_Submit", async () =>
            {
                var cfg = await GetResultAsync(stuReady, "/api/xinyi/client/device/check-config", ct);
                Assert.True(cfg.ValueKind == JsonValueKind.Object);

                await PostResultAsync(stuReady, "/api/xinyi/client/device/check-result", new
                {
                    resultLevel = "Passed",
                    browser = "Chrome 130",
                    os = "Linux",
                    screen = "1920x1080",
                    dpr = 1.0m,
                    fullscreenSupported = true,
                    audioOk = true,
                    networkLatencyMs = 24.5m,
                    fpsEstimate = 60.0m,
                    rawJson = "{\"sim\":true}"
                }, ct);
            });

            await Step("Client.Ready.Training_FullLifecycle_Start_Upload_Finish", async () =>
            {
                var taskCfg = await GetResultAsync(stuReady, $"/api/xinyi/client/training/task/{firstTaskId}", ct);
                Assert.Equal(firstTaskId, ReadInt64(taskCfg.GetProperty("taskId")));

                var startOut = await PostResultAsync(stuReady, "/api/xinyi/client/training/session/start", new
                {
                    taskId = firstTaskId,
                    taskType = 1
                }, ct);
                readySessionId = ReadInt64(startOut.GetProperty("sessionId"));
                var sessionToken = startOut.GetProperty("sessionToken").GetString()!;
                Assert.True(readySessionId > 0, "Expected valid sessionId");
                Assert.False(string.IsNullOrWhiteSpace(sessionToken), "Expected non-empty sessionToken");

                var now = DateTime.UtcNow;
                var trials = Enumerable.Range(1, 10).Select(i => new
                {
                    taskId = firstTaskId,
                    trialIndex = i,
                    trialType = i % 2 == 0 ? "Target" : "NonTarget",
                    difficultyLevel = "L1",
                    stimulusType = "Text",
                    stimulusContent = $"Stim-{i}",
                    stimulusPayloadJson = "{}",
                    scheduledShowTime = i * 1000.0,
                    actualShowTime = i * 1000.0 + 2.0,
                    timingErrorMs = 2.0,
                    responseTime = i * 1000.0 + 420.0,
                    reactionTimeMs = 420.0 + i * 5,
                    keyPressed = "F",
                    isCorrect = i <= 8,
                    isTimeout = false,
                    isFocusLost = false,
                    isVisibilityHidden = false,
                    isFullscreenExit = false,
                    isLongFrame = false,
                    isValidTrial = true
                }).ToList();

                // 负向验签测试：无签名上报必须快速拒收且不引发 SQLite 死锁
                using (var badResp = await stuReady.PostAsJsonAsync("/api/xinyi/client/training/session/upload", new
                {
                    sessionId = readySessionId,
                    projectId = PilotProjectId,
                    participantId = ReadyParticipantId,
                    taskId = firstTaskId,
                    startTime = now.AddMinutes(-3),
                    endTime = now,
                    totalTrialsCount = 10,
                    correctTrialsCount = 8,
                    averageReactionTime = 445.0m,
                    trials
                }, ct))
                {
                    Assert.True(IsErrorEnvelopeOrNon2xx(badResp, await badResp.Content.ReadAsStringAsync(ct)));
                }

                // 正向验签上传：使用服务端下发的 sessionToken 计算真实 HMAC-SHA256 签名
                var digests = trials.Select(t => new XyTrialIntegrity.TrialDigest(
                    t.trialIndex, t.reactionTimeMs, t.isCorrect,
                    IsTimeout: t.isTimeout, IsFocusLost: t.isFocusLost,
                    IsVisibilityHidden: t.isVisibilityHidden, IsFullscreenExit: t.isFullscreenExit,
                    IsLongFrame: t.isLongFrame, IsValidTrial: t.isValidTrial,
                    DifficultyLevel: t.difficultyLevel)).ToList();
                var signature = XyTrialIntegrity.ComputeSignature(sessionToken, readySessionId, 10, 8, digests);

                await PostResultAsync(stuReady, "/api/xinyi/client/training/session/upload", new
                {
                    sessionId = readySessionId,
                    projectId = PilotProjectId,
                    participantId = ReadyParticipantId,
                    taskId = firstTaskId,
                    startTime = now.AddMinutes(-3),
                    endTime = now,
                    totalTrialsCount = 10,
                    correctTrialsCount = 8,
                    averageReactionTime = 445.0m,
                    deviceCheckSnapshotJson = "{\"fps\":60}",
                    qualityTelemetryJson = "{\"focusLost\":0}",
                    integritySignature = signature,
                    trials
                }, ct);

                await PostResultAsync(stuReady, "/api/xinyi/client/training/session/finish", new { id = readySessionId }, ct);
            });

            await Step("Client.Ready.Growth_Report_Ranking_Notifications", async () =>
            {
                var growth = await GetResultAsync(stuReady, "/api/xinyi/client/growth/summary", ct);
                Assert.True(growth.ValueKind == JsonValueKind.Object);

                var report = await GetResultAsync(stuReady, "/api/xinyi/client/report/my", ct);
                Assert.True(report.ValueKind == JsonValueKind.Object);

                var ranking = await GetResultAsync(stuReady, "/api/xinyi/client/ranking", ct);
                Assert.True(ranking.ValueKind == JsonValueKind.Array);

                var notifs = await GetResultAsync(stuReady, "/api/xinyi/client/notification/list?page=1&pageSize=10", ct);
                Assert.True(notifs.ValueKind == JsonValueKind.Object);

                await PostResultAsync(stuReady, "/api/xinyi/client/notification/read-all", new { }, ct);
            });

            await Step("Client.Ready.Submit_Personal_DataRequest", async () =>
            {
                var reqId = await PostResultAsync(stuReady, "/api/xinyi/client/data-request", new
                {
                    requestType = 1, // Export
                    reason = "自动化仿真：申请导出本人训练与测评数据副本"
                }, ct);
                studentDataRequestId = ReadInt64(reqId);
                Assert.True(studentDataRequestId > 0);
            });
        }

        // ====================================================================
        // 4. 学生端（待同意 XY-002）全门控流程：拦截未同意 -> 签署知情同意 -> 管理员确认监护人授权 -> 提交T0基线 -> 解锁训练
        // ====================================================================
        using (var stuPending = ClientFor("xinyi_student_pending"))
        using (var schoolAdmin = ClientFor("xinyi_school_admin"))
        {
            await Step("Client.Pending.Gate_Blocks_StartSession_Before_Consent", async () =>
            {
                using var resp = await stuPending.PostAsJsonAsync("/api/xinyi/client/training/session/start", new { taskId = 1320200000301L, taskType = 1 }, ct);
                var body = await resp.Content.ReadAsStringAsync(ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(resp, body), $"Expected gate block before consent, got HTTP {(int)resp.StatusCode}: {body}");
            });

            await Step("Client.Pending.Consent_Sign_And_Admin_GuardianConfirm", async () =>
            {
                var consent = await GetResultAsync(stuPending, "/api/xinyi/client/consent/current", ct);
                var templateId = ReadInt64(consent.GetProperty("templateId"));
                Assert.True(templateId > 0);

                await PostResultAsync(stuPending, "/api/xinyi/client/consent/sign", new
                {
                    templateId,
                    confirmed = true,
                    signatureHash = "sim-consent-hash-xy002"
                }, ct);

                // Still blocked because minor needs guardian consent
                using var resp2 = await stuPending.PostAsJsonAsync("/api/xinyi/client/training/session/start", new { taskId = 1320200000301L, taskType = 1 }, ct);
                var body2 = await resp2.Content.ReadAsStringAsync(ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(resp2, body2), $"Expected guardian consent gate block, got HTTP {(int)resp2.StatusCode}: {body2}");

                // School admin confirms guardian consent
                await PostResultAsync(schoolAdmin, "/api/xinyi/admin/guardian-consent", new
                {
                    participantId = PendingParticipantId,
                    guardianName = "仿真监护人王家长",
                    status = (int)XyConsentStatusEnum.OfflineGuardianConfirmed
                }, ct);

                // XY-002 now completes T0 baseline scale to become 100% ready for RCT & DataLock
                var todos2 = await GetResultAsync(stuPending, "/api/xinyi/client/scale/todo", ct);
                if (todos2.ValueKind == JsonValueKind.Array && todos2.GetArrayLength() > 0)
                {
                    var sId2 = ReadInt64(todos2[0].GetProperty("scaleId"));
                    var tp2 = todos2[0].GetProperty("timePoint").GetInt32();
                    var det2 = await GetResultAsync(stuPending, $"/api/xinyi/client/scale/detail/{sId2}", ct);
                    var ans2 = new List<object>();
                    foreach (var q in det2.GetProperty("questions").EnumerateArray())
                    {
                        var firstOpt = q.GetProperty("options")[0];
                        ans2.Add(new
                        {
                            questionId = ReadInt64(q.GetProperty("questionId")),
                            optionId = ReadInt64(firstOpt.GetProperty("optionId")),
                            score = firstOpt.GetProperty("score").GetDecimal()
                        });
                    }
                    await PostResultAsync(stuPending, "/api/xinyi/client/scale/submit", new
                    {
                        scaleId = sId2,
                        timePoint = tp2,
                        answers = ans2
                    }, ct);
                }
            });
        }

        // ====================================================================
        // 5. 学生端（待T0基线 XY-003）高分触发风险预警 -> 教师端全功能处理 + 班主任/心理委员查看
        // ====================================================================
        long baselineResponseId = 0;
        using (var stuBaseline = ClientFor("xinyi_student_baseline"))
        {
            await Step("Client.Baseline.Gate_Blocks_Training_Before_T0", async () =>
            {
                using var resp = await stuBaseline.PostAsJsonAsync("/api/xinyi/client/training/session/start", new { taskId = 1320200000301L, taskType = 1 }, ct);
                var body = await resp.Content.ReadAsStringAsync(ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(resp, body), $"Expected baseline gate block, got HTTP {(int)resp.StatusCode}: {body}");
            });

            await Step("Client.Baseline.Submit_HighRisk_T0_Scale", async () =>
            {
                var todos = await GetResultAsync(stuBaseline, "/api/xinyi/client/scale/todo", ct);
                Assert.True(todos.ValueKind == JsonValueKind.Array && todos.GetArrayLength() > 0, "Expected at least 1 todo scale for XY-003");
                var firstScaleId = ReadInt64(todos[0].GetProperty("scaleId"));
                var timePoint = todos[0].GetProperty("timePoint").GetInt32();

                var detail = await GetResultAsync(stuBaseline, $"/api/xinyi/client/scale/detail/{firstScaleId}", ct);
                var questions = detail.GetProperty("questions");
                var answers = new List<object>();
                foreach (var q in questions.EnumerateArray())
                {
                    var qId = ReadInt64(q.GetProperty("questionId"));
                    var opts = q.GetProperty("options");
                    // Pick highest-score option to test risk alert trigger
                    JsonElement bestOpt = default;
                    decimal maxScore = decimal.MinValue;
                    foreach (var o in opts.EnumerateArray())
                    {
                        var sc = o.GetProperty("score").GetDecimal();
                        if (sc >= maxScore) { maxScore = sc; bestOpt = o; }
                    }
                    answers.Add(new
                    {
                        questionId = qId,
                        optionId = ReadInt64(bestOpt.GetProperty("optionId")),
                        score = maxScore
                    });
                }

                var respId = await PostResultAsync(stuBaseline, "/api/xinyi/client/scale/submit", new
                {
                    scaleId = firstScaleId,
                    timePoint,
                    answers
                }, ct);
                baselineResponseId = ReadInt64(respId);
                Assert.True(baselineResponseId > 0);
            });
        }

        // ====================================================================
        // 6. 教师端全角色（教师/班主任/心理委员）全功能流程
        // ====================================================================
        using (var teacher = ClientFor("xinyi_teacher"))
        using (var advisor = ClientFor("xinyi_class_advisor"))
        using (var commissioner = ClientFor("xinyi_psychological_commissioner"))
        {
            await Step("Teacher.Dashboard_Classes_Summary_Trend_Lists_WeeklyReport", async () =>
            {
                var dash = await GetResultAsync(teacher, "/api/xinyi/teacher/dashboard", ct);
                Assert.True(dash.ValueKind == JsonValueKind.Object);

                var opts = await GetResultAsync(teacher, "/api/xinyi/teacher/class/options", ct);
                Assert.True(opts.ValueKind == JsonValueKind.Array);

                var summary = await GetResultAsync(teacher, $"/api/xinyi/teacher/class/{PilotClassId}/summary", ct);
                Assert.True(summary.ValueKind == JsonValueKind.Object);

                var trend = await GetResultAsync(teacher, $"/api/xinyi/teacher/class/{PilotClassId}/training-trend?days=7", ct);
                Assert.True(trend.ValueKind == JsonValueKind.Object);

                var pSummary = await GetResultAsync(teacher, $"/api/xinyi/teacher/participant/{ReadyParticipantId}/summary", ct);
                Assert.True(pSummary.ValueKind == JsonValueKind.Object);

                var attn = await GetResultAsync(teacher, $"/api/xinyi/teacher/attention-list?classId={PilotClassId}", ct);
                Assert.True(attn.ValueKind == JsonValueKind.Array);

                var inactive = await GetResultAsync(teacher, $"/api/xinyi/teacher/inactive-list?classId={PilotClassId}", ct);
                Assert.True(inactive.ValueKind == JsonValueKind.Array);

                var recheck = await GetResultAsync(teacher, "/api/xinyi/teacher/recheck-reminders?days=14", ct);
                Assert.True(recheck.ValueKind == JsonValueKind.Array);

                var weekly = await GetResultAsync(teacher, "/api/xinyi/teacher/weekly-report", ct);
                Assert.True(weekly.ValueKind == JsonValueKind.Object);
            });

            await Step("Teacher.RiskList_HandleRisk_And_CreateReferral", async () =>
            {
                var riskList = await GetResultAsync(teacher, $"/api/xinyi/teacher/class/{PilotClassId}/risk-list", ct);
                Assert.True(riskList.ValueKind == JsonValueKind.Array);

                long? alertId = null;
                long refParticipantId = BaselineParticipantId;
                foreach (var r in riskList.EnumerateArray())
                {
                    if (r.TryGetProperty("alertId", out var aid) && aid.ValueKind is JsonValueKind.Number or JsonValueKind.String)
                    {
                        alertId = ReadInt64(aid);
                        if (r.TryGetProperty("participantId", out var pidProp) && pidProp.ValueKind is JsonValueKind.Number or JsonValueKind.String)
                            refParticipantId = ReadInt64(pidProp);
                        break;
                    }
                    if (r.TryGetProperty("id", out var idProp) && idProp.ValueKind is JsonValueKind.Number or JsonValueKind.String)
                    {
                        alertId = ReadInt64(idProp);
                        if (r.TryGetProperty("participantId", out var pidProp) && pidProp.ValueKind is JsonValueKind.Number or JsonValueKind.String)
                            refParticipantId = ReadInt64(pidProp);
                        break;
                    }
                }

                if (alertId.HasValue && alertId.Value > 0)
                {
                    // 并发闸门：两名教师同时处理同一预警，只允许一个成功，另一个必须被拒且不重复写随访记录
                    var handlePayload = new
                    {
                        alertId = alertId.Value,
                        followupMethod = 1,
                        interviewSummary = "自动化仿真面谈：已安抚情绪并安排复查",
                        isReferralTriggered = false,
                        recheckDays = 7
                    };
                    var handleResponses = await Task.WhenAll(
                        teacher.PostAsJsonAsync("/api/xinyi/teacher/risk/handle", handlePayload, ct),
                        teacher.PostAsJsonAsync("/api/xinyi/teacher/risk/handle", handlePayload, ct));
                    var handleSuccesses = 0;
                    foreach (var resp in handleResponses)
                    {
                        using (resp)
                        {
                            if (!IsErrorEnvelopeOrNon2xx(resp, await resp.Content.ReadAsStringAsync(ct))) handleSuccesses++;
                        }
                    }
                    Assert.True(handleSuccesses == 1, $"Concurrent HandleRisk must succeed exactly once, got {handleSuccesses}");
                }

                var refId = await PostResultAsync(teacher, "/api/xinyi/teacher/referral/create", new
                {
                    participantId = refParticipantId,
                    alertId,
                    referralTo = "校心理健康中心",
                    remark = "自动化仿真转介验证"
                }, ct);
                Assert.True(ReadInt64(refId) > 0);

                var refPage = await PostResultAsync(teacher, "/api/xinyi/teacher/referral/page", new { page = 1, pageSize = 10 }, ct);
                Assert.True(refPage.GetProperty("total").GetInt32() >= 1);
            });

            await Step("ClassAdvisor_And_Commissioner_Access_TeacherEndpoints", async () =>
            {
                var advDash = await GetResultAsync(advisor, "/api/xinyi/teacher/dashboard", ct);
                Assert.True(advDash.ValueKind == JsonValueKind.Object);

                var comDash = await GetResultAsync(commissioner, "/api/xinyi/teacher/dashboard", ct);
                Assert.True(comDash.ValueKind == JsonValueKind.Object);
            });
        }

        // ====================================================================
        // 7. 管理端（学校管理员 & 系统管理员）全 CRUD + 学生开户全流程
        // ====================================================================
        using (var sysAdmin = ClientFor("xinyi_system_admin"))
        {
            await Step("Admin.School_And_Class_CRUD", async () =>
            {
                var sId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/school", new
                {
                    name = "仿真实验中学",
                    code = "SIM-SCH-01",
                    contactName = "张老师",
                    contactPhone = "13800001111",
                    remark = "自动化仿真"
                }, ct));
                Assert.True(sId > 0);

                await PostResultAsync(sysAdmin, "/api/xinyi/admin/school/page", new { page = 1, pageSize = 10, keyword = "仿真实验中学" }, ct);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/school", new
                {
                    id = sId,
                    name = "仿真实验中学(更新)",
                    code = "SIM-SCH-01",
                    contactName = "李老师",
                    contactPhone = "13800002222",
                    remark = "已更新"
                }, ct);

                var cId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/class", new
                {
                    schoolId = sId,
                    name = "仿真初二(1)班"
                }, ct));
                Assert.True(cId > 0);

                await PostResultAsync(sysAdmin, "/api/xinyi/admin/class/page", new { page = 1, pageSize = 10, schoolId = sId }, ct);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/class", new
                {
                    id = cId,
                    schoolId = sId,
                    name = "仿真初二(1)班-更新"
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/class/{cId}", ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/school/{sId}", ct);

                var userOpts = await GetResultAsync(sysAdmin, "/api/xinyi/admin/user/options", ct);
                Assert.True(userOpts.ValueKind == JsonValueKind.Array);
            });

            await Step("Admin.Account_Provision_Readiness_Lifecycle_And_LoginVerify", async () =>
            {
                var init = await GetResultAsync(sysAdmin, "/api/xinyi/admin/account/form-init", ct);
                Assert.True(init.ValueKind == JsonValueKind.Object);

                var created = await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/create", new
                {
                    account = "xinyi_sim_stu_001",
                    realName = "仿真新生001",
                    password = DefaultPassword,
                    projectId = PilotProjectId,
                    schoolId = PilotSchoolId,
                    classId = PilotClassId,
                    participantNo = "XY-SIM-001",
                    gradeName = "初一",
                    gender = "Female",
                    ageRange = "12-14岁",
                    isMinor = true
                }, ct);
                var newParticipantId = ReadInt64(created.GetProperty("participantId"));
                Assert.True(newParticipantId > 0);

                // Verify new student can actually log in and complete onboarding!
                var newStuToken = await LoginAsync(anonClient, "xinyi_sim_stu_001", DefaultPassword, ct);
                Assert.False(string.IsNullOrWhiteSpace(newStuToken));
                using (var newStu = CreateClient())
                {
                    newStu.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newStuToken);
                    var cNew = await GetResultAsync(newStu, "/api/xinyi/client/consent/current", ct);
                    await PostResultAsync(newStu, "/api/xinyi/client/consent/sign", new
                    {
                        templateId = ReadInt64(cNew.GetProperty("templateId")),
                        confirmed = true,
                        signatureHash = "sim-new-stu-hash"
                    }, ct);
                    await PostResultAsync(sysAdmin, "/api/xinyi/admin/guardian-consent", new
                    {
                        participantId = newParticipantId,
                        guardianName = "仿真新生家长",
                        status = (int)XyConsentStatusEnum.OfflineGuardianConfirmed
                    }, ct);
                    var tNew = await GetResultAsync(newStu, "/api/xinyi/client/scale/todo", ct);
                    if (tNew.ValueKind == JsonValueKind.Array && tNew.GetArrayLength() > 0)
                    {
                        var sNewId = ReadInt64(tNew[0].GetProperty("scaleId"));
                        var tpNew = tNew[0].GetProperty("timePoint").GetInt32();
                        var dNew = await GetResultAsync(newStu, $"/api/xinyi/client/scale/detail/{sNewId}", ct);
                        var aNew = new List<object>();
                        foreach (var q in dNew.GetProperty("questions").EnumerateArray())
                        {
                            var fo = q.GetProperty("options")[0];
                            aNew.Add(new { questionId = ReadInt64(q.GetProperty("questionId")), optionId = ReadInt64(fo.GetProperty("optionId")), score = fo.GetProperty("score").GetDecimal() });
                        }
                        await PostResultAsync(newStu, "/api/xinyi/client/scale/submit", new { scaleId = sNewId, timePoint = tpNew, answers = aNew }, ct);
                    }
                }

                var readiness = await GetResultAsync(sysAdmin, $"/api/xinyi/admin/account/readiness?participantId={newParticipantId}", ct);
                Assert.True(readiness.ValueKind == JsonValueKind.Object);

                await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/disable", new { participantIds = new[] { newParticipantId } }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/enable", new { participantIds = new[] { newParticipantId } }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/reset-password", new { participantIds = new[] { newParticipantId } }, ct);

                await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/candidate/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/participant/page", new { page = 1, pageSize = 10 }, ct);
            });

            await Step("Admin.ConsentTemplate_Scale_Task_Plan_Content_RiskRule_Audit_CRUD", async () =>
            {
                // Consent template CRUD (POST -> GET -> PUT -> DELETE)
                var tplId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/consent-template", new
                {
                    title = "仿真知情同意模板",
                    version = "v9.9",
                    content = "测试知情同意正文内容",
                    isEnabled = false
                }, ct));
                Assert.True(tplId > 0);
                await GetResultAsync(sysAdmin, $"/api/xinyi/admin/consent-template/{tplId}", ct);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/consent-template", new
                {
                    id = tplId,
                    title = "仿真知情同意模板(更新)",
                    version = "v9.9",
                    content = "更新后的知情同意正文",
                    isEnabled = false
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/consent-template/{tplId}", ct);

                // Scale + Question + Option CRUD (POST -> PUT -> GET -> DELETE)
                var scId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/scale", new
                {
                    name = "仿真量表",
                    code = "SIM-SCALE-01",
                    version = "v1.0",
                    isEnabled = true
                }, ct));
                Assert.True(scId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/scale", new
                {
                    id = scId,
                    name = "仿真量表(更新)",
                    code = "SIM-SCALE-01",
                    version = "v1.1",
                    isEnabled = true
                }, ct);

                var qId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/scale/question", new
                {
                    scaleId = scId,
                    sortNo = 1,
                    questionText = "仿真题目1",
                    dimension = "Anxiety"
                }, ct));
                Assert.True(qId > 0);

                var oId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/scale/option", new
                {
                    questionId = qId,
                    optionCode = "A",
                    optionText = "完全符合",
                    score = 4m,
                    sortNo = 1
                }, ct));
                Assert.True(oId > 0);

                await GetResultAsync(sysAdmin, $"/api/xinyi/admin/scale/{scId}/question/list", ct);
                await GetResultAsync(sysAdmin, $"/api/xinyi/admin/scale/question/{qId}/option/list", ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/scale/option/{oId}", ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/scale/question/{qId}", ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/scale/{scId}", ct);

                // Task CRUD
                var taskId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/task", new
                {
                    name = "仿真训练任务",
                    taskType = 1,
                    version = "v1.0",
                    paramsJson = "{\"totalTrials\":10}",
                    difficultyRuleJson = "{\"minN\":1}",
                    isEnabled = true
                }, ct));
                Assert.True(taskId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/task", new
                {
                    id = taskId,
                    name = "仿真训练任务(更新)",
                    taskType = 1,
                    version = "v1.1",
                    paramsJson = "{\"totalTrials\":12}",
                    difficultyRuleJson = "{\"minN\":1}",
                    isEnabled = true
                }, ct);

                // Stimulus CRUD (linked to taskId)
                var stimId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/stimulus", new
                {
                    taskId,
                    materialType = "Text",
                    content = "阳光",
                    valence = "Positive",
                    isEnabled = true
                }, ct));
                Assert.True(stimId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/stimulus", new
                {
                    id = stimId,
                    taskId,
                    materialType = "Text",
                    content = "温暖",
                    valence = "Positive",
                    isEnabled = true
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/stimulus/{stimId}", ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/task/{taskId}", ct);

                // Training Plan CRUD
                var planId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/training-plan", new
                {
                    name = "仿真训练计划",
                    projectId = PilotProjectId,
                    startDate = DateTime.UtcNow.Date,
                    endDate = DateTime.UtcNow.Date.AddDays(14),
                    isEnabled = false
                }, ct));
                Assert.True(planId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/training-plan", new
                {
                    id = planId,
                    name = "仿真训练计划(更新)",
                    projectId = PilotProjectId,
                    startDate = DateTime.UtcNow.Date,
                    endDate = DateTime.UtcNow.Date.AddDays(21),
                    isEnabled = false
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/training-plan/{planId}", ct);

                // Control Content CRUD
                var contentId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/content", new
                {
                    projectId = PilotProjectId,
                    title = "仿真对照阅读",
                    content = "这是一段用于对照组阅读测试的科普短文。",
                    isEnabled = true
                }, ct));
                Assert.True(contentId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/content", new
                {
                    id = contentId,
                    projectId = PilotProjectId,
                    title = "仿真对照阅读(更新)",
                    content = "更新后的科普短文内容。",
                    isEnabled = true
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/content/{contentId}", ct);

                // Risk Rule CRUD
                var ruleId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/risk-rule", new
                {
                    name = "仿真风险规则",
                    riskLevel = 2,
                    ruleJson = "{\"minScore\":20}",
                    isEnabled = false
                }, ct));
                Assert.True(ruleId > 0);
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/risk-rule", new
                {
                    id = ruleId,
                    name = "仿真风险规则(更新)",
                    riskLevel = 3,
                    ruleJson = "{\"minScore\":25}",
                    isEnabled = false
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/risk-rule/{ruleId}", ct);

                // Batch Student Account Import
                var importRes = await PostResultAsync(sysAdmin, "/api/xinyi/admin/account/import", new
                {
                    rows = new[]
                    {
                        new
                        {
                            rowNo = 1,
                            account = "xinyi_sim_imp_001",
                            realName = "仿真导入生001",
                            password = DefaultPassword,
                            projectId = PilotProjectId,
                            schoolId = PilotSchoolId,
                            classId = PilotClassId,
                            participantNo = "XY-IMP-001",
                            gradeName = "初一",
                            gender = "Male",
                            ageRange = "12-14岁",
                            isMinor = false
                        }
                    }
                }, ct);
                Assert.True(importRes.GetProperty("successCount").GetInt32() == 1, $"Expected 1 imported student, got {importRes}");
                var impToken = await LoginAsync(anonClient, "xinyi_sim_imp_001", DefaultPassword, ct);
                using (var impCli = CreateClient())
                {
                    impCli.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", impToken);
                    var cImp = await GetResultAsync(impCli, "/api/xinyi/client/consent/current", ct);
                    await PostResultAsync(impCli, "/api/xinyi/client/consent/sign", new
                    {
                        templateId = ReadInt64(cImp.GetProperty("templateId")),
                        confirmed = true,
                        signatureHash = "sim-imp-hash"
                    }, ct);
                    // Submit a PIPL Delete (erasure) request for the imported student to verify full anonymization loop later
                    importedDeleteReqId = ReadInt64(await PostResultAsync(impCli, "/api/xinyi/client/data-request", new
                    {
                        requestType = (int)XyDataRequestTypeEnum.Delete,
                        reason = "自动化仿真 PIPL 擦除闭环验证"
                    }, ct));
                    Assert.True(importedDeleteReqId > 0);

                    var tImp = await GetResultAsync(impCli, "/api/xinyi/client/scale/todo", ct);
                    if (tImp.ValueKind == JsonValueKind.Array && tImp.GetArrayLength() > 0)
                    {
                        var sImpId = ReadInt64(tImp[0].GetProperty("scaleId"));
                        var tpImp = tImp[0].GetProperty("timePoint").GetInt32();
                        var dImp = await GetResultAsync(impCli, $"/api/xinyi/client/scale/detail/{sImpId}", ct);
                        var aImp = new List<object>();
                        foreach (var q in dImp.GetProperty("questions").EnumerateArray())
                        {
                            var fo = q.GetProperty("options")[0];
                            aImp.Add(new { questionId = ReadInt64(q.GetProperty("questionId")), optionId = ReadInt64(fo.GetProperty("optionId")), score = fo.GetProperty("score").GetDecimal() });
                        }
                        await PostResultAsync(impCli, "/api/xinyi/client/scale/submit", new { scaleId = sImpId, timePoint = tpImp, answers = aImp }, ct);
                    }
                }

                // GuardianConsent GET / PUT / DELETE lifecycle on a temporary pending record
                var tmpGcId = ReadInt64(await PostResultAsync(sysAdmin, "/api/xinyi/admin/guardian-consent", new
                {
                    participantId = PendingParticipantId,
                    guardianName = "仿真临时监护人",
                    status = (int)XyConsentStatusEnum.GuardianPending
                }, ct));
                Assert.True(tmpGcId > 0);
                var gcDetail = await GetResultAsync(sysAdmin, $"/api/xinyi/admin/guardian-consent/{tmpGcId}", ct);
                Assert.Equal("仿真临时监护人", gcDetail.GetProperty("guardianName").GetString());
                await PutResultAsync(sysAdmin, "/api/xinyi/admin/guardian-consent", new
                {
                    id = tmpGcId,
                    participantId = PendingParticipantId,
                    guardianName = "仿真临时监护人(更新)",
                    status = (int)XyConsentStatusEnum.GuardianPending
                }, ct);
                await DeleteResultAsync(sysAdmin, $"/api/xinyi/admin/guardian-consent/{tmpGcId}", ct);
                // Restore confirmed guardian consent for PendingParticipantId so project data-lock integrity check passes
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/guardian-consent", new
                {
                    participantId = PendingParticipantId,
                    guardianName = "仿真监护人(恢复)",
                    status = (int)XyConsentStatusEnum.OfflineGuardianConfirmed
                }, ct);

                // Verify all admin page queries
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/task/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/training-plan/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/stimulus/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/content/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/risk-rule/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(sysAdmin, "/api/xinyi/admin/audit/page", new { page = 1, pageSize = 10 }, ct);
            });
        }

        // ====================================================================
        // 8. 科研端（项目负责人 / PI / 数据分析员）全流程 + 合规端审批与下载闭环
        // ====================================================================
        long exportJobId = 0;
        long trialExportJobId = 0;
        long dataLockId = 0;
        using (var owner = ClientFor("xinyi_project_owner"))
        using (var pi = ClientFor("xinyi_pi"))
        using (var analyst = ClientFor("xinyi_data_analyst"))
        using (var compliance = ClientFor("xinyi_compliance_officer"))
        {
            await Step("Research.Project_And_Member_CRUD_And_Archive", async () =>
            {
                var pPage = await PostResultAsync(owner, "/api/xinyi/research/project/page", new { page = 1, pageSize = 10 }, ct);
                Assert.True(pPage.GetProperty("total").GetInt32() >= 1);

                var projId = ReadInt64(await PostResultAsync(owner, "/api/xinyi/research/project", new
                {
                    projectName = "仿真科研项目",
                    projectCode = "SIM-PROJ-01",
                    schoolId = PilotSchoolId,
                    sampleTarget = 50,
                    startDate = DateTime.UtcNow.Date,
                    endDate = DateTime.UtcNow.Date.AddDays(90)
                }, ct));
                Assert.True(projId > 0);

                await PutResultAsync(owner, "/api/xinyi/research/project", new
                {
                    id = projId,
                    projectName = "仿真科研项目(更新)",
                    projectCode = "SIM-PROJ-01",
                    schoolId = PilotSchoolId,
                    sampleTarget = 60
                }, ct);

                var memId = ReadInt64(await PostResultAsync(owner, "/api/xinyi/research/project/member", new
                {
                    projectId = projId,
                    userId = 1300000000209L, // xinyi_data_analyst
                    roleCode = "xinyi_data_analyst"
                }, ct));
                Assert.True(memId > 0);

                var members = await GetResultAsync(owner, $"/api/xinyi/research/project/member/list?projectId={projId}", ct);
                Assert.True(members.GetArrayLength() >= 1);

                await DeleteResultAsync(owner, $"/api/xinyi/research/project/member/{memId}", ct);
                await PostResultAsync(owner, "/api/xinyi/research/project/archive", new { id = projId }, ct);
            });

            await Step("Research.RCT_FullFlow_Group_Randomize_Balance_Lock", async () =>
            {
                var groups = await GetResultAsync(owner, $"/api/xinyi/research/rct/group/list?projectId={PilotProjectId}", ct);
                Assert.True(groups.ValueKind == JsonValueKind.Array);
                if (groups.GetArrayLength() < 2)
                {
                    await PostResultAsync(owner, "/api/xinyi/research/rct/group", new
                    {
                        projectId = PilotProjectId,
                        groupCode = "EXP",
                        groupName = "实验组",
                        blindLabel = "A",
                        ratioWeight = 1
                    }, ct);
                    await PostResultAsync(owner, "/api/xinyi/research/rct/group", new
                    {
                        projectId = PilotProjectId,
                        groupCode = "CTRL",
                        groupName = "对照组",
                        blindLabel = "B",
                        ratioWeight = 1
                    }, ct);
                }

                // Execute real RCT randomization & lock
                await PostResultAsync(owner, "/api/xinyi/research/rct/randomize", new
                {
                    projectId = PilotProjectId,
                    randomSeed = "SIM-SEED-2026",
                    stratifyVariables = new[] { "gender" }
                }, ct);

                var balance = await GetResultAsync(owner, $"/api/xinyi/research/rct/balance-report?projectId={PilotProjectId}", ct);
                Assert.True(balance.ValueKind == JsonValueKind.Object);

                await PostResultAsync(owner, "/api/xinyi/research/rct/randomization/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                await PostResultAsync(owner, "/api/xinyi/research/rct/lock", new { id = PilotProjectId }, ct);
            });

            await Step("Research.DemoViewer_Masked_ReadOnly_Access", async () =>
            {
                using var demo = ClientFor("xinyi_demo_viewer");
                var demoPage = await PostResultAsync(demo, "/api/xinyi/research/participant/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                var items = demoPage.GetProperty("items");
                if (items.GetArrayLength() > 0)
                {
                    Assert.True(items[0].GetProperty("isMasked").GetBoolean(), "DemoViewer must receive masked participant data");
                }
            });

            await Step("Research.HRV_ManualEntry_And_Page", async () =>
            {
                var hrvId = ReadInt64(await PostResultAsync(owner, "/api/xinyi/research/hrv/manual-entry", new
                {
                    participantId = ReadyParticipantId,
                    sessionId = readySessionId > 0 ? (long?)readySessionId : null,
                    phase = "rest",
                    rrText = "800,810,795,820,805,815,790,825,800,810,798,812,805,818,792,822,804,808,796,814",
                    deviceModel = "SimHRV-100",
                    note = "自动化仿真HRV录入"
                }, ct));
                Assert.True(hrvId > 0);

                var hrvPage = await PostResultAsync(analyst, "/api/xinyi/research/hrv/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                Assert.True(hrvPage.GetProperty("total").GetInt32() >= 1);
            });

            await Step("Research.Data_Integrity_Sessions_Trials_Scales_DataLock", async () =>
            {
                var integrity = await GetResultAsync(analyst, $"/api/xinyi/research/data-integrity?projectId={PilotProjectId}", ct);
                Assert.True(integrity.ValueKind == JsonValueKind.Object);

                var partPage = await PostResultAsync(analyst, "/api/xinyi/research/participant/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                Assert.True(partPage.GetProperty("total").GetInt32() >= 3);

                var sessPage = await PostResultAsync(analyst, "/api/xinyi/research/training/session/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                if (readySessionId > 0)
                {
                    var trials = await GetResultAsync(analyst, $"/api/xinyi/research/training/session/{readySessionId}/trials", ct);
                    Assert.True(trials.GetArrayLength() >= 1);
                }

                var scPage = await PostResultAsync(analyst, "/api/xinyi/research/scale/response/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                Assert.True(scPage.GetProperty("total").GetInt32() >= 1);

                if (baselineResponseId > 0)
                {
                    // PI (ResearchManager) can read answers
                    var ans = await GetResultAsync(pi, $"/api/xinyi/research/scale/response/{baselineResponseId}/answers", ct);
                    Assert.True(ans.GetArrayLength() >= 1);
                }

                // Data lock & release
                var lockOut = await PostResultAsync(pi, "/api/xinyi/research/data-lock", new
                {
                    projectId = PilotProjectId,
                    lockReason = "自动化仿真锁库验证"
                }, ct);
                var lockId = lockOut.TryGetProperty("id", out var lid) ? ReadInt64(lid)
                    : (lockOut.ValueKind is JsonValueKind.Number or JsonValueKind.String ? ReadInt64(lockOut) : 0L);

                var lockPage = await PostResultAsync(analyst, "/api/xinyi/research/data-lock/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                Assert.True(lockPage.GetProperty("total").GetInt32() >= 1);
                if (lockId == 0 && lockPage.GetProperty("items").GetArrayLength() > 0)
                    lockId = ReadInt64(lockPage.GetProperty("items")[0].GetProperty("id"));

                dataLockId = lockId;
                Assert.True(dataLockId > 0);
            });

            await Step("Research_Compliance.Export_Apply_Approve_And_LegacyLogRejected", async () =>
            {
                var applyOut = await PostResultAsync(owner, "/api/xinyi/research/export/apply", new
                {
                    projectId = PilotProjectId,
                    datasetType = "sessionsummary",
                    applyReason = "自动化仿真科研统计导出"
                }, ct);
                exportJobId = applyOut.TryGetProperty("id", out var eid) ? ReadInt64(eid)
                    : (applyOut.TryGetProperty("jobId", out var jid) ? ReadInt64(jid)
                    : (applyOut.ValueKind is JsonValueKind.Number or JsonValueKind.String ? ReadInt64(applyOut) : 0L));
                Assert.True(exportJobId > 0, $"Expected valid exportJobId, got {applyOut}");

                var expPage = await PostResultAsync(owner, "/api/xinyi/research/export/page", new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
                Assert.True(expPage.GetProperty("total").GetInt32() >= 1);

                // Standalone download-log must be rejected
                using var rej1 = await owner.PostAsJsonAsync("/api/xinyi/research/export/download-log", new { }, ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(rej1, await rej1.Content.ReadAsStringAsync(ct)));

                using var rej2 = await compliance.PostAsJsonAsync("/api/xinyi/compliance/download-log", new { }, ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(rej2, await rej2.Content.ReadAsStringAsync(ct)));

                // Also apply for trainingtrialdetails keyset-paginated streaming export while PilotProjectId is locked
                var trialApplyOut = await PostResultAsync(owner, "/api/xinyi/research/export/apply", new
                {
                    projectId = PilotProjectId,
                    datasetType = "trainingtrialdetails",
                    applyReason = "自动化仿真：验证 trainingtrialdetails 键集分页流式加密导出"
                }, ct);
                trialExportJobId = trialApplyOut.TryGetProperty("id", out var teid) ? ReadInt64(teid)
                    : (trialApplyOut.TryGetProperty("jobId", out var tjid) ? ReadInt64(tjid)
                    : (trialApplyOut.ValueKind is JsonValueKind.Number or JsonValueKind.String ? ReadInt64(trialApplyOut) : 0L));
                Assert.True(trialExportJobId > 0, $"Expected valid trialExportJobId, got {trialApplyOut}");

                // Compliance approves both research exports
                await PostResultAsync(compliance, "/api/xinyi/compliance/export/approve", new
                {
                    id = exportJobId,
                    approved = true,
                    remark = "自动化仿真合规审批通过"
                }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/export/approve", new
                {
                    id = trialExportJobId,
                    approved = true,
                    remark = "自动化仿真合规审批通过(流式Trial导出)"
                }, ct);

                // Release data lock after export workflow verified
                if (dataLockId > 0)
                {
                    await PostResultAsync(pi, "/api/xinyi/research/data-lock/release", new { id = dataLockId, remark = "自动化仿真解锁" }, ct);
                }
            });

            await Step("Compliance.FullPages_And_Approve_StudentDataRequest", async () =>
            {
                var drPage = await PostResultAsync(compliance, "/api/xinyi/compliance/data-request/page", new { page = 1, pageSize = 10 }, ct);
                Assert.True(drPage.GetProperty("total").GetInt32() >= 1);

                if (studentDataRequestId > 0)
                {
                    await PostResultAsync(compliance, "/api/xinyi/compliance/data-request/approve", new
                    {
                        id = studentDataRequestId,
                        approved = true,
                        remark = "自动化仿真合规同意个人数据申请"
                    }, ct);
                }

                if (importedDeleteReqId > 0)
                {
                    await PostResultAsync(compliance, "/api/xinyi/compliance/data-request/approve", new
                    {
                        id = importedDeleteReqId,
                        approved = true,
                        remark = "自动化仿真合规同意 PIPL 擦除申请"
                    }, ct);

                    // Verify anonymized student account is disabled and rejected on login
                    await Assert.ThrowsAsync<InvalidOperationException>(() =>
                        LoginAsync(anonClient, "xinyi_sim_imp_001", DefaultPassword, ct));
                }

                await PostResultAsync(compliance, "/api/xinyi/compliance/export/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/download-log/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/audit/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/consent/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/guardian-consent/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/risk-audit/page", new { page = 1, pageSize = 10 }, ct);
                await PostResultAsync(compliance, "/api/xinyi/compliance/data-lock/page", new { page = 1, pageSize = 10 }, ct);
            });

            await Step("ExportWorker.Encrypted_Generation_Download_And_PurposeIsolation", async () =>
            {
                // Poll up to 40s for Sundial XyExportJobWorker (30s interval) to complete both research & personal export jobs
                long personalExportJobId = 0;
                bool researchReady = false;
                bool trialExportReady = false;
                bool personalReady = false;

                for (var attempt = 0; attempt < 20; attempt++)
                {
                    var allExports = await PostResultAsync(compliance, "/api/xinyi/compliance/export/page", new { page = 1, pageSize = 20 }, ct);
                    foreach (var item in allExports.GetProperty("items").EnumerateArray())
                    {
                        var jId = ReadInt64(item.GetProperty("id"));
                        var status = item.GetProperty("status").GetInt32();
                        var hasFile = item.TryGetProperty("fileUrl", out var fu) && fu.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(fu.GetString());
                        if (jId == exportJobId && status == 4 && hasFile)
                            researchReady = true;
                        else if (jId == trialExportJobId && status == 4 && hasFile)
                            trialExportReady = true;
                        else if (jId != exportJobId && jId != trialExportJobId)
                        {
                            personalExportJobId = jId;
                            if (status == 4 && hasFile)
                                personalReady = true;
                        }
                    }
                    if (researchReady && trialExportReady && (personalExportJobId == 0 || personalReady))
                        break;
                    await Task.Delay(2000, ct);
                }

                Assert.True(researchReady, $"Research export job {exportJobId} did not finish within 40s");
                Assert.True(trialExportReady, $"Streaming trial export job {trialExportJobId} did not finish within 40s");

                // 1. Researcher downloads approved de-identified research export -> HTTP 200 + non-empty bytes
                using (var dlRes = await owner.GetAsync($"/api/xinyi/research/export/download/{exportJobId}", ct))
                {
                    var bytes = await dlRes.Content.ReadAsByteArrayAsync(ct);
                    Assert.True(dlRes.IsSuccessStatusCode, $"Research export download failed HTTP {(int)dlRes.StatusCode}");
                    Assert.True(bytes.Length > 0, "Research export file should not be empty");
                }

                // 1b. Researcher downloads keyset-paginated streaming trainingtrialdetails export -> verify de-identified CSV + HMAC watermark
                using (var trialDlRes = await owner.GetAsync($"/api/xinyi/research/export/download/{trialExportJobId}", ct))
                {
                    var csv = await trialDlRes.Content.ReadAsStringAsync(ct);
                    Assert.True(trialDlRes.IsSuccessStatusCode, $"Streaming trial export download failed HTTP {(int)trialDlRes.StatusCode}");
                    var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    Assert.True(lines.Length >= 2, $"Expected header + >=1 trial row, got {lines.Length} lines.");
                    Assert.Contains("SessionKey", lines[0], StringComparison.OrdinalIgnoreCase);
                    Assert.Contains("SubjectKey", lines[0], StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("RealName", lines[0], StringComparison.OrdinalIgnoreCase);
                    Assert.Contains("# HMACSHA256,", csv, StringComparison.Ordinal);
                }

                // 2. If student personal data export job was created, verify Purpose Isolation & Compliance download
                if (personalExportJobId > 0)
                {
                    Assert.True(personalReady, $"Personal data export job {personalExportJobId} did not finish within 40s");

                    // Purpose Isolation: Researcher MUST NOT download student personal data export!
                    using (var isoRes = await owner.GetAsync($"/api/xinyi/research/export/download/{personalExportJobId}", ct))
                    {
                        var isoBody = await isoRes.Content.ReadAsStringAsync(ct);
                        Assert.True(IsErrorEnvelopeOrNon2xx(isoRes, isoBody),
                            $"Purpose isolation breach: researcher downloaded personal export {personalExportJobId}!");
                    }

                    // Compliance downloads personal data export -> HTTP 200 + non-empty bytes
                    using (var compDl = await compliance.GetAsync($"/api/xinyi/compliance/export/download/{personalExportJobId}", ct))
                    {
                        var cBytes = await compDl.Content.ReadAsByteArrayAsync(ct);
                        Assert.True(compDl.IsSuccessStatusCode, $"Compliance export download failed HTTP {(int)compDl.StatusCode}");
                        Assert.True(cBytes.Length > 0, "Compliance personal export file should not be empty");
                    }
                }

                // 3. Verify download audit logs recorded!
                var dlLogPage = await PostResultAsync(compliance, "/api/xinyi/compliance/download-log/page", new { page = 1, pageSize = 10 }, ct);
                Assert.True(dlLogPage.GetProperty("total").GetInt32() >= 1, "Expected at least 1 download log entry");
            });
        }

        // ====================================================================
        // 9. 运营端（运营经理）全功能流程
        // ====================================================================
        using (var ops = ClientFor("xinyi_operation_manager"))
        {
            await Step("Operation.Dashboard_Retention_Ranking_Growth_Badge", async () =>
            {
                var dash = await GetResultAsync(ops, "/api/xinyi/operation/dashboard", ct);
                Assert.True(dash.ValueKind == JsonValueKind.Object);

                var ret = await GetResultAsync(ops, "/api/xinyi/operation/retention", ct);
                Assert.True(ret.ValueKind == JsonValueKind.Object);

                var rank = await GetResultAsync(ops, "/api/xinyi/operation/ranking", ct);
                Assert.True(rank.ValueKind == JsonValueKind.Array);

                var growth = await GetResultAsync(ops, "/api/xinyi/operation/growth", ct);
                Assert.True(growth.ValueKind == JsonValueKind.Object);

                var badgeId = ReadInt64(await PostResultAsync(ops, "/api/xinyi/operation/badge", new
                {
                    name = "仿真先锋勋章",
                    ruleJson = "{\"minSessions\":1}",
                    isEnabled = true
                }, ct));
                Assert.True(badgeId > 0);

                var bPage = await PostResultAsync(ops, "/api/xinyi/operation/badge/page", new { page = 1, pageSize = 10 }, ct);
                Assert.True(bPage.GetProperty("total").GetInt32() >= 1);
            });
        }

        Assert.True(failures.Count == 0,
            $"Full lifecycle simulation passed {passedSteps} steps but found {failures.Count} failure(s):\n" +
            string.Join("\n", failures));
    }

    private static HttpClient CreateClient() =>
        new() { BaseAddress = new Uri(ApiBase!), Timeout = TimeSpan.FromSeconds(30) };

    [Fact, XySimulationOrder(2)]
    public async Task Simulation_Deep_Security_Concurrency_Streaming_And_Remaining_Routes()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("XINYI_HTTP_IT"), "1", StringComparison.OrdinalIgnoreCase))
            return;

        var baseUrl = (Environment.GetEnvironmentVariable("XINYI_API_BASE") ?? "http://127.0.0.1:5005").TrimEnd('/');
        var ct = TestContext.Current.CancellationToken;
        var failures = new List<string>();

        async Task Step(string name, Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { failures.Add($"[{name}] {ex.GetType().Name}: {ex.Message}"); }
        }

        using var anon = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
        HttpClient AuthClient(string token)
        {
            var c = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return c;
        }

        var adminToken = await LoginAsync(anon, "xinyi_system_admin", DefaultPassword, ct);
        var piToken = await LoginAsync(anon, "xinyi_pi", DefaultPassword, ct);
        var ownerToken = await LoginAsync(anon, "xinyi_project_owner", DefaultPassword, ct);
        var complianceToken = await LoginAsync(anon, "xinyi_compliance_officer", DefaultPassword, ct);
        var stuReadyToken = await LoginAsync(anon, "xinyi_student_ready", DefaultPassword, ct);

        using var admin = AuthClient(adminToken);
        using var pi = AuthClient(piToken);
        using var owner = AuthClient(ownerToken);
        using var compliance = AuthClient(complianceToken);
        using var stuReady = AuthClient(stuReadyToken);

        // 1. Cover remaining untested admin & client routes
        await Step("RemainingRoutes.Admin_ScalePage_ConsentPages_And_NotificationRead", async () =>
        {
            var scalePage = await PostResultAsync(admin, "/api/xinyi/admin/scale/page", new { page = 1, pageSize = 10 }, ct);
            Assert.True(scalePage.GetProperty("total").GetInt32() >= 1);

            var ctPage = await PostResultAsync(admin, "/api/xinyi/admin/consent-template/page", new { page = 1, pageSize = 10 }, ct);
            Assert.True(ctPage.GetProperty("total").GetInt32() >= 1);

            var gcPage = await PostResultAsync(admin, "/api/xinyi/admin/guardian-consent/page", new { page = 1, pageSize = 10 }, ct);
            Assert.True(gcPage.TryGetProperty("items", out _));

            var notifs = await GetResultAsync(stuReady, "/api/xinyi/client/notification/list?page=1&pageSize=10", ct);
            if (notifs.TryGetProperty("items", out var nItems) && nItems.ValueKind == JsonValueKind.Array && nItems.GetArrayLength() > 0)
            {
                var nid = ReadInt64(nItems[0].GetProperty("id"));
                await PostResultAsync(stuReady, "/api/xinyi/client/notification/read", new { id = nid }, ct);
            }

            // Verify /api/xinyi/admin/account/link rejects non-existent user cleanly (no 500)
            using var linkResp = await admin.PostAsJsonAsync("/api/xinyi/admin/account/link", new
            {
                userId = 999999999999L,
                projectId = PilotProjectId,
                schoolId = PilotSchoolId,
                classId = PilotClassId,
                participantNo = $"SIM-LINK-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 100000}"
            }, ct);
            var linkBody = await linkResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(linkResp, linkBody), $"Expected domain error for non-existent link user: {linkBody}");
            Assert.NotEqual(HttpStatusCode.InternalServerError, linkResp.StatusCode);
        });

        // 2. Scale L1 Cache Consistency (Update scale -> immediately reflected in Client ScaleDetail without waiting 30s TTL)
        await Step("CacheConsistency.ScaleUpdate_Invalidates_L1_Cache_Immediately", async () =>
        {
            var scalePage = await PostResultAsync(admin, "/api/xinyi/admin/scale/page", new { page = 1, pageSize = 10 }, ct);
            var firstScale = scalePage.GetProperty("items")[0];
            var scaleId = ReadInt64(firstScale.GetProperty("id"));
            var origName = firstScale.GetProperty("name").GetString()!;
            var code = firstScale.GetProperty("code").GetString()!;
            var version = firstScale.TryGetProperty("version", out var vEl) && vEl.ValueKind == JsonValueKind.String ? vEl.GetString()! : "1.0";
            var scoringRuleJson = firstScale.TryGetProperty("scoringRuleJson", out var srEl) && srEl.ValueKind == JsonValueKind.String ? srEl.GetString() : null;
            var isEnabled = !firstScale.TryGetProperty("isEnabled", out var enEl) || enEl.GetBoolean();

            var detailBefore = await GetResultAsync(stuReady, $"/api/xinyi/client/scale/detail/{scaleId}", ct);
            Assert.Equal(origName, detailBefore.GetProperty("name").GetString());

            var updatedName = $"{origName}_SimCacheCheck";
            try
            {
                await PostResultAsync(admin, "/api/xinyi/admin/scale", new
                {
                    id = scaleId,
                    name = updatedName,
                    code,
                    version,
                    scoringRuleJson,
                    isEnabled
                }, ct);

                var detailAfter = await GetResultAsync(stuReady, $"/api/xinyi/client/scale/detail/{scaleId}", ct);
                Assert.Equal(updatedName, detailAfter.GetProperty("name").GetString());
            }
            finally
            {
                await PostResultAsync(admin, "/api/xinyi/admin/scale", new
                {
                    id = scaleId,
                    name = origName,
                    code,
                    version,
                    scoringRuleJson,
                    isEnabled
                }, ct);
            }
        });

        // 3. Fresh Student Full Adversarial Lifecycle:
        //    Concurrent Scale Double-Submit Race -> Research ParticipantStatus -> Adversarial Trial Tampering (forged counts rejected, avgRt recalculated, EndTime clamped) -> PIPL Withdraw Immediate JWT Revocation
        await Step("Lifecycle.FreshStudent_ConcurrentScale_Status_TrialTampering_And_PiplWithdraw_JwtRevocation", async () =>
        {
            var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 1000000;
            var accName = $"sim_deep_{suffix}";
            var partNo = $"P-DEEP-{suffix}";
            var created = await PostResultAsync(admin, "/api/xinyi/admin/account/create", new
            {
                account = accName,
                realName = $"深测学生{suffix}",
                password = DefaultPassword,
                participantNo = partNo,
                projectId = PilotProjectId,
                schoolId = PilotSchoolId,
                classId = PilotClassId,
                gradeName = "高一",
                gender = "Female",
                ageRange = "15-16",
                isMinor = false
            }, ct);
            var partId = ReadInt64(created.GetProperty("participantId"));
            var initPwd = created.TryGetProperty("initialPassword", out var ip) && ip.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(ip.GetString()) ? ip.GetString()! : DefaultPassword;

            var freshToken = await LoginAsync(anon, accName, initPwd, ct);
            using var freshCli = AuthClient(freshToken);
            var meBefore = await GetResultAsync(freshCli, "/api/xinyi/client/me", ct);
            Assert.Equal(JsonValueKind.Object, meBefore.ValueKind);

            // 3a. Sign consent
            var curConsent = await GetResultAsync(freshCli, "/api/xinyi/client/consent/current", ct);
            await PostResultAsync(freshCli, "/api/xinyi/client/consent/sign", new
            {
                templateId = ReadInt64(curConsent.GetProperty("templateId")),
                confirmed = true,
                signatureHash = $"sim-deep-{suffix}"
            }, ct);

            // 3b. Concurrent scale double-submit race test
            var todoScales = await GetResultAsync(freshCli, "/api/xinyi/client/scale/todo", ct);
            Assert.True(todoScales.ValueKind == JsonValueKind.Array && todoScales.GetArrayLength() > 0, "Expected >=1 todo scale for fresh student");
            var scaleId = ReadInt64(todoScales[0].GetProperty("scaleId"));
            var timePoint = todoScales[0].GetProperty("timePoint").GetInt32();
            var detail = await GetResultAsync(freshCli, $"/api/xinyi/client/scale/detail/{scaleId}", ct);
            var answers = new List<object>();
            foreach (var q in detail.GetProperty("questions").EnumerateArray())
            {
                var fo = q.GetProperty("options")[0];
                answers.Add(new
                {
                    questionId = ReadInt64(q.GetProperty("questionId")),
                    optionId = ReadInt64(fo.GetProperty("optionId")),
                    score = fo.GetProperty("score").GetDecimal()
                });
            }
            var submitPayload = new { scaleId, timePoint, answers };
            var t1 = freshCli.PostAsJsonAsync("/api/xinyi/client/scale/submit", submitPayload, ct);
            var t2 = freshCli.PostAsJsonAsync("/api/xinyi/client/scale/submit", submitPayload, ct);
            var responses = await Task.WhenAll(t1, t2);
            int okCount = 0;
            foreach (var r in responses)
            {
                var b = await r.Content.ReadAsStringAsync(ct);
                Assert.NotEqual(HttpStatusCode.InternalServerError, r.StatusCode);
                if (!IsErrorEnvelopeOrNon2xx(r, b)) okCount++;
                r.Dispose();
            }
            Assert.True(okCount >= 1, "At least one concurrent scale submission should succeed");

            // 3c. Cover /api/xinyi/research/participant/status (transition to Training)
            await PostResultAsync(pi, "/api/xinyi/research/participant/status", new
            {
                id = partId,
                status = (int)XyParticipantStatusEnum.Training,
                remark = "自动化仿真：研究端状态流转至训练中"
            }, ct);

            // 3d. Adversarial Trial Tampering Defense:
            //     1) Forged correctTrialsCount (4 instead of 3) must be rejected even with matching HMAC
            //     2) Forged averageReactionTime=1ms & EndTime=+10 years -> server must recalculate avgRt=550ms and clamp EndTime
            // Complete device check before starting training
            await PostResultAsync(freshCli, "/api/xinyi/client/device/check-result", new
            {
                resultLevel = "Passed",
                browser = "Chrome 130",
                os = "Linux",
                screen = "1920x1080",
                dpr = 1.0m,
                fullscreenSupported = true,
                audioOk = true,
                networkLatencyMs = 20.0m,
                fpsEstimate = 60.0m,
                rawJson = "{\"sim\":true}"
            }, ct);

            const long firstTaskId = 1320200000301L;
            var startOut = await PostResultAsync(freshCli, "/api/xinyi/client/training/session/start", new
            {
                taskId = firstTaskId,
                taskType = 1
            }, ct);
            var tamperedSessionId = ReadInt64(startOut.GetProperty("sessionId"));
            var sessionToken = startOut.GetProperty("sessionToken").GetString()!;

            var now = DateTime.UtcNow;
            var rawTrials = new[]
            {
                new { taskId = firstTaskId, trialIndex = 1, trialType = "Target", difficultyLevel = "L1", stimulusType = "Text", stimulusContent = "T1", stimulusPayloadJson = "{}", scheduledShowTime = 1000.0, actualShowTime = 1002.0, timingErrorMs = 2.0, responseTime = 1402.0, reactionTimeMs = 400.0, keyPressed = "F", isCorrect = true, isTimeout = false, isFocusLost = false, isVisibilityHidden = false, isFullscreenExit = false, isLongFrame = false, isValidTrial = true },
                new { taskId = firstTaskId, trialIndex = 2, trialType = "NonTarget", difficultyLevel = "L1", stimulusType = "Text", stimulusContent = "T2", stimulusPayloadJson = "{}", scheduledShowTime = 2000.0, actualShowTime = 2002.0, timingErrorMs = 2.0, responseTime = 2502.0, reactionTimeMs = 500.0, keyPressed = "J", isCorrect = true, isTimeout = false, isFocusLost = false, isVisibilityHidden = false, isFullscreenExit = false, isLongFrame = false, isValidTrial = true },
                new { taskId = firstTaskId, trialIndex = 3, trialType = "Target", difficultyLevel = "L1", stimulusType = "Text", stimulusContent = "T3", stimulusPayloadJson = "{}", scheduledShowTime = 3000.0, actualShowTime = 3002.0, timingErrorMs = 2.0, responseTime = 3602.0, reactionTimeMs = 600.0, keyPressed = "F", isCorrect = true, isTimeout = false, isFocusLost = false, isVisibilityHidden = false, isFullscreenExit = false, isLongFrame = false, isValidTrial = true },
                new { taskId = firstTaskId, trialIndex = 4, trialType = "NonTarget", difficultyLevel = "L1", stimulusType = "Text", stimulusContent = "T4", stimulusPayloadJson = "{}", scheduledShowTime = 4000.0, actualShowTime = 4002.0, timingErrorMs = 2.0, responseTime = 4702.0, reactionTimeMs = 700.0, keyPressed = "F", isCorrect = false, isTimeout = false, isFocusLost = false, isVisibilityHidden = false, isFullscreenExit = false, isLongFrame = false, isValidTrial = true }
            };
            var digests = rawTrials.Select(t => new XyTrialIntegrity.TrialDigest(
                t.trialIndex, t.reactionTimeMs, t.isCorrect,
                IsTimeout: t.isTimeout, IsFocusLost: t.isFocusLost,
                IsVisibilityHidden: t.isVisibilityHidden, IsFullscreenExit: t.isFullscreenExit,
                IsLongFrame: t.isLongFrame, IsValidTrial: t.isValidTrial,
                DifficultyLevel: t.difficultyLevel)).ToList();

            var forgedSig = XyTrialIntegrity.ComputeSignature(sessionToken, tamperedSessionId, 4, 4, digests);
            using (var forgedResp = await freshCli.PostAsJsonAsync("/api/xinyi/client/training/session/upload", new
            {
                sessionId = tamperedSessionId,
                projectId = PilotProjectId,
                participantId = partId,
                taskId = firstTaskId,
                startTime = now.AddMinutes(-2),
                endTime = now,
                totalTrialsCount = 4,
                correctTrialsCount = 4,
                averageReactionTime = 550.0m,
                integritySignature = forgedSig,
                trials = rawTrials
            }, ct))
            {
                var forgedBody = await forgedResp.Content.ReadAsStringAsync(ct);
                Assert.True(IsErrorEnvelopeOrNon2xx(forgedResp, forgedBody),
                    $"Expected forged correctTrialsCount to be rejected, got HTTP {(int)forgedResp.StatusCode}: {forgedBody}");
            }

            var validSig = XyTrialIntegrity.ComputeSignature(sessionToken, tamperedSessionId, 4, 3, digests);
            await PostResultAsync(freshCli, "/api/xinyi/client/training/session/upload", new
            {
                sessionId = tamperedSessionId,
                projectId = PilotProjectId,
                participantId = partId,
                taskId = firstTaskId,
                startTime = now.AddMinutes(-2),
                endTime = now.AddYears(10),
                totalTrialsCount = 4,
                correctTrialsCount = 3,
                averageReactionTime = 1.0m,
                deviceCheckSnapshotJson = "{\"fps\":60}",
                qualityTelemetryJson = "{\"focusLost\":0}",
                integritySignature = validSig,
                trials = rawTrials
            }, ct);

            await PostResultAsync(freshCli, "/api/xinyi/client/training/session/finish", new { id = tamperedSessionId }, ct);

            var sessPage = await PostResultAsync(owner, "/api/xinyi/research/training/session/page", new
            {
                projectId = PilotProjectId,
                page = 1,
                pageSize = 30
            }, ct);
            JsonElement? matched = null;
            foreach (var item in sessPage.GetProperty("items").EnumerateArray())
            {
                if (ReadInt64(item.GetProperty("id")) == tamperedSessionId)
                {
                    matched = item;
                    break;
                }
            }
            Assert.True(matched.HasValue, $"Could not find finished session {tamperedSessionId}");
            var s = matched.Value;
            Assert.Equal(4, s.GetProperty("totalTrialsCount").GetInt32());
            Assert.Equal(3, s.GetProperty("correctTrialsCount").GetInt32());
            var avgRt = s.GetProperty("averageReactionTime").GetDouble();
            Assert.InRange(avgRt, 549.0, 551.0);
            var endTime = DateTime.Parse(s.GetProperty("endTime").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(endTime <= DateTime.Now.AddMinutes(10), $"Forged EndTime was not clamped: {endTime:O}");

            // 3e. Submit PIPL Withdraw request & approve it -> existing JWT must be IMMEDIATELY rejected (401/403)
            var withdrawReqId = ReadInt64(await PostResultAsync(freshCli, "/api/xinyi/client/data-request", new
            {
                requestType = (int)XyDataRequestTypeEnum.Withdraw,
                reason = "自动化仿真：验证 PIPL 撤回同意后旧 JWT 即时失效"
            }, ct));

            await PostResultAsync(compliance, "/api/xinyi/compliance/data-request/approve", new
            {
                id = withdrawReqId,
                approved = true,
                remark = "同意撤回并触发即时令牌吊销"
            }, ct);

            using var revokedResp = await freshCli.GetAsync("/api/xinyi/client/me", ct);
            var revokedBody = await revokedResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsDenied(revokedResp, revokedBody),
                $"SECURITY BUG: Old JWT still accepted after PIPL Withdraw! HTTP {(int)revokedResp.StatusCode}: {Truncate(revokedBody)}");
        });

        // 4. Hardening verification: Date-span DoS guard, Referral AlertId IDOR guard, School/Class existence & FK guards, DataRequest idempotency & list
        await Step("Hardening.Boundary_Idempotency_And_Idor_Guards", async () =>
        {
            // 4a. Operation dashboard > 366-day range rejected
            var opClient = AuthClient(await LoginAsync(anon, "xinyi_operation_manager", DefaultPassword, ct));
            using var wideResp = await opClient.GetAsync("/api/xinyi/operation/dashboard?startDate=2024-01-01&endDate=2026-12-01", ct);
            var wideBody = await wideResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(wideResp, wideBody),
                $"Operation dashboard accepted >366-day span: {Truncate(wideBody)}");

            // 4b. Teacher CreateReferral rejects empty ReferralTo & nonexistent/cross-student AlertId
            var teacherClient = AuthClient(await LoginAsync(anon, "xinyi_teacher", DefaultPassword, ct));
            using var emptyRefResp = await teacherClient.PostAsJsonAsync("/api/xinyi/teacher/referral/create", new
            {
                participantId = 1L,
                referralTo = "   ",
                remark = "test"
            }, ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(emptyRefResp, await emptyRefResp.Content.ReadAsStringAsync(ct)),
                "CreateReferral accepted blank referralTo");

            using var badAlertResp = await teacherClient.PostAsJsonAsync("/api/xinyi/teacher/referral/create", new
            {
                participantId = 1L,
                alertId = 9999999999999L,
                referralTo = "合作医院心理科",
                remark = "test"
            }, ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(badAlertResp, await badAlertResp.Content.ReadAsStringAsync(ct)),
                "CreateReferral accepted nonexistent AlertId");

            // 4c. Admin UpdateSchool & UpdateClass reject nonexistent IDs
            var adminClient = AuthClient(await LoginAsync(anon, "xinyi_school_admin", DefaultPassword, ct));
            using var ghostSchoolResp = await adminClient.PutAsJsonAsync("/api/xinyi/admin/school", new
            {
                id = 9999999999999L,
                name = "不存在学校",
                code = "GHOST-SCH-999"
            }, ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(ghostSchoolResp, await ghostSchoolResp.Content.ReadAsStringAsync(ct)),
                "UpdateSchool silently accepted nonexistent ID");

            using var ghostClassResp = await adminClient.PutAsJsonAsync("/api/xinyi/admin/class", new
            {
                id = 9999999999999L,
                schoolId = 1L,
                name = "不存在班级"
            }, ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(ghostClassResp, await ghostClassResp.Content.ReadAsStringAsync(ct)),
                "UpdateClass silently accepted nonexistent ID");

            // 4d. Student PIPL data-request list + duplicate in-flight guard + >512 char reason guard
            var stuClient = AuthClient(await LoginAsync(anon, "xinyi_student_ready", DefaultPassword, ct));
            var drList = await GetResultAsync(stuClient, "/api/xinyi/client/data-request/list", ct);
            Assert.Equal(JsonValueKind.Array, drList.ValueKind);

            using var longReasonResp = await stuClient.PostAsJsonAsync("/api/xinyi/client/data-request", new
            {
                requestType = (int)XyDataRequestTypeEnum.Export,
                reason = new string('A', 600)
            }, ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(longReasonResp, await longReasonResp.Content.ReadAsStringAsync(ct)),
                "SubmitDataRequest accepted >512 char reason");

            // Submit once (or if already pending/processing, duplicate must be rejected)
            using var firstExportResp = await stuClient.PostAsJsonAsync("/api/xinyi/client/data-request", new
            {
                requestType = (int)XyDataRequestTypeEnum.Export,
                reason = "自动化仿真：验证防重复待审提交"
            }, ct);
            _ = await firstExportResp.Content.ReadAsStringAsync(ct);

            using var dupExportResp = await stuClient.PostAsJsonAsync("/api/xinyi/client/data-request", new
            {
                requestType = (int)XyDataRequestTypeEnum.Export,
                reason = "自动化仿真：重复提交应被拒绝"
            }, ct);
            var dupBody = await dupExportResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(dupExportResp, dupBody),
                $"SubmitDataRequest allowed duplicate in-flight Export request: {Truncate(dupBody)}");

            // 4e. 分页上限：超大 pageSize 不能绕过导出审批整表拉取，服务端必须钳制到 MaxPageSize
            var analystClient = AuthClient(await LoginAsync(anon, "xinyi_data_analyst", DefaultPassword, ct));
            var hugePage = await PostResultAsync(analystClient, "/api/xinyi/research/participant/page",
                new { page = 0, pageSize = 10_000_000, projectId = PilotProjectId }, ct);
            Assert.Equal(XyPageInput.MaxPageSize, hugePage.GetProperty("pageSize").GetInt32());
            Assert.Equal(1, hugePage.GetProperty("page").GetInt32());
            Assert.True(hugePage.GetProperty("items").GetArrayLength() <= XyPageInput.MaxPageSize);

            // 4f. RCT 分组整体锁定后禁止追加新组别（主流程已对试点项目执行 rct/lock）
            var ownerClient = AuthClient(await LoginAsync(anon, "xinyi_project_owner", DefaultPassword, ct));
            using var addAfterLockResp = await ownerClient.PostAsJsonAsync("/api/xinyi/research/rct/group", new
            {
                projectId = PilotProjectId,
                groupCode = "LATE",
                blindLabel = "迟到组",
                ratio = 1
            }, ct);
            var addAfterLockBody = await addAfterLockResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(addAfterLockResp, addAfterLockBody) && addAfterLockBody.Contains("RCT分组已锁定"),
                $"SaveRctGroup allowed adding a group after RCT lock: {Truncate(addAfterLockBody)}");

            // 4g. 已完成基线测评（Training 状态）的学生被禁用后再启用，应恢复为 Training 而非回退到 PendingBaseline 死锁
            var sysAdminClient = AuthClient(await LoginAsync(anon, "xinyi_system_admin", DefaultPassword, ct));
            var readyStuClient = AuthClient(await LoginAsync(anon, "xinyi_student_ready", DefaultPassword, ct));
            var readyMeBefore = await GetResultAsync(readyStuClient, "/api/xinyi/client/me", ct);
            var readyPid = ReadInt64(readyMeBefore.GetProperty("participant").GetProperty("id"));
            Assert.Equal((int)XyParticipantStatusEnum.Training, readyMeBefore.GetProperty("participant").GetProperty("status").GetInt32());

            await PostResultAsync(sysAdminClient, "/api/xinyi/admin/account/disable", new { participantIds = new[] { readyPid } }, ct);
            await PostResultAsync(sysAdminClient, "/api/xinyi/admin/account/enable", new { participantIds = new[] { readyPid } }, ct);

            var readyStuAfter = AuthClient(await LoginAsync(anon, "xinyi_student_ready", DefaultPassword, ct));
            var readyMeAfter = await GetResultAsync(readyStuAfter, "/api/xinyi/client/me", ct);
            Assert.Equal((int)XyParticipantStatusEnum.Training, readyMeAfter.GetProperty("participant").GetProperty("status").GetInt32());

            // 4h. 已退出（Withdrawn）的被试禁止被管理员禁用/启用/重置密码
            var withdrawnPage = await PostResultAsync(ownerClient, "/api/xinyi/research/participant/page",
                new { page = 1, pageSize = 20, projectId = PilotProjectId, status = (int)XyParticipantStatusEnum.Withdrawn }, ct);
            var withdrawnItems = withdrawnPage.GetProperty("items");
            Assert.True(withdrawnItems.GetArrayLength() > 0, "Expected at least one withdrawn participant from earlier steps");
            var withdrawnPid = ReadInt64(withdrawnItems[0].GetProperty("id"));

            using var enableWithdrawnResp = await sysAdminClient.PostAsJsonAsync("/api/xinyi/admin/account/enable",
                new { participantIds = new[] { withdrawnPid } }, ct);
            var enableWithdrawnBody = await enableWithdrawnResp.Content.ReadAsStringAsync(ct);
            Assert.True(IsErrorEnvelopeOrNon2xx(enableWithdrawnResp, enableWithdrawnBody),
                $"Enable allowed on Withdrawn participant {withdrawnPid}: {Truncate(enableWithdrawnBody)}");

            // 4i. 盲法隔离校验：无原始数据特权的分析师查询随机化记录时，ParticipantId 必须归零且 RandomSeed 必须脱敏
            var blindRandPage = await PostResultAsync(analystClient, "/api/xinyi/research/rct/randomization/page",
                new { page = 1, pageSize = 10, projectId = PilotProjectId }, ct);
            var blindRandItems = blindRandPage.GetProperty("items");
            Assert.True(blindRandItems.GetArrayLength() > 0, "Expected randomization records for blind isolation check");
            var firstRand = blindRandItems[0];
            Assert.True(firstRand.GetProperty("isMasked").GetBoolean(), "RandomizationPage must mark IsMasked=true for blinded analyst");
            Assert.Equal(0L, ReadInt64(firstRand.GetProperty("participantId")));
            Assert.Equal("***", firstRand.GetProperty("randomSeed").GetString());
        });

        Assert.True(failures.Count == 0, "Deep simulation failures:\n" + string.Join("\n", failures));
    }

    private static async Task<string> LoginAsync(HttpClient client, string account, string password, CancellationToken ct)
    {
        var cipher = GMUtil.SM2Encrypt(DefaultSm2PublicKey, password);
        using var resp = await client.PostAsJsonAsync("/api/sysAuth/login", new
        {
            account,
            password = cipher,
            codeId = 0L,
            code = string.Empty
        }, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        Assert.True(resp.IsSuccessStatusCode, $"Login HTTP {(int)resp.StatusCode} for {account}: {body}");
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("code", out var codeEl) && codeEl.GetInt32() != 200)
            throw new InvalidOperationException($"Login failed for {account}: {body}");
        var token = root.GetProperty("result").GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token), $"Missing accessToken for {account}: {body}");
        return token!;
    }

    private static async Task<JsonElement> GetResultAsync(HttpClient client, string url, CancellationToken ct)
    {
        using var resp = await client.GetAsync(url, ct);
        return await ParseUnifyResultAsync(resp, $"GET {url}", ct);
    }

    private static async Task<JsonElement> PostResultAsync(HttpClient client, string url, object payload, CancellationToken ct)
    {
        using var resp = await client.PostAsJsonAsync(url, payload, ct);
        return await ParseUnifyResultAsync(resp, $"POST {url}", ct);
    }

    private static async Task<JsonElement> PutResultAsync(HttpClient client, string url, object payload, CancellationToken ct)
    {
        using var resp = await client.PutAsJsonAsync(url, payload, ct);
        return await ParseUnifyResultAsync(resp, $"PUT {url}", ct);
    }

    private static async Task<JsonElement> DeleteResultAsync(HttpClient client, string url, CancellationToken ct)
    {
        using var resp = await client.DeleteAsync(url, ct);
        return await ParseUnifyResultAsync(resp, $"DELETE {url}", ct);
    }

    private static async Task<JsonElement> ParseUnifyResultAsync(HttpResponseMessage resp, string label, CancellationToken ct)
    {
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"{label} -> HTTP {(int)resp.StatusCode}: {Truncate(body)}");
        if (string.IsNullOrWhiteSpace(body))
            return default;
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("code", out var codeEl) && codeEl.ValueKind == JsonValueKind.Number && codeEl.GetInt32() != 200)
            throw new InvalidOperationException($"{label} -> BizCode {codeEl.GetInt32()}: {Truncate(body)}");
        if (root.TryGetProperty("result", out var resultEl))
            return resultEl.Clone();
        return root.Clone();
    }

    private static bool IsDenied(HttpResponseMessage resp, string body)
    {
        if (resp.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
            return true;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.Number)
                return c.GetInt32() is 401 or 403 or 400;
        }
        catch { }
        return false;
    }

    private static bool IsErrorEnvelopeOrNon2xx(HttpResponseMessage resp, string body)
    {
        if (!resp.IsSuccessStatusCode) return true;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.Number)
                return c.GetInt32() != 200;
        }
        catch { }
        return false;
    }

    private static long ReadInt64(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Number) return el.GetInt64();
        if (el.ValueKind == JsonValueKind.String && long.TryParse(el.GetString(), out var v)) return v;
        throw new InvalidOperationException($"Cannot parse Int64 from {el.ValueKind}: {el}");
    }

    private static string Truncate(string s) => s.Length > 400 ? s[..400] + "..." : s;
}
