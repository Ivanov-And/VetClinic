using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Data;
using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.Web.Controllers;

public class VisitsController : Controller
{
    private readonly IRepository<Visit> _visits;
    private readonly IRepository<Pet> _pets;
    private readonly IRepository<Vet> _vets;
    private readonly IVisitService _service;

    public VisitsController(IRepository<Visit> visits, IRepository<Pet> pets, IRepository<Vet> vets, IVisitService service)
    {
        _visits = visits;
        _pets = pets;
        _vets = vets;
        _service = service;
    }

    public async Task<IActionResult> Index() => View(await _visits.GetAllAsync(x => x.Pet, x => x.Vet));

    public Task<IActionResult> Create() => FormAsync(new Visit());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Visit model)
    {
        if (!ModelState.IsValid) return await FormAsync(model);

        var result = await _service.BookAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError("", result.Error!);
            return await FormAsync(model);
        }

        TempData["Success"] = model.Price > 0 ? $"Візит заплановано, до сплати {model.Price:0.##} грн" : "Візит заплановано";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _visits.GetByIdAsync(id);
        return model is null ? NotFound() : await FormAsync(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Visit model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return await FormAsync(model);

        var result = await _service.RescheduleAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError("", result.Error!);
            return await FormAsync(model);
        }

        TempData["Success"] = "Зміни збережено";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _service.CancelAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        else
        {
            var fee = (await _visits.GetByIdAsync(id))!.CancellationFee;
            TempData["Success"] = fee > 0 ? $"Візит скасовано, штраф {fee:0.##} грн" : "Візит скасовано безкоштовно";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _service.CompleteAsync(id);
        if (!result.Success) TempData["Error"] = result.Error;
        else TempData["Success"] = "Візит завершено";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var model = await _visits.GetByIdAsync(id);
        if (model is null) return NotFound();

        await _visits.DeleteAsync(model);
        TempData["Success"] = "Запис видалено";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(Visit model)
    {
        ViewBag.Pets = new SelectList(await _pets.GetAllAsync(), "Id", "Name");
        ViewBag.Vets = new SelectList(await _vets.GetAllAsync(), "Id", "FullName");
        return View("Form", model);
    }
}
