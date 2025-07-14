# EVENT MANAGER DASHBOARD CONTROLLER API DOCUMENTATION

## Base URL
```
http://localhost:5006/api/analytics/eventManager
```

## Authentication
- **Required**: Bearer Token (JWT)
- **Role**: EventManager only
- **Header**: `Authorization: Bearer {your_jwt_token_here}`
- **Note**: Event managers can only access their own data

---

## ENDPOINTS

### 1. GET Event Manager Dashboard
- **Endpoint**: `GET /dashboard`
- **Description**: Get comprehensive event manager dashboard with overview, financial data, and ticket statistics

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for data |
| customStartDate | DateTime | No | null | Custom start date (if period is Custom) |
| customEndDate | DateTime | No | null | Custom end date (if period is Custom) |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping method |
| includeMetrics | string[] | No | [] | Specific metrics to include |
| includeRealtimeData | bool | No | true | Include real-time data |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "overview": {
      "eventManagerId": "12345678-1234-1234-1234-123456789012",
      "eventManagerName": "John Smith",
      "totalEvents": 25,
      "activeEvents": 8,
      "completedEvents": 15,
      "totalTicketsSold": 1250,
      "totalAttendees": 1250,
      "totalRevenue": 45000.00,
      "availableBalance": 44550.00
    },
    "financial": {
      "todayRevenue": 250.00,
      "weekRevenue": 2500.00,
      "monthRevenue": 12000.00,
      "yearRevenue": 45000.00,
      "revenueByEvent": [ /* Revenue breakdown by event */ ],
      "revenueTimeline": [ /* Revenue over time */ ]
    },
    "ticketStats": {
      "totalTicketsCreated": 1500,
      "totalTicketsSold": 1250,
      "overallSoldPercentage": 83.3,
      "averageTicketPrice": 36.00,
      "salesTrend": [ /* Sales trend data */ ]
    },
    "upcomingEvents": [ /* Upcoming events list */ ],
    "recentActivities": [ /* Recent activities */ ],
    "generatedAt": "2024-01-20T10:30:00Z"
  }
}
```

---

### 2. GET Event Manager Revenue Analytics
- **Endpoint**: `GET /analytics/revenue`
- **Description**: Get detailed revenue analytics for the event manager's events

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| eventIds | Guid[] | No | [] | Filter by specific events |
| categoryIds | string[] | No | [] | Filter by categories |
| paymentStatus | PaymentStatus (int) | No | null | Filter by payment status |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": [
    {
      "eventId": "87654321-4321-4321-4321-210987654321",
      "eventName": "Summer Music Festival",
      "revenue": 15000.00,
      "netRevenue": 14850.00,
      "ticketsSold": 500,
      "eventDate": "2024-07-15T18:00:00Z",
      "status": 3
    }
  ]
}
```

---

### 3. GET Event Manager Ticket Statistics
- **Endpoint**: `GET /analytics/tickets`
- **Description**: Get detailed ticket statistics for the event manager's events

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "totalTicketsCreated": 1500,
    "totalTicketsSold": 1250,
    "overallSoldPercentage": 83.3,
    "averageTicketPrice": 36.00,
    "salesTrend": [
      {
        "period": "2024-01-01T00:00:00Z",
        "ticketsSold": 150,
        "revenue": 5400.00,
        "periodLabel": "Jan 01"
      }
    ]
  }
}
```

---

### 4. GET Upcoming Events
- **Endpoint**: `GET /analytics/upcoming-events`
- **Description**: Get list of upcoming events for the event manager

#### Request Parameters
None

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": [
    {
      "eventId": "87654321-4321-4321-4321-210987654321",
      "eventName": "Spring Concert",
      "eventDate": "2024-04-15T19:00:00Z",
      "status": 2,
      "totalTickets": 300,
      "ticketsSold": 150,
      "revenue": 4500.00,
      "daysUntilEvent": 45
    }
  ]
}
```

---

### 5. GET Event Revenue Analytics (Specific Event)
- **Endpoint**: `GET /events/{eventId}/revenue`
- **Description**: Get revenue analytics for a specific event (must be owner or co-manager)

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| eventId | Guid | Yes | - | Event ID (in URL path) |
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "eventId": "87654321-4321-4321-4321-210987654321",
    "eventName": "Summer Music Festival",
    "revenue": 15000.00,
    "netRevenue": 14850.00,
    "ticketsSold": 500,
    "eventDate": "2024-07-15T18:00:00Z",
    "status": 3
  }
}
```

---

### 6. GET Event Ticket Analytics (Specific Event)
- **Endpoint**: `GET /events/{eventId}/tickets`
- **Description**: Get ticket analytics for a specific event (must be owner or co-manager)

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| eventId | Guid | Yes | - | Event ID (in URL path) |
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "totalTicketsCreated": 600,
    "totalTicketsSold": 500,
    "overallSoldPercentage": 83.3,
    "averageTicketPrice": 30.00,
    "salesTrend": [ /* Sales trend for this event */ ]
  }
}
```

