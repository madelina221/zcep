DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'TenantSSOConfigs' AND column_name = 'LogoutEndpoint') THEN
        ALTER TABLE "TenantSSOConfigs" ADD COLUMN "LogoutEndpoint" text;
    END IF;
END $$;

-- Update Zorlu Tenant (if exists) with the requested Logout URL
UPDATE "TenantSSOConfigs"
SET "LogoutEndpoint" = 'https://sso.zorlu.com/Logout'
WHERE "TenantId" IN (SELECT "Id" FROM "Tenants" WHERE "Subdomain" = 'zorluholding')
  AND "IsActive" = true;
