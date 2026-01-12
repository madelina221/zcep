'use client';

import * as React from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import {
    Shield,
    Server,
    Scan,
    Bug,
    FileText,
    Settings,
    LayoutDashboard,
    Bell,
    ChevronDown,
    LogOut,
    User,
} from 'lucide-react';
import { cn } from '@/lib/utils';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Separator } from '@/components/ui/separator';
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip';

import { useAuth } from '@/providers/auth-provider';
import { ModeToggle } from '@/components/theme-toggle';

interface NavItem {
    title: string;
    href: string;
    icon: React.ElementType;
    badge?: number;
    roles?: string[];
}

const navItems: NavItem[] = [
    { title: 'Dashboard', href: '/dashboard', icon: LayoutDashboard },
    { title: 'Varlıklar', href: '/assets', icon: Server },
    { title: 'Taramalar', href: '/scans', icon: Scan },
    { title: 'Açıklar', href: '/vulnerabilities', icon: Bug, badge: 12 },
    { title: 'Raporlar', href: '/reports', icon: FileText },
    { title: 'Platform Yönetimi', href: '/admin', icon: Shield, roles: ['PlatformAdmin'] },
    { title: 'Ayarlar', href: '/settings', icon: Settings, roles: ['PlatformAdmin', 'SecurityAdmin'] },
];

interface AppShellProps {
    children: React.ReactNode;
}

