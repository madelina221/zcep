'use client';

import * as React from 'react';
import { useRouter } from 'next/navigation';
import Link from 'next/link';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Shield, Check, Loader2, Building2, User, Mail, Lock, Globe, ArrowRight, ArrowLeft } from 'lucide-react';
import { Progress } from '@/components/ui/progress';

const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

type Step = 'company' | 'admin' | 'confirm';

export default function RegisterPage() {
    const router = useRouter();
    const [step, setStep] = React.useState<Step>('company');
    const [isLoading, setIsLoading] = React.useState(false);
    const [error, setError] = React.useState<string | null>(null);
    const [subdomainAvailable, setSubdomainAvailable] = React.useState<boolean | null>(null);
    const [checkingSubdomain, setCheckingSubdomain] = React.useState(false);

    // Form data
    const [formData, setFormData] = React.useState({
        companyName: '',
        subdomain: '',
        adminName: '',
        adminEmail: '',
        password: '',
        confirmPassword: '',
    });

    // Subdomain check with debounce
    React.useEffect(() => {
        if (formData.subdomain.length < 3) {
            setSubdomainAvailable(null);
            return;
        }

        const timer = setTimeout(async () => {
            setCheckingSubdomain(true);
            try {
                const res = await fetch(`${API_URL}/onboarding/check-subdomain/${formData.subdomain}`);
                const data = await res.json();
                setSubdomainAvailable(data.available);
            } catch {
                setSubdomainAvailable(null);
            } finally {
                setCheckingSubdomain(false);
            }
        }, 500);

        return () => clearTimeout(timer);
    }, [formData.subdomain]);

    const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
        setError(null);
    };

    const handleSubdomainChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const value = e.target.value.toLowerCase().replace(/[^a-z0-9-]/g, '');
        setFormData(prev => ({ ...prev, subdomain: value }));
        setSubdomainAvailable(null);
    };

    const canProceed = () => {
        switch (step) {
            case 'company':
                return formData.companyName.length >= 2 &&
                    formData.subdomain.length >= 3 &&
                    subdomainAvailable === true;
            case 'admin':
                return formData.adminName.length >= 2 &&
                    formData.adminEmail.includes('@') &&
                    formData.password.length >= 6 &&
                    formData.password === formData.confirmPassword;
            case 'confirm':
                return true;
            default:
                return false;
        }
    };

    const nextStep = () => {
        if (step === 'company') setStep('admin');
        else if (step === 'admin') setStep('confirm');
        else handleSubmit();
    };

    const prevStep = () => {
        if (step === 'admin') setStep('company');
        else if (step === 'confirm') setStep('admin');
    };

    const handleSubmit = async () => {
        setIsLoading(true);
        setError(null);

        try {
            const res = await fetch(`${API_URL}/onboarding/register`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    companyName: formData.companyName,
                    subdomain: formData.subdomain,
                    adminName: formData.adminName,
                    adminEmail: formData.adminEmail,
                    password: formData.password,
                }),
            });

            const data = await res.json();

            if (!res.ok) {
                throw new Error(data.error || 'Registration failed');
            }

            // Success - redirect to login
            router.push(`/login?registered=true&subdomain=${formData.subdomain}`);
        } catch (err) {
            setError(err instanceof Error ? err.message : 'An error occurred');
        } finally {
            setIsLoading(false);
        }
    };

    const stepProgress = {
        company: 33,
        admin: 66,
        confirm: 100,
    };

    return (
        <div className="min-h-screen bg-gradient-to-br from-slate-900 via-slate-800 to-slate-900 flex items-center justify-center p-4">
            <div className="w-full max-w-lg">
                {/* Logo */}
                <div className="text-center mb-8">
                    <div className="inline-flex items-center gap-2 text-white">
                        <Shield className="h-10 w-10 text-blue-500" />
                        <span className="text-3xl font-bold">Z-CEP</span>
                    </div>
                    <p className="text-slate-400 mt-2">Enterprise Security Platform</p>
                </div>

                <Card className="border-slate-700 bg-slate-800/50 backdrop-blur">
                    <CardHeader>
                        <CardTitle className="text-white">Yeni Hesap Oluştur</CardTitle>
                        <CardDescription>
                            14 günlük ücretsiz deneme ile başlayın
                        </CardDescription>
                    </CardHeader>
                    <CardContent className="space-y-6">
                        {/* Progress */}
                        <div>
                            <Progress value={stepProgress[step]} className="h-2" />
                            <div className="flex justify-between mt-2 text-xs text-slate-400">
                                <span className={step === 'company' ? 'text-blue-400 font-medium' : ''}>1. Firma</span>
                                <span className={step === 'admin' ? 'text-blue-400 font-medium' : ''}>2. Yönetici</span>
                                <span className={step === 'confirm' ? 'text-blue-400 font-medium' : ''}>3. Onay</span>
                            </div>
                        </div>

                        {/* Error */}
                        {error && (
                            <div className="p-3 bg-red-500/10 border border-red-500/30 rounded-lg text-red-400 text-sm">
                                {error}
                            </div>
                        )}

                        {/* Step 1: Company Info */}
                        {step === 'company' && (
                            <div className="space-y-4">
                                <div className="space-y-2">
                                    <Label htmlFor="companyName" className="text-slate-200">
                                        <Building2 className="h-4 w-4 inline mr-2" />
                                        Firma Adı
                                    </Label>
                                    <Input
                                        id="companyName"
                                        name="companyName"
                                        placeholder="Örn: Acme Corp"
                                        value={formData.companyName}
                                        onChange={handleChange}
                                        className="bg-slate-700 border-slate-600"
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="subdomain" className="text-slate-200">
                                        <Globe className="h-4 w-4 inline mr-2" />
                                        Subdomain
                                    </Label>
                                    <div className="flex items-center gap-2">
                                        <Input
                                            id="subdomain"
                                            name="subdomain"
                                            placeholder="firma-adi"
                                            value={formData.subdomain}
                                            onChange={handleSubdomainChange}
                                            className="bg-slate-700 border-slate-600"
                                        />
                                        <span className="text-slate-400 whitespace-nowrap">.zcep.io</span>
                                    </div>
                                    {checkingSubdomain && (
                                        <p className="text-xs text-slate-400">Kontrol ediliyor...</p>
                                    )}
                                    {!checkingSubdomain && subdomainAvailable === true && (
                                        <p className="text-xs text-green-400 flex items-center gap-1">
                                            <Check className="h-3 w-3" /> Subdomain kullanılabilir
                                        </p>
                                    )}
                                    {!checkingSubdomain && subdomainAvailable === false && (
                                        <p className="text-xs text-red-400">Bu subdomain zaten alınmış</p>
                                    )}
                                </div>
                            </div>
                        )}

                        {/* Step 2: Admin Info */}
                        {step === 'admin' && (
                            <div className="space-y-4">
                                <div className="space-y-2">
                                    <Label htmlFor="adminName" className="text-slate-200">
                                        <User className="h-4 w-4 inline mr-2" />
                                        Ad Soyad
                                    </Label>
                                    <Input
                                        id="adminName"
                                        name="adminName"
                                        placeholder="Örn: Ahmet Yılmaz"
                                        value={formData.adminName}
                                        onChange={handleChange}
                                        className="bg-slate-700 border-slate-600"
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="adminEmail" className="text-slate-200">
                                        <Mail className="h-4 w-4 inline mr-2" />
                                        E-posta
                                    </Label>
                                    <Input
                                        id="adminEmail"
                                        name="adminEmail"
                                        type="email"
                                        placeholder="ornek@firma.com"
                                        value={formData.adminEmail}
                                        onChange={handleChange}
                                        className="bg-slate-700 border-slate-600"
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="password" className="text-slate-200">
                                        <Lock className="h-4 w-4 inline mr-2" />
                                        Şifre
                                    </Label>
                                    <Input
                                        id="password"
                                        name="password"
                                        type="password"
                                        placeholder="En az 6 karakter"
                                        value={formData.password}
                                        onChange={handleChange}
                                        className="bg-slate-700 border-slate-600"
                                    />
                                </div>

                                <div className="space-y-2">
                                    <Label htmlFor="confirmPassword" className="text-slate-200">
                                        <Lock className="h-4 w-4 inline mr-2" />
                                        Şifre Tekrar
                                    </Label>
                                    <Input
                                        id="confirmPassword"
                                        name="confirmPassword"
                                        type="password"
                                        placeholder="Şifreyi tekrar girin"
                                        value={formData.confirmPassword}
                                        onChange={handleChange}
                                        className="bg-slate-700 border-slate-600"
                                    />
                                    {formData.password && formData.confirmPassword &&
                                        formData.password !== formData.confirmPassword && (
                                            <p className="text-xs text-red-400">Şifreler eşleşmiyor</p>
                                        )}
                                </div>
                            </div>
                        )}

                        {/* Step 3: Confirmation */}
                        {step === 'confirm' && (
                            <div className="space-y-4">
                                <div className="p-4 bg-slate-700/50 rounded-lg space-y-3">
                                    <h3 className="font-medium text-white">Hesap Özeti</h3>
                                    <div className="grid grid-cols-2 gap-2 text-sm">
                                        <span className="text-slate-400">Firma:</span>
                                        <span className="text-white">{formData.companyName}</span>
                                        <span className="text-slate-400">Portal:</span>
                                        <span className="text-white">{formData.subdomain}.zcep.io</span>
                                        <span className="text-slate-400">Yönetici:</span>
                                        <span className="text-white">{formData.adminName}</span>
                                        <span className="text-slate-400">E-posta:</span>
                                        <span className="text-white">{formData.adminEmail}</span>
                                    </div>
                                </div>

                                <div className="p-4 bg-blue-500/10 border border-blue-500/30 rounded-lg">
                                    <p className="text-sm text-blue-300">
                                        <strong>14 günlük ücretsiz deneme</strong> ile başlıyorsunuz.
                                        Deneme süresince tüm özellikler aktif olacak.
                                    </p>
                                </div>

                                <Badge className="bg-green-500/10 text-green-400 border-green-500/30">
                                    Free Plan • 5 varlık • 10 tarama/ay
                                </Badge>
                            </div>
                        )}

                        {/* Navigation */}
                        <div className="flex gap-3">
                            {step !== 'company' && (
                                <Button variant="outline" onClick={prevStep} className="flex-1">
                                    <ArrowLeft className="h-4 w-4 mr-2" />
                                    Geri
                                </Button>
                            )}
                            <Button
                                onClick={nextStep}
                                disabled={!canProceed() || isLoading}
                                className="flex-1"
                            >
                                {isLoading ? (
                                    <>
                                        <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                                        Kaydediliyor...
                                    </>
                                ) : step === 'confirm' ? (
                                    <>
                                        <Check className="h-4 w-4 mr-2" />
                                        Hesap Oluştur
                                    </>
                                ) : (
                                    <>
                                        Devam
                                        <ArrowRight className="h-4 w-4 ml-2" />
                                    </>
                                )}
                            </Button>
                        </div>

                        {/* Login link */}
                        <div className="text-center text-sm text-slate-400">
                            Zaten hesabınız var mı?{' '}
                            <Link href="/login" className="text-blue-400 hover:underline">
                                Giriş yapın
                            </Link>
                        </div>
                    </CardContent>
                </Card>
            </div>
        </div>
    );
}
