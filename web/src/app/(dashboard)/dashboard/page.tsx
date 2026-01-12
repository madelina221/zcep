'use client';

import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import {
    Shield,
    AlertTriangle,
    Activity,
    Server,
    Bug,
    Scan,
    ArrowUpRight,
    TrendingUp,
    TrendingDown,
    RefreshCcw,
    AlertCircle,
} from 'lucide-react';
import Link from 'next/link';
import { useDashboardOverview, useDashboardTrends } from '@/hooks/use-api';
import {
    Area,
    AreaChart,
    CartesianGrid,
    Cell,
    Pie,
    PieChart,
    ResponsiveContainer,
    Tooltip,
    XAxis,
    YAxis,
} from 'recharts';
import { useTheme } from 'next-themes';

// ===========================================
// Loading Skeletons
// ===========================================

function RiskScoreCardSkeleton() {
    return (
        <Card className="bg-muted/20">
            <CardHeader className="pb-2">
                <Skeleton className="h-4 w-24" />
            </CardHeader>
            <CardContent>
                <Skeleton className="h-10 w-20" />
                <Skeleton className="h-4 w-32 mt-2" />
            </CardContent>
        </Card>
    );
}

function StatCardSkeleton() {
    return (
        <Card>
            <CardHeader className="pb-2">
                <Skeleton className="h-4 w-24" />
            </CardHeader>
            <CardContent>
                <div className="flex items-center gap-3">
                    <Skeleton className="h-9 w-9 rounded-lg" />
                    <Skeleton className="h-8 w-12" />
                </div>
            </CardContent>
        </Card>
    );
}

function ChartSkeleton() {
    return (
        <Card>
            <CardContent className="py-8">
                <Skeleton className="h-[300px] w-full" />
            </CardContent>
        </Card>
    );
}

// ===========================================
// Error State
// ===========================================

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

// ===========================================
// Empty State
// ===========================================

