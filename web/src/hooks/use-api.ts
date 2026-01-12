'use client';

import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAuth } from '@/providers/auth-provider';

// ===========================================
// Core Types
// ===========================================

export interface PagedResult<T> {
    items: T[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

// ===========================================
// API Client Helper
// ===========================================

async function fetchWithAuth<T>(
    endpoint: string,
    token: string | null,
    options: RequestInit = {}
): Promise<T> {
    const response = await fetch(`${API_BASE_URL}${endpoint}`, {
        ...options,
        headers: {
            'Content-Type': 'application/json',
            ...(token && { Authorization: `Bearer ${token}` }),
            ...options.headers,
        },
    });

    if (!response.ok) {
        const error = await response.json().catch(() => ({ error: { message: 'API Error' } }));
        throw new Error(error.error?.message || `API Error: ${response.status}`);
    }

    const result = await response.json();
    return result.data;
}

// ===========================================
// Dashboard Hooks
// ===========================================

export interface DashboardOverview {
    findingsBySeverity: {
        critical: number;
        high: number;
        medium: number;
        low: number;
        info: number;
        total: number;
    };
    totalAssets: number;
    scannedAssets: number;
    recentScans: Array<{
        id: string;
        scanName: string;
        scannerType: string;
        status: string;
        targetCount: number;
        findingCount: number;
        completedAt: string | null;
    }>;
    topRiskyAssets: Array<{
        id: string;
        hostname: string;
        environment: string;
        criticality: string;
        riskScore: number;
        openFindings: number;
    }>;
}

export function useDashboardOverview() {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['dashboard', 'overview'],
        queryFn: () => fetchWithAuth<DashboardOverview>('/dashboard/overview', token),
        enabled: !!token,
        staleTime: 30 * 1000, // 30 seconds
        refetchInterval: 60 * 1000, // Auto-refresh every minute
    });
}

export function useDashboardTrends(days: number = 30) {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['dashboard', 'trends', days],
        queryFn: () => fetchWithAuth<Array<{
            date: string;
            newFindings: number;
            critical: number;
            high: number;
        }>>(`/dashboard/trends?days=${days}`, token),
        enabled: !!token,
    });
}

// ===========================================
// Assets Hooks
// ===========================================

export interface AssetDto {
    id: string;
    hostname: string;
    ipAddress: string | null;
    assetType: string;
    environment: string;
    criticality: string;
    lastScanDate: string | null;
    openFindingCount: number;
    isActive: boolean;
}

export function useAssets(params?: {
    page?: number;
    pageSize?: number;
    type?: string;
    environment?: string;
    search?: string;
}) {
    const { token } = useAuth();
    const query = new URLSearchParams();
    if (params?.page) query.set('page', params.page.toString());
    if (params?.pageSize) query.set('pageSize', params.pageSize.toString());
    if (params?.type) query.set('assetType', params.type);
    if (params?.environment) query.set('environment', params.environment);
    if (params?.search) query.set('search', params.search);

    return useQuery({
        queryKey: ['assets', params],
        queryFn: () => fetchWithAuth<PagedResult<AssetDto>>(`/assets?${query}`, token),
        enabled: !!token,
    });
}

export function useAsset(id: string) {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['assets', id],
        queryFn: () => fetchWithAuth<AssetDto>(`/assets/${id}`, token),
        enabled: !!token && !!id,
    });
}

export function useCreateAsset() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async (data: {
            hostname: string;
            ipAddress?: string;
            assetType: string;
            environment: string;

            criticality: string;
            repositoryUrl?: string; // New
            branchName?: string;    // New
        }) => {
            return fetchWithAuth<AssetDto>('/assets', token, {
                method: 'POST',
                body: JSON.stringify(data),
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['assets'] });
            queryClient.invalidateQueries({ queryKey: ['dashboard'] });
        },
    });
}

// ===========================================
// Findings Hooks
// ===========================================

export interface FindingDto {
    id: string;
    title: string;
    description: string;
    severity: string;
    cvssScore: number | null;
    riskScore: number | null;
    status: string;
    vulnerabilityId: string | null;
    endpoint: string | null;
    assetId: string;
    assetHostname: string;
    firstSeenAt: string;
    lastSeenAt: string;
    occurrenceCount: number;
}

