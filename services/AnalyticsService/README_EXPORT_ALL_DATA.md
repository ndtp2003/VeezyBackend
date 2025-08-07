# Export All Data Functionality

## Overview
This feature allows administrators to export data from 19 specific collections to an Excel file with multiple sheets, one for each collection.

## New Endpoint
```
GET /api/analytics/admin/analytics/export/all-data
```

### Parameters
- `language` (optional): Language for the export (default: Default)

### Response
- Returns an Excel file (.xlsx) containing data from 19 collections
- Each collection becomes a separate sheet in the Excel file
- File name format: `admin-all-data-YYYYMMDD.xlsx`

## Collections Included (19 total)

### 1. Users (with joined data)
- Combines User, Account, and UserConfig collections
- Uses MongoDB aggregation pipeline for efficient joining
- Includes all user information, account details, and user preferences
- Removes duplicate fields (e.g., only one userId field)

### 2. Events
- All event data including details, status, approval info

### 3. Tickets
- All ticket information including pricing, availability

### 4. News
- All news articles with approval status

### 5. TicketOrders
- All ticket orders with items and status

### 6. Payments
- All payment transactions

### 7. Reports
- All system reports

### 8. Categories
- All event categories

### 9. Comments
- All user comments on events

### 10. Notifications
- All user notifications

### 11. CheckInLogs
- All check-in records

### 12. Attendances
- All attendance records

### 13. DiscountCodes
- All discount codes

### 14. EventFunds
- All event fund information

### 15. FaceLogs
- All face recognition logs

### 16. FundTransactions
- All fund transactions

### 17. TicketsIssued
- All issued tickets

### 18. VerificationCodes
- All verification codes

### 19. AuthSessions
- All authentication sessions

### 20. AdminNotifications
- All admin notifications

## Technical Implementation

### Performance Optimizations
1. **MongoDB Aggregation Pipeline**: Used for joining Users with Accounts and UserConfigs
2. **Parallel Processing**: All collections are queried efficiently
3. **Memory Efficient**: Data is processed in chunks

### Excel Generation
- Uses EPPlus library for Excel generation
- Each collection becomes a separate worksheet
- Headers are automatically generated from collection field names
- Auto-fit columns for better readability

### Data Handling
- Handles both MongoDB BsonDocument and regular C# objects
- Properly formats dates and complex data types
- Handles null values gracefully
- Removes duplicate fields when joining collections

## Usage Example

```bash
# Export all data with default language
curl -X GET "https://your-api/api/analytics/admin/analytics/export/all-data" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -o "admin-all-data-20241201.xlsx"

# Export with specific language
curl -X GET "https://your-api/api/analytics/admin/analytics/export/all-data?language=Vietnamese" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -o "admin-all-data-20241201.xlsx"
```

## Security
- Requires Admin role authentication
- All data is properly filtered and sanitized
- No sensitive data exposure

## Error Handling
- Returns appropriate HTTP status codes
- Detailed error messages for debugging
- Graceful handling of missing collections

## Dependencies
- EPPlus 7.0.5 for Excel generation
- MongoDB.Driver for data access
- AutoMapper for object mapping
