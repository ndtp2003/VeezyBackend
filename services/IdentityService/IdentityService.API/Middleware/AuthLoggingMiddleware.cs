using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace IdentityService.API.Middleware
{
    public class AuthLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AuthLoggingMiddleware> _logger;

        public AuthLoggingMiddleware(RequestDelegate next, ILogger<AuthLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path;
            var method = context.Request.Method;

            // Only log for our specific endpoints
            if (path.StartsWithSegments("/api/Account/hasFaceAuth") || 
                path.StartsWithSegments("/api/Account/updateFace"))
            {
                _logger.LogInformation("[AuthMiddleware] Request: {Method} {Path}", method, path);

                // Check if endpoint requires authorization
                var endpoint = context.GetEndpoint();
                var requiresAuth = endpoint?.Metadata?.GetMetadata<AuthorizeAttribute>() != null;
                _logger.LogInformation("[AuthMiddleware] Requires Authorization: {RequiresAuth}", requiresAuth);

                // Check Authorization header
                var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
                if (authHeader != null)
                {
                    _logger.LogInformation("[AuthMiddleware] Auth Header Present: {HasBearer}", authHeader.StartsWith("Bearer "));
                    if (authHeader.StartsWith("Bearer "))
                    {
                        var token = authHeader.Substring("Bearer ".Length);
                        _logger.LogInformation("[AuthMiddleware] Token Length: {TokenLength}", token.Length);
                        _logger.LogInformation("[AuthMiddleware] Token Preview: {TokenPreview}...", token.Substring(0, Math.Min(20, token.Length)));
                        
                        // Try to parse token to check basic structure
                        var parts = token.Split('.');
                        _logger.LogInformation("[AuthMiddleware] Token Parts Count: {PartsCount}", parts.Length);
                    }
                }
                else
                {
                    _logger.LogWarning("[AuthMiddleware] No Authorization header found");
                }

                // Log user claims after authentication
                await _next(context);

                // Log authentication result
                _logger.LogInformation("[AuthMiddleware] User Authenticated: {IsAuthenticated}", context.User.Identity?.IsAuthenticated ?? false);
                
                if (context.User.Identity?.IsAuthenticated == true)
                {
                    var userIdClaim = context.User.FindFirst("sub")?.Value ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    var emailClaim = context.User.FindFirst("email")?.Value ?? context.User.FindFirst(ClaimTypes.Email)?.Value;
                    
                    _logger.LogInformation("[AuthMiddleware] User ID Claim: {UserId}", userIdClaim);
                    _logger.LogInformation("[AuthMiddleware] Email Claim: {Email}", emailClaim);
                    _logger.LogInformation("[AuthMiddleware] Claims Count: {ClaimsCount}", context.User.Claims.Count());
                    
                    // Log all claims for debugging
                    foreach (var claim in context.User.Claims)
                    {
                        _logger.LogInformation("[AuthMiddleware] Claim: {Type} = {Value}", claim.Type, claim.Value);
                    }
                }

                _logger.LogInformation("[AuthMiddleware] Response Status: {StatusCode}", context.Response.StatusCode);
            }
            else
            {
                await _next(context);
            }
        }
    }
}
