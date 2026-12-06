namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训申报书标准量表种子（SAI-C-15 / SWMB-S / LES-S / NASA-TLX / SUS）。
// 复用既有量表引擎（xy_scale / xy_scale_question / xy_scale_option），无新表。
// 固定 Id 段：1320200001000+，与试点/CEQ/MCQ-C 种子完全隔离，重复执行幂等。
// ============================================================================

/// <summary>申报书标准量表定义种子（SAI-C-15、SWMB-S、LES-S、NASA-TLX、SUS）。</summary>
public class XyWordSpecScaleSeedData : ISqlSugarEntitySeedData<XyScale>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-15 00:00:00");

    public IEnumerable<XyScale> HasData() => new[]
    {
        new XyScale
        {
            Id = 1320200001001,
            Name = "青少年亚临床焦虑量表（SAI-C 完整版）",
            Code = "SAI-C-15",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["状态担忧","躯体唤醒","注意干扰"],"scoring":"sum","minTotal":15,"maxTotal":75,"subclinicalRange":[45,55],"level2AlertThreshold":65,"likert":5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScale
        {
            Id = 1320200001002,
            Name = "校园工作记忆微训练体验量表（SWMB-S）",
            Code = "SWMB-S",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["认知负荷","情绪效用","使用意愿","社群归属"],"scoring":"sum","itemCount":16,"likert":5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScale
        {
            Id = 1320200001003,
            Name = "学习投入量表（LES-S）",
            Code = "LES-S",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["活力","奉献","专注"],"scoring":"sum","itemCount":8,"likert":5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScale
        {
            Id = 1320200001004,
            Name = "主观认知负荷量表（NASA-TLX）",
            Code = "NASA-TLX",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["脑力需求","体力需求","时间压力","绩效表现","努力程度","挫败感"],"scoring":"mean_normalized","targetBand":[0.6,0.8],"likert":5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
        new XyScale
        {
            Id = 1320200001005,
            Name = "系统可用性量表（SUS）",
            Code = "SUS",
            Version = "v1.0",
            ScoringRuleJson = """{"dimensions":["易用性","学习性"],"scoring":"sus_100","targetScore":70,"likert":5}""",
            IsEnabled = true,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        },
    };
}

/// <summary>申报书标准量表题目种子（共 55 题）。</summary>
public class XyWordSpecScaleQuestionSeedData : ISqlSugarEntitySeedData<XyScaleQuestion>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-15 00:00:00");

    internal static readonly (long Id, long ScaleId, int SortNo, string Dimension, bool Reverse, string Text)[] Questions =
    {
        // SAI-C-15（15 题，1~5 分，总分 15~75）
        (1320200001101, 1320200001001, 1,  "状态担忧", false, "最近一周，我经常无缘无故感到紧张或忐忑。"),
        (1320200001102, 1320200001001, 2,  "状态担忧", false, "面对即将到来的测验或作业，我会反复担心做不好。"),
        (1320200001103, 1320200001001, 3,  "状态担忧", false, "我总觉得可能会有什么令人不安的事情发生。"),
        (1320200001104, 1320200001001, 4,  "状态担忧", true,  "大多数时候，我感到心情平静、能够放松下来。"),
        (1320200001105, 1320200001001, 5,  "状态担忧", false, "即使事情已经结束，我仍会反复回想自己哪里没做好。"),
        (1320200001106, 1320200001001, 6,  "躯体唤醒", false, "在学业或社交压力下，我会感到心跳加快或呼吸变浅。"),
        (1320200001107, 1320200001001, 7,  "躯体唤醒", false, "我常觉得肩颈紧绷或身体难以彻底放松。"),
        (1320200001108, 1320200001001, 8,  "躯体唤醒", false, "晚上躺下后，脑海里的担忧会让我难以顺利入睡。"),
        (1320200001109, 1320200001001, 9,  "躯体唤醒", true,  "我在日常学习中精力较为稳定，较少感到莫名疲惫。"),
        (1320200001110, 1320200001001, 10, "躯体唤醒", false, "遇到突发提问或公开展示时，我会感到手心出汗或发紧。"),
        (1320200001111, 1320200001001, 11, "注意干扰", false, "听课或自习时，担忧的念头会打断我的思路。"),
        (1320200001112, 1320200001001, 12, "注意干扰", false, "刚记住的知识点或步骤，在紧张时容易瞬间忘掉。"),
        (1320200001113, 1320200001001, 13, "注意干扰", false, "我常常需要反复重读同一段文字才能理解意思。"),
        (1320200001114, 1320200001001, 14, "注意干扰", true,  "当周围出现干扰时，我能够较快把注意力拉回学习任务。"),
        (1320200001115, 1320200001001, 15, "注意干扰", false, "担心他人评价会让我难以专注于手头正在做的事情。"),

        // SWMB-S（16 题：认知负荷 5 + 情绪效用 5 + 使用意愿 3 + 社群归属 3）
        (1320200001201, 1320200001002, 1,  "认知负荷", false, "每次 5 分钟的微训练难度适中，既具挑战又不会让我喘不过气。"),
        (1320200001202, 1320200001002, 2,  "认知负荷", false, "任务界面的提示和步骤清晰，我不需要额外耗费精力去理解规则。"),
        (1320200001203, 1320200001002, 3,  "认知负荷", false, "自适应升降阶机制让训练节奏与我当前的状态比较匹配。"),
        (1320200001204, 1320200001002, 4,  "认知负荷", false, "任务间隙的正念呼吸休息能帮助我缓解短暂的脑力疲劳。"),
        (1320200001205, 1320200001002, 5,  "认知负荷", true,  "完成一次训练后，我感到头脑非常疲惫，影响接下来的学习。"),
        (1320200001206, 1320200001002, 6,  "情绪效用", false, "完成微训练后，我的思绪比训练前更加清晰平稳。"),
        (1320200001207, 1320200001002, 7,  "情绪效用", false, "训练过程中面对干扰词时，我学会了更快把注意力拉回目标。"),
        (1320200001208, 1320200001002, 8,  "情绪效用", false, "每日情绪日志和温和反馈让我更了解自己的状态波动。"),
        (1320200001209, 1320200001002, 9,  "情绪效用", false, "微训练的界面和反馈让我没有心理压力或被贴标签的感觉。"),
        (1320200001210, 1320200001002, 10, "情绪效用", false, "在考试或任务较重时，微训练能帮我快速进入专注状态。"),
        (1320200001211, 1320200001002, 11, "使用意愿", false, "我愿意在课间或自习间隙继续使用心忆轻训进行日常练习。"),
        (1320200001212, 1320200001002, 12, "使用意愿", false, "我会把这款轻量化训练工具推荐给同样想提升专注力的同学。"),
        (1320200001213, 1320200001002, 13, "使用意愿", false, "星尘积分与徽章设计提升了我的持续参与意愿。"),
        (1320200001214, 1320200001002, 14, "社群归属", false, "班级匿名排行榜让我感受到同伴一起坚持的氛围而无隐私担忧。"),
        (1320200001215, 1320200001002, 15, "社群归属", false, "心理委员或老师的温和提醒让我更愿意保持练习节奏。"),
        (1320200001216, 1320200001002, 16, "社群归属", false, "在记忆星球主题下参与训练，让我觉得自己不是孤单一个人。"),

        // LES-S 学习投入量表（8 题）
        (1320200001301, 1320200001003, 1, "活力", false, "开始学习时，我通常感到精力充沛。"),
        (1320200001302, 1320200001003, 2, "活力", false, "即使遇到难题，我也能坚持较长时间继续思考。"),
        (1320200001303, 1320200001003, 3, "活力", false, "每天进入学习状态对我来说比较顺畅。"),
        (1320200001304, 1320200001003, 4, "奉献", false, "我觉得当前的学习内容对我成长有意义和价值。"),
        (1320200001305, 1320200001003, 5, "奉献", false, "我对自己的学业目标抱有积极的投入热情。"),
        (1320200001306, 1320200001003, 6, "专注", false, "学习时，我常常沉浸其中而不易被无关念头打断。"),
        (1320200001307, 1320200001003, 7, "专注", false, "在课堂或自习中，我能持续跟上老师或书本的节奏。"),
        (1320200001308, 1320200001003, 8, "专注", false, "完成学习任务时，我能较好地屏蔽周围的细小干扰。"),

        // NASA-TLX 主观认知负荷量表（6 维度）
        (1320200001401, 1320200001004, 1, "脑力需求", false, "本次训练需要动用的记忆、判断和思考强度如何？"),
        (1320200001402, 1320200001004, 2, "体力需求", false, "本次训练的操作按键或视觉注视带来的身体负担如何？"),
        (1320200001403, 1320200001004, 3, "时间压力", false, "本次训练的节奏是否让你感到时间紧迫？"),
        (1320200001404, 1320200001004, 4, "绩效表现", true,  "你对自己在本次训练中达成目标的满意程度如何？"),
        (1320200001405, 1320200001004, 5, "努力程度", false, "为了维持当前表现，你付出了多大程度的主观努力？"),
        (1320200001406, 1320200001004, 6, "挫败感",   false, "训练过程中你感到紧张、气馁或烦躁的程度如何？"),

        // SUS 系统可用性量表（10 题）
        (1320200001501, 1320200001005, 1,  "易用性", false, "我认为我会愿意经常使用心忆轻训平台。"),
        (1320200001502, 1320200001005, 2,  "易用性", true,  "我觉得这个系统过于复杂，没有必要。"),
        (1320200001503, 1320200001005, 3,  "易用性", false, "我觉得这个系统非常容易使用。"),
        (1320200001504, 1320200001005, 4,  "学习性", true,  "我认为我需要技术人员的帮助才能使用这个系统。"),
        (1320200001505, 1320200001005, 5,  "易用性", false, "我觉得系统的各项功能整合得很好。"),
        (1320200001506, 1320200001005, 6,  "易用性", true,  "我觉得系统内部存在太多不一致的地方。"),
        (1320200001507, 1320200001005, 7,  "学习性", false, "我相信大多数同学都能很快学会使用这个系统。"),
        (1320200001508, 1320200001005, 8,  "易用性", true,  "我觉得使用这个系统非常繁琐。"),
        (1320200001509, 1320200001005, 9,  "易用性", false, "在使用这个系统的过程中，我感到很有信心。"),
        (1320200001510, 1320200001005, 10, "学习性", true,  "在正式使用前，我需要学习很多额外知识。"),
    };

    public IEnumerable<XyScaleQuestion> HasData() =>
        Questions.Select(q => new XyScaleQuestion
        {
            Id = q.Id,
            ScaleId = q.ScaleId,
            SortNo = q.SortNo,
            QuestionText = q.Text,
            Dimension = q.Dimension,
            IsReverseScored = q.Reverse,
            CreateTime = T,
            TenantId = SqlSugarConst.DefaultTenantId,
        });
}

/// <summary>申报书标准量表选项种子（5 级李克特 1~5 分，供 5 套量表共 55 题复用）。</summary>
public class XyWordSpecScaleOptionSeedData : ISqlSugarEntitySeedData<XyScaleOption>
{
    private static readonly DateTime T = DateTime.Parse("2026-07-15 00:00:00");
    private static readonly (string Text, decimal Score)[] Likert5 =
    {
        ("完全不符合 / 极低", 1m),
        ("不太符合 / 较低", 2m),
        ("一般 / 中等", 3m),
        ("比较符合 / 较高", 4m),
        ("非常符合 / 极高", 5m),
    };

    public IEnumerable<XyScaleOption> HasData()
    {
        var list = new List<XyScaleOption>();
        long optionId = 1320200002000;
        foreach (var q in XyWordSpecScaleQuestionSeedData.Questions)
        {
            for (var i = 0; i < Likert5.Length; i++)
            {
                list.Add(new XyScaleOption
                {
                    Id = optionId++,
                    QuestionId = q.Id,
                    OptionText = Likert5[i].Text,
                    Score = Likert5[i].Score,
                    SortNo = i + 1,
                    CreateTime = T,
                    TenantId = SqlSugarConst.DefaultTenantId,
                });
            }
        }
        return list;
    }
}
