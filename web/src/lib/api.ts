// API Configuration
export const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

// API Client for Z-CEP Backend
class ApiClient {
    private baseUrl: string;
    private token: string | null = null;

    constructor(baseUrl: string) {
        this.baseUrl = baseUrl;
    }

    setToken(token: string | null) {
        this.token = token;
    }

    private async request<T>(
        endpoint: string,
        options: RequestInit = {}
    ): Promise<T> {
        const headers: HeadersInit = {
            'Content-Type': 'application/json',
            ...(this.token && { Authorization: `Bearer ${this.token}` }),
            ...options.headers,
        };

        const response = await fetch(`${this.baseUrl}${endpoint}`, {
            ...options,
            headers,
        });

        if (!response.ok) {
            const error = await response.json().catch(() => ({}));
            throw new Error(error.message || `API Error: ${response.status}`);
        }

        return response.json();
    }

    // Auth
    async login(username: string, password: string) {
        return this.request<{ data: { accessToken: string; user: object } }>('/auth/login', {
            method: 'POST',
            body: JSON.stringify({ username, password }),
        });
    }

    async getCurrentUser() {
        return this.request<{ data: object }>('/auth/me');
    }

    // Assets
    async getAssets(params?: { page?: number; pageSize?: number }) {
        const query = new URLSearchParams();
        if (params?.page) query.set('page', params.page.toString());
        if (params?.pageSize) query.set('pageSize', params.pageSize.toString());
        return this.request<{ data: object[] }>(`/assets?${query}`);
    }

    async getAsset(id: string) {
        return this.request<{ data: object }>(`/assets/${id}`);
    }

    // Scans
    async getScans() {
        return this.request<{ data: object[] }>('/scans');
    }

    async getScan(id: string) {
        return this.request<{ data: object }>(`/scans/${id}`);
    }

    async startScan(assetId: string, scannerType: string) {
        return this.request<{ data: object }>(`/scans/${scannerType.toLowerCase()}/start`, {
            method: 'POST',
            body: JSON.stringify({ assetId }),
        });
    }

    // Findings
    async getFindings(params?: { severity?: string; status?: string }) {
        const query = new URLSearchParams();
        if (params?.severity) query.set('severity', params.severity);
        if (params?.status) query.set('status', params.status);
        return this.request<{ data: object[] }>(`/findings?${query}`);
    }

    async getFinding(id: string) {
        return this.request<{ data: object }>(`/findings/${id}`);
    }

    async updateFindingStatus(id: string, status: string, reason?: string) {
        return this.request<{ data: object }>(`/findings/${id}/status`, {
            method: 'PUT',
            body: JSON.stringify({ status, reason }),
        });
    }

    // Reports
    async downloadReport(type: 'scan' | 'asset' | 'executive-summary', id?: string) {
        const endpoint = type === 'executive-summary'
            ? '/reports/executive-summary'
            : `/reports/${type}/${id}`;

        const response = await fetch(`${this.baseUrl}${endpoint}`, {
            headers: {
                ...(this.token && { Authorization: `Bearer ${this.token}` }),
            },
        });

        if (!response.ok) throw new Error('Failed to download report');
        return response.blob();
    }

    // Dashboard Stats
    async getDashboardStats() {
        return this.request<{ data: object }>('/dashboard/stats');
    }
}

export const api = new ApiClient(API_BASE_URL);