---

### 7. GET Event Activities (Specific Event)
- **Endpoint**: `GET /events/{eventId}/activities`
- **Description**: Get activity log for a specific event (must be owner or co-manager)

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| eventId | Guid | Yes | - | Event ID (in URL path) |
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": [
    {
      "activityType": "TICKET_SALE",
      "description": "5 tickets sold for VIP section",
      "timestamp": "2024-01-20T10:15:00Z",
      "relatedEntityId": "ticket-order-123",
      "amount": 150.00
    }
  ]
}
```

---

### 8. GET Real-time Overview
- **Endpoint**: `GET /realtime/overview`
- **Description**: Get real-time overview data for the event manager

#### Request Parameters
None

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "eventManagerId": "12345678-1234-1234-1234-123456789012",
    "eventManagerName": "John Smith",
    "totalEvents": 25,
    "activeEvents": 8,
    "completedEvents": 15,
    "totalTicketsSold": 1250,
    "totalAttendees": 1250,
    "totalRevenue": 45000.00,
    "availableBalance": 44550.00
  }
}
```

---

### 9. GET Quick Export Analytics (Simple)
- **Endpoint**: `GET /analytics/export/excel`
- **Description**: Quick export analytics to CSV with basic filters

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| analyticsType | string | Yes | - | Type: "revenue", "tickets", "dashboard" |
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| language | Language (int) | No | 0 (Default) | Export language |

#### Response
- **Content-Type**: `text/csv`
- **File Download**: `event-analytics-{analyticsType}-{yyyyMMdd}.csv`

---

### 10. POST Export Analytics (Advanced)
- **Endpoint**: `POST /analytics/export/excel`
- **Description**: Export analytics with advanced options and pre-fetched data

#### Request Body
```json
{
  "analyticsType": "revenue",
  "language": 1,
  "analyticsData": null,
  "filter": {
    "period": 3,
    "customStartDate": "2024-01-01T00:00:00Z",
    "customEndDate": "2024-01-31T23:59:59Z",
    "groupBy": 1,
    "eventIds": ["event1", "event2"],
    "paymentStatus": 1
  }
}
```

#### Response
- **Content-Type**: `text/csv`
- **File Download**: `event-analytics-{analyticsType}-{yyyyMMdd}.csv`

---

## ENUMS

### TimePeriod
```csharp
public enum TimePeriod
{
    Today = 0,
    Yesterday = 1,
    ThisWeek = 2,
    ThisMonth = 3,
    LastWeek = 4,
    LastMonth = 5,
    Last30Days = 6,
    Last90Days = 7,
    ThisQuarter = 8,
    LastQuarter = 9,
    ThisYear = 10,
    LastYear = 11,
    Custom = 12
}
```

### GroupBy
```csharp
public enum GroupBy
{
    Hour = 0,
    Day = 1,
    Week = 2,
    Month = 3,
    Quarter = 4,
    Year = 5
}
```

### Language
```csharp
public enum Language
{
    Default = 0,
    Vie = 1,
    Eng = 2
}
```

### EventStatus
```csharp
public enum EventStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Active = 3,
    Completed = 4,
    Cancelled = 5,
    Rejected = 6
}
```

### PaymentStatus
```csharp
public enum PaymentStatus
{
    Pending = 0,
    Success = 1,
    Failed = 2,
    Refunded = 3
}
```

---

## EXAMPLE REQUESTS

