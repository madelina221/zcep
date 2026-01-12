'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Skeleton } from '@/components/ui/skeleton';
import { Textarea } from '@/components/ui/textarea';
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
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import { Bug, Search, AlertTriangle, CheckCircle, Clock, Brain, Shield, ChevronRight, RefreshCcw, AlertCircle, Sparkles, Loader2 } from 'lucide-react';
import { useFindings, useUpdateFindingStatus, useAiAnalyzeFinding, type FindingDto, type AiAnalysisResult } from '@/hooks/use-api';

// ===========================================
// Types
// ===========================================

const severityColors: Record<string, string> = {
    Critical: 'bg-red-500',
    High: 'bg-orange-500',
    Medium: 'bg-yellow-500',
    Low: 'bg-green-500',
    Info: 'bg-blue-500',
};

const statusIcons: Record<string, React.ElementType> = {
    New: AlertTriangle,
    Triaged: Clock,
    Assigned: Clock,
    InProgress: Clock,
    Fixed: CheckCircle,
    Verified: CheckCircle,
    FalsePositive: CheckCircle,
};

const statusLabels: Record<string, string> = {
    New: 'Yeni',
    Triaged: 'İncelendi',
    Assigned: 'Atandı',
    InProgress: 'Çözülüyor',
    Fixed: 'Düzeltildi',
    Verified: 'Doğrulandı',
    FalsePositive: 'Yanlış Pozitif',
};

// ===========================================
// Components
// ===========================================

function CVSSBar({ score }: { score: number }) {
    const color = score >= 9 ? 'bg-red-500' : score >= 7 ? 'bg-orange-500' : score >= 4 ? 'bg-yellow-500' : 'bg-green-500';
    return (
        <div className="flex items-center gap-2">
            <div className="w-20 h-2 bg-muted rounded-full overflow-hidden">
                <div className={`h-full ${color} transition-all`} style={{ width: `${(score / 10) * 100}%` }} />
            </div>
            <span className="text-sm font-medium">{(score || 0).toFixed(1)}</span>
        </div>
    );
}

