'use client';

import * as React from 'react';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Progress } from '@/components/ui/progress';
import { Scan, ChevronRight, ChevronLeft, Check, Search, Server, Globe, Database, Network, Loader2 } from 'lucide-react';
import { useAssets, useBulkScan, type AssetDto, type ScannerType, type BulkScanResult } from '@/hooks/use-api';

// ===========================================
// Types
// ===========================================

type WizardStep = 'assets' | 'scanner' | 'confirm' | 'result';

interface BulkScanWizardProps {
    trigger?: React.ReactNode;
    onComplete?: (result: BulkScanResult) => void;
}

const typeIcons: Record<string, React.ElementType> = {
    Web: Globe,
    Server: Server,
    Database: Database,
    Network: Network,
};

const scannerInfo = {
    Nmap: {
        name: 'Nmap',
        description: 'Port ve servis tarama',
        color: 'bg-green-500',
        duration: '~2-5 dakika',
    },
    OpenVas: {
        name: 'OpenVAS',
        description: 'Zafiyet taraması',
        color: 'bg-blue-500',
        duration: '~15-60 dakika',
    },
    Zap: {
        name: 'OWASP ZAP',
        description: 'Web güvenlik taraması',
        color: 'bg-purple-500',
        duration: '~5-20 dakika',
    },
    SonarQube: {
        name: 'SonarQube',
        description: 'Kod kalitesi analizi',
        color: 'bg-orange-500',
        duration: '~5-15 dakika',
    },
    Semgrep: {
        name: 'Semgrep',
        description: 'Statik güvenlik analizi',
        color: 'bg-teal-500',
        duration: '~2-10 dakika',
    },
};

// ===========================================
// Wizard Component
// ===========================================

