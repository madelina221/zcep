-- Create TenantSSOConfigs Table
CREATE TABLE IF NOT EXISTS "TenantSSOConfigs" (
    "Id" uuid NOT NULL,
    "TenantId" uuid NOT NULL,
    "ProviderType" character varying(20) NOT NULL,
    "DisplayName" character varying(100) NOT NULL,
    "Authority" character varying(500) NOT NULL,
    "ClientId" character varying(200) NOT NULL,
    "ClientSecret" character varying(200) NOT NULL,
    "MetadataUrl" character varying(500) NULL,
    "IsActive" boolean NOT NULL DEFAULT TRUE,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    CONSTRAINT "PK_TenantSSOConfigs" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_TenantSSOConfigs_Tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES "Tenants" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_TenantSSOConfigs_TenantId" ON "TenantSSOConfigs" ("TenantId");
