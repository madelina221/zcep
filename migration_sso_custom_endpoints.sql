ALTER TABLE "TenantSSOConfigs" ADD COLUMN "AuthorizationEndpoint" text;
ALTER TABLE "TenantSSOConfigs" ADD COLUMN "TokenEndpoint" text;
ALTER TABLE "TenantSSOConfigs" ADD COLUMN "UserInfoEndpoint" text;
