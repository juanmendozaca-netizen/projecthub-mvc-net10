using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectHub.Web.Models.DTOs.Tags;
using ProjectHub.Web.Services.Tags;

namespace ProjectHub.Web.Controllers;

[Authorize]
public class TagsController : Controller
{
    private readonly ITagService _tagService;

    public TagsController(ITagService tagService)
    {
        _tagService = tagService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("No se pudo identificar al usuario autenticado.");

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var tags = await _tagService.GetAllAsync(CurrentUserId, cancellationToken);
        return View(tags);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new TagFormDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TagFormDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _tagService.CreateAsync(model, CurrentUserId, cancellationToken);
        if (result == TagSaveResult.DuplicateName)
        {
            ModelState.AddModelError(nameof(TagFormDto.Name), "Ya tienes una etiqueta con ese nombre.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var tag = await _tagService.GetForEditAsync(id, CurrentUserId, cancellationToken);
        if (tag is null)
        {
            return NotFound();
        }

        ViewData["TagId"] = id;
        return View(tag);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TagFormDto model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["TagId"] = id;
            return View(model);
        }

        var result = await _tagService.UpdateAsync(id, model, CurrentUserId, cancellationToken);
        if (result == TagSaveResult.NotFound)
        {
            return NotFound();
        }

        if (result == TagSaveResult.DuplicateName)
        {
            ModelState.AddModelError(nameof(TagFormDto.Name), "Ya tienes una etiqueta con ese nombre.");
            ViewData["TagId"] = id;
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var tag = await _tagService.GetForEditAsync(id, CurrentUserId, cancellationToken);
        if (tag is null)
        {
            return NotFound();
        }

        ViewData["TagId"] = id;
        return View(tag);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var deleted = await _tagService.DeleteAsync(id, CurrentUserId, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }
}
