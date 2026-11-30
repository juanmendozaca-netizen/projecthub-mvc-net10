using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using ProjectHub.Web.Models.DTOs.Tasks;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Security;
using ProjectHub.Web.Services.Tasks;

namespace ProjectHub.Web.Controllers;

[Authorize]
public class TasksController : Controller
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("No se pudo identificar al usuario autenticado.");

    [HttpGet]
    public async Task<IActionResult> Index(
        int? projectId,
        int? tagId,
        ProjectTaskStatus? status,
        TaskPriority? priority,
        string? searchTerm,
        CancellationToken cancellationToken)
    {
        ViewData["SearchTerm"] = searchTerm;
        ViewData["SelectedProjectId"] = projectId?.ToString() ?? string.Empty;
        ViewData["SelectedTagId"] = tagId?.ToString() ?? string.Empty;
        ViewData["SelectedStatus"] = status.HasValue ? ((int)status.Value).ToString() : string.Empty;
        ViewData["SelectedPriority"] = priority.HasValue ? ((int)priority.Value).ToString() : string.Empty;
        ViewData["CanManage"] = true;

        var options = await _taskService.GetFormOptionsAsync(CurrentUserId, cancellationToken);
        ViewBag.ProjectFilterOptions = new SelectList(options.Projects, "Value", "Text", projectId?.ToString());
        ViewBag.TagFilterOptions = new SelectList(options.Tags, "Value", "Text", tagId?.ToString());

        var tasks = await _taskService.GetForOwnerAsync(
            CurrentUserId, projectId, tagId, status, priority, searchTerm, cancellationToken);
        return View(tasks);
    }

    [HttpGet]
    public async Task<IActionResult> MyAssigned(ProjectTaskStatus? status, CancellationToken cancellationToken)
    {
        ViewData["SelectedStatus"] = status.HasValue ? ((int)status.Value).ToString() : string.Empty;
        ViewData["CanManage"] = false;
        var tasks = await _taskService.GetAssignedToUserAsync(CurrentUserId, status, cancellationToken);
        return View(tasks);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? projectId, CancellationToken cancellationToken)
    {
        await PopulateFormOptionsAsync(projectId, null, cancellationToken);
        return View(new TaskFormDto { ProjectId = projectId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RequestLimits.TaskWrites)]
    public async Task<IActionResult> Create(TaskFormDto model, CancellationToken cancellationToken)
    {
        await ValidateAssigneeAsync(model, cancellationToken);
        if (ModelState.IsValid)
        {
            var taskId = await _taskService.CreateAsync(model, CurrentUserId, cancellationToken);
            if (taskId.HasValue)
            {
                return RedirectToAction(nameof(Details), new { id = taskId.Value });
            }

            ModelState.AddModelError(string.Empty, "El proyecto, el responsable o alguna etiqueta seleccionada no está disponible.");
        }

        await PopulateFormOptionsAsync(model.ProjectId, model.SelectedTagIds, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return task is null ? NotFound() : View(task);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetForEditAsync(id, CurrentUserId, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        await PopulateFormOptionsAsync(task.ProjectId, task.SelectedTagIds, cancellationToken);
        ViewData["TaskId"] = id;
        return View(task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RequestLimits.TaskWrites)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("ProjectId,Title,Description,StartDate,DueDate,Status,Priority,AssigneeEmail,SelectedTagIds")] TaskFormDto model,
        CancellationToken cancellationToken)
    {
        await ValidateAssigneeAsync(model, cancellationToken);
        if (ModelState.IsValid)
        {
            var updated = await _taskService.UpdateAsync(id, model, CurrentUserId, cancellationToken);
            if (updated)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(string.Empty, "El proyecto, el responsable o alguna etiqueta seleccionada no está disponible.");
        }

        await PopulateFormOptionsAsync(model.ProjectId, model.SelectedTagIds, cancellationToken);
        ViewData["TaskId"] = id;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        ProjectTaskStatus? status,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        // Sin "?" un estado ausente o inválido se convertiría en "Pendiente".
        if (!ModelState.IsValid || status is null || !Enum.IsDefined(status.Value))
        {
            return BadRequest();
        }

        var updated = await _taskService.UpdateStatusAsync(id, CurrentUserId, status.Value, cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(MyAssigned));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetForEditAsync(id, CurrentUserId, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        ViewData["TaskId"] = id;
        return View(task);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var deleted = await _taskService.DeleteAsync(id, CurrentUserId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAssigneeAsync(TaskFormDto model, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(model.AssigneeEmail)
            && !await _taskService.AssigneeExistsAsync(model.AssigneeEmail, cancellationToken))
        {
            ModelState.AddModelError(nameof(TaskFormDto.AssigneeEmail), "No hay ningún usuario registrado con ese correo.");
        }
    }

    private async Task PopulateFormOptionsAsync(
        int? selectedProjectId,
        IEnumerable<int>? selectedTagIds,
        CancellationToken cancellationToken)
    {
        var options = await _taskService.GetFormOptionsAsync(CurrentUserId, cancellationToken);
        ViewBag.ProjectOptions = new SelectList(options.Projects, "Value", "Text", selectedProjectId?.ToString());
        ViewBag.TagOptions = new MultiSelectList(options.Tags, "Value", "Text", selectedTagIds?.Select(id => id.ToString()));
    }
}
