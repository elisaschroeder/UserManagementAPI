using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;
    private readonly JwtSettings _jwtSettings;

    // Demo credentials - in production, use proper user store
    private readonly Dictionary<string, string> _demoUsers = new()
    {
        { "admin", "admin123" },
        { "hr_user", "hr123" },
        { "it_user", "it123" }
    };

    public AuthController(ITokenService tokenService, ILogger<AuthController> logger, JwtSettings jwtSettings)
    {
        _tokenService = tokenService;
        _logger = logger;
        _jwtSettings = jwtSettings;
    }

    /// <summary>
    /// Authenticate user and generate JWT token
    /// </summary>
    /// <param name="loginRequest">Username and password</param>
    /// <returns>JWT token with expiration</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Login([FromBody] LoginRequest loginRequest)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Validate credentials
            if (!_demoUsers.TryGetValue(loginRequest.Username, out var password) || 
                password != loginRequest.Password)
            {
                _logger.LogWarning("Failed login attempt for username: {Username}", loginRequest.Username);
                return Unauthorized(new { message = "Invalid username or password" });
            }

            // Determine role based on username
            var role = loginRequest.Username.Contains("admin") ? "Admin" : "User";

            // Generate token
            var token = _tokenService.GenerateToken(loginRequest.Username, role);
            var expiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);

            _logger.LogInformation("User {Username} logged in successfully", loginRequest.Username);

            return Ok(new LoginResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                Username = loginRequest.Username
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for user: {Username}", loginRequest.Username);
            return StatusCode(500, new { message = "An error occurred during login", error = ex.Message });
        }
    }

    /// <summary>
    /// Validate the current token
    /// </summary>
    [Authorize]
    [HttpGet("validate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult ValidateToken()
    {
        try
        {
            var username = User.Identity?.Name;
            var role = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Role)?.Value;

            return Ok(new
            {
                message = "Token is valid",
                username = username,
                role = role
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating token");
            return StatusCode(500, new { message = "An error occurred during validation", error = ex.Message });
        }
    }
}
