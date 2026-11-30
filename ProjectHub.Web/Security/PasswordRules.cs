using Microsoft.AspNetCore.Identity;

namespace ProjectHub.Web.Security;

// Política de contraseñas en un solo lugar: la usan Identity, las validaciones y las vistas.
public static class PasswordRules
{
    public const int MinimumLength = 6;

    public const int MaximumLength = 100;

    public static readonly string Description =
        $"Mínimo {MinimumLength} caracteres, con al menos una mayúscula, una minúscula, un número y un símbolo.";

    public static void Apply(PasswordOptions options)
    {
        options.RequiredLength = MinimumLength;
        options.RequireUppercase = true;
        options.RequireLowercase = true;
        options.RequireDigit = true;
        options.RequireNonAlphanumeric = true;
        options.RequiredUniqueChars = 1;
    }
}
