# 🚀 Veezy Backend - Render.com Deployment Guide

## Overview
Deploy Veezy microservices architecture on Render.com with 8 individual services.

## Prerequisites
- GitHub repo: `https://github.com/ndtp2003/VeezyBackend`
- Branch: `deploy2`
- Render.com account (free tier available)

## Services to Deploy

### 1. **Gateway** (API Gateway & SignalR)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `Gateway/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 2. **IdentityService** (Authentication)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/IdentityService/IdentityService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 3. **EventService** (Events & Categories)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/EventService/EventService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 4. **TicketService** (Tickets & Payments)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/TicketService/TicketService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 5. **ChatService** (Real-time Chat & AI)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/ChatService/ChatService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 6. **AnalyticsService** (Analytics & Reporting)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/AnalyticsService/AnalyticsService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 7. **NotificationService** (Push Notifications)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/NotificationService/NotificationService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

### 8. **FeedbackService** (User Feedback)
- **Service Type:** Web Service
- **Repository:** `https://github.com/ndtp2003/VeezyBackend`
- **Branch:** `deploy2`
- **Root Directory:** `/`
- **Dockerfile Path:** `services/FeedbackService/FeedbackService.API/Dockerfile`
- **Port:** `80`
- **Environment Variables:**
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://+:80
  ```

## Deployment Steps

### Step 1: Create Services on Render
1. Go to [render.com](https://render.com) and sign up/login
2. Click **"New +"** → **"Web Service"**
3. Connect your GitHub account
4. Select repository: `ndtp2003/VeezyBackend`
5. Choose branch: `deploy2`

### Step 2: Configure Each Service
For each service above, create a new Web Service with:
- **Name:** `veezy-[servicename]` (e.g., `veezy-gateway`)
- **Dockerfile Path:** As specified above
- **Instance Type:** Free (for testing)
- **Environment Variables:** As specified above

### Step 3: Update Ocelot Configuration
After all services are deployed, update Gateway's ocelot.Production.json with actual Render URLs:

Replace `servicename:80` with actual Render URLs like:
```json
"Host": "veezy-identityservice.onrender.com"
"Port": 443
```

### Step 4: Test Deployment
1. Wait for all services to deploy (15-30 minutes)
2. Test Gateway: `https://veezy-gateway.onrender.com/api/Category`
3. Test individual services: `https://veezy-eventservice.onrender.com/swagger`

## Production URLs (After Deployment)
- **Gateway:** `https://veezy-gateway.onrender.com`
- **IdentityService:** `https://veezy-identityservice.onrender.com`
- **EventService:** `https://veezy-eventservice.onrender.com`
- **TicketService:** `https://veezy-ticketservice.onrender.com`
- **ChatService:** `https://veezy-chatservice.onrender.com`
- **AnalyticsService:** `https://veezy-analyticsservice.onrender.com`
- **NotificationService:** `https://veezy-notificationservice.onrender.com`
- **FeedbackService:** `https://veezy-feedbackservice.onrender.com`

## Testing Endpoints
```bash
# Test through Gateway (main endpoint)
GET https://veezy-gateway.onrender.com/api/Category
GET https://veezy-gateway.onrender.com/api/Event/home?onlyUpcoming=false

# Test individual services
GET https://veezy-eventservice.onrender.com/api/Category
GET https://veezy-identityservice.onrender.com/swagger
```

## Notes
- Free tier services sleep after 15 minutes of inactivity
- First request after sleep takes 30-60 seconds to wake up
- MongoDB Atlas and Supabase connections are already configured
- All services use HTTPS in production automatically