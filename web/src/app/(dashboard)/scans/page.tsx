'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { Checkbox } from '@/components/ui/checkbox';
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
import { Scan, Play, Clock, CheckCircle, XCircle, AlertCircle, RefreshCw, RefreshCcw, StopCircle, Loader2 } from 'lucide-react';
import { useScans, useStartScan, useAssets, useScanQueueStatus, useCancelScan, type ScanDto, type AssetDto } from '@/hooks/use-api';
import { BulkScanWizard } from '@/components/bulk-scan-wizard';

// ===========================================
// Constants
// ===========================================

const scannerColors: Record<string, string> = {
    Nmap: 'bg-green-500',
    Zap: 'bg-purple-500',
    OpenVas: 'bg-blue-500',
    SonarQube: 'bg-orange-500',
    Semgrep: 'bg-teal-500',
};

const statusIcons: Record<string, React.ElementType> = {
    Completed: CheckCircle,
    Running: RefreshCw,
    Failed: XCircle,
    Queued: Clock,
    Cancelled: XCircle,
};

const statusColors: Record<string, string> = {
    Completed: 'text-green-500',
    Running: 'text-blue-500',
    Failed: 'text-red-500',
    Queued: 'text-yellow-500',
    Cancelled: 'text-muted-foreground',
};

const statusLabels: Record<string, string> = {
    Completed: 'Tamamlandı',
    Running: 'Çalışıyor',
    Failed: 'Başarısız',
    Queued: 'Sırada',
    Cancelled: 'İptal',
};

// ===========================================
// Components
// ===========================================

