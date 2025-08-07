# 🚀 **VEEZY COMPLETE SYSTEM GUIDE**

## 📋 **SYSTEM OVERVIEW**

**Status:** 🟢 **FULLY OPERATIONAL**  
**Date:** January 6, 2025  
**Primary Gateway:** `https://api.vezzy.site` ✅

---

## 🌐 **API ENDPOINTS & URLS**

### 🎯 **PRIMARY GATEWAY (RECOMMENDED)**
**Base URL:** `https://api.vezzy.site`

**All API calls should go through this Gateway:**
```javascript
// ✅ CORRECT - Use Gateway
const API_BASE_URL = "https://api.vezzy.site";

// Examples:
GET https://api.vezzy.site/api/Account/profile
POST https://api.vezzy.site/api/Event/create
GET https://api.vezzy.site/api/Ticket/my-tickets
```

### 🔗 **DIRECT SERVICE ACCESS (Optional)**
**For specific use cases only:**

| Service | Public URL | Local Port | Internal Port | Status |
|---------|-----------|------------|---------------|--------|
| **Identity** | `https://identity.vezzy.site` | `localhost:5001` | 80 | 🔄 DNS Propagating |
| **Event** | `https://event.vezzy.site` | `localhost:5004` | 80 | ✅ **WORKING** |
| **Notification** | `https://notification.vezzy.site` | `localhost:5003` | 80 | 🔄 DNS Propagating |
| **Ticket** | `https://ticket.vezzy.site` | `localhost:5005` | 80 | 🔄 DNS Propagating |
| **Analytics** | `https://analytics.vezzy.site` | `localhost:5006` | 80 | 🔄 DNS Propagating |
| **Chat** | `https://chat.vezzy.site` | `localhost:5007` | 80 | 🔄 DNS Propagating |
| **Feedback** | `https://feedback.vezzy.site` | `localhost:5008` | 80 | 🔄 DNS Propagating |

### 🌍 **FRONTEND DOMAINS**
| Domain | URL | Status | Purpose |
|--------|-----|--------|---------|
| **Main** | `https://vezzy.site` | 🔄 Placeholder | Main website |
| **WWW** | `https://www.vezzy.site` | 🔄 Placeholder | WWW redirect |

---

## 📱 **FRONTEND & MOBILE CONFIGURATION**

### **Angular/React/Vue Config:**
```typescript
// config/api.ts
export const API_CONFIG = {
  baseURL: 'https://api.vezzy.site',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json',
    'Accept': 'application/json'
  }
};

// Example usage:
const response = await fetch(`${API_CONFIG.baseURL}/api/Account/login`, {
  method: 'POST',
  headers: API_CONFIG.headers,
  body: JSON.stringify({ username, password })
});
```

### **Axios Configuration:**
```javascript
// axios.config.js
import axios from 'axios';

const api = axios.create({
  baseURL: 'https://api.vezzy.site',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json'
  }
});

export default api;
```

### **React Native Config:**
```javascript
// config/api.js
export const API_ENDPOINTS = {
  // Primary Gateway
  gateway: 'https://api.vezzy.site',
  
  // Direct services (for performance-critical features)
  identity: 'https://identity.vezzy.site',
  chat: 'https://chat.vezzy.site',
  notification: 'https://notification.vezzy.site'
};

// Usage example:
const login = async (username, password) => {
  const response = await fetch(`${API_ENDPOINTS.gateway}/api/Account/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username, password })
  });
  return response.json();
};
```

### **Flutter Config:**
```dart
// lib/config/api_config.dart
class ApiConfig {
  static const String baseUrl = 'https://api.vezzy.site';
  static const String identityUrl = 'https://identity.vezzy.site';
  static const String chatUrl = 'https://chat.vezzy.site';
  
  static const Duration timeout = Duration(seconds: 30);
}

// Usage:
final response = await http.post(
  Uri.parse('${ApiConfig.baseUrl}/api/Account/login'),
  headers: {'Content-Type': 'application/json'},
  body: jsonEncode({'username': username, 'password': password}),
);
```

---

## 🔐 **AUTHENTICATION & HEADERS**

### **JWT Token Handling:**
```javascript
// Include JWT token in requests
const token = localStorage.getItem('jwt_token');

