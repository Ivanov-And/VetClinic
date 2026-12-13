using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

public class VetsController : Controller
{
    private readonly IRepository<Vet> _items;
    private readonly IRepository<Visit> _visits;

    public VetsController(IRepository<Vet> items, IRepository<Visit> visits)
    {
        _items = items;
        _visits = visits;
    }

    public async Task<IActionResult> Index() => View(await _items.GetAllAsync());

    public Task<IActionResult> Create() => FormAsync(new Vet());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Vet model)
    {
        if (!ModelState.IsValid) return await FormAsync(model);

        await _items.AddAsync(model);
        TempData["Success"] = "Запис додано";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _items.GetByIdAsync(id);
        return model is null ? NotFound() : await FormAsync(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Vet model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return await FormAsync(model);

        await _items.UpdateAsync(model);
        TempData["Success"] = "Зміни збережено";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await _items.GetByIdAsync(id);
        if (model is null) return NotFound();

        if ((await _visits.GetAllAsync()).Any(x => x.VetId == id))
        {
            TempData["Error"] = "Не можна видалити лікаря, у якого є візити";
            return RedirectToAction(nameof(Index));
        }

        await _items.DeleteAsync(model);
        TempData["Success"] = "Запис видалено";
        return RedirectToAction(nameof(Index));
    }

    private Task<IActionResult> FormAsync(Vet model) =>
        Task.FromResult<IActionResult>(View("Form", model));
}
