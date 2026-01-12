-- Create Tenants table
CREATE TABLE IF NOT EXISTS "Tenants" (
    "Id" UUID PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Subdomain" TEXT NOT NULL,
    "CustomDomain" TEXT,
    "LogoUrl" TEXT,
    "PrimaryColor" TEXT,
    "Status" INTEGER NOT NULL DEFAULT 1,
    "Plan" INTEGER NOT NULL DEFAULT 0,
    "TrialEndsAt" TIMESTAMPTZ,
    "MaxAssets" INTEGER NOT NULL DEFAULT 1000,
    "MaxScansPerMonth" INTEGER NOT NULL DEFAULT 1000,
    "MaxUsers" INTEGER NOT NULL DEFAULT 100,
    "BillingEmail" TEXT,
    "ExternalCustomerId" TEXT,
    "Timezone" TEXT NOT NULL DEFAULT 'Europe/Istanbul',
    "DataIsolationEnabled" BOOLEAN NOT NULL DEFAULT false,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Create Subscriptions table
CREATE TABLE IF NOT EXISTS "Subscriptions" (
    "Id" UUID PRIMARY KEY,
    "TenantId" UUID NOT NULL REFERENCES "Tenants"("Id") ON DELETE CASCADE,
    "Plan" INTEGER NOT NULL DEFAULT 0,
    "Status" INTEGER NOT NULL DEFAULT 0,
    "StartDate" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "EndDate" TIMESTAMPTZ,
    "CurrentPeriodStart" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "CurrentPeriodEnd" TIMESTAMPTZ NOT NULL DEFAULT NOW() + INTERVAL '30 days',
    "ExternalSubscriptionId" TEXT,
    "PriceInCents" INTEGER NOT NULL DEFAULT 0,
    "Currency" TEXT NOT NULL DEFAULT 'TRY',
    "TrialEndsAt" TIMESTAMPTZ,
    "AutoRenew" BOOLEAN NOT NULL DEFAULT true,
    "CancelledAt" TIMESTAMPTZ,
    "CancellationReason" TEXT,
    "CreatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Create default tenant
INSERT INTO "Tenants" ("Id", "Name", "Subdomain", "Status", "Plan", "MaxAssets", "MaxScansPerMonth", "MaxUsers")
VALUES ('00000000-0000-0000-0000-000000000001', 'Default Tenant', 'default', 1, 0, 10000, 10000, 1000)
ON CONFLICT ("Id") DO NOTHING;

-- Add TenantId columns if not exist
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'users' AND column_name = 'TenantId') THEN
        ALTER TABLE users ADD COLUMN "TenantId" UUID DEFAULT '00000000-0000-0000-0000-000000000001';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'assets' AND column_name = 'TenantId') THEN
        ALTER TABLE assets ADD COLUMN "TenantId" UUID DEFAULT '00000000-0000-0000-0000-000000000001';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'findings' AND column_name = 'TenantId') THEN
        ALTER TABLE findings ADD COLUMN "TenantId" UUID DEFAULT '00000000-0000-0000-0000-000000000001';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'scan_runs' AND column_name = 'TenantId') THEN
        ALTER TABLE scan_runs ADD COLUMN "TenantId" UUID DEFAULT '00000000-0000-0000-0000-000000000001';
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'scan_profiles' AND column_name = 'TenantId') THEN
        ALTER TABLE scan_profiles ADD COLUMN "TenantId" UUID DEFAULT '00000000-0000-0000-0000-000000000001';
    END IF;
END $$;

-- Update existing records to use default tenant
UPDATE users SET "TenantId" = '00000000-0000-0000-0000-000000000001' WHERE "TenantId" IS NULL;
UPDATE assets SET "TenantId" = '00000000-0000-0000-0000-000000000001' WHERE "TenantId" IS NULL;
UPDATE findings SET "TenantId" = '00000000-0000-0000-0000-000000000001' WHERE "TenantId" IS NULL;
UPDATE scan_runs SET "TenantId" = '00000000-0000-0000-0000-000000000001' WHERE "TenantId" IS NULL;
UPDATE scan_profiles SET "TenantId" = '00000000-0000-0000-0000-000000000001' WHERE "TenantId" IS NULL;

-- Create indexes
CREATE INDEX IF NOT EXISTS "IX_users_TenantId" ON users("TenantId");
CREATE INDEX IF NOT EXISTS "IX_assets_TenantId" ON assets("TenantId");
CREATE INDEX IF NOT EXISTS "IX_findings_TenantId" ON findings("TenantId");
CREATE INDEX IF NOT EXISTS "IX_scan_runs_TenantId" ON scan_runs("TenantId");
CREATE INDEX IF NOT EXISTS "IX_scan_profiles_TenantId" ON scan_profiles("TenantId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Tenants_Subdomain" ON "Tenants"("Subdomain");

-- Mark migration as applied
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260111115317_MultiTenancy', '9.0.0')
ON CONFLICT DO NOTHING;