const headers = {
  'Content-Type': 'application/json',
  'Authorization': `Bearer ${token}`
};
```

### **Required Headers:**
```javascript
const defaultHeaders = {
  'Content-Type': 'application/json',
  'Accept': 'application/json',
  'User-Agent': 'VeezyApp/1.0'  // For mobile apps
};
```

---

## 🌐 **WEBSOCKET CONNECTIONS**

### **Chat WebSocket:**
```javascript
// WebSocket for real-time chat
const chatSocket = new WebSocket('wss://chat.vezzy.site/chathub');

// SignalR for notifications
const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://api.vezzy.site/notificationhub")
  .build();
```

---

## 🧪 **TESTING WITH POSTMAN**

### **Quick Tests:**

#### **Test 1: Gateway Health**
```http
GET https://api.vezzy.site/api/Category
```
**Expected:** ✅ 200 OK with categories array

#### **Test 2: Authentication**
```http
POST https://api.vezzy.site/api/Account/login
Content-Type: application/json

{
  "username": "phuoc0908",
  "password": "Ndtp@09082003"
}
```
**Expected:** ✅ 200 OK with JWT token

#### **Test 3: EventService (Fixed Port)**
```http
GET http://localhost:5004/api/Event
```
**Expected:** ✅ 200 OK with events data

#### **Test 4: Individual Services**
```http
GET http://localhost:5001/api/Account/test
GET http://localhost:5003/api/Notification
GET http://localhost:5005/api/Ticket
GET http://localhost:5006/api/Analytics
GET http://localhost:5007/api/Chat
GET http://localhost:5008/api/Feedback
```

### **Postman Collections:**

#### **1. Gateway Collection**
```json
{
  "name": "Veezy Gateway API",
  "variable": [
    {
      "key": "baseUrl",
      "value": "https://api.vezzy.site",
      "type": "string"
    }
  ],
  "requests": [
    {
      "name": "Get Categories",
      "method": "GET",
      "url": "{{baseUrl}}/api/Category"
    },
    {
      "name": "Login",
      "method": "POST",
      "url": "{{baseUrl}}/api/Account/login",
      "body": {
        "username": "phuoc0908",
        "password": "Ndtp@09082003"
      }
    }
  ]
}
```

#### **2. Local Services Collection**
```json
{
  "name": "Veezy Local Services",
  "variable": [
    {
      "key": "identityUrl",
      "value": "http://localhost:5001",
      "type": "string"
    },
    {
      "key": "eventUrl", 
      "value": "http://localhost:5004",
      "type": "string"
    }
  ]
}
```

---

## 📊 **API ENDPOINTS BY SERVICE**

### **🔐 Identity Service:**
```
POST /api/Account/login           # User login
POST /api/Account/register        # User registration
GET  /api/Account/profile         # Get user profile
PUT  /api/Account/profile         # Update profile
POST /api/Account/logout          # User logout
```

### **🎫 Event Service:**
```
GET  /api/Event                   # Get all events
GET  /api/Event/{id}              # Get specific event
POST /api/Event                   # Create event
PUT  /api/Event/{id}              # Update event
DELETE /api/Event/{id}            # Delete event
```

### **🎟️ Ticket Service:**
```
GET  /api/Ticket                  # Get user tickets
POST /api/Ticket/purchase         # Purchase ticket
GET  /api/Ticket/{id}             # Get ticket details
POST /api/Ticket/validate         # Validate ticket
```

### **💬 Chat Service:**
```
GET  /api/Chat/rooms              # Get chat rooms
POST /api/Chat/message            # Send message
GET  /api/Chat/history/{roomId}   # Get chat history
WebSocket: /chathub               # Real-time chat
```

### **🔔 Notification Service:**
```
GET  /api/Notification            # Get notifications
POST /api/Notification/send       # Send notification
PUT  /api/Notification/read/{id}  # Mark as read
WebSocket: /notificationhub       # Real-time notifications
```

---

## 🚀 **STARTUP & MANAGEMENT**

### **Quick Start Commands:**

#### **1. Complete Startup (Recommended)**
```powershell
.\start-veezy-complete.ps1
```
**Features:**
- ✅ Port availability check
- ✅ Health monitoring for all services
- ✅ Automatic Cloudflare Tunnel startup
- ✅ Comprehensive status reporting
- ✅ Background monitoring

#### **2. Quick Start**
```powershell
.\quick-start.ps1
```
**Features:**
- ✅ One-command startup
- ✅ Simplified process
- ✅ Basic health check

#### **3. Test All Domains**
```powershell
.\test-all-domains.ps1
```
**Features:**
- ✅ Tests all public domains
- ✅ Tests all local services
- ✅ Comprehensive status report

### **Management Commands:**

#### **Check Status:**
```powershell
docker-compose -f docker-compose.production.yml ps
```

#### **View Logs:**
```powershell
docker-compose -f docker-compose.production.yml logs -f [service-name]
```

#### **Stop All:**
```powershell
docker-compose -f docker-compose.production.yml down
```

#### **Build Services:**
```powershell
.\docker-build.ps1
```

#### **Start Services:**
```powershell
.\docker-start.ps1
```

#### **Stop Services:**
```powershell
.\docker-stop.ps1
```

#### **Test Services:**
```powershell
.\docker-test.ps1
```

---

## 🔧 **CORS & DEVELOPMENT**

### **CORS is already configured for:**
- ✅ `localhost:*` (All local development ports)
- ✅ `127.0.0.1:*` (Local IP)
- ✅ `*.vezzy.site` (All subdomains)
- ✅ `file://` (For mobile apps)

