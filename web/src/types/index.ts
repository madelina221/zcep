// Z-CEP SOC Dashboard Types

export type UserRole = 'PlatformAdmin' | 'SecurityAdmin' | 'SystemOwner' | 'Viewer';

export interface User {
    id: string;
    username: string;
    displayName: string;
    email: string;
    role: UserRole;
    department?: string;
}

export interface AuthState {
    user: User | null;
    isAuthenticated: boolean;
    isLoading: boolean;
}

// Asset Types
export type AssetType = 'Web' | 'Server' | 'Network' | 'Database' | 'SourceCode';
export type EnvironmentType = 'Prod' | 'Staging' | 'Test' | 'Dev';
export type CriticalityLevel = 'Critical' | 'High' | 'Medium' | 'Low';

export interface Asset {
    id: string;
    hostname: string;
    ipAddress?: string;
    repositoryUrl?: string; // New
    branchName?: string;    // New
    assetType: AssetType;
    environment: EnvironmentType;
    criticality: CriticalityLevel;
    ownerUnit: string;
    ownerEmail: string;
    lastScanDate?: string;
    findingCount?: number;
}

// Scan Types
export type ScannerType = 'Zap' | 'OpenVas' | 'Nmap' | 'SonarQube' | 'Semgrep';
export type ScanStatus = 'Queued' | 'Running' | 'Completed' | 'Failed' | 'Cancelled';

export interface ScanRun {
    id: string;
    scanName: string;
    scannerType: ScannerType;
    status: ScanStatus;
    startedAt?: string;
    completedAt?: string;
    targetCount: number;
    findingCount: number;
    newFindingCount: number;
}

// Finding Types
export type FindingSeverity = 'Critical' | 'High' | 'Medium' | 'Low' | 'Info';
export type FindingStatus = 'New' | 'Triaged' | 'Assigned' | 'InProgress' | 'Fixed' | 'Verified' | 'FalsePositive';

export interface Finding {
    id: string;
    title: string;
    description?: string;
    severity: FindingSeverity;
    status: FindingStatus;
    cvssScore?: number;
    vulnerabilityId?: string;
    endpoint?: string;
    assetId: string;
    assetHostname?: string;
    firstSeenAt: string;
    aiAnalysis?: AIAnalysis;
}

// AI Analysis Types
export interface AIAnalysis {
    confidence: number;
    isRealVulnerability: boolean;
    rootCause?: string;
    remediationSteps?: string[];
    businessImpact?: string;
    urgencyLevel?: 'Immediate' | 'High' | 'Normal' | 'Low';
}

// Dashboard Stats
export interface DashboardStats {
    totalAssets: number;
    activeScans: number;
    criticalFindings: number;
    highFindings: number;
    mediumFindings: number;
    lowFindings: number;
    riskScore: number;
}
