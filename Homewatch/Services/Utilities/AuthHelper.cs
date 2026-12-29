namespace Homewatch.Core.Utilities
{
    public static class AuthHelper
    {
        public static Guid GetLoggedUserId(System.Security.Claims.ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(CustomClaimTypes.Id)?.Value;
            return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
        }

        public static string GetLoggedUserName(System.Security.Claims.ClaimsPrincipal user)
        {
            return user.FindFirst(CustomClaimTypes.UserName)?.Value ?? string.Empty;
        }
    }
}
