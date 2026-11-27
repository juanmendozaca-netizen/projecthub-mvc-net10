using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectHub.Web.Models.DTOs.Administration;
using ProjectHub.Web.Security;
using ProjectHub.Web.Services.Administration;

namespace ProjectHub.Web.Controllers;

[Authorize(Roles = ApplicationRoles.Administrator)]
public class AdministrationController : Controller
{
    private readonly IAdministrationService _administrationService;

    public AdministrationController(IAdministrationService administrationService)
    {
        _administrationService = administrationService;
    }

    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        var users = await _administrationService.GetUsersAsync(cancellationToken);
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(UpdateUserRoleDto model, CancellationToken cancellationToken)
    {
        var administratorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(administratorId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["AdministrationError"] = "Los datos enviados no son válidos.";
            return RedirectToAction(nameof(Users));
        }

        var updated = await _administrationService.UpdateUserRoleAsync(administratorId, model, cancellationToken);
        TempData[updated ? "AdministrationSuccess" : "AdministrationError"] = updated
            ? "El rol del usuario se actualizó correctamente."
            : "No se pudo actualizar el rol. Comprueba el usuario y asegúrate de conservar al menos un administrador.";

        return RedirectToAction(nameof(Users));
    }
}
