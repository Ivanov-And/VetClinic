using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

public class PetsController : Controller
{
    private readonly IRepository<Pet> _items;
    private readonly IRepository<Owner> _owners;
    private readonly IRepository<Visit> _visits;

    public PetsController(IRepository<Pet> items, IRepository<Owner> owners, IRepository<Visit> visits)
    {
        _items = items;
        _owners = owners;
        _visits = visits;
    }

    public async Task<IActionResult> Index() => View(await _items.GetAllAsync(x => x.Owner));

    public Task<IActionResult> Create() => FormAsync(new Pet());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet model)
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
    public async Task<IActionResult> Edit(int id, Pet model)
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

        if ((await _visits.GetAllAsync()).Any(x => x.PetId == id))
        {
            TempData["Error"] = "Не можна видалити тварину, у якої є візити";
            return RedirectToAction(nameof(Index));
        }

        await _items.DeleteAsync(model);
        TempData["Success"] = "Запис видалено";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Pet model)
    {
        ViewBag.Owners = new SelectList(await _owners.GetAllAsync(), "Id", "FullName");
        return View("Form", model);
    }
}