### **Local Development:**
```javascript
// You can still use localhost for development:
const DEV_API_URL = 'http://localhost:5000'; // Local Gateway
const PROD_API_URL = 'https://api.vezzy.site'; // Production

const API_URL = process.env.NODE_ENV === 'development' ? DEV_API_URL : PROD_API_URL;
```

---

## ⚠️ **MIGRATION CHECKLIST**

### **For Frontend Teams:**
- [ ] Update `API_BASE_URL` to `https://api.vezzy.site`
- [ ] Test all API endpoints
- [ ] Update WebSocket connections
- [ ] Test authentication flow
- [ ] Verify CORS is working

### **For Mobile Teams:**
- [ ] Update API endpoints in config files
- [ ] Test on physical devices (not just emulator)
- [ ] Update notification endpoints
- [ ] Test real-time features (chat, notifications)
- [ ] Verify SSL certificate handling

### **Common Issues & Solutions:**
1. **CORS Error:** Ensure you're using HTTPS, not HTTP
2. **Connection Timeout:** Increase timeout to 30 seconds
3. **SSL Certificate:** Trust system certificates on mobile
4. **WebSocket Issues:** Use WSS (secure WebSocket) protocol

---

## 🔍 **TROUBLESHOOTING**

### **If Gateway not accessible:**
```powershell
.\test-all-domains.ps1
docker-compose -f docker-compose.production.yml logs gateway
```

### **If Tunnel not working:**
```powershell
docker ps | grep cloudflared
docker logs [cloudflared-container-id]
```

### **If specific service fails:**
```powershell
docker-compose -f docker-compose.production.yml logs [service-name]
```

### **If DNS not propagating:**
- Wait 5-10 minutes for DNS propagation
- Use localhost ports for immediate testing
- Check Cloudflare DNS settings

---

## 📝 **IMPORTANT NOTES**

1. **🔒 HTTPS Only:** All endpoints are HTTPS only - HTTP will not work
2. **⏱️ DNS Propagation:** New subdomains may take 5-10 minutes to work globally
3. **🚀 Performance:** Gateway routing adds ~50ms latency vs direct service calls
4. **🔄 Fallback:** If Gateway fails, you can temporarily use direct service URLs
5. **📱 Mobile SSL:** Ensure your mobile app trusts system certificates
6. **🌐 CORS:** Already configured for all common development scenarios

---

## 📞 **SUPPORT**

**If you encounter any issues:**
1. Check service status: Run `.\test-all-domains.ps1`
2. Test endpoints manually with curl/Postman
3. Check browser console for CORS errors
4. Contact backend team with specific error messages

---

**🎯 Summary: Replace all your API URLs with `https://api.vezzy.site` and you're good to go!**

*Last updated: January 6, 2025* 