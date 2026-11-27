using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectHub.Web.Models.DTOs.Projects;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Services.Projects;

namespace ProjectHub.Web.Controllers;

[Authorize]
public class ProjectsController : Controller
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("No se pudo identificar al usuario autenticado.");

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, ProjectStatus? status, CancellationToken cancellationToken)
    {
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedStatus"] = status.HasValue ? ((int)status.Value).ToString() : string.Empty;

        var projects = await _projectService.GetAllAsync(CurrentUserId, searchTerm, status, cancellationToken);
        return View(projects);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ProjectFormDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var projectId = await _projectService.CreateAsync(model, CurrentUserId, cancellationToken);
        return RedirectToAction(nameof(Details), new { id = projectId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return project is null ? NotFound() : View(project);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetForEditAsync(id, CurrentUserId, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        ViewData["ProjectId"] = id;
        return View(project);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Name,Description,StartDate,DueDate,Status")] ProjectFormDto model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["ProjectId"] = id;
            return View(model);
        }

        var updated = await _projectService.UpdateAsync(id, model, CurrentUserId, cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var project = await _projectService.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return project is null ? NotFound() : View(project);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var deleted = await _projectService.DeleteAsync(id, CurrentUserId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}
