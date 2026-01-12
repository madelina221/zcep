'use client';

import * as React from 'react';
import { useRouter } from 'next/navigation';
import { Shield, Lock, User, AlertCircle, ArrowRight, ArrowLeft } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { useAuth } from '@/providers/auth-provider';

type LoginStep = 'email' | 'password';

export default function LoginPage() {
    const [step, setStep] = React.useState<LoginStep>('email');
    const [email, setEmail] = React.useState('');
    const [password, setPassword] = React.useState('');
    const [error, setError] = React.useState('');
    const [isLoading, setIsLoading] = React.useState(false);
    const { login, isAuthenticated } = useAuth();
    const router = useRouter();

    // Redirect if already authenticated
    React.useEffect(() => {
        if (isAuthenticated) {
            router.push('/dashboard');
        }
    }, [isAuthenticated, router]);

    const API_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

    const handleDiscovery = async (e: React.FormEvent) => {
        e.preventDefault();
        setError('');
        setIsLoading(true);

        try {
            // Check for SSO via Discovery Endpoint
            const response = await fetch(`${API_URL}/auth/sso/discovery`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email }),
            });

            if (!response.ok) {
                // Should fall back to password flow (either user not found or not SSO)
                setStep('password');
            } else {
                const data = await response.json();
                if (data.flow === 'sso' && data.redirectUrl) {
                    window.location.href = data.redirectUrl;
                    return; // Don't stop loading indicator while redirecting
                } else {
                    setStep('password');
                }
            }
        } catch (err) {
            console.error('Discovery failed', err);
            // Fallback to password flow on error
            setStep('password');
        } finally {
            // If we didn't redirect, stop loading
            // We use a check on window.location to guess if we are redirecting
            // But checking step is safer for internal state
            if (step !== 'email') {
                // Wait, step change won't reflect immediately in 'step' variable here due to closure?
                // Actually setStep triggers re-render. 
                // But we should turn off loading if we are NOT redirecting.
                // If we are here, we finished the fetch.
                // If we redirected, the page acts as unloading? No, href change takes time.
                setIsLoading(false);
            } else {
                // If checking discovery, we want to stop loading unless redirecting
                // If we are redirecting, we return early above? No, we return inside the if.
                // So if we are here, we are NOT redirecting.
                setIsLoading(false);
            }
        }
    };

    const handleLogin = async (e: React.FormEvent) => {
        e.preventDefault();
        setError('');
        setIsLoading(true);

        try {
            const success = await login(email, password);

            if (!success) {
                setError('Geçersiz kullanıcı adı veya şifre');
                setIsLoading(false);
            } else {
                // Login successful, AuthProvider is redirecting.
                // We keep loading state true to show transition.
                // But safety fallback:
                setTimeout(() => {
                    if (window.location.pathname === '/login') setIsLoading(false);
                }, 5000);
            }
        } catch (error) {
            setError('Bir hata oluştu');
            setIsLoading(false);
        }
    };

    return (
        <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-background via-background to-primary/5 p-4">
            <Card className="w-full max-w-md">
                <CardHeader className="text-center">
                    <div className="flex justify-center mb-4">
                        <div className="p-3 rounded-full bg-primary/10">
                            <Shield className="h-10 w-10 text-primary" />
                        </div>
                    </div>
                    <CardTitle className="text-2xl">Z-CEP</CardTitle>
                    <CardDescription>
                        Zorlu Continuous Exposure Platform
                    </CardDescription>
                </CardHeader>
                <CardContent>

                    {error && (
                        <div className="flex items-center gap-2 p-3 text-sm text-red-500 bg-red-500/10 rounded-lg mb-4">
                            <AlertCircle className="h-4 w-4" />
                            {error}
                        </div>
                    )}

                    {step === 'email' ? (
                        <form onSubmit={handleDiscovery} className="space-y-4">
                            <div className="space-y-2">
                                <div className="relative">
                                    <User className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                                    <Input
                                        type="email"
                                        placeholder="E-posta Adresi"
                                        value={email}
                                        onChange={(e) => setEmail(e.target.value)}
                                        className="pl-10 h-12"
                                        required
                                        autoFocus
                                    />
                                </div>
                                <p className="text-xs text-muted-foreground ml-1">
                                    Kurumsal e-posta adresinizi giriniz.
                                </p>
                            </div>

                            <Button type="submit" className="w-full h-12" disabled={isLoading}>
                                {isLoading ? (
                                    <span className="flex items-center gap-2">
                                        <span className="h-4 w-4 animate-spin rounded-full border-2 border-current border-t-transparent" />
                                        Kontrol ediliyor...
                                    </span>
                                ) : (
                                    <span className="flex items-center gap-2">
                                        Devam Et <ArrowRight className="h-4 w-4" />
                                    </span>
                                )}
                            </Button>
                        </form>
                    ) : (
                        <form onSubmit={handleLogin} className="space-y-4">
                            <div className="flex items-center justify-between bg-muted/50 p-3 rounded-lg text-sm mb-4">
                                <span className="font-medium text-foreground">{email}</span>
                                <button
                                    type="button"
                                    onClick={() => { setStep('email'); setError(''); setPassword(''); }}
                                    className="text-primary hover:underline text-xs"
                                >
                                    Değiştir
                                </button>
                            </div>

                            <div className="space-y-2">
                                <div className="relative">
                                    <Lock className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                                    <Input
                                        type="password"
                                        placeholder="Şifre"
                                        value={password}
                                        onChange={(e) => setPassword(e.target.value)}
                                        className="pl-10 h-12"
                                        required
                                        autoFocus
                                    />
                                </div>
                            </div>

                            <Button type="submit" className="w-full h-12" disabled={isLoading}>
                                {isLoading ? (
                                    <span className="flex items-center gap-2">
                                        <span className="h-4 w-4 animate-spin rounded-full border-2 border-current border-t-transparent" />
                                        Giriş yapılıyor...
                                    </span>
                                ) : (
                                    'Giriş Yap'
                                )}
                            </Button>

                            <Button
                                type="button"
                                variant="ghost"
                                className="w-full"
                                onClick={() => setStep('email')}
                            >
                                <ArrowLeft className="mr-2 h-4 w-4" />
                                Geri Dön
                            </Button>
                        </form>
                    )}

                    <p className="mt-6 text-center text-xs text-muted-foreground">
                        Güvenlik Operasyonları Merkezi v1.0
                    </p>
                </CardContent>
            </Card>
        </div>
    );
}
