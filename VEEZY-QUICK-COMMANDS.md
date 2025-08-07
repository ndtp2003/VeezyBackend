# 🚀 **VEEZY QUICK COMMANDS GUIDE**

## 📋 **SYSTEM OVERVIEW**

**Status:** 🟢 **FULLY OPERATIONAL**  
**Primary Gateway:** `https://api.vezzy.site` ✅  
**Local Gateway:** `http://localhost:5000` ✅

---

## 🚀 **START ALL SERVICES + TUNNEL**

### **Option 1: Complete Startup (Recommended)**
```powershell
.\start-veezy-complete.ps1
```
**✅ Features:**
- Port availability check
- Health monitoring for all services
- Automatic Cloudflare Tunnel startup
- Comprehensive status reporting
- Background monitoring

### **Option 2: Quick Start**
```powershell
.\quick-start.ps1
```
**✅ Features:**
- One-command startup
- Simplified process
- Basic health check

### **Option 3: Simple Start**
```powershell
.\start-veezy-simple.ps1
```
**✅ Features:**
- Simple startup without complex monitoring
- Good for development

### **Option 4: Manual Docker Commands**
```powershell
# Start all services
docker-compose -f docker-compose.production.yml up -d

# Start Cloudflare Tunnel separately
docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run
```

---

## 🛑 **STOP ALL SERVICES**

### **Option 1: Stop Everything**
```powershell
# Stop all Docker services
docker-compose -f docker-compose.production.yml down

# Stop Cloudflare Tunnel (if running separately)
docker ps | grep cloudflared | awk '{print $1}' | xargs docker stop
```

### **Option 2: Using Stop Script**
```powershell
.\docker-stop.ps1
```

### **Option 3: Force Stop All**
```powershell
# Stop all containers
docker stop $(docker ps -q)

# Remove all containers
docker rm $(docker ps -aq)

# Remove all images (optional - be careful!)
docker rmi $(docker images -q)
```

---

## 🔨 **BUILD & DEPLOY SERVICES**

### **Build All Services**
```powershell
# Build all services with no cache
.\docker-build.ps1
```

### **Build Individual Service**
```powershell
# Build specific service
docker-compose -f docker-compose.production.yml build [service-name]

# Examples:
docker-compose -f docker-compose.production.yml build gateway
docker-compose -f docker-compose.production.yml build identityservice
docker-compose -f docker-compose.production.yml build eventservice
```

### **Build with No Cache**
```powershell
# Build all services with no cache
docker-compose -f docker-compose.production.yml build --no-cache

# Build specific service with no cache
docker-compose -f docker-compose.production.yml build --no-cache [service-name]
```

### **Deploy Production**
```powershell
# Complete production deployment
.\deploy-production.ps1
```

---

## 🔄 **RESTART SERVICES**

### **Restart All Services**
```powershell
# Stop all
docker-compose -f docker-compose.production.yml down

# Start all
docker-compose -f docker-compose.production.yml up -d

# Start tunnel
docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run
```

### **Restart Individual Service**
```powershell
# Restart specific service
docker-compose -f docker-compose.production.yml restart [service-name]

# Examples:
docker-compose -f docker-compose.production.yml restart gateway
docker-compose -f docker-compose.production.yml restart identityservice
docker-compose -f docker-compose.production.yml restart eventservice
```

---

## 📊 **MONITORING & STATUS**

### **Check Service Status**
```powershell
# Check all services
docker-compose -f docker-compose.production.yml ps

# Check specific service logs
docker-compose -f docker-compose.production.yml logs [service-name]

# Follow logs in real-time
docker-compose -f docker-compose.production.yml logs -f [service-name]
```

### **Test All Domains**
```powershell
# Test public domains and local services
.\test-all-domains.ps1
```

### **Health Check**
```powershell
# Test Gateway
curl https://api.vezzy.site/api/Category

# Test local services
curl http://localhost:5000/api/Category
curl http://localhost:5001/api/Account/test
curl http://localhost:5004/api/Event
```

---

## 🧪 **TESTING COMMANDS**

### **Test Docker Services**
```powershell
# Test all services
.\docker-test.ps1
```

### **Test Individual Services**
```powershell
# Test Gateway
curl http://localhost:5000/api/Category

# Test Identity
curl http://localhost:5001/api/Account/test

# Test Event
curl http://localhost:5004/api/Event

# Test Ticket
curl http://localhost:5005/api/Ticket

# Test Analytics
curl http://localhost:5006/api/Analytics

# Test Chat
curl http://localhost:5007/api/Chat

# Test Notification
curl http://localhost:5003/api/Notification

# Test Feedback
curl http://localhost:5008/api/Feedback
```

