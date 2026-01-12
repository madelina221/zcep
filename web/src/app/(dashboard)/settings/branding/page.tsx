'use client';

import * as React from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import {
    Palette, Globe, Building2, Save, Loader2, Check, AlertCircle, Trash2
} from 'lucide-react';
import { useAuth } from '@/providers/auth-provider';

const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

interface Branding {
    name: string;
    subdomain: string;
    customDomain?: string;
    logoUrl?: string;
    primaryColor: string;
    timezone: string;
}

const colorPresets = [
    { name: 'Mavi', value: '#3b82f6' },
    { name: 'Mor', value: '#8b5cf6' },
    { name: 'Yeşil', value: '#22c55e' },
    { name: 'Turuncu', value: '#f97316' },
    { name: 'Kırmızı', value: '#ef4444' },
    { name: 'Pembe', value: '#ec4899' },
    { name: 'Cyan', value: '#06b6d4' },
];

export default function BrandingPage() {
    const { token } = useAuth();
    const [branding, setBranding] = React.useState<Branding | null>(null);
    const [isLoading, setIsLoading] = React.useState(true);
    const [isSaving, setIsSaving] = React.useState(false);
    const [saveSuccess, setSaveSuccess] = React.useState(false);
    const [error, setError] = React.useState<string | null>(null);

    // Form state
    const [formData, setFormData] = React.useState({
        name: '',
        logoUrl: '',
        primaryColor: '#3b82f6',
        timezone: 'Europe/Istanbul',
    });
    const [customDomain, setCustomDomain] = React.useState('');

    const fetchBranding = React.useCallback(async () => {
        if (!token) return;
        setIsLoading(true);
        try {
            const res = await fetch(`${API_URL}/tenant/branding`, {
                headers: { Authorization: `Bearer ${token}` }
            });
            if (res.ok) {
                const data = await res.json();
                setBranding(data);
                setFormData({
                    name: data.name,
                    logoUrl: data.logoUrl || '',
                    primaryColor: data.primaryColor,
                    timezone: data.timezone,
                });
            }
        } catch (error) {
            console.error('Failed to fetch branding:', error);
        } finally {
            setIsLoading(false);
        }
    }, [token]);

    React.useEffect(() => {
        fetchBranding();
    }, [fetchBranding]);

    const handleSave = async () => {
        if (!token) return;
        setIsSaving(true);
        setError(null);
        setSaveSuccess(false);

        try {
            const res = await fetch(`${API_URL}/tenant/branding`, {
                method: 'PATCH',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify(formData)
            });

            if (res.ok) {
                setSaveSuccess(true);
                setTimeout(() => setSaveSuccess(false), 3000);
                fetchBranding();
            } else {
                const data = await res.json();
                setError(data.error || 'Failed to save');
            }
        } catch (err) {
            setError('An error occurred');
        } finally {
            setIsSaving(false);
        }
    };

    const handleSetCustomDomain = async () => {
        if (!token || !customDomain) return;
        setError(null);

        try {
            const res = await fetch(`${API_URL}/tenant/branding/custom-domain`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    Authorization: `Bearer ${token}`
                },
                body: JSON.stringify({ domain: customDomain })
            });

            if (res.ok) {
                fetchBranding();
                setCustomDomain('');
            } else {
                const data = await res.json();
                setError(data.error || 'Failed to set domain');
            }
        } catch (err) {
            setError('An error occurred');
        }
    };

    const handleRemoveCustomDomain = async () => {
        if (!token) return;

        try {
            const res = await fetch(`${API_URL}/tenant/branding/custom-domain`, {
                method: 'DELETE',
                headers: { Authorization: `Bearer ${token}` }
            });

            if (res.ok) {
                fetchBranding();
            }
        } catch (err) {
            setError('An error occurred');
        }
    };

    return (
        <div className="space-y-6 p-6">
            {/* Header */}
            <div>
                <h1 className="text-3xl font-bold flex items-center gap-2">
                    <Palette className="h-8 w-8" />
                    Marka Ayarları
                </h1>
                <p className="text-muted-foreground">Logo, renk ve domain ayarlarınızı yönetin</p>
            </div>

            {error && (
                <div className="p-3 bg-red-500/10 border border-red-500/30 rounded-lg text-red-500 flex items-center gap-2">
                    <AlertCircle className="h-4 w-4" />
                    {error}
                </div>
            )}

            <div className="grid grid-cols-2 gap-6">
                {/* Branding Settings */}
                <Card>
                    <CardHeader>
                        <CardTitle className="flex items-center gap-2">
                            <Building2 className="h-5 w-5" />
                            Organizasyon Bilgileri
                        </CardTitle>
                        <CardDescription>Firmanızın görünümünü özelleştirin</CardDescription>
                    </CardHeader>
                    <CardContent className="space-y-4">
                        {isLoading ? (
                            <Skeleton className="h-40" />
                        ) : (
                            <>
                                <div className="space-y-2">
                                    <Label htmlFor="name">Firma Adı</Label>
                                    <Input
                                        id="name"
                                        value={formData.name}
                                        onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="logoUrl">Logo URL</Label>
                                    <Input
                                        id="logoUrl"
                                        placeholder="https://..."
                                        value={formData.logoUrl}
                                        onChange={(e) => setFormData({ ...formData, logoUrl: e.target.value })}
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label>Tema Rengi</Label>
                                    <div className="flex gap-2">
                                        {colorPresets.map((color) => (
                                            <button
                                                key={color.value}
                                                className={`w-8 h-8 rounded-full border-2 transition-all ${formData.primaryColor === color.value
                                                    ? 'border-white scale-110'
                                                    : 'border-transparent'
                                                    }`}
                                                style={{ backgroundColor: color.value }}
                                                onClick={() => setFormData({ ...formData, primaryColor: color.value })}
                                                title={color.name}
                                            />
                                        ))}
                                        <Input
                                            type="color"
                                            value={formData.primaryColor}
                                            onChange={(e) => setFormData({ ...formData, primaryColor: e.target.value })}
                                            className="w-8 h-8 p-0 border-0 cursor-pointer"
                                        />
                                    </div>
                                </div>

                                <Button onClick={handleSave} disabled={isSaving} className="w-full">
                                    {isSaving ? (
                                        <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                                    ) : saveSuccess ? (
                                        <Check className="h-4 w-4 mr-2" />
                                    ) : (
                                        <Save className="h-4 w-4 mr-2" />
                                    )}
                                    {saveSuccess ? 'Kaydedildi!' : 'Kaydet'}
                                </Button>
                            </>
                        )}
                    </CardContent>
                </Card>

                {/* Custom Domain */}
                <Card>
                    <CardHeader>
                        <CardTitle className="flex items-center gap-2">
                            <Globe className="h-5 w-5" />
                            Özel Domain
                        </CardTitle>
                        <CardDescription>Kendi domain'inizi kullanın</CardDescription>
                    </CardHeader>
                    <CardContent className="space-y-4">
                        {isLoading ? (
                            <Skeleton className="h-40" />
                        ) : branding?.customDomain ? (
                            <div className="space-y-4">
                                <div className="p-4 bg-green-500/10 border border-green-500/30 rounded-lg">
                                    <p className="text-sm text-green-500 mb-2">Aktif Domain</p>
                                    <p className="font-mono font-bold">{branding.customDomain}</p>
                                </div>
                                <Button
                                    variant="destructive"
                                    onClick={handleRemoveCustomDomain}
                                    className="w-full"
                                >
                                    <Trash2 className="h-4 w-4 mr-2" />
                                    Domain'i Kaldır
                                </Button>
                            </div>
                        ) : (
                            <div className="space-y-4">
                                <div className="p-4 bg-muted rounded-lg">
                                    <p className="text-sm mb-2">Mevcut Adres:</p>
                                    <p className="font-mono">{branding?.subdomain}.zcep.io</p>
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="customDomain">Yeni Domain</Label>
                                    <Input
                                        id="customDomain"
                                        placeholder="security.yourcompany.com"
                                        value={customDomain}
                                        onChange={(e) => setCustomDomain(e.target.value)}
                                    />
                                </div>

                                <Button
                                    onClick={handleSetCustomDomain}
                                    disabled={!customDomain}
                                    className="w-full"
                                >
                                    <Globe className="h-4 w-4 mr-2" />
                                    Domain Ekle
                                </Button>

                                <div className="text-xs text-muted-foreground space-y-1">
                                    <p>1. DNS'de CNAME kaydı ekleyin: {branding?.subdomain}.zcep.io</p>
                                    <p>2. SSL otomatik olarak sağlanır</p>
                                </div>
                            </div>
                        )}

                        <Badge variant="outline" className="mt-4">
                            Pro veya Enterprise plan gerektirir
                        </Badge>
                    </CardContent>
                </Card>
            </div>
        </div>
    );
}