export function useFindings(params?: {
    severity?: string;
    status?: string;
    assetId?: string;
    page?: number;
    pageSize?: number;
}) {
    const { token } = useAuth();
    const query = new URLSearchParams();
    if (params?.severity) query.set('severity', params.severity);
    if (params?.status) query.set('status', params.status);
    if (params?.assetId) query.set('assetId', params.assetId);
    if (params?.page) query.set('page', params.page.toString());
    if (params?.pageSize) query.set('pageSize', params.pageSize.toString());

    return useQuery({
        queryKey: ['findings', params],
        queryFn: () => fetchWithAuth<PagedResult<FindingDto>>(`/findings?${query}`, token),
        enabled: !!token,
    });
}

export function useFinding(id: string) {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['findings', id],
        queryFn: () => fetchWithAuth<FindingDto>(`/findings/${id}`, token),
        enabled: !!token && !!id,
    });
}

export function useUpdateFindingStatus() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async ({
            id,
            status,
            reason,
            aiContext
        }: {
            id: string;
            status: string;
            reason: string;
            aiContext?: {
                recommendation: string;
                confidence: number;
                followed: boolean;
            };
        }) => {
            // AI-aware audit: send full context for decision tracking
            return fetchWithAuth<FindingDto>(`/findings/${id}/status`, token, {
                method: 'PATCH',
                body: JSON.stringify({ status, reason, aiContext }),
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['findings'] });
            queryClient.invalidateQueries({ queryKey: ['dashboard'] });
        },
    });
}

// ===========================================
// Scans Hooks
// ===========================================

export interface ScanDto {
    id: string;
    scanName: string;
    scannerType: string;
    status: string;
    targetCount: number;
    findingCount: number;
    startedAt: string;
    completedAt: string | null;
    duration: number | null;
}

export function useScans(params?: { page?: number; pageSize?: number }) {
    const { token } = useAuth();
    const query = new URLSearchParams();
    if (params?.page) query.set('page', params.page.toString());
    if (params?.pageSize) query.set('pageSize', params.pageSize.toString());

    return useQuery({
        queryKey: ['scans', params],
        queryFn: () => fetchWithAuth<PagedResult<ScanDto>>(`/scans?${query}`, token),
        enabled: !!token,
        refetchInterval: 30000, // Auto-refresh every 30 seconds for active scans
    });
}

export function useScan(id: string) {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['scans', id],
        queryFn: () => fetchWithAuth<ScanDto>(`/scans/${id}`, token),
        enabled: !!token && !!id,
    });
}

export function useStartScan() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async ({
            scannerType,
            assetIds,
            profileId
        }: {
            scannerType: ScannerType;
            assetIds: string[];
            profileId?: string;
        }) => {
            // Backend currently supports single asset scan triggering
            const assetId = assetIds[0];
            return fetchWithAuth<ScanDto>(`/scans/${scannerType}/${assetId}`, token, {
                method: 'POST',
                // body not needed for current endpoint definition
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['scans'] });
        },
    });
}

// ===========================================
// Reports Hooks
// ===========================================

export function useDownloadReport() {
    const { token } = useAuth();

    return useMutation({
        mutationFn: async ({
            type,
            id
        }: {
            type: 'executive-summary' | 'scan' | 'asset';
            id?: string
        }) => {
            const endpoint = type === 'executive-summary'
                ? '/reports/executive-summary'
                : `/reports/${type}/${id}`;

            const response = await fetch(`${API_BASE_URL}${endpoint}`, {
                headers: {
                    ...(token && { Authorization: `Bearer ${token}` }),
                },
            });

            if (!response.ok) throw new Error('Failed to download report');

            const blob = await response.blob();
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = `${type}-report-${new Date().toISOString().slice(0, 10)}.pdf`;
            document.body.appendChild(a);
            a.click();
            window.URL.revokeObjectURL(url);
            document.body.removeChild(a);
        },
    });
}

// ===========================================
// Settings Hooks
// ===========================================

export interface SettingsDto {
    category: string;
    values: Record<string, unknown>;
}

export function useSettings(category: 'general' | 'notifications' | 'scanning') {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['settings', category],
        queryFn: () => fetchWithAuth<SettingsDto>(`/settings/${category}`, token),
        enabled: !!token,
    });
}

