'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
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
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import { FileText, Download, Calendar, BarChart, Loader2, CheckCircle } from 'lucide-react';
import { useScans, useDownloadReport, type ScanDto } from '@/hooks/use-api';

// ===========================================
// Components
// ===========================================

function ExecutiveSummaryCard() {
    const downloadReport = useDownloadReport();

    const handleDownload = async () => {
        await downloadReport.mutateAsync({ type: 'executive-summary' });
    };

    return (
        <Card className="hover:border-primary transition-colors">
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <BarChart className="h-5 w-5" />
                    Yönetici Özeti
                </CardTitle>
                <CardDescription>
                    Üst yönetim için hazırlanmış genel güvenlik durumu raporu
                </CardDescription>
            </CardHeader>
            <CardContent>
                <ul className="text-sm text-muted-foreground space-y-1 mb-4">
                    <li>• Risk skoru trendi</li>
                    <li>• Kritik açıklar özeti</li>
                    <li>• Uyumluluk durumu</li>
                </ul>
                <Button
                    className="w-full"
                    onClick={handleDownload}
                    disabled={downloadReport.isPending}
                >
                    {downloadReport.isPending ? (
                        <>
                            <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                            İndiriliyor...
                        </>
                    ) : (
                        <>
                            <Download className="mr-2 h-4 w-4" />
                            PDF İndir
                        </>
                    )}
                </Button>
            </CardContent>
        </Card>
    );
}

