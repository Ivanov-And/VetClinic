using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

public class OwnersController : Controller
{
    private readonly IRepository<Owner> _items;
    private readonly IRepository<Pet> _pets;

    public OwnersController(IRepository<Owner> items, IRepository<Pet> pets)
    {
        _items = items;
        _pets = pets;
    }

    public async Task<IActionResult> Index() => View(await _items.GetAllAsync());

    public Task<IActionResult> Create() => FormAsync(new Owner());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Owner model)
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
    public async Task<IActionResult> Edit(int id, Owner model)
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

        if ((await _pets.GetAllAsync()).Any(x => x.OwnerId == id))
        {
            TempData["Error"] = "Не можна видалити власника, у якого є тварини";
            return RedirectToAction(nameof(Index));
        }

        await _items.DeleteAsync(model);
        TempData["Success"] = "Запис видалено";
        return RedirectToAction(nameof(Index));
    }

    private Task<IActionResult> FormAsync(Owner model) =>
        Task.FromResult<IActionResult>(View("Form", model));
}
