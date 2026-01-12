'use client';

import * as React from 'react';
import { useRouter } from 'next/navigation';
import type { User } from '@/types';

interface AuthContextType {
    user: User | null;
    token: string | null;
    isAuthenticated: boolean;
    isLoading: boolean;
    login: (username: string, password: string) => Promise<boolean>;
    loginWithSSO: () => void;
    logout: () => void;
}

const AuthContext = React.createContext<AuthContextType | undefined>(undefined);

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000/api';

export function AuthProvider({ children }: { children: React.ReactNode }) {
    const [user, setUser] = React.useState<User | null>(null);
    const [token, setToken] = React.useState<string | null>(null);
    const [isLoading, setIsLoading] = React.useState(true);
    const router = useRouter();

    // Check for existing token on mount
    React.useEffect(() => {
        const storedToken = localStorage.getItem('zcep_token');
        if (storedToken) {
            setToken(storedToken);
            fetchUser(storedToken);
        } else {
            setIsLoading(false);
        }
    }, []);

    const fetchUser = async (accessToken: string) => {
        try {
            const response = await fetch(`${API_BASE_URL}/auth/me`, {
                headers: {
                    Authorization: `Bearer ${accessToken}`,
                },
            });

            if (response.ok) {
                const data = await response.json();
                setUser(data.data);
            } else {
                // Token invalid, clear it
                localStorage.removeItem('zcep_token');
                setToken(null);
            }
        } catch (error) {
            console.error('Failed to fetch user:', error);
            localStorage.removeItem('zcep_token');
            setToken(null);
        } finally {
            setIsLoading(false);
        }
    };

    const login = async (username: string, password: string): Promise<boolean> => {
        try {
            const response = await fetch(`${API_BASE_URL}/auth/login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({ username, password }),
            });

            const data = await response.json();

            if (response.ok && data.data?.accessToken) {
                const accessToken = data.data.accessToken;
                localStorage.setItem('zcep_token', accessToken);
                setToken(accessToken);
                setUser(data.data.user);
                router.push('/dashboard');
                return true;
            }

            return false;
        } catch (error) {
            console.error('Login error:', error);
            return false;
        }
    };

    const loginWithSSO = () => {
        window.location.href = `${API_BASE_URL}/auth/sso/login`;
    };

    const logout = async () => {
        try {
            // Clear local state first
            localStorage.removeItem('zcep_token');
            setToken(null);
            setUser(null);

            if (token) {
                try {
                    const response = await fetch(`${API_BASE_URL}/auth/logout`, {
                        method: 'POST',
                        headers: {
                            Authorization: `Bearer ${token}`,
                        },
                    });

                    if (response.ok && response.status === 200) {
                        const data = await response.json();
                        console.log("Logout response data:", data); // Debug log

                        if (data.redirectUrl) {
                            console.log("Redirecting to SSO logout:", data.redirectUrl); // Debug log
                            // Redirect to SSO logout
                            window.location.href = data.redirectUrl;
                            return;
                        }
                    } else {
                        console.log("Logout response not OK or not 200:", response.status); // Debug log
                    }
                } catch (error) {
                    console.error('Logout API error:', error);
                }
            }

            console.log("No SSO redirect, falling back to local login"); // Debug log
            // Fallback to local login page if no SSO redirect
            router.push('/login');
        } catch (error) {
            console.error('Logout error:', error);
            // Ensure we at least redirect locally on error
            router.push('/login');
        }
    };

    return (
        <AuthContext.Provider
            value={{
                user,
                token,
                isAuthenticated: !!user,
                isLoading,
                login,
                loginWithSSO,
                logout,
            }}
        >
            {children}
        </AuthContext.Provider>
    );
}

export function useAuth() {
    const context = React.useContext(AuthContext);
    if (context === undefined) {
        throw new Error('useAuth must be used within an AuthProvider');
    }
    return context;
}
