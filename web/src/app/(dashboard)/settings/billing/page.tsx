'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Progress } from '@/components/ui/progress';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/components/ui/dialog';
import {
    CreditCard, Package, Users, Server, Scan, Check, AlertTriangle,
    Zap, Crown, Building2, ArrowUp, RefreshCcw
} from 'lucide-react';
import { useAuth } from '@/providers/auth-provider';

const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

interface Subscription {
    id: string;
    plan: string;
    status: string;
    currentPeriodStart: string;
    currentPeriodEnd: string;
    trialEndsAt?: string;
    priceFormatted: string;
    autoRenew: boolean;
}

interface Usage {
    assets: { current: number; limit: number | string };
    scans: { current: number; limit: number | string };
    users: { current: number; limit: number | string };
    usagePercentage: number;
}

interface Plan {
    id: string;
    name: string;
    description: string;
    monthlyPrice: number;
    maxAssets: number;
    maxScansPerMonth: number;
    maxUsers: number;
    features: string[];
}

const planIcons: Record<string, React.ComponentType<{ className?: string }>> = {
    Free: Package,
    Starter: Zap,
    Pro: Crown,
    Enterprise: Building2,
};

const planColors: Record<string, string> = {
    Free: 'bg-gray-500',
    Starter: 'bg-blue-500',
    Pro: 'bg-purple-500',
    Enterprise: 'bg-amber-500',
};

