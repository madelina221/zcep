'use client';

import * as React from 'react';
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Shield, Users, Server, Activity, ArrowRight, Settings, Lock, Building2, Scan } from 'lucide-react';
import Link from 'next/link';
import { Skeleton } from '@/components/ui/skeleton';
import { useAuth } from '@/providers/auth-provider';

const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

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

export default function AdminDashboardPage() {
    const { token } = useAuth();
    const [stats, setStats] = React.useState<PlatformStats | null>(null);
    const [isLoading, setIsLoading] = React.useState(true);

    React.useEffect(() => {
        const fetchStats = async () => {
            if (!token) return;
            try {
                const res = await fetch(`${API_URL}/admin/tenants/stats`, {
                    headers: { Authorization: `Bearer ${token}` }
                });
                if (res.ok) {
                    setStats(await res.json());
                }
            } catch (error) {
                console.error('Failed to fetch stats:', error);
            } finally {
                setIsLoading(false);
            }
        };
        fetchStats();
    }, [token]);

    const statCards = [
        {
            label: 'Toplam Tenant',
            value: stats?.totalTenants || 0,
            icon: Building2,
            color: 'text-blue-500',
            sub: `${stats?.activeTenants || 0} Aktif`
        },
        {
            label: 'Toplam Kullanıcı',
            value: stats?.totalUsers || 0,
            icon: Users,
            color: 'text-green-500',
            sub: 'Tüm tenantlar'
        },
        {
            label: 'Toplam Varlık',
            value: stats?.totalAssets || 0,
            icon: Server,
            color: 'text-purple-500',
            sub: 'Korunan sistem'
        },
        {
            label: 'Toplam Tarama',
            value: stats?.totalScans || 0,
            icon: Scan,
            color: 'text-orange-500',
            sub: 'Bugüne kadar'
        },
    ];

    return (
        <div className="space-y-8 p-6">
            {/* Hero Section */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Platform Yönetimi</h1>
                    <p className="text-muted-foreground mt-2">
                        Z-CEP platformunun genel durumunu ve kiracıları buradan yönetebilirsiniz.
                    </p>
                </div>
                <div className="flex gap-2">
                    <Link href="/admin/tenants">
                        <Button>
                            Tenant Yönetimi <ArrowRight className="ml-2 h-4 w-4" />
                        </Button>
                    </Link>
                </div>
            </div>

            {/* Quick Stats */}
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
                {statCards.map((stat, index) => {
                    const Icon = stat.icon;
                    return (
                        <Card key={index}>
                            <CardContent className="pt-6">
                                <div className="flex items-center justify-between">
                                    <div>
                                        <p className="text-sm font-medium text-muted-foreground">{stat.label}</p>
                                        {isLoading ? (
                                            <Skeleton className="h-8 w-16 mt-2" />
                                        ) : (
                                            <div className="mt-2">
                                                <p className="text-3xl font-bold">{stat.value}</p>
                                                <p className="text-xs text-muted-foreground mt-1">{stat.sub}</p>
                                            </div>
                                        )}
                                    </div>
                                    <div className={`p-3 rounded-full bg-muted/50 ${stat.color}`}>
                                        <Icon className="h-6 w-6" />
                                    </div>
                                </div>
                            </CardContent>
                        </Card>
                    );
                })}
            </div>

            {/* Administration Modules */}
            <div>
                <h2 className="text-xl font-semibold mb-4">Yönetim Modülleri</h2>
                <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                    {/* Tenant Management */}
                    <Link href="/admin/tenants">
                        <Card className="h-full hover:border-primary/50 transition-colors cursor-pointer group">
                            <CardHeader>
                                <CardTitle className="flex items-center gap-2 group-hover:text-primary transition-colors">
                                    <Building2 className="h-5 w-5" />
                                    Tenant Yönetimi
                                </CardTitle>
                                <CardDescription>
                                    Müşteri hesapları, lisanslar ve abonelik planları.
                                </CardDescription>
                            </CardHeader>
                            <CardContent>
                                <ul className="space-y-2 text-sm text-muted-foreground list-disc pl-4">
                                    <li>Yeni tenant oluşturma</li>
                                    <li>SSO yapılandırması</li>
                                    <li>Kullanıcı limitleri</li>
                                </ul>
                            </CardContent>
                        </Card>
                    </Link>

                    {/* System Settings (Placeholder) */}
                    <Card className="h-full hover:border-primary/50 transition-colors cursor-pointer group opacity-60">
                        <CardHeader>
                            <CardTitle className="flex items-center gap-2">
                                <Settings className="h-5 w-5" />
                                Sistem Ayarları (Yakında)
                            </CardTitle>
                            <CardDescription>
                                Global yapılandırma, SMTP ve genel loglar.
                            </CardDescription>
                        </CardHeader>
                    </Card>

                    {/* Security Audit (Placeholder) */}
                    <Card className="h-full hover:border-primary/50 transition-colors cursor-pointer group opacity-60">
                        <CardHeader>
                            <CardTitle className="flex items-center gap-2">
                                <Lock className="h-5 w-5" />
                                Güvenlik Denetimi (Yakında)
                            </CardTitle>
                            <CardDescription>
                                Admin hareketleri ve güvenlik olay günlükleri.
                            </CardDescription>
                        </CardHeader>
                    </Card>
                </div>
            </div>

            {/* Recent Activity Mock */}
            <Card>
                <CardHeader>
                    <CardTitle>Son Aktiviteler</CardTitle>
                    <CardDescription>Sistem üzerindeki son idari işlemler</CardDescription>
                </CardHeader>
                <CardContent>
                    <div className="space-y-4">
                        {[
                            { action: 'Yeni Tenant Oluşturuldu', target: 'Acme Corp', user: 'System Admin', time: '5 dakika önce' },
                            { action: 'SSO Yapılandırması Güncellendi', target: 'Zorlu Holding', user: 'Mehmet Demirci', time: '1 saat önce' },
                            { action: 'Lisans Yükseltildi', target: 'Test A.Ş.', user: 'System Admin', time: '3 saat önce' },
                        ].map((activity, i) => (
                            <div key={i} className="flex items-center justify-between border-b pb-4 last:border-0 last:pb-0">
                                <div>
                                    <p className="font-medium">{activity.action}</p>
                                    <p className="text-sm text-muted-foreground">
                                        {activity.target} - <span className="text-xs bg-muted px-1 rounded">{activity.user}</span>
                                    </p>
                                </div>
                                <span className="text-sm text-muted-foreground">{activity.time}</span>
                            </div>
                        ))}
                    </div>
                </CardContent>
            </Card>
        </div>
    );
}
