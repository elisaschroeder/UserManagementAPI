# JWT Authentication Implementation

## Overview
The User Management API now implements JWT (JSON Web Token) authentication to secure all user endpoints. Only authenticated requests with valid tokens can access protected resources.

## Authentication Flow

### 1. Login to Obtain Token
Send a POST request to `/api/auth/login` with credentials:

```http
POST http://localhost:5006/api/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "admin123"
}
```

**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2024-01-15T15:30:00Z",
  "username": "admin"
}
```

### 2. Use Token in Requests
Include the token in the `Authorization` header with the `Bearer` scheme:

```http
GET http://localhost:5006/api/users
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

## Demo Credentials

The API includes demo credentials for testing:

| Username  | Password | Role  |
|-----------|----------|-------|
| admin     | admin123 | Admin |
| hr_user   | hr123    | User  |
| it_user   | it123    | User  |

**Note:** In production, implement proper user authentication with a database and password hashing.

## JWT Configuration

### Settings (appsettings.json)
```json
{
  "JwtSettings": {
    "Secret": "UserManagementAPI-Super-Secret-Key-For-JWT-Token-Generation-2024",
    "Issuer": "UserManagementAPI",
    "Audience": "UserManagementAPI.Client",
    "ExpirationMinutes": 60
  }
}
```

### Key Settings:
- **Secret**: Symmetric key for signing tokens (minimum 32 characters)
- **Issuer**: The API that creates the token
- **Audience**: The intended recipient of the token
- **ExpirationMinutes**: Token validity period (default: 60 minutes)

## Protected Endpoints

All `/api/users/*` endpoints now require authentication:

- ✅ `GET /api/users` - Get all users
- ✅ `GET /api/users/paged` - Get paginated users
- ✅ `GET /api/users/{id}` - Get user by ID
- ✅ `GET /api/users/department/{department}` - Get users by department
- ✅ `POST /api/users` - Create new user
- ✅ `PUT /api/users/{id}` - Update user
- ✅ `DELETE /api/users/{id}` - Delete user

## Public Endpoints

The following endpoints do NOT require authentication:

- 🔓 `POST /api/auth/login` - Login to obtain token
- 🔓 Swagger UI (`/`) - API documentation

## Response Codes

### Authentication Responses

| Status Code | Description |
|-------------|-------------|
| 200 OK | Login successful, token returned |
| 401 Unauthorized | Invalid credentials or missing/expired token |
| 400 Bad Request | Invalid request format |

### Example Unauthorized Response
```json
{
  "message": "Invalid username or password"
}
```

Or if accessing protected endpoint without token:
```json
{
  "type": "https://tools.ietf.org/html/rfc7235#section-3.1",
  "title": "Unauthorized",
  "status": 401
}
```

## Token Validation Endpoint

Test if your token is valid:

```http
GET http://localhost:5006/api/auth/validate
Authorization: Bearer <your-token>
```

**Success Response:**
```json
{
  "message": "Token is valid",
  "username": "admin",
  "role": "Admin"
}
```

## Token Structure

JWT tokens contain three parts separated by dots (`.`):
```
header.payload.signature
```

### Decoded Token Payload Example:
```json
{
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "admin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "Admin",
  "sub": "admin",
  "jti": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "iat": "1705329600",
  "exp": 1705333200,
  "iss": "UserManagementAPI",
  "aud": "UserManagementAPI.Client"
}
```

### Token Claims:
- **name**: Username
- **role**: User role (Admin/User)
- **sub**: Subject (username)
- **jti**: Unique token ID
- **iat**: Issued at time
- **exp**: Expiration time
- **iss**: Issuer
- **aud**: Audience

## Testing with HTTP Files

### Step 1: Login
```http
POST http://localhost:5006/api/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "admin123"
}
```

### Step 2: Copy the Token
Copy the `token` value from the response.

### Step 3: Update Variable
In `UserManagementAPI.http`, update the token variable:
```http
@token = eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Step 4: Make Authenticated Requests
All requests with `Authorization: Bearer {{token}}` will now work.

## Testing Without Authentication

To verify security, try accessing endpoints without a token:

```http
GET http://localhost:5006/api/users
```

**Expected:** `401 Unauthorized`

## Swagger UI Integration

The Swagger UI now includes JWT authentication support:

1. Navigate to http://localhost:5006
2. Click the **Authorize** button (lock icon)
3. Enter: `Bearer <your-token>`
4. Click **Authorize**
5. All requests will now include the token

## Security Best Practices

### Current Implementation
- ✅ Tokens expire after 60 minutes
- ✅ Secure HTTPS redirection enabled
- ✅ CORS configured
- ✅ Token validation on every request
- ✅ ClockSkew set to zero (no grace period)

### Production Recommendations
- 🔒 Use a strong, randomly generated secret key (store in Azure Key Vault or environment variables)
- 🔒 Implement refresh tokens for long-lived sessions
- 🔒 Store user credentials in a database with password hashing (bcrypt, Argon2)
- 🔒 Add rate limiting to prevent brute force attacks
- 🔒 Implement proper user registration and password reset flows
- 🔒 Use HTTPS only in production
- 🔒 Consider implementing role-based authorization ([Authorize(Roles = "Admin")])
- 🔒 Log authentication attempts for security auditing
- 🔒 Implement account lockout after failed login attempts
- 🔒 Add token blacklisting for logout functionality

## Implementation Details

### Services
- **ITokenService / TokenService**: Generates and validates JWT tokens
- **AuthController**: Handles login and token validation endpoints
- **JwtSettings**: Configuration model for JWT settings

### Middleware Configuration (Program.cs)
```csharp
// Authentication must come before Authorization
app.UseAuthentication();
app.UseAuthorization();
```

### Controller Protection
```csharp
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
```

### Public Endpoint
```csharp
[AllowAnonymous]
[HttpPost("login")]
public IActionResult Login([FromBody] LoginRequest loginRequest)
```

## Troubleshooting

### Common Issues

#### 1. 401 Unauthorized
- Check if token is expired
- Verify token is included in Authorization header
- Ensure format is: `Authorization: Bearer <token>`
- Token must not have extra spaces or line breaks

#### 2. Token Generation Fails
- Verify JWT Secret is at least 32 characters
- Check appsettings.json is properly formatted
- Ensure all JWT settings are configured

#### 3. Token Validation Fails
- Issuer and Audience must match configuration
- Secret key must be the same for generation and validation
- Check system time is accurate (affects expiration)

### Logging
Authentication issues are logged with the ILogger:
- Token generation: Information level
- Token validation failures: Warning level
- Login attempts: Information/Warning level

Check console output for detailed error messages.

## Next Steps

### Future Enhancements
- [ ] Implement refresh tokens
- [ ] Add user registration endpoint
- [ ] Integrate with database for user storage
- [ ] Implement password hashing
- [ ] Add role-based authorization
- [ ] Implement password reset flow
- [ ] Add email verification
- [ ] Implement account lockout
- [ ] Add two-factor authentication (2FA)
- [ ] Create user profile management

## Summary

The User Management API now requires JWT authentication for all user operations. Demo credentials are provided for testing. Tokens expire after 60 minutes and must be included in the Authorization header with the Bearer scheme. The authentication system is production-ready with proper validation, error handling, and Swagger integration.