### **Test Production URLs**
```powershell
# Test Gateway
curl https://api.vezzy.site/api/Category

# Test Login
curl -X POST https://api.vezzy.site/api/Account/login \
  -H "Content-Type: application/json" \
  -d '{"username":"phuoc0908","password":"Ndtp@09082003"}'
```

---

## 🔧 **TROUBLESHOOTING COMMANDS**

### **Check Docker Status**
```powershell
# List all containers
docker ps

# List all images
docker images

# Check Docker system info
docker system df
```

### **Clean Up Docker**
```powershell
# Remove stopped containers
docker container prune

# Remove unused images
docker image prune

# Remove unused networks
docker network prune

# Remove unused volumes
docker volume prune

# Clean everything
docker system prune -a
```

### **Check Service Logs**
```powershell
# Gateway logs
docker-compose -f docker-compose.production.yml logs gateway

# Identity service logs
docker-compose -f docker-compose.production.yml logs identityservice

# Event service logs
docker-compose -f docker-compose.production.yml logs eventservice

# All services logs
docker-compose -f docker-compose.production.yml logs
```

### **Check Cloudflare Tunnel**
```powershell
# Check tunnel container
docker ps | grep cloudflared

# Check tunnel logs
docker logs $(docker ps | grep cloudflared | awk '{print $1}')

# Test tunnel connection
curl https://api.vezzy.site/api/Category
```

---

## 📋 **QUICK REFERENCE**

### **🚀 START COMMANDS:**
```powershell
.\start-veezy-complete.ps1    # Complete startup (Recommended)
.\quick-start.ps1              # Quick startup
.\start-veezy-simple.ps1       # Simple startup
```

### **🛑 STOP COMMANDS:**
```powershell
docker-compose -f docker-compose.production.yml down  # Stop all
.\docker-stop.ps1                                     # Using script
```

### **🔨 BUILD COMMANDS:**
```powershell
.\docker-build.ps1                                    # Build all
docker-compose -f docker-compose.production.yml build [service]  # Build specific
```

### **📊 MONITORING:**
```powershell
docker-compose -f docker-compose.production.yml ps    # Check status
.\test-all-domains.ps1                               # Test domains
.\docker-test.ps1                                    # Test services
```

### **🔄 RESTART:**
```powershell
docker-compose -f docker-compose.production.yml restart [service]  # Restart specific
docker-compose -f docker-compose.production.yml down && docker-compose -f docker-compose.production.yml up -d  # Restart all
```

---

## ⚡ **COMMON SCENARIOS**

### **Scenario 1: Fresh Start**
```powershell
# 1. Stop everything
docker-compose -f docker-compose.production.yml down

# 2. Clean up
docker system prune -f

# 3. Build all services
.\docker-build.ps1

# 4. Start everything
.\start-veezy-complete.ps1
```

### **Scenario 2: Update Single Service**
```powershell
# 1. Build specific service
docker-compose -f docker-compose.production.yml build --no-cache [service-name]

# 2. Restart specific service
docker-compose -f docker-compose.production.yml restart [service-name]

# 3. Check logs
docker-compose -f docker-compose.production.yml logs -f [service-name]
```

### **Scenario 3: Production Deployment**
```powershell
# 1. Deploy production
.\deploy-production.ps1

# 2. Test domains
.\test-all-domains.ps1

# 3. Monitor logs
docker-compose -f docker-compose.production.yml logs -f
```

### **Scenario 4: Development Mode**
```powershell
# 1. Start services only (no tunnel)
docker-compose -f docker-compose.yml up -d

# 2. Test local services
curl http://localhost:5000/api/Category

# 3. Stop when done
docker-compose -f docker-compose.yml down
```

---

## 📝 **IMPORTANT NOTES**

1. **🔒 Always use HTTPS for production:** `https://api.vezzy.site`
2. **🏠 Use HTTP for local development:** `http://localhost:5000`
3. **⏱️ Wait 60-120 seconds** after starting for all services to be ready
4. **🔍 Check logs** if services don't respond
5. **🔄 DNS propagation** takes 5-10 minutes for new subdomains
6. **📱 Test on real devices** for mobile apps, not just emulators

---

## 🆘 **EMERGENCY COMMANDS**

### **If everything is broken:**
```powershell
# Nuclear option - clean everything
docker stop $(docker ps -aq)
docker rm $(docker ps -aq)
docker rmi $(docker images -q)
docker system prune -a -f

# Fresh start
.\docker-build.ps1
.\start-veezy-complete.ps1
```

### **If tunnel is not working:**
```powershell
# Restart tunnel only
docker ps | grep cloudflared | awk '{print $1}' | xargs docker stop
docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run
```

---

**🎯 Summary: Use `.\start-veezy-complete.ps1` to start everything, `docker-compose -f docker-compose.production.yml down` to stop everything!**

*Last updated: January 6, 2025* 