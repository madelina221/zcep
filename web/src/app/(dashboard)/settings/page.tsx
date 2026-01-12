'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Skeleton } from '@/components/ui/skeleton';
import {
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '@/components/ui/select';
import { Settings, Bell, Shield, Calendar, Users, Save, Loader2, RefreshCcw, AlertCircle } from 'lucide-react';
import { useSettings, useUpdateSettings, useSendTestEmail, useSendTestSlack } from '@/hooks/use-api';

// ===========================================
// General Settings Tab
// ===========================================

function GeneralSettingsTab() {
    const { data, isLoading, error, refetch } = useSettings('general');
    const updateSettings = useUpdateSettings();
    const [values, setValues] = React.useState<Record<string, unknown>>({});

    React.useEffect(() => {
        if (data?.values) {
            setValues(data.values);
        }
    }, [data]);

    const handleSave = async () => {
        await updateSettings.mutateAsync({ category: 'general', values });
    };

    if (error) {
        return (
            <Card className="border-red-500/30">
                <CardContent className="py-8">
                    <div className="flex flex-col items-center text-center gap-4">
                        <AlertCircle className="h-12 w-12 text-red-500" />
                        <p className="text-red-500">Ayarlar yüklenemedi</p>
                        <Button variant="outline" onClick={() => refetch()}>
                            <RefreshCcw className="mr-2 h-4 w-4" />
                            Tekrar Dene
                        </Button>
                    </div>
                </CardContent>
            </Card>
        );
    }

    return (
        <Card>
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <Shield className="h-5 w-5" />
                    Genel Ayarlar
                </CardTitle>
                <CardDescription>Platform genelinde uygulanan ayarlar</CardDescription>
            </CardHeader>
            <CardContent className="space-y-6">
                {isLoading ? (
                    <div className="space-y-4">
                        <Skeleton className="h-16 w-full" />
                        <Skeleton className="h-16 w-full" />
                    </div>
                ) : (
                    <>
                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label htmlFor="riskThreshold" className="font-medium">Risk Skoru Eşiği</Label>
                                <p className="text-sm text-muted-foreground">Kritik uyarı için minimum skor</p>
                            </div>
                            <Input
                                id="riskThreshold"
                                type="number"
                                className="w-24"
                                value={values.riskScoreThreshold as number ?? 80}
                                onChange={(e) => setValues(prev => ({ ...prev, riskScoreThreshold: parseInt(e.target.value) }))}
                            />
                        </div>

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Otomatik Eskalasyon</Label>
                                <p className="text-sm text-muted-foreground">Kritik açıklar için otomatik bildirim</p>
                            </div>
                            <Switch
                                checked={values.autoEscalation as boolean ?? true}
                                onCheckedChange={(checked) => setValues(prev => ({ ...prev, autoEscalation: checked }))}
                            />
                        </div>

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Veri Saklama Süresi</Label>
                                <p className="text-sm text-muted-foreground">Bulguların tutulma süresi (gün)</p>
                            </div>
                            <Input
                                type="number"
                                className="w-24"
                                value={values.retentionDays as number ?? 90}
                                onChange={(e) => setValues(prev => ({ ...prev, retentionDays: parseInt(e.target.value) }))}
                            />
                        </div>

                        <Button onClick={handleSave} disabled={updateSettings.isPending}>
                            {updateSettings.isPending ? (
                                <><Loader2 className="mr-2 h-4 w-4 animate-spin" />Kaydediliyor...</>
                            ) : (
                                <><Save className="mr-2 h-4 w-4" />Kaydet</>
                            )}
                        </Button>
                    </>
                )}
            </CardContent>
        </Card>
    );
}

// ===========================================
// Notifications Settings Tab
// ===========================================

function NotificationsSettingsTab() {
    const { data, isLoading, error, refetch } = useSettings('notifications');
    const updateSettings = useUpdateSettings();
    const sendTestEmail = useSendTestEmail();
    const sendTestSlack = useSendTestSlack();
    const [values, setValues] = React.useState<Record<string, unknown>>({});
    const [testMessage, setTestMessage] = React.useState<{ type: 'success' | 'error', text: string } | null>(null);

    React.useEffect(() => {
        if (data?.values) {
            setValues(data.values);
        }
    }, [data]);

    const handleSave = async () => {
        setTestMessage(null);
        await updateSettings.mutateAsync({ category: 'notifications', values });
    };

    const handleTestEmail = async () => {
        setTestMessage(null);
        try {
            const email = values.emailRecipients as string;
            // Use first recipient for test
            const firstRecipient = email?.split(',')[0]?.trim();

            if (!firstRecipient) {
                setTestMessage({ type: 'error', text: 'Lütfen önce geçerli bir alıcı girin ve kaydedin.' });
                return;
            }

            await sendTestEmail.mutateAsync(firstRecipient);
            setTestMessage({ type: 'success', text: `Test emaili gönderildi: ${firstRecipient}` });
        } catch (err: any) {
            setTestMessage({ type: 'error', text: 'Email gönderilemedi. Ayarlarınızı kontrol edin.' });
        }
    };

    const handleTestSlack = async () => {
        setTestMessage(null);
        try {
            const channel = values.slackChannel as string;
            await sendTestSlack.mutateAsync(channel);
            setTestMessage({ type: 'success', text: `Slack bildirimi gönderildi: ${channel || 'default'}` });
        } catch (err: any) {
            setTestMessage({ type: 'error', text: 'Slack bildirimi gönderilemedi. Webhook URL kontrol edin.' });
        }
    };

    if (error) {
        return (
            <Card className="border-red-500/30">
                <CardContent className="py-8">
                    <div className="flex flex-col items-center text-center gap-4">
                        <AlertCircle className="h-12 w-12 text-red-500" />
                        <p className="text-red-500">Ayarlar yüklenemedi</p>
                        <Button variant="outline" onClick={() => refetch()}>Tekrar Dene</Button>
                    </div>
                </CardContent>
            </Card>
        );
    }

    return (
        <Card>
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <Bell className="h-5 w-5" />
                    Bildirim Ayarları
                </CardTitle>
                <CardDescription>Email ve Slack bildirimleri</CardDescription>
            </CardHeader>
            <CardContent className="space-y-6">
                {isLoading ? (
                    <div className="space-y-4">
                        <Skeleton className="h-16 w-full" />
                        <Skeleton className="h-16 w-full" />
                    </div>
                ) : (
                    <>
                        {testMessage && (
                            <div className={`p-4 rounded-lg flex items-center gap-2 ${testMessage.type === 'success' ? 'bg-green-50 text-green-700' : 'bg-red-50 text-red-700'}`}>
                                {testMessage.type === 'success' ? <Shield className="h-4 w-4" /> : <AlertCircle className="h-4 w-4" />}
                                {testMessage.text}
                            </div>
                        )}

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Email Bildirimleri</Label>
                                <p className="text-sm text-muted-foreground">Kritik açıklık ve tarama sonuçları</p>
                            </div>
                            <Switch
                                checked={values.emailEnabled as boolean ?? true}
                                onCheckedChange={(checked) => setValues(prev => ({ ...prev, emailEnabled: checked }))}
                            />
                        </div>

                        {values.emailEnabled && (
                            <div className="p-4 border rounded-lg space-y-4">
                                <div className="flex gap-4 items-end">
                                    <div className="flex-1 space-y-2">
                                        <Label className="font-medium">Email Alıcıları</Label>
                                        <Input
                                            placeholder="admin@company.com, security@company.com"
                                            value={values.emailRecipients as string ?? ''}
                                            onChange={(e) => setValues(prev => ({ ...prev, emailRecipients: e.target.value }))}
                                        />
                                    </div>
                                    <Button variant="outline" onClick={handleTestEmail} disabled={sendTestEmail.isPending}>
                                        {sendTestEmail.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : 'Test Et'}
                                    </Button>
                                </div>
                            </div>
                        )}

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Slack Entegrasyonu</Label>
                                <p className="text-sm text-muted-foreground">#security-alerts kanalı</p>
                            </div>
                            <Switch
                                checked={values.slackEnabled as boolean ?? false}
                                onCheckedChange={(checked) => setValues(prev => ({ ...prev, slackEnabled: checked }))}
                            />
                        </div>

                        {values.slackEnabled && (
                            <div className="p-4 border rounded-lg space-y-4">
                                <div className="space-y-2">
                                    <Label className="font-medium">Slack Webhook URL</Label>
                                    <Input
                                        placeholder="https://hooks.slack.com/services/..."
                                        type="password"
                                        value={values.slackWebhookUrl as string ?? ''}
                                        onChange={(e) => setValues(prev => ({ ...prev, slackWebhookUrl: e.target.value }))}
                                    />
                                </div>
                                <div className="flex gap-4 items-end">
                                    <div className="flex-1 space-y-2">
                                        <Label className="font-medium">Kanal</Label>
                                        <Input
                                            placeholder="#security-alerts"
                                            value={values.slackChannel as string ?? ''}
                                            onChange={(e) => setValues(prev => ({ ...prev, slackChannel: e.target.value }))}
                                        />
                                    </div>
                                    <Button variant="outline" onClick={handleTestSlack} disabled={sendTestSlack.isPending}>
                                        {sendTestSlack.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : 'Test Et'}
                                    </Button>
                                </div>
                            </div>
                        )}

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Sadece Kritik</Label>
                                <p className="text-sm text-muted-foreground">Sadece kritik seviye bulgular için bildirim</p>
                            </div>
                            <Switch
                                checked={values.criticalOnly as boolean ?? false}
                                onCheckedChange={(checked) => setValues(prev => ({ ...prev, criticalOnly: checked }))}
                            />
                        </div>

                        <Button onClick={handleSave} disabled={updateSettings.isPending}>
                            {updateSettings.isPending ? (
                                <><Loader2 className="mr-2 h-4 w-4 animate-spin" />Kaydediliyor...</>
                            ) : (
                                <><Save className="mr-2 h-4 w-4" />Kaydet</>
                            )}
                        </Button>
                    </>
                )}
            </CardContent>
        </Card>
    );
}

// ===========================================
// Scanning Settings Tab
// ===========================================

function ScanningSettingsTab() {
    const { data, isLoading, error, refetch } = useSettings('scanning');
    const updateSettings = useUpdateSettings();
    const [values, setValues] = React.useState<Record<string, unknown>>({});

    React.useEffect(() => {
        if (data?.values) {
            setValues(data.values);
        }
    }, [data]);

    const handleSave = async () => {
        await updateSettings.mutateAsync({ category: 'scanning', values });
    };

    if (error) {
        return (
            <Card className="border-red-500/30">
                <CardContent className="py-8">
                    <div className="flex flex-col items-center text-center gap-4">
                        <AlertCircle className="h-12 w-12 text-red-500" />
                        <p className="text-red-500">Ayarlar yüklenemedi</p>
                        <Button variant="outline" onClick={() => refetch()}>Tekrar Dene</Button>
                    </div>
                </CardContent>
            </Card>
        );
    }

    return (
        <Card>
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <Calendar className="h-5 w-5" />
                    Tarama Ayarları
                </CardTitle>
                <CardDescription>Zamanlanmış taramalar ve profiller</CardDescription>
            </CardHeader>
            <CardContent className="space-y-6">
                {isLoading ? (
                    <div className="space-y-4">
                        <Skeleton className="h-16 w-full" />
                        <Skeleton className="h-16 w-full" />
                    </div>
                ) : (
                    <>
                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Maksimum Eşzamanlı Tarama</Label>
                                <p className="text-sm text-muted-foreground">Aynı anda çalışabilecek tarama sayısı</p>
                            </div>
                            <Input
                                type="number"
                                className="w-24"
                                value={values.maxConcurrentScans as number ?? 3}
                                onChange={(e) => setValues(prev => ({ ...prev, maxConcurrentScans: parseInt(e.target.value) }))}
                            />
                        </div>

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Tarama Zaman Aşımı</Label>
                                <p className="text-sm text-muted-foreground">Dakika cinsinden maksimum süre</p>
                            </div>
                            <Input
                                type="number"
                                className="w-24"
                                value={values.scanTimeoutMinutes as number ?? 120}
                                onChange={(e) => setValues(prev => ({ ...prev, scanTimeoutMinutes: parseInt(e.target.value) }))}
                            />
                        </div>

                        <div className="flex items-center justify-between p-4 border rounded-lg">
                            <div>
                                <Label className="font-medium">Otomatik Zamanlama</Label>
                                <p className="text-sm text-muted-foreground">Periyodik taramaları etkinleştir</p>
                            </div>
                            <Switch
                                checked={values.autoScheduleEnabled as boolean ?? true}
                                onCheckedChange={(checked) => setValues(prev => ({ ...prev, autoScheduleEnabled: checked }))}
                            />
                        </div>

                        {values.autoScheduleEnabled && (
                            <div className="p-4 border rounded-lg space-y-4">
                                <div className="grid grid-cols-2 gap-4">
                                    <div className="space-y-2">
                                        <Label className="font-medium">Haftalık ZAP Tarama Günü</Label>
                                        <Select
                                            value={values.weeklyZapDay as string ?? 'monday'}
                                            onValueChange={(val) => setValues(prev => ({ ...prev, weeklyZapDay: val }))}
                                        >
                                            <SelectTrigger>
                                                <SelectValue />
                                            </SelectTrigger>
                                            <SelectContent>
                                                <SelectItem value="monday">Pazartesi</SelectItem>
                                                <SelectItem value="tuesday">Salı</SelectItem>
                                                <SelectItem value="wednesday">Çarşamba</SelectItem>
                                                <SelectItem value="thursday">Perşembe</SelectItem>
                                                <SelectItem value="friday">Cuma</SelectItem>
                                                <SelectItem value="saturday">Cumartesi</SelectItem>
                                                <SelectItem value="sunday">Pazar</SelectItem>
                                            </SelectContent>
                                        </Select>
                                    </div>
                                    <div className="space-y-2">
                                        <Label className="font-medium">Saat</Label>
                                        <Input
                                            type="time"
                                            value={values.weeklyZapTime as string ?? '02:00'}
                                            onChange={(e) => setValues(prev => ({ ...prev, weeklyZapTime: e.target.value }))}
                                        />
                                    </div>
                                </div>
                                <div className="space-y-2">
                                    <Label className="font-medium">Günlük Nmap Tarama Saati</Label>
                                    <Input
                                        type="time"
                                        value={values.dailyNmapTime as string ?? '00:00'}
                                        onChange={(e) => setValues(prev => ({ ...prev, dailyNmapTime: e.target.value }))}
                                    />
                                </div>
                            </div>
                        )}

                        <Button onClick={handleSave} disabled={updateSettings.isPending}>
                            {updateSettings.isPending ? (
                                <><Loader2 className="mr-2 h-4 w-4 animate-spin" />Kaydediliyor...</>
                            ) : (
                                <><Save className="mr-2 h-4 w-4" />Kaydet</>
                            )}
                        </Button>
                    </>
                )}
            </CardContent>
        </Card>
    );
}

// ===========================================
// Main Page
// ===========================================

export default function SettingsPage() {
    return (
        <div className="space-y-6">
            {/* Header */}
            <div>
                <h1 className="text-3xl font-bold flex items-center gap-2">
                    <Settings className="h-8 w-8" />
                    Ayarlar
                </h1>
                <p className="text-muted-foreground">Platform yapılandırması ve yönetimi</p>
            </div>

            <Tabs defaultValue="general" className="space-y-4">
                <TabsList>
                    <TabsTrigger value="general">Genel</TabsTrigger>
                    <TabsTrigger value="notifications">Bildirimler</TabsTrigger>
                    <TabsTrigger value="scanning">Tarama</TabsTrigger>
                    <TabsTrigger value="users">Kullanıcılar</TabsTrigger>
                </TabsList>

                <TabsContent value="general">
                    <GeneralSettingsTab />
                </TabsContent>

                <TabsContent value="notifications">
                    <NotificationsSettingsTab />
                </TabsContent>

                <TabsContent value="scanning">
                    <ScanningSettingsTab />
                </TabsContent>

                <TabsContent value="users">
                    <Card>
                        <CardHeader>
                            <CardTitle className="flex items-center gap-2">
                                <Users className="h-5 w-5" />
                                Kullanıcı Yönetimi
                            </CardTitle>
                            <CardDescription>Rol ve yetki yönetimi</CardDescription>
                        </CardHeader>
                        <CardContent>
                            <p className="text-muted-foreground">SSO entegrasyonu ile kullanıcılar otomatik senkronize edilir.</p>
                        </CardContent>
                    </Card>
                </TabsContent>
            </Tabs>
        </div>
    );
}