export function AppShell({ children }: AppShellProps) {
    const pathname = usePathname();
    const [collapsed, setCollapsed] = React.useState(false);
    const { user, logout } = useAuth();

    const userInitials = user?.displayName
        ?.split(' ')
        .map((n) => n[0])
        .join('')
        .toUpperCase()
        .slice(0, 2) || 'U';

    return (
        <TooltipProvider>
            <div className="min-h-screen bg-background flex">
                {/* Sidebar */}
                <aside
                    className={cn(
                        'fixed left-0 top-0 z-40 h-screen border-r bg-card transition-all duration-300',
                        collapsed ? 'w-16' : 'w-64'
                    )}
                >
                    {/* Logo */}
                    <div className="flex h-16 items-center justify-between px-4 border-b">
                        {!collapsed && (
                            <Link href="/dashboard" className="flex items-center gap-2">
                                <Shield className="h-8 w-8 text-primary" />
                                <span className="font-bold text-xl">Z-CEP</span>
                            </Link>
                        )}
                        {collapsed && (
                            <Link href="/dashboard">
                                <Shield className="h-8 w-8 text-primary mx-auto" />
                            </Link>
                        )}
                    </div>

                    {/* Environment Badge */}
                    <div className="px-4 py-2">
                        <Badge variant="outline" className="w-full justify-center bg-yellow-500/10 text-yellow-600 border-yellow-500/30">
                            DEV
                        </Badge>
                    </div>

                    {/* Navigation */}
                    <nav className="flex-1 px-2 py-4 space-y-1">
                        {navItems.map((item) => {
                            const isActive = pathname === item.href || pathname.startsWith(item.href + '/');
                            const Icon = item.icon;

                            // Role-based visibility
                            if (item.roles && user?.role && !item.roles.includes(user.role)) {
                                return null;
                            }

                            if (collapsed) {
                                return (
                                    <Tooltip key={item.href} delayDuration={0}>
                                        <TooltipTrigger asChild>
                                            <Link
                                                href={item.href}
                                                className={cn(
                                                    'flex items-center justify-center h-10 w-full rounded-md transition-colors relative',
                                                    isActive
                                                        ? 'bg-primary text-primary-foreground'
                                                        : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground'
                                                )}
                                            >
                                                <Icon className="h-5 w-5" />
                                                {item.badge && (
                                                    <span className="absolute -top-1 -right-1 h-4 w-4 rounded-full bg-red-500 text-[10px] text-white flex items-center justify-center">
                                                        {item.badge}
                                                    </span>
                                                )}
                                            </Link>
                                        </TooltipTrigger>
                                        <TooltipContent side="right">{item.title}</TooltipContent>
                                    </Tooltip>
                                );
                            }

                            return (
                                <Link
                                    key={item.href}
                                    href={item.href}
                                    className={cn(
                                        'flex items-center gap-3 px-3 py-2 rounded-md transition-colors',
                                        isActive
                                            ? 'bg-primary text-primary-foreground'
                                            : 'text-muted-foreground hover:bg-accent hover:text-accent-foreground'
                                    )}
                                >
                                    <Icon className="h-5 w-5 flex-shrink-0" />
                                    <span className="flex-1">{item.title}</span>
                                    {item.badge && (
                                        <Badge variant="destructive" className="h-5 min-w-[20px] justify-center">
                                            {item.badge}
                                        </Badge>
                                    )}
                                </Link>
                            );
                        })}
                    </nav>

                    {/* Collapse Toggle */}
                    <div className="absolute bottom-4 left-0 right-0 px-2">
                        <Button
                            variant="ghost"
                            size="sm"
                            className="w-full justify-center"
                            onClick={() => setCollapsed(!collapsed)}
                        >
                            <ChevronDown
                                className={cn('h-4 w-4 transition-transform', collapsed ? 'rotate-[-90deg]' : 'rotate-90')}
                            />
                        </Button>
                    </div>
                </aside>

                {/* Main Content */}
                <div className={cn('flex-1 transition-all duration-300', collapsed ? 'ml-16' : 'ml-64')}>
                    {/* Top Bar */}
                    <header className="sticky top-0 z-30 h-16 border-b bg-background/95 backdrop-blur supports-[backdrop-filter]:bg-background/60">
                        <div className="flex h-full items-center justify-between px-6">
                            <div className="flex items-center gap-4">
                                <h1 className="text-lg font-semibold">SOC Komuta Merkezi</h1>
                            </div>

                            <div className="flex items-center gap-4">
                                {/* Theme Toggle */}
                                <ModeToggle />

                                {/* Notifications */}
                                <Button variant="ghost" size="icon" className="relative">
                                    <Bell className="h-5 w-5" />
                                    <span className="absolute -top-1 -right-1 h-4 w-4 rounded-full bg-red-500 text-[10px] text-white flex items-center justify-center">
                                        3
                                    </span>
                                </Button>

                                <Separator orientation="vertical" className="h-8" />

                                {/* User Menu */}
                                <DropdownMenu>
                                    <DropdownMenuTrigger asChild>
                                        <Button variant="ghost" className="flex items-center gap-2">
                                            <Avatar className="h-8 w-8">
                                                <AvatarFallback>{userInitials}</AvatarFallback>
                                            </Avatar>
                                            <span className="hidden md:inline-block">{user?.displayName || user?.username}</span>
                                            <ChevronDown className="h-4 w-4" />
                                        </Button>
                                    </DropdownMenuTrigger>
                                    <DropdownMenuContent align="end" className="w-56">
                                        <div className="px-2 py-1.5">
                                            <p className="text-sm font-medium">{user?.displayName || user?.username}</p>
                                            <p className="text-xs text-muted-foreground">{user?.email}</p>
                                        </div>
                                        <DropdownMenuSeparator />
                                        <DropdownMenuItem>
                                            <User className="mr-2 h-4 w-4" />
                                            Profil
                                        </DropdownMenuItem>
                                        <DropdownMenuItem>
                                            <Settings className="mr-2 h-4 w-4" />
                                            Ayarlar
                                        </DropdownMenuItem>
                                        <DropdownMenuSeparator />
                                        <DropdownMenuItem className="text-red-600" onClick={logout}>
                                            <LogOut className="mr-2 h-4 w-4" />
                                            Çıkış
                                        </DropdownMenuItem>
                                    </DropdownMenuContent>
                                </DropdownMenu>
                            </div>
                        </div>
                    </header>

                    {/* Page Content */}
                    <main className="p-6">{children}</main>
                </div>
            </div>
        </TooltipProvider>
    );
}
