# Global Exception Handler Middleware

## Overview
The Global Exception Handler Middleware catches all unhandled exceptions in the API and returns consistent JSON error responses.

---

## Features

### 1. **Catches All Unhandled Exceptions**
- Wraps the entire request pipeline
- Prevents application crashes
- Ensures graceful error handling

### 2. **Returns Structured JSON Responses**
All error responses follow this format:

```json
{
  "success": false,
  "message": "A user-friendly error message",
  "error": "Detailed error information",
  "statusCode": 400,
  "path": "/api/users",
  "timestamp": "2025-11-07T10:30:00Z",
  "details": "Stack trace (Development only)"
}
```

### 3. **Exception Type Mapping**

| Exception Type | HTTP Status | Message |
|----------------|-------------|---------|
| `ArgumentNullException` | 400 Bad Request | "Invalid input: required field is missing" |
| `ArgumentException` | 400 Bad Request | "Invalid input provided" |
| `InvalidOperationException` | 500 Internal Server Error | "An operation failed" |
| `UnauthorizedAccessException` | 401 Unauthorized | "Unauthorized access" |
| `KeyNotFoundException` | 404 Not Found | "Resource not found" |
| **All Other Exceptions** | 500 Internal Server Error | "An unexpected error occurred" |

### 4. **Environment-Aware Responses**

**Development Mode:**
- ✅ Full error messages
- ✅ Stack traces included
- ✅ Exception details visible

**Production Mode:**
- ✅ Generic error messages
- ❌ No stack traces
- ❌ No sensitive details exposed

---

## Example Error Responses

### ArgumentException (400 Bad Request)
```json
{
  "success": false,
  "message": "Invalid input provided",
  "error": "User ID must be greater than zero",
  "statusCode": 400,
  "path": "/api/users/0",
  "timestamp": "2025-11-07T10:30:00Z",
  "details": "Stack trace here (Development only)"
}
```

### KeyNotFoundException (404 Not Found)
```json
{
  "success": false,
  "message": "Resource not found",
  "error": "User with ID 999 not found",
  "statusCode": 404,
  "path": "/api/users/999",
  "timestamp": "2025-11-07T10:30:00Z"
}
```

### Unhandled Exception (500 Internal Server Error)
```json
{
  "success": false,
  "message": "An unexpected error occurred",
  "error": "An internal server error occurred. Please contact support.",
  "statusCode": 500,
  "path": "/api/users",
  "timestamp": "2025-11-07T10:30:00Z"
}
```

---

## Middleware Order in Pipeline

```csharp
var app = builder.Build();

// 1. Global Exception Handler (FIRST - catches all exceptions)
app.UseGlobalExceptionHandler();

// 2. Request Logging (logs all requests)
app.UseRequestLogging();

// 3. Swagger (Development only)
app.UseSwagger();
app.UseSwaggerUI();

// 4. HTTPS Redirection
app.UseHttpsRedirection();

// 5. CORS
app.UseCors("AllowAll");

// 6. Authorization
app.UseAuthorization();

// 7. Controllers (LAST)
app.MapControllers();
```

**Why First?**
- Catches exceptions from all subsequent middleware
- Ensures consistent error handling throughout the application
- Prevents unhandled exceptions from crashing the API

---

## Logging

All exceptions are logged with full details:

```
error: UserManagementAPI.Middleware.GlobalExceptionHandlerMiddleware[0]
      An unhandled exception occurred: User ID must be greater than zero
      System.ArgumentException: User ID must be greater than zero
         at UserManagementAPI.Services.UserService.GetUserByIdAsync(Int32 id)
         ...
```

---

## Benefits

✅ **Consistent Error Format** - All errors follow the same JSON structure
✅ **Better Security** - Hides sensitive details in production
✅ **Improved Debugging** - Full stack traces in development
✅ **User-Friendly Messages** - Clear, actionable error messages
✅ **Prevents Crashes** - Gracefully handles all exceptions
✅ **Centralized Logic** - All error handling in one place
✅ **Production Ready** - Different behavior for dev/prod environments

---

## Testing Exception Handling

You can test the exception handler by triggering various errors:

1. **ArgumentException** - Try invalid pagination: `GET /api/users/paged?pageNumber=0`
2. **Not Found** - Try non-existent user: `GET /api/users/99999`
3. **Validation Errors** - Send invalid data in POST/PUT requests
4. **Service Errors** - Any unhandled error in the service layer

All exceptions will be caught and returned as JSON with appropriate status codes!
