
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/medicines")]
[Authorize]
public class MedicineController : ControllerBase
{
    private readonly IMedicineService _medicineService;

    public MedicineController(IMedicineService medicineService)
    {
        _medicineService = medicineService;
    }

    // GET: api/medicines
    // MEDECIN et PHARMACIEN peuvent consulter les médicaments.
    [HttpGet]
    [Authorize(Roles = "MEDECIN,PHARMACIEN")]
    public async Task<IActionResult> GetAll()
    {
        var medicines = await _medicineService.GetAllAsync();
        return Ok(medicines);
    }

    // GET: api/medicines/1
    [HttpGet("{id:int}")]
    [Authorize(Roles = "MEDECIN,PHARMACIEN")]
    public async Task<IActionResult> GetById(int id)
    {
        var medicine = await _medicineService.GetByIdAsync(id);

        if (medicine is null)
            return NotFound(new
            {
                message = "Médicament introuvable."
            });

        return Ok(medicine);
    }

    // POST: api/medicines
    // PHARMACIEN uniquement.
    [HttpPost]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMedicineRequest request)
    {
        var medicine = await _medicineService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = medicine.Id },
            medicine
        );
    }

    // PUT: api/medicines/1
    [HttpPut("{id:int}")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateMedicineRequest request)
    {
        var medicine = await _medicineService.UpdateAsync(id, request);

        if (medicine is null)
            return NotFound(new
            {
                message = "Médicament introuvable."
            });

        return Ok(new
        {
            message = "Médicament modifié avec succès.",
            medicine
        });
    }

    // DELETE: api/medicines/1
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _medicineService.DeleteAsync(id);

            if (!deleted)
                return NotFound(new
                {
                    message = "Médicament introuvable."
                });

            return Ok(new
            {
                message = "Médicament supprimé avec succès."
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }
}