export function BulkScanWizard({ trigger, onComplete }: BulkScanWizardProps) {
    const [open, setOpen] = React.useState(false);
    const [step, setStep] = React.useState<WizardStep>('assets');
    const [selectedAssets, setSelectedAssets] = React.useState<Set<string>>(new Set());
    const [selectedScanner, setSelectedScanner] = React.useState<ScannerType | null>(null);
    const [searchQuery, setSearchQuery] = React.useState('');
    const [result, setResult] = React.useState<BulkScanResult | null>(null);

    const { data: assetsData, isLoading: assetsLoading } = useAssets({ pageSize: 500 });
    const bulkScan = useBulkScan();

    const assets = assetsData?.items || [];
    const filteredAssets = assets.filter((a: AssetDto) =>
        a.hostname.toLowerCase().includes(searchQuery.toLowerCase()) ||
        (a.ipAddress && a.ipAddress.includes(searchQuery))
    );

    // Reset state when dialog closes
    const handleOpenChange = (isOpen: boolean) => {
        setOpen(isOpen);
        if (!isOpen) {
            setStep('assets');
            setSelectedAssets(new Set());
            setSelectedScanner(null);
            setSearchQuery('');
            setResult(null);
        }
    };

    // Selection helpers
    const toggleAsset = (id: string) => {
        setSelectedAssets(prev => {
            const next = new Set(prev);
            if (next.has(id)) {
                next.delete(id);
            } else {
                next.add(id);
            }
            return next;
        });
    };

    const toggleAll = () => {
        if (selectedAssets.size === filteredAssets.length) {
            setSelectedAssets(new Set());
        } else {
            setSelectedAssets(new Set(filteredAssets.map((a: AssetDto) => a.id)));
        }
    };

    // Navigation
    const canProceed = () => {
        switch (step) {
            case 'assets': return selectedAssets.size > 0;
            case 'scanner': return selectedScanner !== null;
            case 'confirm': return true;
            default: return false;
        }
    };

    const nextStep = () => {
        switch (step) {
            case 'assets': setStep('scanner'); break;
            case 'scanner': setStep('confirm'); break;
            case 'confirm': handleSubmit(); break;
        }
    };

    const prevStep = () => {
        switch (step) {
            case 'scanner': setStep('assets'); break;
            case 'confirm': setStep('scanner'); break;
            case 'result':
                setStep('assets');
                setResult(null);
                break;
        }
    };

    const handleSubmit = async () => {
        if (!selectedScanner) return;

        const res = await bulkScan.mutateAsync({
            assetIds: Array.from(selectedAssets),
            scannerType: selectedScanner,
        });

        setResult(res);
        setStep('result');
        onComplete?.(res);
    };

    // Progress calculation
    const stepProgress = {
        assets: 25,
        scanner: 50,
        confirm: 75,
        result: 100,
    };

    return (
        <Dialog open={open} onOpenChange={handleOpenChange}>
            <DialogTrigger asChild>
                {trigger || (
                    <Button>
                        <Scan className="mr-2 h-4 w-4" />
                        Toplu Tarama Wizard
                    </Button>
                )}
            </DialogTrigger>
            <DialogContent className="max-w-3xl max-h-[80vh] overflow-hidden flex flex-col">
                <DialogHeader>
                    <DialogTitle className="flex items-center gap-2">
                        <Scan className="h-5 w-5" />
                        Toplu Tarama Başlat
                    </DialogTitle>
                    <DialogDescription>
                        Birden fazla varlığı aynı anda taramak için adımları takip edin
                    </DialogDescription>
                </DialogHeader>

                {/* Progress Bar */}
                <div className="py-2">
                    <Progress value={stepProgress[step]} className="h-2" />
                    <div className="flex justify-between mt-2 text-xs text-muted-foreground">
                        <span className={step === 'assets' ? 'text-primary font-medium' : ''}>1. Varlık Seç</span>
                        <span className={step === 'scanner' ? 'text-primary font-medium' : ''}>2. Tarayıcı Seç</span>
                        <span className={step === 'confirm' ? 'text-primary font-medium' : ''}>3. Onayla</span>
                        <span className={step === 'result' ? 'text-primary font-medium' : ''}>4. Sonuç</span>
                    </div>
                </div>

                {/* Step Content */}
                <div className="flex-1 overflow-y-auto py-4">
                    {/* Step 1: Asset Selection */}
                    {step === 'assets' && (
                        <div className="space-y-4">
                            <div className="flex items-center gap-4">
                                <div className="relative flex-1">
                                    <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                                    <Input
                                        placeholder="Varlık ara..."
                                        value={searchQuery}
                                        onChange={(e) => setSearchQuery(e.target.value)}
                                        className="pl-9"
                                    />
                                </div>
                                <Button variant="outline" onClick={toggleAll}>
                                    {selectedAssets.size === filteredAssets.length ? 'Seçimi Kaldır' : 'Tümünü Seç'}
                                </Button>
                            </div>

                            <div className="border rounded-lg max-h-64 overflow-y-auto">
                                {assetsLoading ? (
                                    <div className="flex items-center justify-center py-8">
                                        <Loader2 className="h-6 w-6 animate-spin" />
                                    </div>
                                ) : filteredAssets.length === 0 ? (
                                    <p className="text-center text-muted-foreground py-8">Varlık bulunamadı</p>
                                ) : (
                                    filteredAssets.map((asset: AssetDto) => {
                                        const TypeIcon = typeIcons[asset.assetType] || Server;
                                        return (
                                            <div
                                                key={asset.id}
                                                className={`flex items-center gap-3 p-3 hover:bg-muted/50 cursor-pointer border-b last:border-0 ${selectedAssets.has(asset.id) ? 'bg-primary/5' : ''
                                                    }`}
                                                onClick={() => toggleAsset(asset.id)}
                                            >
                                                <Checkbox checked={selectedAssets.has(asset.id)} />
                                                <TypeIcon className="h-4 w-4 text-muted-foreground" />
                                                <div className="flex-1">
                                                    <p className="font-medium">{asset.hostname}</p>
                                                    <p className="text-xs text-muted-foreground">
                                                        {asset.ipAddress || '-'} • {asset.assetType} • {asset.environment}
                                                    </p>
                                                </div>
                                                <Badge variant="outline">{asset.criticality}</Badge>
                                            </div>
                                        );
                                    })
                                )}
                            </div>

                            <p className="text-sm text-muted-foreground">
                                <strong>{selectedAssets.size}</strong> varlık seçildi
                            </p>
                        </div>
                    )}

                    {/* Step 2: Scanner Selection */}
                    {step === 'scanner' && (
                        <div className="grid grid-cols-3 gap-4">
                            {(Object.keys(scannerInfo) as ScannerType[]).map((scanner) => {
                                const info = scannerInfo[scanner];
                                const isSelected = selectedScanner === scanner;
                                return (
                                    <Card
                                        key={scanner}
                                        className={`cursor-pointer transition-all ${isSelected
                                            ? 'border-primary ring-2 ring-primary/20'
                                            : 'hover:border-primary/50'
                                            }`}
                                        onClick={() => setSelectedScanner(scanner)}
                                    >
                                        <CardContent className="pt-6 text-center">
                                            <div className={`w-16 h-16 rounded-full ${info.color}/10 flex items-center justify-center mx-auto mb-4`}>
                                                <span className={`text-2xl font-bold ${info.color.replace('bg-', 'text-')}`}>
                                                    {info.name.substring(0, 2).toUpperCase()}
                                                </span>
                                            </div>
                                            <h3 className="font-semibold text-lg">{info.name}</h3>
                                            <p className="text-sm text-muted-foreground mt-1">{info.description}</p>
                                            <p className="text-xs text-muted-foreground mt-2">Tahmini süre: {info.duration}</p>
                                            {isSelected && (
                                                <div className="mt-3">
                                                    <Badge className="bg-primary text-primary-foreground">
                                                        <Check className="h-3 w-3 mr-1" /> Seçildi
                                                    </Badge>
                                                </div>
                                            )}
                                        </CardContent>
                                    </Card>
                                );
                            })}
                        </div>
                    )}

                    {/* Step 3: Confirmation */}
                    {step === 'confirm' && selectedScanner && (
                        <div className="space-y-6">
                            <Card>
                                <CardContent className="pt-6">
                                    <h3 className="font-semibold mb-4">Tarama Özeti</h3>
                                    <div className="grid grid-cols-2 gap-4">
                                        <div>
                                            <p className="text-sm text-muted-foreground">Seçilen Varlıklar</p>
                                            <p className="text-2xl font-bold">{selectedAssets.size}</p>
                                        </div>
                                        <div>
                                            <p className="text-sm text-muted-foreground">Tarama Motoru</p>
                                            <Badge className={`${scannerInfo[selectedScanner].color} text-white mt-1`}>
                                                {scannerInfo[selectedScanner].name}
                                            </Badge>
                                        </div>
                                        <div>
                                            <p className="text-sm text-muted-foreground">Tahmini Süre</p>
                                            <p className="font-medium">{scannerInfo[selectedScanner].duration}</p>
                                        </div>
                                        <div>
                                            <p className="text-sm text-muted-foreground">Tarama Tipi</p>
                                            <p className="font-medium">{scannerInfo[selectedScanner].description}</p>
                                        </div>
                                    </div>
                                </CardContent>
                            </Card>

                            <div className="p-4 bg-muted/50 rounded-lg">
                                <p className="text-sm">
                                    <strong>Not:</strong> Taramalar Hangfire kuyruğuna eklenecek ve arka planda çalışacaktır.
                                    Tarama ilerlemesini &quot;Taramalar&quot; sayfasından takip edebilirsiniz.
                                </p>
                            </div>
                        </div>
                    )}

                    {/* Step 4: Result */}
                    {step === 'result' && result && (
                        <div className="space-y-6">
                            <div className="text-center py-6">
                                <div className="w-16 h-16 rounded-full bg-green-500/10 flex items-center justify-center mx-auto mb-4">
                                    <Check className="h-8 w-8 text-green-500" />
                                </div>
                                <h3 className="text-xl font-semibold">Taramalar Kuyruğa Eklendi!</h3>
                                <p className="text-muted-foreground mt-2">
                                    {result.totalQueued} tarama başarıyla kuyruğa alındı
                                </p>
                            </div>

                            <Card>
                                <CardContent className="pt-6">
                                    <div className="grid grid-cols-3 gap-4 text-center">
                                        <div>
                                            <p className="text-2xl font-bold text-green-500">{result.totalQueued}</p>
                                            <p className="text-sm text-muted-foreground">Kuyruğa Alındı</p>
                                        </div>
                                        <div>
                                            <p className="text-2xl font-bold text-yellow-500">{result.alreadyRunning}</p>
                                            <p className="text-sm text-muted-foreground">Zaten Çalışıyor</p>
                                        </div>
                                        <div>
                                            <p className="text-2xl font-bold text-red-500">{result.failed}</p>
                                            <p className="text-sm text-muted-foreground">Başarısız</p>
                                        </div>
                                    </div>
                                </CardContent>
                            </Card>

                            {result.errors.length > 0 && (
                                <div className="p-4 bg-red-500/10 border border-red-500/30 rounded-lg">
                                    <p className="font-medium text-red-500 mb-2">Hatalar:</p>
                                    <ul className="text-sm text-red-400 list-disc list-inside">
                                        {result.errors.map((error, i) => (
                                            <li key={i}>{error}</li>
                                        ))}
                                    </ul>
                                </div>
                            )}
                        </div>
                    )}
                </div>

                {/* Footer */}
                <DialogFooter className="gap-2">
                    {step !== 'result' && step !== 'assets' && (
                        <Button variant="outline" onClick={prevStep}>
                            <ChevronLeft className="h-4 w-4 mr-1" />
                            Geri
                        </Button>
                    )}

                    {step === 'result' ? (
                        <Button onClick={() => handleOpenChange(false)}>
                            Kapat
                        </Button>
                    ) : (
                        <Button onClick={nextStep} disabled={!canProceed() || bulkScan.isPending}>
                            {bulkScan.isPending ? (
                                <>
                                    <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                                    İşleniyor...
                                </>
                            ) : step === 'confirm' ? (
                                <>
                                    <Check className="h-4 w-4 mr-1" />
                                    Taramayı Başlat
                                </>
                            ) : (
                                <>
                                    İleri
                                    <ChevronRight className="h-4 w-4 ml-1" />
                                </>
                            )}
                        </Button>
                    )}
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}
