# Export EventManager Data Functionality

## Overview
This feature allows EventManagers to export their own data to an Excel file with multiple sheets, one for each collection related to their events and activities.

## New Endpoint
```
GET /api/analytics/eventManager/analytics/export/all-data
```

### Parameters
- `language` (optional): Language for the export (default: Default)

### Response
- Returns an Excel file (.xlsx) containing data from 9 collections
- Each collection becomes a separate sheet in the Excel file
- File name format: `eventmanager-all-data-YYYYMMDD.xlsx`

## Collections Included (9 total)

### 1. 📄 Events
- **Data**: Events created by the EventManager (`Event.CreatedBy = eventManagerId`)
- **Content**: All event information including name, description, location, dates, etc.

### 2. 📄 EventFunds  
- **Data**: Funds of events created by the EventManager
- **Content**: Financial data including revenue, withdrawals, platform fees, etc.

### 3. 📄 EventCollaborators
- **Data**: Collaborators created by the EventManager (with join to Users and Accounts)
- **Content**: Collaborator information with user details (name, email, username, etc.)

### 4. 📄 News
- **Data**: News written by the EventManager (`News.AuthorId = eventManagerId`)
- **Content**: All news articles authored by the EventManager

### 5. 📄 Tickets
- **Data**: Tickets of events created by the EventManager
- **Content**: Ticket information including prices, quantities, sales data, etc.

### 6. 📄 CheckInLogs
- **Data**: Check-in logs of collaborators in events created by the EventManager
- **Logic**: 
  - Get EventCollaborators created by EventManager
  - Get CheckInLogs where CheckInBy is in collaborator AccountIds
- **Content**: Check-in history with timestamps and methods

### 7. 📄 Attendances
- **Data**: Attendances of events created by the EventManager
- **Content**: Attendance records and statistics

### 8. 📄 Comments
- **Data**: Comments in events created by the EventManager
- **Content**: All comments posted in the EventManager's events

### 9. 📄 Notifications
- **Data**: Notifications received by the EventManager (`Notification.UserId = eventManagerId`)
- **Content**: All notifications received by the EventManager

## Logic Filters

### EventManager-Specific Data
- **Events**: Only events where `Event.CreatedBy = eventManagerId`
- **News**: Only news where `News.AuthorId = eventManagerId`
- **EventCollaborators**: Only collaborators where `EventCollaborator.AddedBy = eventManagerId`
- **EventFunds**: Only funds of events created by the EventManager
- **Tickets/Attendances/Comments**: Only data from events created by the EventManager
- **CheckInLogs**: Only logs from collaborators created by the EventManager
- **Notifications**: Only notifications where `Notification.UserId = eventManagerId`

### Data Relationships
- EventManager creates Events → Events have EventFunds, Tickets, Attendances, Comments
- EventManager creates EventCollaborators → Collaborators perform CheckIns
- EventManager writes News → All news authored by them

## Authentication
- Requires EventManager role authentication
- Uses JWT token to identify current EventManager
- Automatically filters data based on authenticated user

## Technical Implementation
- Uses MongoDB aggregation pipelines for efficient joins
- EPPlus library for Excel generation with multiple sheets
- Proper error handling and validation
- Supports multiple languages

## Dependencies
- MongoDB.Driver for data access
- EPPlus for Excel file generation
- AutoMapper for object mapping