function EmptyState({ title, description }: { title: string; description: string }) {
    return (
        <Card>
            <CardContent className="py-8">
                <div className="flex flex-col items-center text-center gap-2">
                    <Bug className="h-12 w-12 text-muted-foreground/50" />
                    <p className="font-medium text-muted-foreground">{title}</p>
                    <p className="text-sm text-muted-foreground">{description}</p>
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// Real Components with API Data
// ===========================================

function RiskScoreCard({ data }: { data: { critical: number; high: number; medium: number; low: number } }) {
    // Calculate risk score based on severity distribution
    const riskScore = Math.min(100, Math.round(
        (data.critical * 25 + data.high * 10 + data.medium * 3 + data.low * 1)
    ));

    const riskColor = riskScore >= 80 ? 'text-red-500' : riskScore >= 50 ? 'text-yellow-500' : 'text-green-500';
    const bgColor = riskScore >= 80 ? 'bg-red-500/10' : riskScore >= 50 ? 'bg-yellow-500/10' : 'bg-green-500/10';

    return (
        <Card className={bgColor}>
            <CardHeader className="pb-2">
                <CardTitle className="text-sm font-medium flex items-center gap-2">
                    <Shield className="h-4 w-4" />
                    Risk Skoru
                </CardTitle>
            </CardHeader>
            <CardContent>
                <div className="flex items-end gap-2">
                    <span className={`text-4xl font-bold ${riskColor}`}>{riskScore}</span>
                    <span className="text-muted-foreground text-sm mb-1">/100</span>
                </div>
                <div className="flex items-center gap-1 mt-2">
                    {riskScore < 50 ? (
                        <TrendingDown className="h-4 w-4 text-green-500" />
                    ) : (
                        <TrendingUp className="h-4 w-4 text-red-500" />
                    )}
                    <span className={riskScore < 50 ? 'text-green-500 text-sm' : 'text-red-500 text-sm'}>
                        {data.critical} kritik açık
                    </span>
                </div>
            </CardContent>
        </Card>
    );
}

function StatCard({ label, value, icon: Icon, color }: { label: string; value: number; icon: React.ElementType; color: string }) {
    return (
        <Card>
            <CardHeader className="pb-2">
                <CardTitle className="text-sm font-medium text-muted-foreground">{label}</CardTitle>
            </CardHeader>
            <CardContent>
                <div className="flex items-center gap-3">
                    <div className={`p-2 rounded-lg ${color}`}>
                        <Icon className="h-5 w-5" />
                    </div>
                    <span className="text-3xl font-bold">{value}</span>
                </div>
            </CardContent>
        </Card>
    );
}

function SeverityPieChart({ stats }: { stats: { critical: number; high: number; medium: number; low: number; total: number } }) {
    const { theme } = useTheme();
    const isDark = theme === 'dark';

    const data = [
        { name: 'Kritik', value: stats.critical, color: '#ef4444' }, // red-500
        { name: 'Yüksek', value: stats.high, color: '#f97316' },     // orange-500
        { name: 'Orta', value: stats.medium, color: '#eab308' },     // yellow-500
        { name: 'Düşük', value: stats.low, color: '#22c55e' },       // green-500
    ].filter(item => item.value > 0);

    if (stats.total === 0) {
        return (
            <Card className="h-full">
                <CardHeader>
                    <CardTitle>Açıklık Dağılımı</CardTitle>
                    <CardDescription>Aktif açık bulunamadı</CardDescription>
                </CardHeader>
                <CardContent className="flex items-center justify-center h-[300px]">
                    <div className="text-center text-muted-foreground">
                        <Bug className="h-12 w-12 mx-auto mb-2 opacity-50" />
                        <p>Henüz veri yok</p>
                    </div>
                </CardContent>
            </Card>
        );
    }

    return (
        <Card className="h-full">
            <CardHeader>
                <CardTitle>Açıklık Dağılımı</CardTitle>
                <CardDescription>Severity bazında dağılım</CardDescription>
            </CardHeader>
            <CardContent>
                <div className="h-[300px] w-full">
                    <ResponsiveContainer width="100%" height="100%">
                        <PieChart>
                            <Pie
                                data={data}
                                cx="50%"
                                cy="50%"
                                innerRadius={60}
                                outerRadius={80}
                                paddingAngle={5}
                                dataKey="value"
                            >
                                {data.map((entry, index) => (
                                    <Cell key={`cell-${index}`} fill={entry.color} stroke={isDark ? '#1e293b' : '#fff'} strokeWidth={2} />
                                ))}
                            </Pie>
                            <Tooltip
                                contentStyle={{
                                    backgroundColor: isDark ? '#1e293b' : '#fff',
                                    borderColor: isDark ? '#334155' : '#e2e8f0',
                                    borderRadius: '8px',
                                }}
                            />
                        </PieChart>
                    </ResponsiveContainer>
                </div>
                <div className="flex justify-center gap-4 mt-4">
                    {data.map((item) => (
                        <div key={item.name} className="flex items-center gap-2 text-sm">
                            <div className="w-3 h-3 rounded-full" style={{ backgroundColor: item.color }} />
                            <span className="text-muted-foreground">{item.name}</span>
                            <span className="font-medium">{item.value}</span>
                        </div>
                    ))}
                </div>
            </CardContent>
        </Card>
    );
}

function TrendChart() {
    const { data: trends, isLoading } = useDashboardTrends();
    const { theme } = useTheme();
    const isDark = theme === 'dark';

    if (isLoading) return <ChartSkeleton />;

    // Mock data if API returns empty (for demonstration)
    const chartData = trends?.length ? trends : [
        { date: 'Pzt', critical: 4, high: 2, medium: 8, low: 15 },
        { date: 'Sal', critical: 3, high: 5, medium: 10, low: 12 },
        { date: 'Çar', critical: 5, high: 4, medium: 12, low: 18 },
        { date: 'Per', critical: 2, high: 3, medium: 15, low: 20 },
        { date: 'Cum', critical: 1, high: 2, medium: 14, low: 22 },
        { date: 'Cmt', critical: 1, high: 1, medium: 12, low: 25 },
        { date: 'Paz', critical: 0, high: 1, medium: 10, low: 28 },
    ];

    return (
        <Card className="h-full">
            <CardHeader>
                <CardTitle>Trend Analizi</CardTitle>
                <CardDescription>Son 7 gün için bulgu değişimi</CardDescription>
            </CardHeader>
            <CardContent>
                <div className="h-[300px] w-full">
                    <ResponsiveContainer width="100%" height="100%">
                        <AreaChart data={chartData} margin={{ top: 10, right: 30, left: 0, bottom: 0 }}>
                            <defs>
                                <linearGradient id="colorCritical" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#ef4444" stopOpacity={0.8} />
                                    <stop offset="95%" stopColor="#ef4444" stopOpacity={0} />
                                </linearGradient>
                                <linearGradient id="colorHigh" x1="0" y1="0" x2="0" y2="1">
                                    <stop offset="5%" stopColor="#f97316" stopOpacity={0.8} />
                                    <stop offset="95%" stopColor="#f97316" stopOpacity={0} />
                                </linearGradient>
                            </defs>
                            <XAxis
                                dataKey="date"
                                stroke={isDark ? '#94a3b8' : '#64748b'}
                                tickLine={false}
                                axisLine={false}
                            />
                            <YAxis
                                stroke={isDark ? '#94a3b8' : '#64748b'}
                                tickLine={false}
                                axisLine={false}
                                tickFormatter={(value) => `${value}`}
                            />
                            <CartesianGrid vertical={false} strokeDasharray="3 3" stroke={isDark ? '#334155' : '#e2e8f0'} />
                            <Tooltip
                                contentStyle={{
                                    backgroundColor: isDark ? '#1e293b' : '#fff',
                                    borderColor: isDark ? '#334155' : '#e2e8f0',
                                    borderRadius: '8px',
                                }}
                            />
                            <Area
                                type="monotone"
                                dataKey="critical"
                                name="Kritik"
                                stackId="1"
                                stroke="#ef4444"
                                fill="url(#colorCritical)"
                            />
                            <Area
                                type="monotone"
                                dataKey="high"
                                name="Yüksek"
                                stackId="1"
                                stroke="#f97316"
                                fill="url(#colorHigh)"
                            />
                        </AreaChart>
                    </ResponsiveContainer>
                </div>
            </CardContent>
        </Card>
    );
}

function CriticalFindingsWidget({ assets }: { assets: Array<{ id: string; hostname: string; riskScore: number; openFindings: number }> }) {
    if (assets.length === 0) {
        return (
            <EmptyState
                title="Kritik açık bulunamadı"
                description="Harika! Sistemde kritik güvenlik açığı yok."
            />
        );
    }

    return (
        <Card className="border-red-500/30 h-full">
            <CardHeader className="flex flex-row items-center justify-between">
                <div>
                    <CardTitle className="text-lg flex items-center gap-2">
                        <AlertTriangle className="h-5 w-5 text-red-500" />
                        Risk Sıralaması
                    </CardTitle>
                    <CardDescription>En yüksek riskli varlıklar</CardDescription>
                </div>
                <Button variant="outline" size="sm" asChild>
                    <Link href="/vulnerabilities?severity=Critical">
                        Tümünü Gör
                        <ArrowUpRight className="ml-1 h-4 w-4" />
                    </Link>
                </Button>
            </CardHeader>
            <CardContent>
                <div className="space-y-3">
                    {assets.slice(0, 5).map((asset) => (
                        <div
                            key={asset.id}
                            className="flex items-center justify-between p-3 rounded-lg bg-red-500/5 hover:bg-red-500/10 transition-colors cursor-pointer"
                        >
                            <div className="flex-1 min-w-0">
                                <p className="font-medium truncate">{asset.hostname}</p>
                                <p className="text-sm text-muted-foreground">{asset.openFindings} açık bulgu</p>
                            </div>
                            <Badge variant="destructive" className="ml-2">
                                Risk {asset.riskScore.toFixed(0)}
                            </Badge>
                        </div>
                    ))}
                </div>
            </CardContent>
        </Card>
    );
}

function RecentScansWidget({ scans }: { scans: Array<{ id: string; scanName: string; status: string; findingCount: number; completedAt: string | null }> }) {
    if (scans.length === 0) {
        return (
            <EmptyState
                title="Henüz tarama yapılmadı"
                description="İlk taramanızı başlatmak için Taramalar sayfasına gidin."
            />
        );
    }

    const getStatusLabel = (status: string) => {
        const labels: Record<string, string> = {
            Running: 'Devam Ediyor',
            Completed: 'Tamamlandı',
            Failed: 'Başarısız',
            Queued: 'Sırada',
        };
        return labels[status] || status;
    };

    const formatTime = (dateStr: string | null) => {
        if (!dateStr) return 'Devam ediyor';
        const date = new Date(dateStr);
        const now = new Date();
        const diff = now.getTime() - date.getTime();
        const hours = Math.floor(diff / (1000 * 60 * 60));
        if (hours < 1) return 'Az önce';
        if (hours < 24) return `${hours} saat önce`;
        return `${Math.floor(hours / 24)} gün önce`;
    };

    return (
        <Card>
            <CardHeader className="flex flex-row items-center justify-between">
                <div>
                    <CardTitle className="text-lg flex items-center gap-2">
                        <Scan className="h-5 w-5" />
                        Son Taramalar
                    </CardTitle>
                    <CardDescription>Son 24 saat</CardDescription>
                </div>
                <Button variant="outline" size="sm" asChild>
                    <Link href="/scans">
                        Tümünü Gör
                        <ArrowUpRight className="ml-1 h-4 w-4" />
                    </Link>
                </Button>
            </CardHeader>
            <CardContent>
                <div className="space-y-3">
                    {scans.map((scan) => (
                        <div
                            key={scan.id}
                            className="flex items-center justify-between p-3 rounded-lg bg-muted/50 hover:bg-muted transition-colors"
                        >
                            <div className="flex-1 min-w-0">
                                <p className="font-medium">{scan.scanName}</p>
                                <p className="text-sm text-muted-foreground">{formatTime(scan.completedAt)}</p>
                            </div>
                            <div className="flex items-center gap-2">
                                {scan.findingCount > 0 && (
                                    <Badge variant="secondary">{scan.findingCount} bulgu</Badge>
                                )}
                                <Badge
                                    variant={scan.status === 'Running' ? 'default' : 'outline'}
                                    className={scan.status === 'Running' ? 'animate-pulse' : ''}
                                >
                                    {getStatusLabel(scan.status)}
                                </Badge>
                            </div>
                        </div>
                    ))}
                </div>
            </CardContent>
        </Card>
    );
}

// ===========================================
// Main Dashboard Page
// ===========================================

export default function DashboardPage() {
    const { data, isLoading, error, refetch } = useDashboardOverview();

    // Error state
    if (error) {
        return (
            <div className="space-y-6">
                <div>
                    <h1 className="text-3xl font-bold">Dashboard</h1>
                    <p className="text-muted-foreground">Güvenlik durumunuzun genel görünümü</p>
                </div>
                <ErrorState message={error.message} onRetry={() => refetch()} />
            </div>
        );
    }

    // Loading state
    if (isLoading || !data) {
        return (
            <div className="space-y-6">
                <div>
                    <h1 className="text-3xl font-bold">Dashboard</h1>
                    <p className="text-muted-foreground">Güvenlik durumunuzun genel görünümü</p>
                </div>
                <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
                    <RiskScoreCardSkeleton />
                    <StatCardSkeleton />
                    <StatCardSkeleton />
                    <StatCardSkeleton />
                </div>
                <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
                    <div className="lg:col-span-2">
                        <ChartSkeleton />
                    </div>
                    <div>
                        <ChartSkeleton />
                    </div>
                </div>
            </div>
        );
    }

    // Real data
    const totalFindings = data.findingsBySeverity.total;
    const runningScans = data.recentScans.filter(s => s.status === 'Running').length;

    return (
        <div className="space-y-6">
            {/* Header */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold">Dashboard</h1>
                    <p className="text-muted-foreground">Güvenlik durumunuzun genel görünümü</p>
                </div>
                <Button variant="outline" size="sm" onClick={() => refetch()}>
                    <RefreshCcw className="mr-2 h-4 w-4" />
                    Yenile
                </Button>
            </div>

            {/* Stats Grid */}
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
                <RiskScoreCard data={data.findingsBySeverity} />
                <StatCard
                    label="Toplam Varlık"
                    value={data.totalAssets}
                    icon={Server}
                    color="bg-blue-500/10 text-blue-500"
                />
                <StatCard
                    label="Aktif Tarama"
                    value={runningScans}
                    icon={Activity}
                    color="bg-green-500/10 text-green-500"
                />
                <StatCard
                    label="Toplam Açık"
                    value={totalFindings}
                    icon={Bug}
                    color="bg-orange-500/10 text-orange-500"
                />
            </div>

            {/* Charts Row */}
            <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 h-[400px]">
                <div className="lg:col-span-2 h-full">
                    <TrendChart />
                </div>
                <div className="h-full">
                    <SeverityPieChart stats={data.findingsBySeverity} />
                </div>
            </div>

            {/* Lists Row */}
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
                <CriticalFindingsWidget assets={data.topRiskyAssets} />
                <RecentScansWidget scans={data.recentScans} />
            </div>
        </div>
    );
}