function ScanReportCard() {
    const [open, setOpen] = React.useState(false);
    const [selectedScan, setSelectedScan] = React.useState<string>('');
    const { data: scansData, isLoading } = useScans({ pageSize: 50 });
    const downloadReport = useDownloadReport();

    const completedScans = (scansData?.items || []).filter(s => s.status === 'Completed');

    const handleDownload = async () => {
        if (!selectedScan) return;
        await downloadReport.mutateAsync({ type: 'scan', id: selectedScan });
        setOpen(false);
        setSelectedScan('');
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <Card className="hover:border-primary transition-colors">
                <CardHeader>
                    <CardTitle className="flex items-center gap-2">
                        <FileText className="h-5 w-5" />
                        Tarama Raporu
                    </CardTitle>
                    <CardDescription>
                        Belirli bir taramanın detaylı sonuç raporu
                    </CardDescription>
                </CardHeader>
                <CardContent>
                    <ul className="text-sm text-muted-foreground space-y-1 mb-4">
                        <li>• Taranan varlıklar</li>
                        <li>• Bulunan açıklar</li>
                        <li>• Önerilen aksiyonlar</li>
                    </ul>
                    <DialogTrigger asChild>
                        <Button variant="outline" className="w-full">
                            Tarama Seç
                        </Button>
                    </DialogTrigger>
                </CardContent>
            </Card>

            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Tarama Raporu İndir</DialogTitle>
                    <DialogDescription>
                        Rapor oluşturmak için tamamlanmış bir tarama seçin
                    </DialogDescription>
                </DialogHeader>

                <div className="py-4">
                    {isLoading ? (
                        <Skeleton className="h-10 w-full" />
                    ) : completedScans.length === 0 ? (
                        <p className="text-center text-muted-foreground py-4">
                            Tamamlanmış tarama bulunamadı
                        </p>
                    ) : (
                        <Select value={selectedScan} onValueChange={setSelectedScan}>
                            <SelectTrigger>
                                <SelectValue placeholder="Tarama seçin..." />
                            </SelectTrigger>
                            <SelectContent>
                                {completedScans.map(scan => (
                                    <SelectItem key={scan.id} value={scan.id}>
                                        <div className="flex items-center gap-2">
                                            <span>{scan.scanName}</span>
                                            <Badge variant="secondary" className="text-xs">
                                                {scan.findingCount} bulgu
                                            </Badge>
                                        </div>
                                    </SelectItem>
                                ))}
                            </SelectContent>
                        </Select>
                    )}
                </div>

                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>
                        İptal
                    </Button>
                    <Button
                        onClick={handleDownload}
                        disabled={!selectedScan || downloadReport.isPending}
                    >
                        {downloadReport.isPending ? (
                            <>
                                <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                                İndiriliyor...
                            </>
                        ) : (
                            <>
                                <Download className="mr-2 h-4 w-4" />
                                PDF İndir
                            </>
                        )}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

function PeriodicReportCard() {
    const [open, setOpen] = React.useState(false);
    const [period, setPeriod] = React.useState<string>('weekly');
    const downloadReport = useDownloadReport();

    const handleDownload = async () => {
        // For now we use executive summary for periodic reports
        await downloadReport.mutateAsync({ type: 'executive-summary' });
        setOpen(false);
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <Card className="hover:border-primary transition-colors">
                <CardHeader>
                    <CardTitle className="flex items-center gap-2">
                        <Calendar className="h-5 w-5" />
                        Periyodik Rapor
                    </CardTitle>
                    <CardDescription>
                        Haftalık / aylık güvenlik değerlendirmesi
                    </CardDescription>
                </CardHeader>
                <CardContent>
                    <ul className="text-sm text-muted-foreground space-y-1 mb-4">
                        <li>• Dönem karşılaştırması</li>
                        <li>• Trend analizi</li>
                        <li>• KPI metrikleri</li>
                    </ul>
                    <DialogTrigger asChild>
                        <Button variant="outline" className="w-full">
                            Dönem Seç
                        </Button>
                    </DialogTrigger>
                </CardContent>
            </Card>

            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Periyodik Rapor</DialogTitle>
                    <DialogDescription>
                        Rapor dönemi seçin
                    </DialogDescription>
                </DialogHeader>

                <div className="py-4">
                    <Select value={period} onValueChange={setPeriod}>
                        <SelectTrigger>
                            <SelectValue />
                        </SelectTrigger>
                        <SelectContent>
                            <SelectItem value="weekly">Son 7 Gün</SelectItem>
                            <SelectItem value="biweekly">Son 14 Gün</SelectItem>
                            <SelectItem value="monthly">Son 30 Gün</SelectItem>
                            <SelectItem value="quarterly">Son 90 Gün</SelectItem>
                        </SelectContent>
                    </Select>
                </div>

                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>
                        İptal
                    </Button>
                    <Button
                        onClick={handleDownload}
                        disabled={downloadReport.isPending}
                    >
                        {downloadReport.isPending ? (
                            <>
                                <Loader2 className="mr-2 h-4 w-4 animate-spin" />
                                İndiriliyor...
                            </>
                        ) : (
                            <>
                                <Download className="mr-2 h-4 w-4" />
                                PDF İndir
                            </>
                        )}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

function RecentReportsSection() {
    const { data: scansData, isLoading } = useScans({ pageSize: 10 });
    const downloadReport = useDownloadReport();

    const completedScans = (scansData?.items || [])
        .filter(s => s.status === 'Completed')
        .slice(0, 5);

    if (isLoading) {
        return (
            <Card>
                <CardHeader>
                    <CardTitle>Son Tamamlanan Taramalar</CardTitle>
                    <CardDescription>Rapor indirmek için tıklayın</CardDescription>
                </CardHeader>
                <CardContent>
                    <div className="space-y-3">
                        {[...Array(3)].map((_, i) => (
                            <Skeleton key={i} className="h-16 w-full" />
                        ))}
                    </div>
                </CardContent>
            </Card>
        );
    }

    if (completedScans.length === 0) {
        return (
            <Card>
                <CardHeader>
                    <CardTitle>Son Tamamlanan Taramalar</CardTitle>
                    <CardDescription>Rapor indirmek için tıklayın</CardDescription>
                </CardHeader>
                <CardContent>
                    <p className="text-center text-muted-foreground py-8">
                        Henüz tamamlanmış tarama yok
                    </p>
                </CardContent>
            </Card>
        );
    }

    return (
        <Card>
            <CardHeader>
                <CardTitle>Son Tamamlanan Taramalar</CardTitle>
                <CardDescription>Rapor indirmek için tıklayın</CardDescription>
            </CardHeader>
            <CardContent>
                <div className="space-y-3">
                    {completedScans.map((scan) => (
                        <div
                            key={scan.id}
                            className="flex items-center justify-between p-3 rounded-lg bg-muted/50 hover:bg-muted transition-colors"
                        >
                            <div className="flex items-center gap-3">
                                <CheckCircle className="h-5 w-5 text-green-500" />
                                <div>
                                    <p className="font-medium">{scan.scanName}</p>
                                    <p className="text-sm text-muted-foreground">
                                        {scan.completedAt
                                            ? new Date(scan.completedAt).toLocaleDateString('tr-TR')
                                            : '-'}
                                        {' • '}{scan.scannerType}
                                        {' • '}{scan.findingCount} bulgu
                                    </p>
                                </div>
                            </div>
                            <Button
                                variant="ghost"
                                size="sm"
                                onClick={() => downloadReport.mutate({ type: 'scan', id: scan.id })}
                                disabled={downloadReport.isPending}
                            >
                                <Download className="h-4 w-4" />
                            </Button>
                        </div>
                    ))}
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// Main Page
// ===========================================

export default function ReportsPage() {
    return (
        <div className="space-y-6">
            {/* Header */}
            <div>
                <h1 className="text-3xl font-bold flex items-center gap-2">
                    <FileText className="h-8 w-8" />
                    Raporlar
                </h1>
                <p className="text-muted-foreground">Güvenlik raporları oluşturun ve indirin</p>
            </div>

            {/* Report Types */}
            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                <ExecutiveSummaryCard />
                <ScanReportCard />
                <PeriodicReportCard />
            </div>

            {/* Recent Reports */}
            <RecentReportsSection />
        </div>
    );
}
