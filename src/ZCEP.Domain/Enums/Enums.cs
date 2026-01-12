namespace ZCEP.Domain.Enums;

public enum AssetType
{
    Web,
    Server,
    Network,
    Database,
    SourceCode
}

public enum EnvironmentType
{
    Prod,
    Staging,
    Test,
    Dev
}

public enum CriticalityLevel
{
    Critical,
    High,
    Medium,
    Low
}

public enum ScannerType
{
    Zap,
    OpenVas,
    Nmap,
    SonarQube,
    Semgrep
}

public enum ScanTriggerType
{
    Scheduled,
    Manual,
    CiCd
}

public enum ScanStatus
{
    Queued,
    Running,
    Completed,
    Failed,
    Cancelled
}

public enum FindingSeverity
{
    Critical,
    High,
    Medium,
    Low,
    Info
}

public enum FindingStatus
{
    New,
    Triaged,
    Assigned,
    InProgress,
    Fixed,
    Verified,
    FalsePositive
}

public enum AssignmentStatus
{
    Assigned,
    InProgress,
    Fixed,
    Verified,
    Escalated
}

public enum AssignmentPriority
{
    Immediate,
    High,
    Normal,
    Low
}

public enum UserRole
{
    PlatformAdmin,
    SecurityAdmin,
    SystemOwner,
    Viewer
}

// ==========================================
// Multi-Tenancy Enums
// ==========================================

public enum TenantStatus
{
    Trial,
    Active,
    Suspended,
    Cancelled
}

public enum TenantPlan
{
    Free,       // 5 asset, 10 scan/month
    Starter,    // 25 asset, 50 scan/month
    Pro,        // 100 asset, unlimited scans
    Enterprise  // Unlimited
}

public enum SubscriptionStatus
{
    Trialing,
    Active,
    PastDue,
    Cancelled,
    Expired
}
