# Z-CEP - Zorlu Continuous Exposure Platform

Enterprise security vulnerability management and continuous exposure platform.

## Quick Start

### Development

```bash
# Backend
cd src
dotnet run --project ZCEP.Api

# Frontend
cd web
npm run dev
```

### Docker Deployment

```bash
# Copy and configure environment
cp .env.example .env

# Start all services
docker-compose up -d

# With Nginx reverse proxy (production)
docker-compose --profile production up -d
```

## Services

| Service | Port | Description |
|---------|------|-------------|
| API | 5000 | .NET 9 REST API |
| Web | 3000 | Next.js 16 Frontend |
| PostgreSQL | 5432 | Database |
| Hangfire | 5000/hangfire | Job Dashboard |

## Default Credentials

```
Username: admin
Password: Admin123!
```

## Features

- 🔍 Multi-scanner support (Nmap, OpenVAS, ZAP)
- 🔐 JWT + SSO Authentication
- 📊 Risk scoring and AI analysis
- ⏰ Scheduled scans with Hangfire
- 📧 Email and Slack notifications
- 📄 PDF report generation
- 🎨 Modern React dashboard

## Architecture

```
Z-CEP/
├── src/                 # .NET Backend
│   ├── ZCEP.Api/        # REST API
│   ├── ZCEP.Application/
│   ├── ZCEP.Domain/     # Entities
│   └── ZCEP.Infrastructure/
├── web/                 # Next.js Frontend
├── docs/                # Documentation
└── docker-compose.yml
```

## License

Proprietary - Zorlu Holding