### Example 1: Get Event Manager Dashboard - This Month Data
```http
GET http://localhost:5006/api/analytics/eventManager/dashboard?period=3&groupBy=1&includeRealtimeData=true
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 2: Get Event Manager Dashboard - Custom Date Range
```http
GET http://localhost:5006/api/analytics/eventManager/dashboard?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-03-31T23:59:59Z&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 3: Get Event Manager Dashboard - Last Quarter
```http
GET http://localhost:5006/api/analytics/eventManager/dashboard?period=9&groupBy=3&includeMetrics=revenue,tickets
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 4: Get Revenue Analytics - This Year
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/revenue?period=10&groupBy=3
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 5: Get Revenue Analytics - Filtered by Events
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/revenue?period=3&eventIds=event1,event2,event3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 6: Get Revenue Analytics - Filtered by Payment Status
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/revenue?period=6&paymentStatus=1&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 7: Get Ticket Statistics - This Month
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/tickets?period=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 8: Get Ticket Statistics - Last 90 Days
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/tickets?period=7&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 9: Get Ticket Statistics - Custom Range
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/tickets?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-06-30T23:59:59Z&groupBy=3
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 10: Get Upcoming Events
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/upcoming-events
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 11: Get Upcoming Events (Alternative endpoint)
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/upcoming-events
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 12: Get Upcoming Events (Alternative endpoint 2)
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/upcoming-events
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 13: Get Event Revenue - Specific Event (This Month)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/revenue?period=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 14: Get Event Revenue - Specific Event (Custom Range)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/revenue?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-01-31T23:59:59Z&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 15: Get Event Revenue - Specific Event (Last Quarter)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/revenue?period=9&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 16: Get Event Tickets - Specific Event (This Month)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/tickets?period=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 17: Get Event Tickets - Specific Event (Last 30 Days)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/tickets?period=6&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 18: Get Event Tickets - Specific Event (This Year)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/tickets?period=10&groupBy=3
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 19: Get Event Activities - Specific Event (This Month)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/activities?period=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 20: Get Event Activities - Specific Event (Last Week)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/activities?period=4&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 21: Get Event Activities - Specific Event (Custom Range)
```http
GET http://localhost:5006/api/analytics/eventManager/events/87654321-4321-4321-4321-210987654321/activities?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-01-31T23:59:59Z&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 22: Get Real-time Overview
```http
GET http://localhost:5006/api/analytics/eventManager/realtime/overview
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 23: Get Real-time Overview (Alternative call)
```http
GET http://localhost:5006/api/analytics/eventManager/realtime/overview
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 24: Get Real-time Overview (Alternative call 2)
```http
GET http://localhost:5006/api/analytics/eventManager/realtime/overview
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 25: Quick Export Revenue Analytics - English
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/export/excel?analyticsType=revenue&period=3&groupBy=1&language=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 26: Quick Export Ticket Analytics - Vietnamese
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/export/excel?analyticsType=tickets&period=6&groupBy=2&language=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 27: Quick Export Dashboard Analytics - Default Language
```http
GET http://localhost:5006/api/analytics/eventManager/analytics/export/excel?analyticsType=dashboard&period=10&groupBy=3&language=0
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 28: Advanced Export Revenue Analytics - Vietnamese
```http
POST http://localhost:5006/api/analytics/eventManager/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "revenue",
  "language": 1,
  "filter": {
    "period": 3,
    "groupBy": 1,
    "eventIds": ["event1", "event2"],
    "paymentStatus": 1
  }
}
```

### Example 29: Advanced Export Ticket Analytics - English
```http
POST http://localhost:5006/api/analytics/eventManager/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "tickets",
  "language": 2,
  "filter": {
    "period": 12,
    "customStartDate": "2024-01-01T00:00:00Z",
    "customEndDate": "2024-12-31T23:59:59Z",
    "groupBy": 3
  }
}
```

### Example 30: Advanced Export Dashboard Analytics - Default
```http
POST http://localhost:5006/api/analytics/eventManager/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "dashboard",
  "language": 0,
  "filter": {
    "period": 6,
    "groupBy": 2,
    "includeRealtimeData": true,
    "includeMetrics": ["revenue", "tickets", "events"]
  }
}
```

---

## ERROR RESPONSES

### 400 Bad Request
```json
{
  "isSuccess": false,
  "statusCode": 400,
  "message": "Invalid request parameters",
  "data": null
}
```

### 401 Unauthorized
```json
{
  "isSuccess": false,
  "statusCode": 401,
  "message": "Authentication required",
  "data": null
}
```

### 403 Forbidden (Event Access)
```json
{
  "isSuccess": false,
  "statusCode": 403,
  "message": "You are not authorized to view analytics for this event",
  "data": null
}
```

### 403 Forbidden (Role Access)
```json
{
  "isSuccess": false,
  "statusCode": 403,
  "message": "EventManager access required",
  "data": null
}
```

### 404 Not Found
```json
{
  "isSuccess": false,
  "statusCode": 404,
  "message": "Event not found or you don't have access to it",
  "data": null
}
```

### 500 Internal Server Error
```json
{
  "isSuccess": false,
  "statusCode": 500,
  "message": "An error occurred while retrieving event manager dashboard data",
  "data": null
}
```

---

## AUTHORIZATION NOTES

### Event-Specific Endpoints Authorization
For endpoints that access specific events (`/events/{eventId}/*`), the system checks:

1. **Event Owner**: Event manager who created the event (full access)
2. **Event Co-Manager**: Event manager added as collaborator (full access)
3. **Other Event Managers**: No access (403 Forbidden)

### Data Isolation
- Event managers can only see data for events they own or co-manage
- No access to other event managers' data
- System-wide analytics are not available to event managers

---

## NOTES

1. **Authentication**: All endpoints require valid JWT token with EventManager role
2. **Data Scope**: Event managers only see data for their own events
3. **Authorization**: Event-specific endpoints check ownership/collaboration
4. **Rate Limiting**: Export endpoints may have rate limiting applied
5. **Export Format**: All exports are in CSV format with UTF-8 BOM for Excel compatibility
6. **Localization**: Vietnamese (1), English (2), Default (0 - fallback to English)
7. **Date Format**: All dates should be in ISO 8601 format (YYYY-MM-DDTHH:mm:ssZ)
8. **File Downloads**: Export endpoints return file downloads with appropriate headers
9. **Real-time Data**: Some endpoints provide real-time vs cached data options
10. **Event Status**: Event managers see events in all statuses (including pending approval) 