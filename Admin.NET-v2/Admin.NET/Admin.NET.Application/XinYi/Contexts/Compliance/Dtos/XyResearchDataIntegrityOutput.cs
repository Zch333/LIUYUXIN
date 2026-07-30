namespace Admin.NET.Application;

public class XyResearchDataIntegrityOutput
{
    public long ProjectId { get; set; }
    public int ParticipantCount { get; set; }
    public int ConsentCompletedCount { get; set; }
    public int GuardianRequiredCount { get; set; }
    public int GuardianCompletedCount { get; set; }
    public int RctAssignedCount { get; set; }
    public int TrainingFinishedParticipants { get; set; }
    public int FinishedSessionCount { get; set; }
    public int UploadedSessionCount { get; set; }
    public int TrialCount { get; set; }
    public int ValidTrialCount { get; set; }
    public int ScaleResponseCount { get; set; }
    public int T0CompletedCount { get; set; }
    public int T1CompletedCount { get; set; }
    public int T2CompletedCount { get; set; }
    public int T3CompletedCount { get; set; }
    public int MissingBaselineCount { get; set; }
    public decimal DataCompletenessRate { get; set; }
    public bool IsLockReady { get; set; }
    public List<string> Issues { get; set; } = new();
}