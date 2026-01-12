DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_name = 'TenantSSOConfigs'
        AND column_name = 'AllowedEmailDomains'
    ) THEN
        ALTER TABLE "TenantSSOConfigs" ADD COLUMN "AllowedEmailDomains" text;
    END IF;
END $$;
