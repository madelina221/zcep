'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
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
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
    DialogTrigger,
} from '@/components/ui/dialog';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import {
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import { Label } from '@/components/ui/label';
import { Server, Globe, Database, Network, Plus, Search, MoreHorizontal, Scan, Eye, RefreshCcw, AlertCircle, CheckSquare, Square, X, ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-react';
import { useAssets, useCreateAsset, useStartScan, useBulkScan, type AssetDto, type ScannerType } from '@/hooks/use-api';
import { Checkbox } from '@/components/ui/checkbox';
import Link from 'next/link';

// ===========================================
// Types
// ===========================================

const typeIcons: Record<string, React.ElementType> = {
    Web: Globe,
    Server: Server,
    Database: Database,
    Network: Network,
    SourceCode: Square // Using Square for now, or maybe something else like Code
};

const criticalityColors: Record<string, string> = {
    Critical: 'bg-red-500',
    High: 'bg-orange-500',
    Medium: 'bg-yellow-500',
    Low: 'bg-green-500',
};

const envBadgeColors: Record<string, string> = {
    Prod: 'bg-red-500/10 text-red-500 border-red-500/30',
    Staging: 'bg-yellow-500/10 text-yellow-600 border-yellow-500/30',
    Test: 'bg-blue-500/10 text-blue-500 border-blue-500/30',
    Dev: 'bg-green-500/10 text-green-600 border-green-500/30',
};

// ===========================================
// Components
// ===========================================

function TableSkeleton() {
    return (
        <div className="space-y-3">
            {[...Array(6)].map((_, i) => (
                <div key={i} className="flex items-center gap-4 p-3">
                    <Skeleton className="h-4 w-4" />
                    <Skeleton className="h-4 flex-1" />
                    <Skeleton className="h-4 w-24" />
                    <Skeleton className="h-4 w-16" />
                    <Skeleton className="h-4 w-16" />
                </div>
            ))}
        </div>
    );
}

function ErrorState({ message, onRetry }: { message: string; onRetry: () => void }) {
    return (
        <Card className="border-red-500/30">
            <CardContent className="py-8">
                <div className="flex flex-col items-center text-center gap-4">
                    <AlertCircle className="h-12 w-12 text-red-500" />
                    <div>
                        <p className="font-medium text-red-500">Veri yüklenemedi</p>
                        <p className="text-sm text-muted-foreground">{message}</p>
                    </div>
                    <Button variant="outline" onClick={onRetry}>
                        <RefreshCcw className="mr-2 h-4 w-4" />
                        Tekrar Dene
                    </Button>
                </div>
            </CardContent>
        </Card>
    );
}

function EmptyState() {
    return (
        <Card>
            <CardContent className="py-12">
                <div className="flex flex-col items-center text-center gap-4">
                    <Server className="h-16 w-16 text-muted-foreground/50" />
                    <div>
                        <p className="font-medium text-lg">Henüz varlık eklenmemiş</p>
                        <p className="text-muted-foreground">İlk varlığınızı ekleyerek başlayın.</p>
                    </div>
                    <CreateAssetDialog />
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// Create Asset Dialog
// ===========================================

function CreateAssetDialog() {
    const [open, setOpen] = React.useState(false);
    const [formData, setFormData] = React.useState({
        hostname: '',
        ipAddress: '',
        assetType: 'Server',
        environment: 'Prod',
        criticality: 'Medium',
        repositoryUrl: '',
        branchName: ''
    });
    const createAsset = useCreateAsset();

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();

        if (formData.assetType === 'SourceCode') {
            if (!formData.repositoryUrl.trim()) {
                alert('Repository URL zorunludur');
                return;
            }
        } else {
            if (!formData.hostname.trim() && !formData.ipAddress.trim()) {
                alert('Hostname veya IP Adresi zorunludur');
                return;
            }
        }

        await createAsset.mutateAsync({
            hostname: formData.hostname.trim() || formData.repositoryUrl.trim(),
            ipAddress: formData.ipAddress.trim() || undefined,
            assetType: formData.assetType,
            environment: formData.environment,
            criticality: formData.criticality,
            repositoryUrl: formData.repositoryUrl,
            branchName: formData.branchName
        });

        setOpen(false);
        setFormData({
            hostname: '',
            ipAddress: '',
            assetType: 'Server',
            environment: 'Prod',
            criticality: 'Medium',
            repositoryUrl: '',
            branchName: ''
        });
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <DialogTrigger asChild>
                <Button>
                    <Plus className="mr-2 h-4 w-4" />
                    Varlık Ekle
                </Button>
            </DialogTrigger>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Yeni Varlık Ekle</DialogTitle>
                    <DialogDescription>
                        Taranacak yeni bir sistem varlığı tanımlayın.
                    </DialogDescription>
                </DialogHeader>

                <form onSubmit={handleSubmit} className="space-y-4 py-4">
                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-2">
                            <Label>Tip</Label>
                            <Select
                                value={formData.assetType}
                                onValueChange={(value) => setFormData(prev => ({ ...prev, assetType: value }))}
                            >
                                <SelectTrigger>
                                    <SelectValue />
                                </SelectTrigger>
                                <SelectContent>
                                    <SelectItem value="Web">Web</SelectItem>
                                    <SelectItem value="Server">Server</SelectItem>
                                    <SelectItem value="Database">Database</SelectItem>
                                    <SelectItem value="Network">Network</SelectItem>
                                    <SelectItem value="SourceCode">Kaynak Kod (Git)</SelectItem>
                                </SelectContent>
                            </Select>
                        </div>

                        <div className="space-y-2">
                            <Label>Ortam</Label>
                            <Select
                                value={formData.environment}
                                onValueChange={(value) => setFormData(prev => ({ ...prev, environment: value }))}
                            >
                                <SelectTrigger>
                                    <SelectValue />
                                </SelectTrigger>
                                <SelectContent>
                                    <SelectItem value="Prod">Production</SelectItem>
                                    <SelectItem value="Staging">Staging</SelectItem>
                                    <SelectItem value="Test">Test</SelectItem>
                                    <SelectItem value="Dev">Development</SelectItem>
                                </SelectContent>
                            </Select>
                        </div>
                    </div>

                    {formData.assetType === 'SourceCode' ? (
                        <>
                            <div className="space-y-2">
                                <Label htmlFor="repositoryUrl">Git Repository URL</Label>
                                <Input
                                    id="repositoryUrl"
                                    placeholder="https://github.com/org/repo.git"
                                    value={formData.repositoryUrl}
                                    onChange={(e) => setFormData(prev => ({ ...prev, repositoryUrl: e.target.value }))}
                                />
                            </div>
                            <div className="space-y-2">
                                <Label htmlFor="branchName">Branch (Opsiyonel)</Label>
                                <Input
                                    id="branchName"
                                    placeholder="main"
                                    value={formData.branchName}
                                    onChange={(e) => setFormData(prev => ({ ...prev, branchName: e.target.value }))}
                                />
                            </div>
                        </>
                    ) : (
                        <>
                            <div className="space-y-2">
                                <Label htmlFor="hostname">
                                    Hostname <span className="text-xs text-muted-foreground ml-2">(Opsiyonel, IP girilirse boş bırakılabilir)</span>
                                </Label>
                                <Input
                                    id="hostname"
                                    placeholder="api.example.com"
                                    value={formData.hostname}
                                    onChange={(e) => setFormData(prev => ({ ...prev, hostname: e.target.value }))}
                                />
                            </div>

                            <div className="space-y-2">
                                <Label htmlFor="ipAddress">IP Adresi</Label>
                                <Input
                                    id="ipAddress"
                                    placeholder="10.0.1.100"
                                    value={formData.ipAddress}
                                    onChange={(e) => setFormData(prev => ({ ...prev, ipAddress: e.target.value }))}
                                />
                            </div>
                        </>
                    )}

                    <div className="space-y-2">
                        <Label>Kritiklik</Label>
                        <Select
                            value={formData.criticality}
                            onValueChange={(value) => setFormData(prev => ({ ...prev, criticality: value }))}
                        >
                            <SelectTrigger>
                                <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                                <SelectItem value="Critical">Kritik</SelectItem>
                                <SelectItem value="High">Yüksek</SelectItem>
                                <SelectItem value="Medium">Orta</SelectItem>
                                <SelectItem value="Low">Düşük</SelectItem>
                            </SelectContent>
                        </Select>
                    </div>

                    <DialogFooter>
                        <Button type="button" variant="outline" onClick={() => setOpen(false)}>
                            İptal
                        </Button>
                        <Button type="submit" disabled={createAsset.isPending}>
                            {createAsset.isPending ? 'Ekleniyor...' : 'Ekle'}
                        </Button>
                    </DialogFooter>
                </form>
            </DialogContent>
        </Dialog>
    );
}

// ===========================================
// Scan Asset Button
// ===========================================

function ScanAssetButton({ asset }: { asset: AssetDto }) {
    const [scanType, setScanType] = React.useState<string>('Nmap');
    const startScan = useStartScan();
    const [open, setOpen] = React.useState(false);

    // Initial value
    React.useEffect(() => {
        if (asset.assetType === 'SourceCode') setScanType('Semgrep');
        else setScanType('Nmap');
    }, [asset.assetType]);

    const handleScan = async () => {
        await startScan.mutateAsync({
            scannerType: scanType as ScannerType,
            assetIds: [asset.id],
        });
        setOpen(false);
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <DialogTrigger asChild>
                <DropdownMenuItem onSelect={(e) => e.preventDefault()}>
                    <Scan className="mr-2 h-4 w-4" />
                    Tara
                </DropdownMenuItem>
            </DialogTrigger>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Tarama Başlat</DialogTitle>
                    <DialogDescription>
                        {asset.hostname} için tarama başlatın
                    </DialogDescription>
                </DialogHeader>

                <div className="py-4 space-y-4">
                    <div className="space-y-2">
                        <Label>Tarama Tipi</Label>
                        <Select value={scanType} onValueChange={(v) => setScanType(v)}>
                            <SelectTrigger>
                                <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                                {asset.assetType === 'SourceCode' ? (
                                    <>
                                        <SelectItem value="Semgrep">Semgrep (Güvenlik)</SelectItem>
                                        <SelectItem value="SonarQube">SonarQube (Kalite)</SelectItem>
                                    </>
                                ) : (
                                    <>
                                        <SelectItem value="Nmap">Nmap (Port Tarama)</SelectItem>
                                        <SelectItem value="Zap">ZAP (Web Güvenlik)</SelectItem>
                                        <SelectItem value="OpenVas">OpenVAS (Zafiyet Tarama)</SelectItem>
                                    </>
                                )}
                            </SelectContent>
                        </Select>
                    </div>
                </div>

                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>
                        İptal
                    </Button>
                    <Button onClick={handleScan} disabled={startScan.isPending}>
                        {startScan.isPending ? 'Başlatılıyor...' : 'Taramayı Başlat'}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

// ===========================================
// Main Page
// ===========================================

export default function AssetsPage() {
    const [searchQuery, setSearchQuery] = React.useState('');
    const [filterType, setFilterType] = React.useState<string | null>(null);
    const [selectedAssets, setSelectedAssets] = React.useState<Set<string>>(new Set());
    const [bulkScanType, setBulkScanType] = React.useState<ScannerType>('Nmap');
    const [currentPage, setCurrentPage] = React.useState(1);
    const pageSize = 25;
    const bulkScan = useBulkScan();

    const { data, isLoading, error, refetch } = useAssets({
        page: currentPage,
        pageSize,
        type: filterType || undefined,
        search: searchQuery || undefined,
    });

    // Reset to page 1 when filters change
    React.useEffect(() => {
        setCurrentPage(1);
    }, [searchQuery, filterType]);

    // Asset type stats
    const typeStats = React.useMemo(() => {
        const items = data?.items || [];
        return {
            Web: items.filter((a: AssetDto) => a.assetType === 'Web').length,
            Server: items.filter((a: AssetDto) => a.assetType === 'Server').length,
            Database: items.filter((a: AssetDto) => a.assetType === 'Database').length,
            Network: items.filter((a: AssetDto) => a.assetType === 'Network').length,
        };
    }, [data?.items]);

    // Error state
    if (error) {
        return (
            <div className="space-y-6">
                <div>
                    <h1 className="text-3xl font-bold">Varlıklar</h1>
                    <p className="text-muted-foreground">Tüm sistem varlıklarını yönetin</p>
                </div>
                <ErrorState message={error.message} onRetry={() => refetch()} />
            </div>
        );
    }

    const assets = data?.items || [];

    // Selection helpers
    const toggleAsset = (id: string) => {
        setSelectedAssets(prev => {
            const next = new Set(prev);
            if (next.has(id)) {
                next.delete(id);
            } else {
                next.add(id);
            }
            return next;
        });
    };

    const toggleAll = () => {
        if (selectedAssets.size === assets.length) {
            setSelectedAssets(new Set());
        } else {
            setSelectedAssets(new Set(assets.map(a => a.id)));
        }
    };

    const clearSelection = () => setSelectedAssets(new Set());

    const handleBulkScan = async () => {
        if (selectedAssets.size === 0) return;
        await bulkScan.mutateAsync({
            assetIds: Array.from(selectedAssets),
            scannerType: bulkScanType,
        });
        clearSelection();
    };

    return (
        <div className="space-y-6">
            {/* Header */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold">Varlıklar</h1>
                    <p className="text-muted-foreground">Tüm sistem varlıklarını yönetin</p>
                </div>
                <div className="flex gap-2">
                    <Button variant="outline" size="sm" onClick={() => refetch()}>
                        <RefreshCcw className="mr-2 h-4 w-4" />
                        Yenile
                    </Button>
                    <CreateAssetDialog />
                </div>
            </div>

            {/* Stats */}
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                {(['Web', 'Server', 'Database', 'Network'] as const).map((type) => {
                    const Icon = typeIcons[type];
                    const count = isLoading ? null : typeStats[type];
                    return (
                        <Card
                            key={type}
                            className={`cursor-pointer transition-colors ${filterType === type ? 'border-primary' : ''}`}
                            onClick={() => setFilterType(filterType === type ? null : type)}
                        >
                            <CardContent className="pt-4">
                                <div className="flex items-center gap-3">
                                    <div className="p-2 rounded-lg bg-muted">
                                        <Icon className="h-5 w-5" />
                                    </div>
                                    <div>
                                        {count === null ? (
                                            <Skeleton className="h-8 w-8" />
                                        ) : (
                                            <p className="text-2xl font-bold">{count}</p>
                                        )}
                                        <p className="text-sm text-muted-foreground">{type}</p>
                                    </div>
                                </div>
                            </CardContent>
                        </Card>
                    );
                })}
            </div>

            {/* Bulk Actions Toolbar */}
            {selectedAssets.size > 0 && (
                <Card className="border-primary bg-primary/5">
                    <CardContent className="py-3">
                        <div className="flex items-center justify-between">
                            <div className="flex items-center gap-3">
                                <CheckSquare className="h-5 w-5 text-primary" />
                                <span className="font-medium">
                                    {selectedAssets.size} varlık seçildi
                                </span>
                                <Button variant="ghost" size="sm" onClick={clearSelection}>
                                    <X className="h-4 w-4 mr-1" />
                                    Temizle
                                </Button>
                            </div>
                            <div className="flex items-center gap-2">
                                <Select value={bulkScanType} onValueChange={(v) => setBulkScanType(v as ScannerType)}>
                                    <SelectTrigger className="w-40">
                                        <SelectValue />
                                    </SelectTrigger>
                                    <SelectContent>
                                        <SelectItem value="Nmap">Nmap (Port)</SelectItem>
                                        <SelectItem value="OpenVas">OpenVAS (Zafiyet)</SelectItem>
                                        <SelectItem value="Zap">ZAP (Web)</SelectItem>
                                    </SelectContent>
                                </Select>
                                <Button onClick={handleBulkScan} disabled={bulkScan.isPending}>
                                    <Scan className="mr-2 h-4 w-4" />
                                    {bulkScan.isPending ? 'Kuyruğa Alınıyor...' : `${selectedAssets.size} Varlığı Tara`}
                                </Button>
                            </div>
                        </div>
                    </CardContent>
                </Card>
            )}

            {/* Table */}
            <Card>
                <CardHeader>
                    <div className="flex items-center justify-between">
                        <div>
                            <CardTitle>Varlık Listesi</CardTitle>
                            <CardDescription>
                                {isLoading ? 'Yükleniyor...' : `${assets.length} varlık listeleniyor`}
                            </CardDescription>
                        </div>
                        <div className="relative w-64">
                            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                            <Input
                                placeholder="Ara..."
                                value={searchQuery}
                                onChange={(e) => setSearchQuery(e.target.value)}
                                className="pl-9"
                            />
                        </div>
                    </div>
                </CardHeader>
                <CardContent>
                    {isLoading ? (
                        <TableSkeleton />
                    ) : assets.length === 0 ? (
                        <EmptyState />
                    ) : (
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead className="w-12">
                                        <Checkbox
                                            checked={assets.length > 0 && selectedAssets.size === assets.length}
                                            onCheckedChange={toggleAll}
                                        />
                                    </TableHead>
                                    <TableHead>Hostname</TableHead>
                                    <TableHead>IP Adresi</TableHead>
                                    <TableHead>Tip</TableHead>
                                    <TableHead>Ortam</TableHead>
                                    <TableHead>Kritiklik</TableHead>
                                    <TableHead>Son Tarama</TableHead>
                                    <TableHead>Bulgular</TableHead>
                                    <TableHead className="w-12"></TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {assets.map((asset: AssetDto) => {
                                    const TypeIcon = typeIcons[asset.assetType] || Server;
                                    return (
                                        <TableRow key={asset.id} className={selectedAssets.has(asset.id) ? 'bg-primary/5' : ''}>
                                            <TableCell>
                                                <Checkbox
                                                    checked={selectedAssets.has(asset.id)}
                                                    onCheckedChange={() => toggleAsset(asset.id)}
                                                />
                                            </TableCell>
                                            <TableCell className="font-medium">
                                                <div className="flex items-center gap-2">
                                                    <TypeIcon className="h-4 w-4 text-muted-foreground" />
                                                    {asset.hostname}
                                                </div>
                                            </TableCell>
                                            <TableCell className="font-mono text-sm">
                                                {asset.ipAddress || '-'}
                                            </TableCell>
                                            <TableCell>
                                                <Badge variant="outline">{asset.assetType}</Badge>
                                            </TableCell>
                                            <TableCell>
                                                <Badge
                                                    variant="outline"
                                                    className={envBadgeColors[asset.environment] || ''}
                                                >
                                                    {asset.environment}
                                                </Badge>
                                            </TableCell>
                                            <TableCell>
                                                <div className="flex items-center gap-2">
                                                    <div className={`h-2 w-2 rounded-full ${criticalityColors[asset.criticality] || 'bg-gray-500'}`} />
                                                    {asset.criticality}
                                                </div>
                                            </TableCell>
                                            <TableCell className="text-muted-foreground">
                                                {asset.lastScanDate
                                                    ? new Date(asset.lastScanDate).toLocaleDateString('tr-TR')
                                                    : '-'}
                                            </TableCell>
                                            <TableCell>
                                                {asset.openFindingCount > 0 ? (
                                                    <Badge variant={asset.openFindingCount >= 5 ? 'destructive' : 'secondary'}>
                                                        {asset.openFindingCount}
                                                    </Badge>
                                                ) : (
                                                    <span className="text-green-500">✓</span>
                                                )}
                                            </TableCell>
                                            <TableCell>
                                                <DropdownMenu>
                                                    <DropdownMenuTrigger asChild>
                                                        <Button variant="ghost" size="icon">
                                                            <MoreHorizontal className="h-4 w-4" />
                                                        </Button>
                                                    </DropdownMenuTrigger>
                                                    <DropdownMenuContent align="end">
                                                        <DropdownMenuItem asChild>
                                                            <Link href={`/vulnerabilities?assetId=${asset.id}`}>
                                                                <Eye className="mr-2 h-4 w-4" />
                                                                Bulgular
                                                            </Link>
                                                        </DropdownMenuItem>
                                                        <ScanAssetButton asset={asset} />
                                                    </DropdownMenuContent>
                                                </DropdownMenu>
                                            </TableCell>
                                        </TableRow>
                                    );
                                })}
                            </TableBody>
                        </Table>
                    )}

                    {/* Pagination */}
                    {data && data.totalPages > 1 && (
                        <div className="flex items-center justify-between pt-4 border-t mt-4">
                            <p className="text-sm text-muted-foreground">
                                {data.totalCount} varlıktan {((currentPage - 1) * pageSize) + 1} - {Math.min(currentPage * pageSize, data.totalCount)} gösteriliyor
                            </p>
                            <div className="flex items-center gap-1">
                                <Button
                                    variant="outline"
                                    size="icon"
                                    onClick={() => setCurrentPage(1)}
                                    disabled={currentPage === 1}
                                >
                                    <ChevronsLeft className="h-4 w-4" />
                                </Button>
                                <Button
                                    variant="outline"
                                    size="icon"
                                    onClick={() => setCurrentPage(p => Math.max(1, p - 1))}
                                    disabled={currentPage === 1}
                                >
                                    <ChevronLeft className="h-4 w-4" />
                                </Button>
                                <span className="px-3 text-sm">
                                    Sayfa {currentPage} / {data.totalPages}
                                </span>
                                <Button
                                    variant="outline"
                                    size="icon"
                                    onClick={() => setCurrentPage(p => Math.min(data.totalPages, p + 1))}
                                    disabled={currentPage === data.totalPages}
                                >
                                    <ChevronRight className="h-4 w-4" />
                                </Button>
                                <Button
                                    variant="outline"
                                    size="icon"
                                    onClick={() => setCurrentPage(data.totalPages)}
                                    disabled={currentPage === data.totalPages}
                                >
                                    <ChevronsRight className="h-4 w-4" />
                                </Button>
                            </div>
                        </div>
                    )}
                </CardContent>
            </Card>
        </div>
    );
}
