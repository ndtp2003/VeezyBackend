# Veezy Backend Deployment Guide

## Overview
This guide provides instructions for deploying the Veezy Backend microservices architecture to production.

## Architecture
- **Gateway**: API Gateway (Port 5000) - Entry point for all requests
- **IdentityService**: Authentication & User Management (Port 5001)
- **EventService**: Event Management (Port 5004)
- **TicketService**: Ticket & Payment Management (Port 5005)
- **ChatService**: Real-time Chat & AI Support (Port 5007)
- **AnalyticsService**: Analytics & Reporting (Port 5006)
- **NotificationService**: Push Notifications (Port 5003)
- **FeedbackService**: User Feedback (Port 5008)

## Prerequisites

### Development Environment
- .NET 8.0 SDK
- Docker Desktop
- PowerShell (for build scripts)

### Production Environment
- Docker runtime
- Container orchestration platform (Docker Swarm, Kubernetes, or cloud container service)
- MongoDB Atlas (already configured)
- Supabase (already configured)

## Configuration

### Environment Variables
The following environment variables are configured:
- `ASPNETCORE_ENVIRONMENT=Production`
- `ASPNETCORE_URLS=http://+:80`
- Service-specific URLs for inter-service communication

### Database Configuration
- **MongoDB**: Configured with connection string to MongoDB Atlas
- **Supabase**: Configured for file storage and additional services

### CORS Configuration
- Configured to allow all origins for maximum compatibility
- Supports credentials for SignalR connections

## Local Development & Testing

### 1. Build and Test
```powershell
# Run the build and test script
.\build-and-test.ps1
```

### 2. Start Services
```powershell
# Start all services with Docker Compose
docker-compose up -d

# View logs
docker-compose logs -f

# Stop services
docker-compose down
```

### 3. Access Services
- **Gateway (Main Entry)**: http://localhost:5000
- **Swagger Documentation**: http://localhost:5000/swagger
- **Individual Services**: See ports listed above

## Production Deployment

### Option 1: Railway Deployment

1. **Prepare Repository**
   ```bash
   git add .
   git commit -m "Production ready configuration"
   git push origin main
   ```

2. **Deploy to Railway**
   - Connect GitHub repository to Railway
   - Configure environment variables in Railway dashboard
   - Deploy each service as separate Railway service
   - Configure custom domains if needed

3. **Environment Variables to Set in Railway**
   ```
   ASPNETCORE_ENVIRONMENT=Production
   ASPNETCORE_URLS=http://+:$PORT
   ```

### Option 2: Render Deployment

1. **Create Render Services**
   - Create separate Render services for each microservice
   - Use Docker deployment method
   - Configure build and start commands

2. **Build Commands** (for each service)
   ```bash
   docker build -t service-name -f path/to/Dockerfile .
   ```

3. **Start Commands**
   ```bash
   docker run -p $PORT:80 service-name
   ```

### Option 3: Docker Swarm

1. **Initialize Swarm**
   ```bash
   docker swarm init
   ```

2. **Deploy Stack**
   ```bash
   docker stack deploy -c docker-compose.yml veezy
   ```

### Option 4: Kubernetes

1. **Create Kubernetes Manifests** (you can generate from docker-compose)
   ```bash
   kompose convert
   ```

2. **Deploy to Kubernetes**
   ```bash
   kubectl apply -f .
   ```

## Configuration for Cloud Deployment

### 1. Update Ocelot Configuration
For production, the Gateway will automatically use `ocelot.Production.json` which has service names instead of localhost.

### 2. Service Discovery
Services communicate using Docker container names:
- `identityservice:80`
- `eventservice:80`
- `ticketservice:80`
- etc.

### 3. Health Checks
Each service exposes health endpoints for monitoring:
- `/health` - Basic health check
- `/swagger` - API documentation

## Monitoring and Logging

### Logs
- All services use structured logging
- Logs are output to console and can be collected by container orchestration platform
- Production log level set to Information

### Health Monitoring
- Use `/health` endpoints for health checks
- Monitor SignalR connection health for real-time features
- Monitor database connections

## Security Considerations

### 1. JWT Authentication
- Secure JWT secret key
- Token expiration configured (180 minutes for access token, 7 days for refresh token)
- HTTPS required in production

### 2. CORS
- Configured to allow all origins for flexibility
- In production, consider restricting to specific domains

### 3. Database Security
- MongoDB Atlas with authentication
- Supabase with API keys
- Connection strings secured

## Troubleshooting

### Common Issues

1. **Service Communication**
   - Ensure all services are on the same Docker network
   - Check service names in Ocelot configuration

2. **Database Connections**
   - Verify MongoDB Atlas connection string
   - Check Supabase configuration

3. **SignalR Issues**
   - Ensure WebSocket support is enabled
   - Check CORS configuration for SignalR hubs

4. **Build Issues**
   - Run `dotnet clean` and `dotnet restore`
   - Check NuGet package versions consistency

### Viewing Logs
```bash
# View logs for specific service
docker-compose logs -f gateway

# View all logs
docker-compose logs -f

# In production
kubectl logs -f deployment/gateway
```

## Scaling

### Horizontal Scaling
Each service can be scaled independently:
```bash
# Docker Compose
docker-compose up -d --scale identityservice=3

# Kubernetes
kubectl scale deployment identityservice --replicas=3
```

### Load Balancing
- Gateway handles routing and load balancing
- Configure load balancer in front of Gateway for high availability

## Backup and Recovery

### Database Backups
- MongoDB Atlas: Automated backups enabled
- Supabase: Automated backups available

### Application State
- Services are stateless
- Configuration stored in environment variables
- No local file storage used

## Support and Maintenance

### Updates
1. Build new Docker images
2. Update service versions in docker-compose.yml
3. Rolling update deployment

### Monitoring
- Monitor service health endpoints
- Track API response times
- Monitor SignalR connection counts

## Contact
For deployment issues or questions, contact the development team.