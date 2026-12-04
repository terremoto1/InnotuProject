using System.Security.Claims;
namespace GestionCitas.Helper;

public static class ClaimsExtensions
{
    public static int? UserId(this ClaimsPrincipal u) =>
        int.TryParse(u.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