export function useUpdateSettings() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async ({
            category,
            values
        }: {
            category: string;
            values: Record<string, unknown>;
        }) => {
            return fetchWithAuth<SettingsDto>(`/settings/${category}`, token, {
                method: 'PUT',
                body: JSON.stringify({ values }),
            });
        },
        onSuccess: (_, variables) => {
            queryClient.invalidateQueries({ queryKey: ['settings', variables.category] });
        },
    });
}

export function useSendTestEmail() {
    const { token } = useAuth();
    return useMutation({
        mutationFn: async (to: string) => {
            return fetchWithAuth<{ message: string }>('/settings/test-email', token, {
                method: 'POST',
                body: JSON.stringify({ to }),
            });
        },
    });
}

export function useSendTestSlack() {
    const { token } = useAuth();
    return useMutation({
        mutationFn: async (channel?: string) => {
            return fetchWithAuth<{ message: string }>('/settings/test-slack', token, {
                method: 'POST',
                body: JSON.stringify({ channel }),
            });
        },
    });
}

// ===========================================
// AI Hooks
// ===========================================

export interface AiAnalysisResult {
    success: boolean;
    error?: string;
    riskExplanation?: string;
    businessImpact?: string;
    technicalDetails?: string;
    remediationSteps?: string;
    priorityScore?: number;
    references?: string[];
    analyzedAt?: string;
}

export function useAiAnalyzeFinding() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async (findingId: string) => {
            return fetchWithAuth<AiAnalysisResult>(`/ai/analyze/finding/${findingId}`, token, {
                method: 'POST',
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['findings'] });
        },
    });
}

export function useAiGenerateRemediation() {
    const { token } = useAuth();

    return useMutation({
        mutationFn: async (findingId: string) => {
            return fetchWithAuth<{ findingId: string; remediationPlan: string }>(`/ai/remediation/${findingId}`, token, {
                method: 'POST',
            });
        },
    });
}

export function useAiExecutiveSummary() {
    const { token } = useAuth();

    return useMutation({
        mutationFn: async (scanRunId: string) => {
            return fetchWithAuth<{ scanRunId: string; executiveSummary: string }>(`/ai/summary/scan/${scanRunId}`, token, {
                method: 'POST',
            });
        },
    });
}

export function useAiStatus() {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['ai', 'status'],
        queryFn: () => fetchWithAuth<{ isConnected: boolean; model?: string; error?: string }>('/ai/status', token),
        enabled: !!token,
        staleTime: 60 * 1000,
    });
}

// ===========================================
// Bulk Scan Hooks
// ===========================================

export interface BulkScanResult {
    totalQueued: number;
    alreadyRunning: number;
    failed: number;
    queuedScanRunIds: string[];
    errors: string[];
}

export interface ScanQueueStatus {
    pendingNmap: number;
    pendingOpenVas: number;
    pendingZap: number;
    runningNmap: number;
    runningOpenVas: number;
    runningZap: number;
    completedToday: number;
    failedToday: number;
}

export type ScannerType = 'Nmap' | 'OpenVas' | 'Zap' | 'SonarQube' | 'Semgrep';

export function useBulkScan() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async ({ assetIds, scannerType }: { assetIds: string[]; scannerType: ScannerType }) => {
            return fetchWithAuth<BulkScanResult>('/scans/bulk', token, {
                method: 'POST',
                body: JSON.stringify({ assetIds, scannerType }),
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['scans'] });
            queryClient.invalidateQueries({ queryKey: ['queue'] });
        },
    });
}

export function useScanQueueStatus() {
    const { token } = useAuth();

    return useQuery({
        queryKey: ['queue', 'status'],
        queryFn: () => fetchWithAuth<ScanQueueStatus>('/scans/queue/status', token),
        enabled: !!token,
        staleTime: 10 * 1000, // 10 seconds
        refetchInterval: 15 * 1000, // Auto-refresh every 15 seconds
    });
}

export function useCancelScan() {
    const { token } = useAuth();
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: async (scanId: string) => {
            return fetchWithAuth<boolean>(`/scans/${scanId}/cancel`, token, {
                method: 'POST',
            });
        },
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['scans'] });
            queryClient.invalidateQueries({ queryKey: ['queue'] });
        },
    });
}