function TableSkeleton() {
    return (
        <div className="space-y-3">
            {[...Array(5)].map((_, i) => (
                <div key={i} className="flex items-center gap-4 p-3">
                    <Skeleton className="h-3 w-3 rounded-full" />
                    <Skeleton className="h-4 flex-1" />
                    <Skeleton className="h-4 w-24" />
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
                    <Shield className="h-16 w-16 text-green-500" />
                    <div>
                        <p className="font-medium text-lg">Güvenlik açığı bulunamadı!</p>
                        <p className="text-muted-foreground">Sistemleriniz şu anda güvende görünüyor.</p>
                    </div>
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// Status Update Dialog (AI-Aware)
// ===========================================

function StatusUpdateDialog({
    finding,
    trigger
}: {
    finding: FindingDto;
    trigger: React.ReactNode;
}) {
    const [open, setOpen] = React.useState(false);
    const [newStatus, setNewStatus] = React.useState(finding.status);
    const [reason, setReason] = React.useState('');
    const updateStatus = useUpdateFindingStatus();

    const handleSubmit = async () => {
        if (!reason.trim()) {
            alert('Gerekçe zorunludur');
            return;
        }

        await updateStatus.mutateAsync({
            id: finding.id,
            status: newStatus,
            reason: reason.trim(),
            // AI-aware audit context
            aiContext: {
                recommendation: (finding.riskScore || 0) >= 70 ? 'Acil müdahale gerekli' : 'Düşük öncelik',
                confidence: Math.round(finding.riskScore || 0),
                followed: newStatus !== 'FalsePositive', // User followed AI if not marking as FP
            },
        });

        setOpen(false);
        setReason('');
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <DialogTrigger asChild>{trigger}</DialogTrigger>
            <DialogContent>
                <DialogHeader>
                    <DialogTitle>Durum Güncelle</DialogTitle>
                    <DialogDescription>
                        {finding.title}
                    </DialogDescription>
                </DialogHeader>

                <div className="space-y-4 py-4">
                    {/* AI Recommendation Box */}
                    <Card className="border-primary/30 bg-primary/5">
                        <CardContent className="py-3">
                            <div className="flex items-center gap-2 mb-2">
                                <Brain className="h-4 w-4 text-primary" />
                                <span className="text-sm font-medium">AI Önerisi</span>
                            </div>
                            <p className="text-sm text-muted-foreground">
                                Risk Skoru: <strong>{(finding.riskScore || 0).toFixed(0)}</strong> -
                                {(finding.riskScore || 0) >= 70
                                    ? ' Acil müdahale önerilir.'
                                    : ' Normal öncelik ile işlenebilir.'}
                            </p>
                        </CardContent>
                    </Card>

                    <div className="space-y-2">
                        <label className="text-sm font-medium">Yeni Durum</label>
                        <Select value={newStatus} onValueChange={setNewStatus}>
                            <SelectTrigger>
                                <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                                <SelectItem value="New">Yeni</SelectItem>
                                <SelectItem value="Triaged">İncelendi</SelectItem>
                                <SelectItem value="Assigned">Atandı</SelectItem>
                                <SelectItem value="InProgress">Çözülüyor</SelectItem>
                                <SelectItem value="Fixed">Düzeltildi</SelectItem>
                                <SelectItem value="Verified">Doğrulandı</SelectItem>
                                <SelectItem value="FalsePositive">Yanlış Pozitif</SelectItem>
                            </SelectContent>
                        </Select>
                    </div>

                    <div className="space-y-2">
                        <label className="text-sm font-medium">
                            Gerekçe <span className="text-red-500">*</span>
                        </label>
                        <Textarea
                            placeholder="Bu kararın gerekçesini yazın..."
                            value={reason}
                            onChange={(e) => setReason(e.target.value)}
                            rows={3}
                        />
                        <p className="text-xs text-muted-foreground">
                            Bu bilgi denetim amaçlı kaydedilecektir.
                        </p>
                    </div>
                </div>

                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>
                        İptal
                    </Button>
                    <Button
                        onClick={handleSubmit}
                        disabled={updateStatus.isPending || !reason.trim()}
                    >
                        {updateStatus.isPending ? 'Kaydediliyor...' : 'Kaydet'}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

// ===========================================
// ===========================================

function FindingDetail({ finding }: { finding: FindingDto }) {
    const [aiAnalysis, setAiAnalysis] = React.useState<AiAnalysisResult | null>(null);
    const analyzeWithAi = useAiAnalyzeFinding();

    const handleAiAnalyze = async () => {
        try {
            const result = await analyzeWithAi.mutateAsync(finding.id);
            setAiAnalysis(result);
        } catch (error) {
            console.error('AI analysis failed:', error);
        }
    };

    return (
        <Dialog>
            <DialogTrigger asChild>
                <Button variant="ghost" size="sm">
                    <ChevronRight className="h-4 w-4" />
                </Button>
            </DialogTrigger>
            <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
                <DialogHeader>
                    <div className="flex items-center gap-2">
                        <Badge className={`${severityColors[finding.severity]} text-white`}>
                            {finding.severity}
                        </Badge>
                        <DialogTitle>{finding.title}</DialogTitle>
                    </div>
                    <DialogDescription>
                        {finding.assetHostname} • {finding.vulnerabilityId || 'CVE yok'}
                    </DialogDescription>
                </DialogHeader>

                <div className="grid gap-4 py-4">
                    {/* Risk Info */}
                    <Card className="border-primary/30">
                        <CardHeader className="pb-2">
                            <CardTitle className="text-sm flex items-center gap-2">
                                <Brain className="h-4 w-4 text-primary" />
                                Risk Analizi
                            </CardTitle>
                        </CardHeader>
                        <CardContent>
                            <div className="grid grid-cols-2 gap-4">
                                <div>
                                    <p className="text-sm text-muted-foreground">CVSS Skoru</p>
                                    <p className="text-2xl font-bold">{(finding.cvssScore || 0).toFixed(1)}</p>
                                </div>
                                <div>
                                    <p className="text-sm text-muted-foreground">Risk Skoru</p>
                                    <p className="text-2xl font-bold">{(finding.riskScore || 0).toFixed(0)}</p>
                                </div>
                            </div>

                            {finding.description && (
                                <div className="mt-4 p-3 bg-muted rounded-lg">
                                    <p className="text-sm font-medium mb-2">📝 Açıklama</p>
                                    <p className="text-sm text-muted-foreground">
                                        {finding.description}
                                    </p>
                                </div>
                            )}

                            <div className="mt-4 grid grid-cols-2 gap-4 text-sm">
                                <div>
                                    <span className="text-muted-foreground">İlk Görülme:</span>
                                    <span className="ml-2">{new Date(finding.firstSeenAt).toLocaleDateString('tr-TR')}</span>
                                </div>
                                <div>
                                    <span className="text-muted-foreground">Son Görülme:</span>
                                    <span className="ml-2">{new Date(finding.lastSeenAt).toLocaleDateString('tr-TR')}</span>
                                </div>
                                <div>
                                    <span className="text-muted-foreground">Tekrar Sayısı:</span>
                                    <span className="ml-2">{finding.occurrenceCount}</span>
                                </div>
                                {finding.endpoint && (
                                    <div>
                                        <span className="text-muted-foreground">Endpoint:</span>
                                        <span className="ml-2 font-mono text-xs">{finding.endpoint}</span>
                                    </div>
                                )}
                            </div>
                        </CardContent>
                    </Card>

                    {/* AI Analysis Section */}
                    <Card className="border-purple-500/30 bg-gradient-to-br from-purple-500/5 to-blue-500/5">
                        <CardHeader className="pb-2">
                            <CardTitle className="text-sm flex items-center gap-2">
                                <Sparkles className="h-4 w-4 text-purple-500" />
                                AI Güvenlik Analizi
                            </CardTitle>
                            <CardDescription>
                                Azure OpenAI ile detaylı güvenlik analizi
                            </CardDescription>
                        </CardHeader>
                        <CardContent>
                            {!aiAnalysis && !analyzeWithAi.isPending && (
                                <Button
                                    onClick={handleAiAnalyze}
                                    variant="outline"
                                    className="w-full border-purple-500/30 hover:bg-purple-500/10"
                                >
                                    <Sparkles className="mr-2 h-4 w-4 text-purple-500" />
                                    AI ile Analiz Et
                                </Button>
                            )}

                            {analyzeWithAi.isPending && (
                                <div className="flex items-center justify-center py-6">
                                    <Loader2 className="h-6 w-6 animate-spin text-purple-500 mr-2" />
                                    <span className="text-sm text-muted-foreground">AI analiz yapılıyor...</span>
                                </div>
                            )}

                            {aiAnalysis && aiAnalysis.success && (
                                <div className="space-y-4">
                                    {aiAnalysis.priorityScore && (
                                        <div className="flex items-center justify-between p-3 bg-background rounded-lg border">
                                            <span className="text-sm font-medium">AI Öncelik Skoru</span>
                                            <Badge variant={aiAnalysis.priorityScore >= 7 ? 'destructive' : aiAnalysis.priorityScore >= 4 ? 'default' : 'secondary'}>
                                                {aiAnalysis.priorityScore}/10
                                            </Badge>
                                        </div>
                                    )}

                                    {aiAnalysis.riskExplanation && (
                                        <div className="p-3 bg-background rounded-lg border">
                                            <p className="text-sm font-medium mb-2 flex items-center gap-2">
                                                <AlertTriangle className="h-4 w-4 text-orange-500" />
                                                Risk Açıklaması
                                            </p>
                                            <p className="text-sm text-muted-foreground">{aiAnalysis.riskExplanation}</p>
                                        </div>
                                    )}

                                    {aiAnalysis.businessImpact && (
                                        <div className="p-3 bg-background rounded-lg border">
                                            <p className="text-sm font-medium mb-2">💼 İş Etkisi</p>
                                            <p className="text-sm text-muted-foreground">{aiAnalysis.businessImpact}</p>
                                        </div>
                                    )}

                                    {aiAnalysis.remediationSteps && (
                                        <div className="p-3 bg-green-500/10 rounded-lg border border-green-500/30">
                                            <p className="text-sm font-medium mb-2 flex items-center gap-2">
                                                <CheckCircle className="h-4 w-4 text-green-500" />
                                                Çözüm Adımları
                                            </p>
                                            <p className="text-sm text-muted-foreground whitespace-pre-wrap">{aiAnalysis.remediationSteps}</p>
                                        </div>
                                    )}
                                </div>
                            )}

                            {aiAnalysis && !aiAnalysis.success && (
                                <div className="p-3 bg-red-500/10 rounded-lg border border-red-500/30">
                                    <p className="text-sm text-red-500">AI analizi başarısız oldu: {aiAnalysis.error}</p>
                                </div>
                            )}
                        </CardContent>
                    </Card>

                    {/* Actions */}
                    <div className="flex gap-2">
                        <StatusUpdateDialog
                            finding={finding}
                            trigger={
                                <Button variant="default" className="flex-1">
                                    <Shield className="mr-2 h-4 w-4" />
                                    Durumu Güncelle
                                </Button>
                            }
                        />
                    </div>
                </div>
            </DialogContent>
        </Dialog>
    );
}

// ===========================================
// Main Page
// ===========================================

export default function VulnerabilitiesPage() {
    const [searchQuery, setSearchQuery] = React.useState('');
    const [activeTab, setActiveTab] = React.useState('all');
    const [severityFilter, setSeverityFilter] = React.useState<string | undefined>(undefined);
    const [statusFilter, setStatusFilter] = React.useState<string | undefined>(undefined);

    // Build filter params based on active tab
    const getFilterParams = () => {
        const params: { severity?: string; status?: string } = {};

        if (activeTab === 'critical') {
            params.severity = 'Critical';
        } else if (activeTab === 'open') {
            // Open = not Fixed, not Verified, not FalsePositive
            // Backend should handle this, for now we filter client-side
        }

        if (severityFilter) params.severity = severityFilter;
        if (statusFilter) params.status = statusFilter;

        return params;
    };

    const { data, isLoading, error, refetch } = useFindings(getFilterParams());

    // Client-side filtering for search and open tab
    const filteredFindings = React.useMemo(() => {
        if (!data?.items) return [];

        let filtered = data.items;

        // Search filter
        if (searchQuery) {
            const query = searchQuery.toLowerCase();
            filtered = filtered.filter(f =>
                f.title.toLowerCase().includes(query) ||
                f.assetHostname.toLowerCase().includes(query)
            );
        }

        // Open tab filter (client-side since backend might not support)
        if (activeTab === 'open') {
            filtered = filtered.filter(f =>
                !['Fixed', 'Verified', 'FalsePositive'].includes(f.status)
            );
        }

        return filtered;
    }, [data?.items, searchQuery, activeTab]);

    // Stats from filtered data
    const stats = React.useMemo(() => {
        const items = data?.items || [];
        return {
            critical: items.filter(v => v.severity === 'Critical').length,
            high: items.filter(v => v.severity === 'High').length,
            open: items.filter(v => !['Fixed', 'Verified', 'FalsePositive'].includes(v.status)).length,
        };
    }, [data?.items]);

    // Error state
    if (error) {
        return (
            <div className="space-y-6">
                <div>
                    <h1 className="text-3xl font-bold flex items-center gap-2">
                        <Bug className="h-8 w-8" />
                        Açıklıklar
                    </h1>
                    <p className="text-muted-foreground">Tespit edilen güvenlik açıklarını yönetin</p>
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
                        <Bug className="h-8 w-8" />
                        Açıklıklar
                    </h1>
                    <p className="text-muted-foreground">Tespit edilen güvenlik açıklarını yönetin</p>
                </div>
                <Button variant="outline" size="sm" onClick={() => refetch()}>
                    <RefreshCcw className="mr-2 h-4 w-4" />
                    Yenile
                </Button>
            </div>

            {/* Stats */}
            <div className="grid grid-cols-3 gap-4">
                <Card className="border-red-500/30">
                    <CardContent className="pt-4">
                        <div className="flex items-center justify-between">
                            <div>
                                <p className="text-sm text-muted-foreground">Kritik</p>
                                <p className="text-3xl font-bold text-red-500">
                                    {isLoading ? <Skeleton className="h-9 w-8" /> : stats.critical}
                                </p>
                            </div>
                            <AlertTriangle className="h-8 w-8 text-red-500" />
                        </div>
                    </CardContent>
                </Card>
                <Card className="border-orange-500/30">
                    <CardContent className="pt-4">
                        <div className="flex items-center justify-between">
                            <div>
                                <p className="text-sm text-muted-foreground">Yüksek</p>
                                <p className="text-3xl font-bold text-orange-500">
                                    {isLoading ? <Skeleton className="h-9 w-8" /> : stats.high}
                                </p>
                            </div>
                            <AlertTriangle className="h-8 w-8 text-orange-500" />
                        </div>
                    </CardContent>
                </Card>
                <Card>
                    <CardContent className="pt-4">
                        <div className="flex items-center justify-between">
                            <div>
                                <p className="text-sm text-muted-foreground">Açık</p>
                                <p className="text-3xl font-bold">
                                    {isLoading ? <Skeleton className="h-9 w-8" /> : stats.open}
                                </p>
                            </div>
                            <Clock className="h-8 w-8 text-muted-foreground" />
                        </div>
                    </CardContent>
                </Card>
            </div>

            {/* Table */}
            <Card>
                <CardHeader>
                    <div className="flex items-center justify-between">
                        <Tabs value={activeTab} onValueChange={setActiveTab}>
                            <TabsList>
                                <TabsTrigger value="all">Tümü</TabsTrigger>
                                <TabsTrigger value="critical">Kritik</TabsTrigger>
                                <TabsTrigger value="open">Açık</TabsTrigger>
                            </TabsList>
                        </Tabs>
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
                    ) : filteredFindings.length === 0 ? (
                        <EmptyState />
                    ) : (
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead>Açıklık</TableHead>
                                    <TableHead>Varlık</TableHead>
                                    <TableHead>CVSS</TableHead>
                                    <TableHead>Durum</TableHead>
                                    <TableHead>Risk</TableHead>
                                    <TableHead className="w-12"></TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {filteredFindings.map((finding) => {
                                    const StatusIcon = statusIcons[finding.status] || Clock;
                                    return (
                                        <TableRow key={finding.id}>
                                            <TableCell>
                                                <div className="flex items-center gap-2">
                                                    <div className={`h-3 w-3 rounded-full ${severityColors[finding.severity]}`} />
                                                    <div>
                                                        <p className="font-medium">{finding.title}</p>
                                                        <p className="text-xs text-muted-foreground">
                                                            {finding.vulnerabilityId || 'CVE yok'}
                                                        </p>
                                                    </div>
                                                </div>
                                            </TableCell>
                                            <TableCell className="font-mono text-sm">{finding.assetHostname}</TableCell>
                                            <TableCell>
                                                <CVSSBar score={finding.cvssScore || 0} />
                                            </TableCell>
                                            <TableCell>
                                                <StatusUpdateDialog
                                                    finding={finding}
                                                    trigger={
                                                        <Badge variant="outline" className="gap-1 cursor-pointer hover:bg-accent">
                                                            <StatusIcon className="h-3 w-3" />
                                                            {statusLabels[finding.status] || finding.status}
                                                        </Badge>
                                                    }
                                                />
                                            </TableCell>
                                            <TableCell>
                                                <Badge
                                                    variant={(finding.riskScore || 0) >= 70 ? 'destructive' : 'secondary'}
                                                >
                                                    {(finding.riskScore || 0).toFixed(0)}
                                                </Badge>
                                            </TableCell>
                                            <TableCell>
                                                <FindingDetail finding={finding} />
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
