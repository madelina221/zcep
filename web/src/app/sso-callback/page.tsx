'use client';

import { Suspense, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Shield, CheckCircle, AlertCircle } from 'lucide-react';
import { Card, CardContent } from '@/components/ui/card';

function SSOCallbackContent() {
    const [status, setStatus] = useState<'loading' | 'success' | 'error'>('loading');
    const [message, setMessage] = useState('SSO doğrulanıyor...');
    const router = useRouter();
    const searchParams = useSearchParams();

    useEffect(() => {
        const token = searchParams.get('token');
        const refreshToken = searchParams.get('refreshToken');

        if (token) {
            // Store tokens in localStorage
            localStorage.setItem('zcep_token', token);
            if (refreshToken) {
                localStorage.setItem('zcep_refresh_token', refreshToken);
            }

            setStatus('success');
            setMessage('Giriş başarılı! Yönlendiriliyorsunuz...');

            // Redirect to dashboard after short delay
            setTimeout(() => {
                // Use window.location.href to force a full reload so AuthProvider re-initializes
                window.location.href = '/dashboard';
            }, 1000);
        } else {
            setStatus('error');
            setMessage('SSO token alınamadı. Lütfen tekrar deneyin.');
        }
    }, [searchParams, router]);

    return (
        <div className="flex flex-col items-center text-center gap-4">
            <div className="p-3 rounded-full bg-primary/10">
                <Shield className="h-10 w-10 text-primary" />
            </div>

            {status === 'loading' && (
                <>
                    <div className="h-8 w-8 animate-spin rounded-full border-4 border-primary border-t-transparent" />
                    <p className="text-muted-foreground">{message}</p>
                </>
            )}

            {status === 'success' && (
                <>
                    <CheckCircle className="h-12 w-12 text-green-500" />
                    <p className="text-green-500 font-medium">{message}</p>
                </>
            )}

            {status === 'error' && (
                <>
                    <AlertCircle className="h-12 w-12 text-red-500" />
                    <p className="text-red-500">{message}</p>
                    <button
                        onClick={() => router.push('/login')}
                        className="text-primary underline"
                    >
                        Giriş sayfasına dön
                    </button>
                </>
            )}
        </div>
    );
}

function LoadingFallback() {
    return (
        <div className="flex flex-col items-center text-center gap-4">
            <div className="p-3 rounded-full bg-primary/10">
                <Shield className="h-10 w-10 text-primary" />
            </div>
            <div className="h-8 w-8 animate-spin rounded-full border-4 border-primary border-t-transparent" />
            <p className="text-muted-foreground">Yükleniyor...</p>
        </div>
    );
}

export default function SSOCallbackPage() {
    return (
        <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-background via-background to-primary/5 p-4">
            <Card className="w-full max-w-md">
                <CardContent className="pt-8 pb-8">
                    <Suspense fallback={<LoadingFallback />}>
                        <SSOCallbackContent />
                    </Suspense>
                </CardContent>
            </Card>
        </div>
    );
}
