# ---------------------------------------
# Stage 1: Build & Publish
# ---------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce sadece proje dosyalarını kopyala (Cache optimizasyonu için)
COPY ZCEP.Domain/ZCEP.Domain.csproj ZCEP.Domain/
COPY ZCEP.Application/ZCEP.Application.csproj ZCEP.Application/
COPY ZCEP.Infrastructure/ZCEP.Infrastructure.csproj ZCEP.Infrastructure/
COPY ZCEP.Api/ZCEP.Api.csproj ZCEP.Api/

# Bağımlılıkları restore et
RUN dotnet restore ZCEP.Api/ZCEP.Api.csproj

# Kodları kopyala ve build al
COPY . .
RUN dotnet publish ZCEP.Api/ZCEP.Api.csproj -c Release -o /app/publish --no-restore

# ---------------------------------------
# Stage 2: Runtime (Production Ready)
# ---------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Healthcheck için curl kurulumu (Minimal kurulum)
# Not: .NET 9 chiseled imajlarda apt-get çalışmaz, standart imaj kullanıyorsanız bu çalışır.
RUN apt-get update && apt-get install -y --no-install-recommends \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Build aşamasından sadece yayınlanan dosyaları al
COPY --from=build /app/publish .

# Environment Ayarları
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Güvenlik için container'ı root olmayan kullanıcıyla çalıştırmak (Best Practice)
# .NET 8 ve 9 imajlarında genellikle 'app' adında bir kullanıcı hazır gelir.
USER app

EXPOSE 8080

# Healthcheck
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "ZCEP.Api.dll"]