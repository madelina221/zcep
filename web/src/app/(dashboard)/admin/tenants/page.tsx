'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '@/components/ui/table';
import {
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/components/ui/dialog';
import {
    Building2, Users, Server, Scan, Shield, Search, RefreshCcw,
    CheckCircle, Clock, XCircle, AlertCircle, MoreHorizontal, Eye, ChevronDown, ChevronUp
} from 'lucide-react';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { useAuth } from '@/providers/auth-provider';

const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

interface Tenant {
    id: string;
    name: string;
    subdomain: string;
    status: 'Trial' | 'Active' | 'Suspended' | 'Cancelled';
    plan: 'Free' | 'Starter' | 'Pro' | 'Enterprise';
    createdAt: string;
    trialEndsAt?: string;
    userCount: number;
    assetCount: number;
    scanCount: number;
}

interface PlatformStats {
    totalTenants: number;
    activeTenants: number;
    trialTenants: number;
    suspendedTenants: number;
    totalUsers: number;
    totalAssets: number;
    totalScans: number;
    totalFindings: number;
}

const statusConfig = {
    Trial: { color: 'bg-yellow-500', icon: Clock, label: 'Deneme' },
    Active: { color: 'bg-green-500', icon: CheckCircle, label: 'Aktif' },
    Suspended: { color: 'bg-red-500', icon: XCircle, label: 'Askıda' },
    Cancelled: { color: 'bg-gray-500', icon: AlertCircle, label: 'İptal' },
};

const planColors = {
    Free: 'bg-gray-500',
    Starter: 'bg-blue-500',
    Pro: 'bg-purple-500',
    Enterprise: 'bg-amber-500',
};

export default function AdminTenantsPage() {
    const { token } = useAuth();
    const [tenants, setTenants] = React.useState<Tenant[]>([]);
    const [stats, setStats] = React.useState<PlatformStats | null>(null);
    const [isLoading, setIsLoading] = React.useState(true);
    const [searchQuery, setSearchQuery] = React.useState('');
    const [statusFilter, setStatusFilter] = React.useState<string>('all');
    const [selectedTenant, setSelectedTenant] = React.useState<Tenant | null>(null);
    const [detailsOpen, setDetailsOpen] = React.useState(false);
    const [ssoDialogOpen, setSsoDialogOpen] = React.useState(false);
    const [ssoConfig, setSsoConfig] = React.useState({
        tenantId: '',
        providerType: 'OIDC',
        displayName: '',
        authority: '',
        clientId: '',
        clientSecret: '',
        metadataUrl: '',
        authorizationEndpoint: '',
        tokenEndpoint: '',
        userInfoEndpoint: '',
        scope: 'openid profile email',
        allowedEmailDomains: '',
        logoutEndpoint: '',
        isActive: true
    });
    const [isSsoLoading, setIsSsoLoading] = React.useState(false);
    const [showAdvanced, setShowAdvanced] = React.useState(false);

    // Create Tenant State
    const [createDialogOpen, setCreateDialogOpen] = React.useState(false);
    const [newTenant, setNewTenant] = React.useState({
        name: '',
        subdomain: '',
        adminEmail: '',
        adminPassword: '',
        plan: 'Free' as 'Free' | 'Starter' | 'Pro' | 'Enterprise'
    });

    const fetchData = React.useCallback(async () => {
        if (!token) return;
        setIsLoading(true);
        try {
            const [tenantsRes, statsRes] = await Promise.all([
                fetch(`${API_URL}/admin/tenants?pageSize=100${statusFilter !== 'all' ? `&status=${statusFilter}` : ''}${searchQuery ? `&search=${searchQuery}` : ''}`, {
                    headers: { Authorization: `Bearer ${token}` }
                }),
                fetch(`${API_URL}/admin/tenants/stats`, {
                    headers: { Authorization: `Bearer ${token}` }
                })
            ]);

            if (tenantsRes.ok) {
                const data = await tenantsRes.json();
                setTenants(data.items || []);
            }
            if (statsRes.ok) {
                setStats(await statsRes.json());
            }
        } catch (error) {
            console.error('Failed to fetch data:', error);
        } finally {
            setIsLoading(false);
        }
    }, [token, statusFilter, searchQuery]);

    React.useEffect(() => {
        fetchData();
    }, [fetchData]);

    const updateTenantStatus = async (tenantId: string, status: string) => {
        try {
            const res = await fetch(`${API_URL}/admin/tenants/${tenantId}/status`, {
                method: 'PATCH',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify({ status })
            });
            if (res.ok) {
                fetchData();
            }
        } catch (error) {
            console.error('Failed to update status:', error);
        }
    };

    const openSsoConfig = async (tenant: Tenant) => {
        setSelectedTenant(tenant);
        setSsoDialogOpen(true);
        setIsSsoLoading(true);
        setSsoConfig({
            tenantId: tenant.id,
            providerType: 'OIDC',
            displayName: '',
            authority: '',
            clientId: '',
            clientSecret: '',
            metadataUrl: '',
            authorizationEndpoint: '',
            tokenEndpoint: '',
            userInfoEndpoint: '',
            scope: 'openid profile email',
            allowedEmailDomains: '',
            logoutEndpoint: '',
            isActive: true
        });

        try {
            const res = await fetch(`${API_URL}/admin/tenants/${tenant.id}/sso`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            if (res.ok) {
                const data = await res.json();
                setSsoConfig(data);
            }
        } catch (error) {
            console.error('Failed to fetch SSO config:', error);
        } finally {
            setIsSsoLoading(false);
            setShowAdvanced(false);
        }
    };

    const saveSsoConfig = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!selectedTenant) return;

        try {
            const res = await fetch(`${API_URL}/admin/tenants/${selectedTenant.id}/sso`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify(ssoConfig)
            });

            if (res.ok) {
                setSsoDialogOpen(false);
                // Optionally show toast
            }
        } catch (error) {
            console.error('Failed to save SSO config:', error);
        }
    };

    const createTenant = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            const res = await fetch(`${API_URL}/admin/tenants`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify(newTenant)
            });

            if (res.ok) {
                setCreateDialogOpen(false);
                setNewTenant({
                    name: '',
                    subdomain: '',
                    adminEmail: '',
                    adminPassword: '',
                    plan: 'Free'
                });
                fetchData();
            } else {
                const err = await res.json();
                alert(`Hata: ${err.message || 'Tenant oluşturulamadı'}`);
            }
        } catch (error) {
            console.error('Failed to create tenant:', error);
            alert('Bir hata oluştu');
        }
    };

    return (
        <div className="space-y-6 p-6">
            {/* Header */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold flex items-center gap-2">
                        <Shield className="h-8 w-8" />
                        Platform Yönetimi
                    </h1>
                    <p className="text-muted-foreground">Tüm tenant'ları yönetin</p>
                </div>
                <Button variant="outline" onClick={fetchData}>
                    <RefreshCcw className="h-4 w-4 mr-2" />
                    Yenile
                </Button>
                <Button onClick={() => setCreateDialogOpen(true)} className="ml-2">
                    <Building2 className="h-4 w-4 mr-2" />
                    Yeni Tenant
                </Button>
            </div>

            {/* Stats Cards */}
            <div className="grid grid-cols-4 gap-4">
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <Building2 className="h-5 w-5 text-blue-500" />
                            <div>
                                {isLoading ? <Skeleton className="h-8 w-12" /> : (
                                    <p className="text-2xl font-bold">{stats?.totalTenants || 0}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Toplam Tenant</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <Users className="h-5 w-5 text-green-500" />
                            <div>
                                {isLoading ? <Skeleton className="h-8 w-12" /> : (
                                    <p className="text-2xl font-bold">{stats?.totalUsers || 0}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Toplam Kullanıcı</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <Server className="h-5 w-5 text-purple-500" />
                            <div>
                                {isLoading ? <Skeleton className="h-8 w-12" /> : (
                                    <p className="text-2xl font-bold">{stats?.totalAssets || 0}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Toplam Varlık</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <Scan className="h-5 w-5 text-orange-500" />
                            <div>
                                {isLoading ? <Skeleton className="h-8 w-12" /> : (
                                    <p className="text-2xl font-bold">{stats?.totalScans || 0}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Toplam Tarama</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
            </div>

            {/* Filters */}
            <Card>
                <CardContent className="pt-4">
                    <div className="flex gap-4">
                        <div className="relative flex-1">
                            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                            <Input
                                placeholder="Tenant ara..."
                                value={searchQuery}
                                onChange={(e) => setSearchQuery(e.target.value)}
                                className="pl-9"
                            />
                        </div>
                        <Select value={statusFilter} onValueChange={setStatusFilter}>
                            <SelectTrigger className="w-40">
                                <SelectValue placeholder="Durum" />
                            </SelectTrigger>
                            <SelectContent>
                                <SelectItem value="all">Tümü</SelectItem>
                                <SelectItem value="Trial">Deneme</SelectItem>
                                <SelectItem value="Active">Aktif</SelectItem>
                                <SelectItem value="Suspended">Askıda</SelectItem>
                                <SelectItem value="Cancelled">İptal</SelectItem>
                            </SelectContent>
                        </Select>
                    </div>
                </CardContent>
            </Card>

            {/* Tenants Table */}
            <Card>
                <CardHeader>
                    <CardTitle>Tenant Listesi</CardTitle>
                    <CardDescription>
                        {isLoading ? 'Yükleniyor...' : `${tenants.length} tenant`}
                    </CardDescription>
                </CardHeader>
                <CardContent>
                    {isLoading ? (
                        <div className="space-y-3">
                            {[...Array(5)].map((_, i) => (
                                <Skeleton key={i} className="h-12 w-full" />
                            ))}
                        </div>
                    ) : (
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead>Tenant</TableHead>
                                    <TableHead>Durum</TableHead>
                                    <TableHead>Plan</TableHead>
                                    <TableHead>Kullanıcı</TableHead>
                                    <TableHead>Varlık</TableHead>
                                    <TableHead>Tarama</TableHead>
                                    <TableHead>Kayıt</TableHead>
                                    <TableHead className="w-12">İşlem</TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {tenants.map((tenant) => {
                                    const statusInfo = statusConfig[tenant.status];
                                    const StatusIcon = statusInfo.icon;
                                    return (
                                        <TableRow key={tenant.id}>
                                            <TableCell>
                                                <div>
                                                    <p className="font-medium">{tenant.name}</p>
                                                    <p className="text-xs text-muted-foreground">
                                                        {tenant.subdomain}.zcep.io
                                                    </p>
                                                </div>
                                            </TableCell>
                                            <TableCell>
                                                <Badge className={`${statusInfo.color} text-white`}>
                                                    <StatusIcon className="h-3 w-3 mr-1" />
                                                    {statusInfo.label}
                                                </Badge>
                                            </TableCell>
                                            <TableCell>
                                                <Badge className={`${planColors[tenant.plan]} text-white`}>
                                                    {tenant.plan}
                                                </Badge>
                                            </TableCell>
                                            <TableCell>{tenant.userCount}</TableCell>
                                            <TableCell>{tenant.assetCount}</TableCell>
                                            <TableCell>{tenant.scanCount}</TableCell>
                                            <TableCell className="text-muted-foreground text-sm">
                                                {new Date(tenant.createdAt).toLocaleDateString('tr-TR')}
                                            </TableCell>
                                            <TableCell>
                                                <DropdownMenu>
                                                    <DropdownMenuTrigger asChild>
                                                        <Button variant="ghost" size="icon">
                                                            <MoreHorizontal className="h-4 w-4" />
                                                        </Button>
                                                    </DropdownMenuTrigger>
                                                    <DropdownMenuContent align="end">
                                                        <DropdownMenuItem onClick={() => { setSelectedTenant(tenant); setDetailsOpen(true); }}>
                                                            <Eye className="h-4 w-4 mr-2" /> Detay
                                                        </DropdownMenuItem>
                                                        <DropdownMenuItem onClick={() => openSsoConfig(tenant)}>
                                                            <Shield className="h-4 w-4 mr-2" /> SSO Ayarları
                                                        </DropdownMenuItem>
                                                        {tenant.status !== 'Active' && (
                                                            <DropdownMenuItem onClick={() => updateTenantStatus(tenant.id, 'Active')}>
                                                                <CheckCircle className="h-4 w-4 mr-2" /> Aktif Et
                                                            </DropdownMenuItem>
                                                        )}
                                                        {tenant.status !== 'Suspended' && (
                                                            <DropdownMenuItem onClick={() => updateTenantStatus(tenant.id, 'Suspended')}>
                                                                <XCircle className="h-4 w-4 mr-2" /> Askıya Al
                                                            </DropdownMenuItem>
                                                        )}
                                                    </DropdownMenuContent>
                                                </DropdownMenu>
                                            </TableCell>
                                        </TableRow>
                                    );
                                })}
                            </TableBody>
                        </Table>
                    )}
                </CardContent>
            </Card>

            {/* Details Dialog */}
            <Dialog open={detailsOpen} onOpenChange={setDetailsOpen}>
                <DialogContent className="max-w-lg">
                    <DialogHeader>
                        <DialogTitle>{selectedTenant?.name}</DialogTitle>
                        <DialogDescription>{selectedTenant?.subdomain}.zcep.io</DialogDescription>
                    </DialogHeader>
                    {selectedTenant && (
                        <div className="space-y-4">
                            <div className="grid grid-cols-2 gap-4">
                                <div>
                                    <p className="text-sm text-muted-foreground">Durum</p>
                                    <Badge className={`${statusConfig[selectedTenant.status].color} text-white mt-1`}>
                                        {statusConfig[selectedTenant.status].label}
                                    </Badge>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Plan</p>
                                    <Badge className={`${planColors[selectedTenant.plan]} text-white mt-1`}>
                                        {selectedTenant.plan}
                                    </Badge>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Kullanıcı</p>
                                    <p className="font-medium">{selectedTenant.userCount}</p>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Varlık</p>
                                    <p className="font-medium">{selectedTenant.assetCount}</p>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Tarama</p>
                                    <p className="font-medium">{selectedTenant.scanCount}</p>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Kayıt Tarihi</p>
                                    <p className="font-medium">{new Date(selectedTenant.createdAt).toLocaleDateString('tr-TR')}</p>
                                </div>
                            </div>
                        </div>
                    )}
                    <DialogFooter>
                        <Button variant="outline" onClick={() => setDetailsOpen(false)}>Kapat</Button>
                    </DialogFooter>
                </DialogContent>
            </Dialog>

            {/* SSO Config Dialog */}
            <Dialog open={ssoDialogOpen} onOpenChange={setSsoDialogOpen}>
                <DialogContent className="max-w-3xl">
                    <DialogHeader>
                        <DialogTitle>SSO Yapılandırması: {selectedTenant?.name}</DialogTitle>
                        <DialogDescription>
                            Tenant için SSO ayarlarını yapılandırın (OIDC).
                        </DialogDescription>
                    </DialogHeader>

                    {isSsoLoading ? (
                        <div className="flex justify-center p-4">
                            <RefreshCcw className="h-6 w-6 animate-spin text-muted-foreground" />
                        </div>
                    ) : (
                        <form onSubmit={saveSsoConfig} className="space-y-4">
                            <div className="grid grid-cols-2 gap-4">
                                <div className="grid grid-cols-2 gap-4">
                                    <div className="space-y-2">
                                        <label className="text-sm font-medium">Client ID</label>
                                        <Input
                                            value={ssoConfig.clientId}
                                            onChange={(e) => setSsoConfig({ ...ssoConfig, clientId: e.target.value })}
                                        />
                                    </div>
                                    <div className="space-y-2">
                                        <label className="text-sm font-medium">Client Secret</label>
                                        <Input
                                            type="password"
                                            value={ssoConfig.clientSecret}
                                            onChange={(e) => setSsoConfig({ ...ssoConfig, clientSecret: e.target.value })}
                                            placeholder={ssoConfig.displayName ? "Değişmeyecekse boş bırakın" : ""}
                                        />
                                    </div>
                                </div>
                            </div>
                            <div className="grid grid-cols-2 gap-4">
                                <div className="space-y-2">
                                    <label className="text-sm font-medium">Provider Tipi</label>
                                    <Select
                                        value={ssoConfig.providerType}
                                        onValueChange={(val) => setSsoConfig({ ...ssoConfig, providerType: val })}
                                    >
                                        <SelectTrigger>
                                            <SelectValue />
                                        </SelectTrigger>
                                        <SelectContent>
                                            <SelectItem value="OIDC">OpenID Connect</SelectItem>
                                            <SelectItem value="SAML2" disabled>SAML2 (Yakında)</SelectItem>
                                        </SelectContent>
                                    </Select>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-sm font-medium">Görünen İsim</label>
                                    <Input
                                        value={ssoConfig.displayName}
                                        onChange={(e) => setSsoConfig({ ...ssoConfig, displayName: e.target.value })}
                                        placeholder="Tenant Giriş"
                                    />
                                </div>
                            </div>

                            <div className="grid grid-cols-2 gap-4">
                                <div className="space-y-2">
                                    <label className="text-sm font-medium">Authority (Issuer URL)</label>
                                    <Input
                                        value={ssoConfig.authority}
                                        onChange={(e) => setSsoConfig({ ...ssoConfig, authority: e.target.value })}
                                        placeholder="https://login.microsoftonline.com/..."
                                    />
                                </div>
                                <div className="space-y-2">
                                    <label className="text-sm font-medium">Metadata URL (Opsiyonel)</label>
                                    <Input
                                        value={ssoConfig.metadataUrl || ''}
                                        onChange={(e) => setSsoConfig({ ...ssoConfig, metadataUrl: e.target.value })}
                                    />
                                </div>
                            </div>

                            {/* Advanced / Custom Endpoints */}
                            <div className="border rounded-md space-y-3 bg-muted/20">
                                <button
                                    type="button"
                                    onClick={() => setShowAdvanced(!showAdvanced)}
                                    className="w-full flex items-center justify-between p-3 text-sm font-medium hover:bg-muted/30 transition-colors"
                                >
                                    <span className="flex items-center gap-2">
                                        <Server className="h-4 w-4" />
                                        Advanced Configuration
                                    </span>
                                    {showAdvanced ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}
                                </button>

                                {showAdvanced && (
                                    <div className="p-3 pt-0 space-y-3 border-t">
                                        <div className="grid grid-cols-3 gap-3">
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">Authorization Endpoint</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="https://..."
                                                    value={ssoConfig.authorizationEndpoint || ''}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, authorizationEndpoint: e.target.value })}
                                                />
                                            </div>
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">Token Endpoint</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="https://..."
                                                    value={ssoConfig.tokenEndpoint || ''}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, tokenEndpoint: e.target.value })}
                                                />
                                            </div>
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">UserInfo Endpoint</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="https://..."
                                                    value={ssoConfig.userInfoEndpoint || ''}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, userInfoEndpoint: e.target.value })}
                                                />
                                            </div>
                                        </div>

                                        <div className="grid grid-cols-2 gap-3">
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">Scope</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="openid profile email"
                                                    value={ssoConfig.scope || 'openid profile email'}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, scope: e.target.value })}
                                                />
                                            </div>
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">Allowed Email Domains</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="example.com, sub.example.com"
                                                    value={ssoConfig.allowedEmailDomains || ''}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, allowedEmailDomains: e.target.value })}
                                                />
                                            </div>
                                            <div className="space-y-2">
                                                <label className="text-xs text-muted-foreground">Logout Endpoint</label>
                                                <Input
                                                    className="h-8 text-sm"
                                                    placeholder="https://sso.example.com/Logout"
                                                    value={ssoConfig.logoutEndpoint || ''}
                                                    onChange={(e) => setSsoConfig({ ...ssoConfig, logoutEndpoint: e.target.value })}
                                                />
                                            </div>
                                        </div>
                                    </div>
                                )}
                            </div>

                            <div className="flex items-center gap-2">
                                <input
                                    type="checkbox"
                                    id="ssoActive"
                                    checked={ssoConfig.isActive}
                                    onChange={(e) => setSsoConfig({ ...ssoConfig, isActive: e.target.checked })}
                                    className="h-4 w-4"
                                />
                                <label htmlFor="ssoActive" className="text-sm font-medium">
                                    SSO Aktif
                                </label>
                            </div>

                            <DialogFooter>
                                <Button type="button" variant="outline" onClick={() => setSsoDialogOpen(false)}>İptal</Button>
                                <Button type="submit">Kaydet</Button>
                            </DialogFooter>
                        </form>
                    )}
                </DialogContent>
            </Dialog>

            {/* Create Tenant Dialog */}
            <Dialog open={createDialogOpen} onOpenChange={setCreateDialogOpen}>
                <DialogContent>
                    <DialogHeader>
                        <DialogTitle>Yeni Tenant Oluştur</DialogTitle>
                        <DialogDescription>
                            Yeni bir müşteri organizasyonu ve yönetici hesabı oluşturun.
                        </DialogDescription>
                    </DialogHeader>
                    <form onSubmit={createTenant} className="space-y-4">
                        <div className="space-y-2">
                            <label className="text-sm font-medium">Organizasyon Adı</label>
                            <Input
                                required
                                placeholder="Örn: Acme Corp"
                                value={newTenant.name}
                                onChange={(e) => setNewTenant({ ...newTenant, name: e.target.value })}
                            />
                        </div>
                        <div className="space-y-2">
                            <label className="text-sm font-medium">Subdomain</label>
                            <div className="flex items-center gap-2">
                                <Input
                                    required
                                    placeholder="acme"
                                    value={newTenant.subdomain}
                                    onChange={(e) => setNewTenant({ ...newTenant, subdomain: e.target.value.toLowerCase() })}
                                />
                                <span className="text-sm text-muted-foreground whitespace-nowrap">.zcep.io</span>
                            </div>
                        </div>
                        <div className="grid grid-cols-2 gap-4">
                            <div className="space-y-2">
                                <label className="text-sm font-medium">Yönetici Email</label>
                                <Input
                                    required
                                    type="email"
                                    placeholder="admin@acme.com"
                                    value={newTenant.adminEmail}
                                    onChange={(e) => setNewTenant({ ...newTenant, adminEmail: e.target.value })}
                                    autoComplete="off"
                                />
                            </div>
                            <div className="space-y-2">
                                <label className="text-sm font-medium">Yönetici Şifresi</label>
                                <Input
                                    required
                                    type="password"
                                    value={newTenant.adminPassword}
                                    onChange={(e) => setNewTenant({ ...newTenant, adminPassword: e.target.value })}
                                    autoComplete="new-password"
                                />
                            </div>
                        </div>
                        <div className="space-y-2">
                            <label className="text-sm font-medium">Plan</label>
                            <Select
                                value={newTenant.plan}
                                onValueChange={(val: any) => setNewTenant({ ...newTenant, plan: val })}
                            >
                                <SelectTrigger>
                                    <SelectValue />
                                </SelectTrigger>
                                <SelectContent>
                                    <SelectItem value="Free">Free</SelectItem>
                                    <SelectItem value="Starter">Starter</SelectItem>
                                    <SelectItem value="Pro">Pro</SelectItem>
                                    <SelectItem value="Enterprise">Enterprise</SelectItem>
                                </SelectContent>
                            </Select>
                        </div>
                        <DialogFooter>
                            <Button type="button" variant="outline" onClick={() => setCreateDialogOpen(false)}>İptal</Button>
                            <Button type="submit">Oluştur</Button>
                        </DialogFooter>
                    </form>
                </DialogContent>
            </Dialog>
        </div>
    );
}