function TableSkeleton() {
    return (
        <div className="space-y-3">
            {[...Array(5)].map((_, i) => (
                <div key={i} className="flex items-center gap-4 p-3">
                    <Skeleton className="h-4 flex-1" />
                    <Skeleton className="h-6 w-16" />
                    <Skeleton className="h-4 w-20" />
                    <Skeleton className="h-4 w-24" />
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
                    <Scan className="h-16 w-16 text-muted-foreground/50" />
                    <div>
                        <p className="font-medium text-lg">Henüz tarama yapılmamış</p>
                        <p className="text-muted-foreground">İlk taramanızı başlatarak güvenlik analizine başlayın.</p>
                    </div>
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// New Scan Dialog
// ===========================================

function NewScanDialog() {
    const [open, setOpen] = React.useState(false);
    const [selectedScanner, setSelectedScanner] = React.useState<'Nmap' | 'Zap' | 'OpenVas' | null>(null);
    const [selectedAssets, setSelectedAssets] = React.useState<string[]>([]);

    const { data: assetsData } = useAssets({ pageSize: 100 });
    const startScan = useStartScan();

    const assets = assetsData?.items || [];

    const handleSubmit = async () => {
        if (!selectedScanner || selectedAssets.length === 0) {
            alert('Lütfen tarama tipi ve hedef varlıkları seçin');
            return;
        }

        await startScan.mutateAsync({
            scannerType: selectedScanner,
            assetIds: selectedAssets,
        });

        setOpen(false);
        setSelectedScanner(null);
        setSelectedAssets([]);
    };

    const toggleAsset = (id: string) => {
        setSelectedAssets(prev =>
            prev.includes(id)
                ? prev.filter(a => a !== id)
                : [...prev, id]
        );
    };

    const selectAll = () => {
        if (selectedAssets.length === assets.length) {
            setSelectedAssets([]);
        } else {
            setSelectedAssets(assets.map((a: AssetDto) => a.id));
        }
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <DialogTrigger asChild>
                <Button>
                    <Play className="mr-2 h-4 w-4" />
                    Yeni Tarama
                </Button>
            </DialogTrigger>
            <DialogContent className="max-w-2xl">
                <DialogHeader>
                    <DialogTitle>Yeni Tarama Başlat</DialogTitle>
                    <DialogDescription>
                        Tarama motorunu seçin ve hedef varlıkları belirleyin
                    </DialogDescription>
                </DialogHeader>

                <div className="grid gap-6 py-4">
                    {/* Scanner Selection */}
                    <div>
                        <p className="text-sm font-medium mb-3">Tarama Motoru</p>
                        <div className="grid grid-cols-3 gap-4">
                            <Card
                                className={`cursor-pointer transition-colors ${selectedScanner === 'Nmap' ? 'border-primary bg-primary/5' : 'hover:border-primary/50'}`}
                                onClick={() => setSelectedScanner('Nmap')}
                            >
                                <CardContent className="pt-4 text-center">
                                    <div className="w-12 h-12 rounded-full bg-green-500/10 flex items-center justify-center mx-auto mb-2">
                                        <span className="text-green-500 font-bold">NM</span>
                                    </div>
                                    <p className="font-medium">Port Scan</p>
                                    <p className="text-xs text-muted-foreground">Nmap</p>
                                </CardContent>
                            </Card>
                            <Card
                                className={`cursor-pointer transition-colors ${selectedScanner === 'Zap' ? 'border-primary bg-primary/5' : 'hover:border-primary/50'}`}
                                onClick={() => setSelectedScanner('Zap')}
                            >
                                <CardContent className="pt-4 text-center">
                                    <div className="w-12 h-12 rounded-full bg-purple-500/10 flex items-center justify-center mx-auto mb-2">
                                        <span className="text-purple-500 font-bold">ZAP</span>
                                    </div>
                                    <p className="font-medium">Web Scan</p>
                                    <p className="text-xs text-muted-foreground">OWASP ZAP</p>
                                </CardContent>
                            </Card>
                            <Card
                                className={`cursor-pointer transition-colors ${selectedScanner === 'OpenVas' ? 'border-primary bg-primary/5' : 'hover:border-primary/50'}`}
                                onClick={() => setSelectedScanner('OpenVas')}
                            >
                                <CardContent className="pt-4 text-center">
                                    <div className="w-12 h-12 rounded-full bg-blue-500/10 flex items-center justify-center mx-auto mb-2">
                                        <span className="text-blue-500 font-bold">OV</span>
                                    </div>
                                    <p className="font-medium">Vulnerability</p>
                                    <p className="text-xs text-muted-foreground">OpenVAS</p>
                                </CardContent>
                            </Card>
                        </div>
                    </div>

                    {/* Asset Selection */}
                    <div>
                        <div className="flex items-center justify-between mb-3">
                            <p className="text-sm font-medium">Hedef Varlıklar</p>
                            <Button variant="ghost" size="sm" onClick={selectAll}>
                                {selectedAssets.length === assets.length ? 'Seçimi Kaldır' : 'Tümünü Seç'}
                            </Button>
                        </div>
                        <div className="border rounded-lg max-h-48 overflow-y-auto">
                            {assets.length === 0 ? (
                                <p className="p-4 text-center text-muted-foreground">Varlık bulunamadı</p>
                            ) : (
                                assets.map((asset: AssetDto) => (
                                    <div
                                        key={asset.id}
                                        className="flex items-center gap-3 p-3 hover:bg-muted/50 cursor-pointer border-b last:border-0"
                                        onClick={() => toggleAsset(asset.id)}
                                    >
                                        <Checkbox checked={selectedAssets.includes(asset.id)} />
                                        <div className="flex-1">
                                            <p className="font-medium">{asset.hostname}</p>
                                            <p className="text-xs text-muted-foreground">
                                                {asset.ipAddress || '-'} • {asset.assetType}
                                            </p>
                                        </div>
                                    </div>
                                ))
                            )}
                        </div>
                        <p className="text-xs text-muted-foreground mt-2">
                            {selectedAssets.length} varlık seçildi
                        </p>
                    </div>
                </div>

                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>
                        İptal
                    </Button>
                    <Button
                        onClick={handleSubmit}
                        disabled={startScan.isPending || !selectedScanner || selectedAssets.length === 0}
                    >
                        {startScan.isPending ? 'Başlatılıyor...' : 'Taramayı Başlat'}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

// ===========================================
// Duration Formatter
// ===========================================

function formatDuration(seconds: number | null): string {
    if (!seconds) return '-';
    if (seconds < 60) return `${seconds}s`;
    if (seconds < 3600) return `${Math.floor(seconds / 60)}m`;
    const hours = Math.floor(seconds / 3600);
    const mins = Math.floor((seconds % 3600) / 60);
    return `${hours}h ${mins}m`;
}

// ===========================================
// Main Page
// ===========================================

export default function ScansPage() {
    const { data, isLoading, error, refetch } = useScans();
    const { data: queueStatus } = useScanQueueStatus();
    const cancelScan = useCancelScan();

    const scans = data?.items || [];

    // Stats
    const stats = React.useMemo(() => ({
        running: scans.filter((s: ScanDto) => s.status === 'Running').length,
        queued: scans.filter((s: ScanDto) => s.status === 'Queued').length,
        completed: scans.filter((s: ScanDto) => s.status === 'Completed').length,
        failed: scans.filter((s: ScanDto) => s.status === 'Failed').length,
    }), [scans]);

    // Error state
    if (error) {
        return (
            <div className="space-y-6">
                <div>
                    <h1 className="text-3xl font-bold flex items-center gap-2">
                        <Scan className="h-8 w-8" />
                        Taramalar
                    </h1>
                    <p className="text-muted-foreground">Güvenlik taramalarını yönetin ve izleyin</p>
                </div>
                <ErrorState message={error.message} onRetry={() => refetch()} />
            </div>
        );
    }

    return (
        <div className="space-y-6">
            {/* Header */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold flex items-center gap-2">
                        <Scan className="h-8 w-8" />
                        Taramalar
                    </h1>
                    <p className="text-muted-foreground">Güvenlik taramalarını yönetin ve izleyin</p>
                </div>
                <div className="flex gap-2">
                    <Button variant="outline" size="sm" onClick={() => refetch()}>
                        <RefreshCcw className="mr-2 h-4 w-4" />
                        Yenile
                    </Button>
                    <BulkScanWizard />
                    <NewScanDialog />
                </div>
            </div>

            {/* Stats */}
            <div className="grid grid-cols-4 gap-4">
                <Card className={stats.running > 0 ? 'border-blue-500/30' : ''}>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <RefreshCw className={`h-5 w-5 ${stats.running > 0 ? 'text-blue-500 animate-spin' : 'text-muted-foreground'}`} />
                            <div>
                                {isLoading ? (
                                    <Skeleton className="h-8 w-8" />
                                ) : (
                                    <p className="text-2xl font-bold">{stats.running}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Çalışan</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <Clock className="h-5 w-5 text-yellow-500" />
                            <div>
                                {isLoading ? (
                                    <Skeleton className="h-8 w-8" />
                                ) : (
                                    <p className="text-2xl font-bold">{stats.queued}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Sırada</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <CheckCircle className="h-5 w-5 text-green-500" />
                            <div>
                                {isLoading ? (
                                    <Skeleton className="h-8 w-8" />
                                ) : (
                                    <p className="text-2xl font-bold">{stats.completed}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Tamamlanan</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center gap-3">
                            <AlertCircle className="h-5 w-5 text-red-500" />
                            <div>
                                {isLoading ? (
                                    <Skeleton className="h-8 w-8" />
                                ) : (
                                    <p className="text-2xl font-bold">{stats.failed}</p>
                                )}
                                <p className="text-sm text-muted-foreground">Başarısız</p>
                            </div>
                        </div>
                    </CardContent>
                </Card>
            </div>

            {/* Queue Status Detail */}
            {queueStatus && (queueStatus.pendingNmap > 0 || queueStatus.pendingOpenVas > 0 || queueStatus.pendingZap > 0 ||
                queueStatus.runningNmap > 0 || queueStatus.runningOpenVas > 0 || queueStatus.runningZap > 0) && (
                    <Card className="border-blue-500/30 bg-blue-500/5">
                        <CardContent className="py-4">
                            <div className="flex items-center justify-between">
                                <div className="flex items-center gap-6">
                                    <div className="flex items-center gap-2">
                                        <Loader2 className="h-4 w-4 animate-spin text-blue-500" />
                                        <span className="text-sm font-medium">Kuyruk Durumu:</span>
                                    </div>
                                    {queueStatus.runningNmap > 0 && (
                                        <Badge className="bg-green-500 text-white">
                                            Nmap: {queueStatus.runningNmap} çalışıyor
                                        </Badge>
                                    )}
                                    {queueStatus.pendingNmap > 0 && (
                                        <Badge variant="outline" className="border-green-500 text-green-500">
                                            Nmap: {queueStatus.pendingNmap} bekliyor
                                        </Badge>
                                    )}
                                    {queueStatus.runningOpenVas > 0 && (
                                        <Badge className="bg-blue-500 text-white">
                                            OpenVAS: {queueStatus.runningOpenVas} çalışıyor
                                        </Badge>
                                    )}
                                    {queueStatus.pendingOpenVas > 0 && (
                                        <Badge variant="outline" className="border-blue-500 text-blue-500">
                                            OpenVAS: {queueStatus.pendingOpenVas} bekliyor
                                        </Badge>
                                    )}
                                    {queueStatus.runningZap > 0 && (
                                        <Badge className="bg-purple-500 text-white">
                                            ZAP: {queueStatus.runningZap} çalışıyor
                                        </Badge>
                                    )}
                                    {queueStatus.pendingZap > 0 && (
                                        <Badge variant="outline" className="border-purple-500 text-purple-500">
                                            ZAP: {queueStatus.pendingZap} bekliyor
                                        </Badge>
                                    )}
                                </div>
                                <div className="text-sm text-muted-foreground">
                                    Bugün: {queueStatus.completedToday} tamamlandı, {queueStatus.failedToday} başarısız
                                </div>
                            </div>
                        </CardContent>
                    </Card>
                )}

            {/* Table */}
            <Card>
                <CardHeader>
                    <CardTitle>Tarama Geçmişi</CardTitle>
                    <CardDescription>
                        {isLoading ? 'Yükleniyor...' : `${scans.length} tarama`}
                        {stats.running > 0 && ' • Otomatik yenileme aktif (30s)'}
                    </CardDescription>
                </CardHeader>
                <CardContent>
                    {isLoading ? (
                        <TableSkeleton />
                    ) : scans.length === 0 ? (
                        <EmptyState />
                    ) : (
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead>Tarama Adı</TableHead>
                                    <TableHead>Motor</TableHead>
                                    <TableHead>Hedef</TableHead>
                                    <TableHead>Durum</TableHead>
                                    <TableHead>Bulgular</TableHead>
                                    <TableHead>Süre</TableHead>
                                    <TableHead className="w-16">İşlem</TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {scans.map((scan) => {
                                    const StatusIcon = statusIcons[scan.status] || Clock;
                                    return (
                                        <TableRow key={scan.id}>
                                            <TableCell className="font-medium">{scan.scanName}</TableCell>
                                            <TableCell>
                                                <Badge className={`${scannerColors[scan.scannerType] || 'bg-gray-500'} text-white`}>
                                                    {scan.scannerType}
                                                </Badge>
                                            </TableCell>
                                            <TableCell>{scan.targetCount} varlık</TableCell>
                                            <TableCell>
                                                <div className="flex items-center gap-2">
                                                    <StatusIcon className={`h-4 w-4 ${statusColors[scan.status] || ''} ${scan.status === 'Running' ? 'animate-spin' : ''}`} />
                                                    <span>{statusLabels[scan.status] || scan.status}</span>
                                                </div>
                                            </TableCell>
                                            <TableCell>
                                                {scan.findingCount > 0 ? (
                                                    <Badge variant="destructive">{scan.findingCount}</Badge>
                                                ) : (
                                                    <span className="text-muted-foreground">-</span>
                                                )}
                                            </TableCell>
                                            <TableCell className="text-muted-foreground">
                                                {formatDuration(scan.duration)}
                                            </TableCell>
                                            <TableCell>
                                                {(scan.status === 'Queued' || scan.status === 'Running') && (
                                                    <Button
                                                        variant="ghost"
                                                        size="icon"
                                                        onClick={() => cancelScan.mutate(scan.id)}
                                                        disabled={cancelScan.isPending}
                                                        title="İptal Et"
                                                    >
                                                        <StopCircle className="h-4 w-4 text-red-500" />
                                                    </Button>
                                                )}
                                            </TableCell>
                                        </TableRow>
                                    );
                                })}
                            </TableBody>
                        </Table>
                    )}
                </CardContent>
            </Card>
        </div>
    );
}