export default function BillingPage() {
    const { token } = useAuth();
    const [subscription, setSubscription] = React.useState<Subscription | null>(null);
    const [usage, setUsage] = React.useState<Usage | null>(null);
    const [plans, setPlans] = React.useState<Plan[]>([]);
    const [isLoading, setIsLoading] = React.useState(true);
    const [upgradeDialogOpen, setUpgradeDialogOpen] = React.useState(false);
    const [selectedPlan, setSelectedPlan] = React.useState<Plan | null>(null);
    const [isUpgrading, setIsUpgrading] = React.useState(false);

    const fetchData = React.useCallback(async () => {
        if (!token) return;
        setIsLoading(true);
        try {
            const [subRes, usageRes, plansRes] = await Promise.all([
                fetch(`${API_URL}/billing/subscription`, {
                    headers: { Authorization: `Bearer ${token}` }
                }),
                fetch(`${API_URL}/billing/usage`, {
                    headers: { Authorization: `Bearer ${token}` }
                }),
                fetch(`${API_URL}/billing/plans`)
            ]);

            if (subRes.ok) setSubscription(await subRes.json());
            if (usageRes.ok) setUsage(await usageRes.json());
            if (plansRes.ok) setPlans(await plansRes.json());
        } catch (error) {
            console.error('Failed to fetch billing data:', error);
        } finally {
            setIsLoading(false);
        }
    }, [token]);

    React.useEffect(() => {
        fetchData();
    }, [fetchData]);

    const handleUpgrade = async () => {
        if (!selectedPlan || !token) return;
        setIsUpgrading(true);
        try {
            const res = await fetch(`${API_URL}/billing/upgrade`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify({ plan: selectedPlan.id })
            });
            if (res.ok) {
                setUpgradeDialogOpen(false);
                fetchData();
            }
        } catch (error) {
            console.error('Failed to upgrade:', error);
        } finally {
            setIsUpgrading(false);
        }
    };

    const formatLimit = (limit: number | string) => {
        return limit === 'Unlimited' || limit === -1 ? '∞' : limit;
    };

    const getUsageColor = (percentage: number) => {
        if (percentage >= 90) return 'bg-red-500';
        if (percentage >= 70) return 'bg-yellow-500';
        return 'bg-green-500';
    };

    return (
        <div className="space-y-6 p-6">
            {/* Header */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold flex items-center gap-2">
                        <CreditCard className="h-8 w-8" />
                        Abonelik ve Faturalama
                    </h1>
                    <p className="text-muted-foreground">Planınızı ve kullanımınızı yönetin</p>
                </div>
                <Button variant="outline" onClick={fetchData}>
                    <RefreshCcw className="h-4 w-4 mr-2" />
                    Yenile
                </Button>
            </div>

            {/* Current Plan */}
            <div className="grid grid-cols-2 gap-6">
                <Card>
                    <CardHeader>
                        <CardTitle>Mevcut Plan</CardTitle>
                        <CardDescription>Aktif abonelik bilgileriniz</CardDescription>
                    </CardHeader>
                    <CardContent>
                        {isLoading ? (
                            <Skeleton className="h-24" />
                        ) : subscription ? (
                            <div className="space-y-4">
                                <div className="flex items-center gap-3">
                                    {React.createElement(planIcons[subscription.plan] || Package, {
                                        className: "h-10 w-10 text-primary"
                                    })}
                                    <div>
                                        <h3 className="text-2xl font-bold">{subscription.plan}</h3>
                                        <Badge className={`${planColors[subscription.plan]} text-white`}>
                                            {subscription.status === 'Active' ? 'Aktif' :
                                                subscription.status === 'Trialing' ? 'Deneme' : subscription.status}
                                        </Badge>
                                    </div>
                                </div>
                                <div className="grid grid-cols-2 gap-2 text-sm">
                                    <span className="text-muted-foreground">Aylık Ücret:</span>
                                    <span className="font-medium">{subscription.priceFormatted || 'Ücretsiz'}</span>
                                    <span className="text-muted-foreground">Dönem Sonu:</span>
                                    <span className="font-medium">
                                        {new Date(subscription.currentPeriodEnd).toLocaleDateString('tr-TR')}
                                    </span>
                                    {subscription.trialEndsAt && (
                                        <>
                                            <span className="text-muted-foreground">Deneme Bitiş:</span>
                                            <span className="font-medium text-yellow-600">
                                                {new Date(subscription.trialEndsAt).toLocaleDateString('tr-TR')}
                                            </span>
                                        </>
                                    )}
                                </div>
                            </div>
                        ) : (
                            <p className="text-muted-foreground">Abonelik bulunamadı</p>
                        )}
                    </CardContent>
                </Card>

                {/* Usage Stats */}
                <Card>
                    <CardHeader>
                        <CardTitle>Kullanım</CardTitle>
                        <CardDescription>Bu ay kotanızı ne kadar kullandınız</CardDescription>
                    </CardHeader>
                    <CardContent>
                        {isLoading ? (
                            <Skeleton className="h-24" />
                        ) : usage ? (
                            <div className="space-y-4">
                                <div className="space-y-2">
                                    <div className="flex justify-between text-sm">
                                        <span className="flex items-center gap-1">
                                            <Server className="h-4 w-4" /> Varlıklar
                                        </span>
                                        <span>{usage.assets.current} / {formatLimit(usage.assets.limit)}</span>
                                    </div>
                                    <Progress
                                        value={typeof usage.assets.limit === 'number' ? (usage.assets.current / usage.assets.limit) * 100 : 0}
                                        className="h-2"
                                    />
                                </div>
                                <div className="space-y-2">
                                    <div className="flex justify-between text-sm">
                                        <span className="flex items-center gap-1">
                                            <Scan className="h-4 w-4" /> Taramalar
                                        </span>
                                        <span>{usage.scans.current} / {formatLimit(usage.scans.limit)}</span>
                                    </div>
                                    <Progress
                                        value={typeof usage.scans.limit === 'number' ? (usage.scans.current / usage.scans.limit) * 100 : 0}
                                        className="h-2"
                                    />
                                </div>
                                <div className="space-y-2">
                                    <div className="flex justify-between text-sm">
                                        <span className="flex items-center gap-1">
                                            <Users className="h-4 w-4" /> Kullanıcılar
                                        </span>
                                        <span>{usage.users.current} / {formatLimit(usage.users.limit)}</span>
                                    </div>
                                    <Progress
                                        value={typeof usage.users.limit === 'number' ? (usage.users.current / usage.users.limit) * 100 : 0}
                                        className="h-2"
                                    />
                                </div>
                                {usage.usagePercentage >= 80 && (
                                    <div className="flex items-center gap-2 text-yellow-600 text-sm mt-2">
                                        <AlertTriangle className="h-4 w-4" />
                                        Kotanızın %{usage.usagePercentage.toFixed(0)}'ını kullandınız
                                    </div>
                                )}
                            </div>
                        ) : null}
                    </CardContent>
                </Card>
            </div>

            {/* Available Plans */}
            <Card>
                <CardHeader>
                    <CardTitle>Mevcut Planlar</CardTitle>
                    <CardDescription>İhtiyaçlarınıza uygun planı seçin</CardDescription>
                </CardHeader>
                <CardContent>
                    <div className="grid grid-cols-4 gap-4">
                        {plans.map((plan) => {
                            const isCurrentPlan = subscription?.plan === plan.name;
                            const PlanIcon = planIcons[plan.name] || Package;
                            return (
                                <Card key={plan.id} className={`relative ${isCurrentPlan ? 'border-primary border-2' : ''}`}>
                                    {isCurrentPlan && (
                                        <Badge className="absolute -top-2 left-1/2 -translate-x-1/2 bg-primary">
                                            Mevcut Plan
                                        </Badge>
                                    )}
                                    <CardHeader className="text-center pt-6">
                                        <PlanIcon className="h-8 w-8 mx-auto mb-2 text-primary" />
                                        <CardTitle>{plan.name}</CardTitle>
                                        <CardDescription>{plan.description}</CardDescription>
                                    </CardHeader>
                                    <CardContent className="space-y-4">
                                        <div className="text-center">
                                            <span className="text-3xl font-bold">
                                                {plan.monthlyPrice === 0 ? 'Ücretsiz' :
                                                    plan.monthlyPrice === -1 ? 'İletişime Geçin' :
                                                        `₺${plan.monthlyPrice}`}
                                            </span>
                                            {plan.monthlyPrice > 0 && (
                                                <span className="text-muted-foreground">/ay</span>
                                            )}
                                        </div>
                                        <ul className="space-y-2 text-sm">
                                            {plan.features.map((feature, idx) => (
                                                <li key={idx} className="flex items-center gap-2">
                                                    <Check className="h-4 w-4 text-green-500" />
                                                    {feature}
                                                </li>
                                            ))}
                                        </ul>
                                        <Button
                                            className="w-full"
                                            variant={isCurrentPlan ? 'outline' : 'default'}
                                            disabled={isCurrentPlan}
                                            onClick={() => { setSelectedPlan(plan); setUpgradeDialogOpen(true); }}
                                        >
                                            {isCurrentPlan ? 'Mevcut' : (
                                                <>
                                                    <ArrowUp className="h-4 w-4 mr-2" />
                                                    Yükselt
                                                </>
                                            )}
                                        </Button>
                                    </CardContent>
                                </Card>
                            );
                        })}
                    </div>
                </CardContent>
            </Card>

            {/* Upgrade Dialog */}
            <Dialog open={upgradeDialogOpen} onOpenChange={setUpgradeDialogOpen}>
                <DialogContent>
                    <DialogHeader>
                        <DialogTitle>Planı Yükselt</DialogTitle>
                        <DialogDescription>
                            {selectedPlan?.name} planına yükseltmek istediğinize emin misiniz?
                        </DialogDescription>
                    </DialogHeader>
                    {selectedPlan && (
                        <div className="py-4">
                            <p className="text-lg font-medium">{selectedPlan.name}</p>
                            <p className="text-muted-foreground">{selectedPlan.description}</p>
                            <p className="text-2xl font-bold mt-2">
                                {selectedPlan.monthlyPrice > 0 ? `₺${selectedPlan.monthlyPrice}/ay` : 'Ücretsiz'}
                            </p>
                        </div>
                    )}
                    <DialogFooter>
                        <Button variant="outline" onClick={() => setUpgradeDialogOpen(false)}>
                            İptal
                        </Button>
                        <Button onClick={handleUpgrade} disabled={isUpgrading}>
                            {isUpgrading ? 'Yükseltiliyor...' : 'Onayla'}
                        </Button>
                    </DialogFooter>
                </DialogContent>
            </Dialog>
        </div>
    );
}
