# User Management Search & Filter Endpoints

## Tổng quan

Các endpoint mới được thêm vào `UserController.cs` để hỗ trợ tìm kiếm và lọc người dùng với thông tin từ cả `User` và `Account` collections.

## Các Endpoint Mới

### 1. Search Users (Tìm kiếm tổng quát)
```
GET /api/User/search
```

**Query Parameters:**
- `searchTerm` (string, optional): Tìm kiếm theo fullName, username, email, phone
- `role` (string, optional): Lọc theo role (Admin, Customer, Collaborator, EventManager)
- `isActive` (bool, optional): Lọc theo trạng thái active
- `isOnline` (bool, optional): Lọc theo trạng thái online
- `isEmailVerified` (bool, optional): Lọc theo trạng thái xác thực email
- `page` (int, default: 1): Trang hiện tại
- `pageSize` (int, default: 10): Số lượng item mỗi trang
- `sortBy` (string, optional): Sắp xếp theo field (fullname, username, email, createdat, lastactiveat, lastlogin)
- `sortDescending` (bool, default: true): Thứ tự sắp xếp

### 2. Search Admins
```
GET /api/User/admins/search
```

**Query Parameters:** (Tương tự như search, nhưng role được fix là "Admin")
- `searchTerm` (string, optional)
- `isActive` (bool, optional)
- `isOnline` (bool, optional)
- `isEmailVerified` (bool, optional)
- `page` (int, default: 1)
- `pageSize` (int, default: 10)
- `sortBy` (string, optional)
- `sortDescending` (bool, default: true)

### 3. Search Customers
```
GET /api/User/customers/search
```

**Query Parameters:** (Tương tự như search, nhưng role được fix là "Customer")
- `searchTerm` (string, optional)
- `isActive` (bool, optional)
- `isOnline` (bool, optional)
- `isEmailVerified` (bool, optional)
- `page` (int, default: 1)
- `pageSize` (int, default: 10)
- `sortBy` (string, optional)
- `sortDescending` (bool, default: true)

### 4. Search Collaborators
```
GET /api/User/collaborators/search
```

**Query Parameters:** (Tương tự như search, nhưng role được fix là "Collaborator")
- `searchTerm` (string, optional)
- `isActive` (bool, optional)
- `isOnline` (bool, optional)
- `isEmailVerified` (bool, optional)
- `page` (int, default: 1)
- `pageSize` (int, default: 10)
- `sortBy` (string, optional)
- `sortDescending` (bool, default: true)

### 5. Search Inactive Users
```
GET /api/User/inactive/search
```

**Query Parameters:** (Tương tự như search, nhưng isActive được fix là false)
- `searchTerm` (string, optional)
- `role` (string, optional)
- `isOnline` (bool, optional)
- `isEmailVerified` (bool, optional)
- `page` (int, default: 1)
- `pageSize` (int, default: 10)
- `sortBy` (string, optional)
- `sortDescending` (bool, default: true)

## Response Format

Tất cả các endpoint đều trả về `UserAccountResponseDto` với thông tin từ cả User và Account:

```json
{
  "flag": true,
  "code": 200,
  "data": {
    "items": [
      {
        "userId": "guid",
        "fullName": "string",
        "phone": "string",
        "email": "string",
        "avatarUrl": "string",
        "gender": "enum",
        "dob": "datetime",
        "location": "string",
        "createdAt": "datetime",
        "accountId": "guid",
        "username": "string",
        "role": "enum",
        "isActive": "boolean",
        "isEmailVerified": "boolean",
        "isOnline": "boolean",
        "lastActiveAt": "datetime",
        "lastLogin": "datetime"
      }
    ],
    "currentPage": 1,
    "pageSize": 10,
    "totalItems": 100,
    "totalPages": 10,
    "hasNextPage": true,
    "hasPreviousPage": false
  },
  "message": null
}
```

## Thứ tự ưu tiên hiển thị

**Mặc định (khi không chỉ định sortBy):**
1. **Online trước** (IsOnline = true)
2. **Theo thời gian tạo** (CreatedAt - mới nhất trước)

**Khi chỉ định sortBy:**
- `fullname`: Sắp xếp theo FullName
- `username`: Sắp xếp theo Username
- `email`: Sắp xếp theo Email
- `createdat`: Sắp xếp theo CreatedAt
- `lastactiveat`: Sắp xếp theo LastActiveAt
- `lastlogin`: Sắp xếp theo LastLogin

## Ví dụ sử dụng

### Tìm kiếm admin online
```
GET /api/User/admins/search?isOnline=true&page=1&pageSize=20
```

### Tìm kiếm customer theo tên
```
GET /api/User/customers/search?searchTerm=Nguyễn%20Văn%20A&page=1&pageSize=10
```

### Tìm kiếm user theo email
```
GET /api/User/search?searchTerm=example@email.com&sortBy=createdat&sortDescending=false
```

### Lọc user chưa xác thực email
```
GET /api/User/search?isEmailVerified=false&isActive=true&page=1&pageSize=50
```

## Lưu ý

1. **URL Encoding**: Các tham số `searchTerm` sẽ được URL decode tự động
2. **Phân trang**: Tất cả endpoint đều hỗ trợ phân trang
3. **Authorization**: Tất cả endpoint đều yêu cầu role "Admin"
4. **SignalR**: Các endpoint sẽ gửi thông báo real-time khi hoàn thành tìm kiếm
5. **Performance**: Sử dụng MongoDB aggregation pipeline để join User và Account collections hiệu quả 