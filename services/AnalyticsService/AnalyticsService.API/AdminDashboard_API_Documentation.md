# ADMIN DASHBOARD CONTROLLER API DOCUMENTATION

## Base URL
```
http://localhost:5006/api/analytics/admin
```

## Authentication
- **Required**: Bearer Token (JWT)
- **Role**: Admin only
- **Header**: `Authorization: Bearer {your_jwt_token_here}`

---

## ENDPOINTS

### 1. GET Admin Dashboard
- **Endpoint**: `GET /dashboard`
- **Description**: Get comprehensive admin dashboard with system overview, financial data, user stats, and event analytics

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
    "systemOverview": {
      "totalUsers": 1250,
      "totalEvents": 89,
      "totalTicketsSold": 3456,
      "totalRevenue": 125000.50,
      "platformRevenue": 1250.00,
      "pendingWithdrawals": 5,
      "pendingEventApprovals": 12,
      "activeEvents": 45,
      "completedEvents": 32,
      "growth": {
        "usersGrowth": 12.5,
        "eventsGrowth": 8.3,
        "revenueGrowth": 15.2,
        "ticketsGrowth": 9.7
      }
    },
    "financialOverview": { /* Financial data */ },
    "userStatistics": { /* User analytics */ },
    "eventStatistics": { /* Event analytics */ },
    "recentActivities": [ /* Recent activities */ ],
    "generatedAt": "2024-01-20T10:30:00Z"
  }
}
```

---

### 2. GET User Analytics
- **Endpoint**: `GET /analytics/users`
- **Description**: Get detailed user analytics including growth, demographics, and activity

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period for analysis |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| includeComparison | bool | No | false | Include comparison data |
| comparisonPeriod | TimePeriod (int) | No | null | Period for comparison |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "userGrowth": {
      "newUsersToday": 15,
      "newUsersThisWeek": 89,
      "newUsersThisMonth": 234,
      "newUsersThisYear": 1250,
      "activeUsers": 1100,
      "inactiveUsers": 150,
      "growthChart": [ /* Growth data by period */ ],
      "usersByRole": {
        "User": 1000,
        "EventManager": 200,
        "Admin": 50
      }
    },
    "userDemographics": { /* Demographics data */ },
    "userActivity": { /* Activity patterns */ }
  }
}
```

---

### 3. GET Event Analytics
- **Endpoint**: `GET /analytics/events`
- **Description**: Get comprehensive event analytics

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Analysis period |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| eventManagerId | Guid | No | null | Filter by event manager |
| eventStatus | EventStatus (int) | No | null | Filter by status |
| categoryIds | string[] | No | [] | Filter by categories |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "overview": {
      "totalEvents": 89,
      "eventsThisMonth": 25,
      "eventsThisYear": 89,
      "upcomingEvents": 45,
      "ongoingEvents": 12,
      "completedEvents": 32
    },
    "eventsByStatus": [ /* Status breakdown */ ],
    "eventsByCategory": [ /* Category breakdown */ ],
    "topPerformingEvents": [ /* Best performing events */ ],
    "approvalMetrics": { /* Approval statistics */ }
  }
}
```

---

### 4. GET News Analytics
- **Endpoint**: `GET /analytics/news`
- **Description**: Get comprehensive news analytics including approval metrics, growth trends, and author statistics

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Analysis period |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| includeComparison | bool | No | false | Include comparison data |
| comparisonPeriod | TimePeriod (int) | No | null | Period for comparison |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "overview": {
      "totalNews": 245,
      "newsToday": 5,
      "newsThisWeek": 28,
      "newsThisMonth": 89,
      "newsThisYear": 245,
      "pendingNews": 12,
      "approvedNews": 198,
      "rejectedNews": 35,
      "visibleNews": 198,
      "hiddenNews": 47
    },
    "newsByStatus": [
      {
        "status": 1,
        "count": 198,
        "percentage": 80.8
      },
      {
        "status": 2,
        "count": 35,
        "percentage": 14.3
      },
      {
        "status": 0,
        "count": 12,
        "percentage": 4.9
      }
    ],
    "newsByEvent": [
      {
        "eventId": "12345678-1234-1234-1234-123456789012",
        "eventName": "Tech Conference 2024",
        "newsCount": 15,
        "approvedCount": 12,
        "pendingCount": 3,
        "lastNewsDate": "2024-01-20T10:30:00Z"
      }
    ],
    "newsByAuthor": [
      {
        "authorId": "87654321-4321-4321-4321-210987654321",
        "authorName": "John Doe",
        "totalNews": 25,
        "approvedNews": 22,
        "pendingNews": 2,
        "rejectedNews": 1,
        "approvalRate": 88.0,
        "lastNewsDate": "2024-01-20T09:15:00Z"
      }
    ],
    "topNews": [
      {
        "newsId": "11111111-2222-3333-4444-555555555555",
        "newsTitle": "Breaking: Major Tech Announcement",
        "eventName": "Tech Conference 2024",
        "authorName": "Jane Smith",
        "status": 1,
        "createdAt": "2024-01-20T08:00:00Z",
        "approvedAt": "2024-01-20T09:00:00Z",
        "viewCount": 1250,
        "commentCount": 45
      }
    ],
    "approvalMetrics": {
      "pendingApprovals": 12,
      "approvedToday": 3,
      "rejectedToday": 1,
      "approvedThisWeek": 18,
      "rejectedThisWeek": 4,
      "averageApprovalTimeHours": 6.5,
      "approvalRate": 81.8,
      "approvalTrend": [ /* Approval trend data */ ]
    },
    "growthTrend": [
      {
        "period": "2024-01-15T00:00:00Z",
        "newNews": 8,
        "totalNews": 237,
        "periodLabel": "Jan 15"
      }
    ]
  }
}
```

---

### 5. GET Financial Analytics
- **Endpoint**: `GET /analytics/financial`
- **Description**: Get detailed financial overview and revenue analytics

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| period | TimePeriod (int) | No | 3 (ThisMonth) | Analysis period |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| eventIds | Guid[] | No | [] | Filter by events |
| categoryIds | string[] | No | [] | Filter by categories |
| paymentStatus | PaymentStatus (int) | No | null | Filter by payment status |

#### Response
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "todayRevenue": 2500.00,
    "weekRevenue": 15000.00,
    "monthRevenue": 45000.00,
    "yearRevenue": 125000.50,
    "revenueTimeline": [ /* Revenue by period */ ],
    "topEventsByRevenue": [ /* Top revenue events */ ],
    "withdrawalStats": { /* Withdrawal data */ },
    "platformFees": { /* Platform fee breakdown */ }
  }
}
```

---

### 5. GET Quick Export Analytics (Simple)
- **Endpoint**: `GET /analytics/export/excel`
- **Description**: Quick export analytics to CSV with basic filters

#### Request Parameters
| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| analyticsType | string | Yes | - | Type: "users", "events", "financial" |
| period | TimePeriod (int) | No | 3 (ThisMonth) | Time period |
| customStartDate | DateTime | No | null | Custom start date |
| customEndDate | DateTime | No | null | Custom end date |
| groupBy | GroupBy (int) | No | 1 (Day) | Data grouping |
| language | Language (int) | No | 0 (Default) | Export language |

#### Response
- **Content-Type**: `text/csv`
- **File Download**: `admin-analytics-{analyticsType}-{yyyyMMdd}.csv`

---

### 6. POST Export Analytics (Advanced)
- **Endpoint**: `POST /analytics/export/excel`
- **Description**: Export analytics with advanced options and pre-fetched data

#### Request Body
```json
{
  "analyticsType": "users",
  "language": 1,
  "analyticsData": null,
  "filter": {
    "period": 3,
    "customStartDate": "2024-01-01T00:00:00Z",
    "customEndDate": "2024-01-31T23:59:59Z",
    "groupBy": 1,
    "includeComparison": true,
    "comparisonPeriod": 2
  }
}
```

#### Response
- **Content-Type**: `text/csv`
- **File Download**: `admin-analytics-{analyticsType}-{yyyyMMdd}.csv`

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

### NewsStatus
```csharp
public enum NewsStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
```

---

## EXAMPLE REQUESTS

### Example 1: Get Admin Dashboard - This Month Data
```http
GET http://localhost:5006/api/analytics/admin/dashboard?period=3&groupBy=1&includeRealtimeData=true
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 2: Get Admin Dashboard - Custom Date Range
```http
GET http://localhost:5006/api/analytics/admin/dashboard?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-01-31T23:59:59Z&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 3: Get Admin Dashboard - Last Quarter with Weekly Grouping
```http
GET http://localhost:5006/api/analytics/admin/dashboard?period=9&groupBy=2&includeMetrics=revenue,users,events
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 4: Get User Analytics - This Year
```http
GET http://localhost:5006/api/analytics/admin/analytics/users?period=10&groupBy=3&includeComparison=true&comparisonPeriod=11
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 5: Get User Analytics - Last 30 Days
```http
GET http://localhost:5006/api/analytics/admin/analytics/users?period=6&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 6: Get User Analytics - Custom Range with Comparison
```http
GET http://localhost:5006/api/analytics/admin/analytics/users?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-03-31T23:59:59Z&groupBy=3&includeComparison=true&comparisonPeriod=8
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 7: Get Event Analytics - This Month
```http
GET http://localhost:5006/api/analytics/admin/analytics/events?period=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 8: Get Event Analytics - Filtered by Status
```http
GET http://localhost:5006/api/analytics/admin/analytics/events?period=6&eventStatus=3&groupBy=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 9: Get Event Analytics - Filtered by Categories
```http
GET http://localhost:5006/api/analytics/admin/analytics/events?period=3&categoryIds=cat1,cat2,cat3&groupBy=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 10: Get Financial Analytics - This Year
```http
GET http://localhost:5006/api/analytics/admin/analytics/financial?period=10&groupBy=3
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 11: Get Financial Analytics - Last Quarter with Event Filter
```http
GET http://localhost:5006/api/analytics/admin/analytics/financial?period=9&groupBy=2&eventIds=event1,event2&paymentStatus=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 12: Get Financial Analytics - Custom Range
```http
GET http://localhost:5006/api/analytics/admin/analytics/financial?period=12&customStartDate=2024-01-01T00:00:00Z&customEndDate=2024-06-30T23:59:59Z&groupBy=3
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 13: Quick Export Users Analytics - English
```http
GET http://localhost:5006/api/analytics/admin/analytics/export/excel?analyticsType=users&period=3&groupBy=1&language=2
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 14: Quick Export Events Analytics - Vietnamese
```http
GET http://localhost:5006/api/analytics/admin/analytics/export/excel?analyticsType=events&period=6&groupBy=2&language=1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 15: Quick Export Financial Analytics - Default Language
```http
GET http://localhost:5006/api/analytics/admin/analytics/export/excel?analyticsType=financial&period=10&groupBy=3&language=0
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Example 16: Advanced Export Users Analytics - Vietnamese
```http
POST http://localhost:5006/api/analytics/admin/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "users",
  "language": 1,
  "filter": {
    "period": 3,
    "groupBy": 1,
    "includeComparison": true,
    "comparisonPeriod": 2
  }
}
```

### Example 17: Advanced Export Events Analytics - English
```http
POST http://localhost:5006/api/analytics/admin/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "events",
  "language": 2,
  "filter": {
    "period": 12,
    "customStartDate": "2024-01-01T00:00:00Z",
    "customEndDate": "2024-12-31T23:59:59Z",
    "groupBy": 3,
    "eventStatus": 3,
    "categoryIds": ["cat1", "cat2"]
  }
}
```

### Example 18: Advanced Export Financial Analytics - Default
```http
POST http://localhost:5006/api/analytics/admin/analytics/export/excel
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "analyticsType": "financial",
  "language": 0,
  "filter": {
    "period": 6,
    "groupBy": 1,
    "paymentStatus": 1,
    "includeComparison": false
  }
}
```

### Example 4: Get Event Analytics with Filters
```http
GET /api/analytics/admin/events/analytics?period=3&groupBy=1&eventStatus=4&categoryIds=cat1,cat2
Authorization: Bearer {admin_jwt_token}
```

### Example 5: Get News Analytics for Current Month
```http
GET /api/analytics/admin/news/analytics?period=3&groupBy=1
Authorization: Bearer {admin_jwt_token}
```

**Response:**
```json
{
  "isSuccess": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "overview": {
      "totalNews": 245,
      "newsToday": 5,
      "newsThisWeek": 28,
      "newsThisMonth": 89,
      "pendingNews": 12,
      "approvedNews": 198,
      "rejectedNews": 35,
      "approvalRate": 81.8
    },
    "newsByStatus": [ /* Status breakdown */ ],
    "newsByEvent": [ /* News by event */ ],
    "newsByAuthor": [ /* Author statistics */ ],
    "topNews": [ /* Top performing news */ ],
    "approvalMetrics": { /* Approval workflow data */ },
    "growthTrend": [ /* Growth over time */ ]
  }
}
```

### Example 6: Get News Analytics with Custom Date Range and Weekly Grouping
```http
GET /api/analytics/admin/news/analytics?period=12&customStartDate=2024-01-01&customEndDate=2024-01-31&groupBy=2
Authorization: Bearer {admin_jwt_token}
```

### Example 7: Get Financial Analytics with Event Filters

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

### 403 Forbidden
```json
{
  "isSuccess": false,
  "statusCode": 403,
  "message": "Admin access required",
  "data": null
}
```

### 500 Internal Server Error
```json
{
  "isSuccess": false,
  "statusCode": 500,
  "message": "An error occurred while retrieving admin dashboard data",
  "data": null
}
```

---

## NOTES

1. **Authentication**: All endpoints require valid JWT token with Admin role
2. **Rate Limiting**: Export endpoints may have rate limiting applied
3. **Data Freshness**: Dashboard data is cached for performance, real-time flag forces fresh data
4. **Export Format**: All exports are in CSV format with UTF-8 BOM for Excel compatibility
5. **Localization**: Vietnamese (1), English (2), Default (0 - fallback to English)
6. **Date Format**: All dates should be in ISO 8601 format (YYYY-MM-DDTHH:mm:ssZ)
7. **File Downloads**: Export endpoints return file downloads with appropriate headers 