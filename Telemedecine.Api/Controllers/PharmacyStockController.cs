
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/pharmacy-stock")]
[Authorize(Roles = "PHARMACIEN")]
public class PharmacyStockController : ControllerBase
{
    private readonly IPharmacyStockService _stockService;

    public PharmacyStockController(
        IPharmacyStockService stockService)
    {
        _stockService = stockService;
    }

    // GET : tout mon stock
    [HttpGet]
    public async Task<IActionResult> GetMyStock()
    {
        var stocks = await _stockService.GetMyStockAsync();
        return Ok(stocks);
    }

    // GET : médicaments avec stock faible
    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock()
    {
        var stocks = await _stockService.GetLowStockAsync();
        return Ok(stocks);
    }

    // GET : stock par ID
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var stock = await _stockService.GetByIdAsync(id);

        if (stock is null)
            return NotFound(new
            {
                message = "Produit introuvable dans votre stock."
            });

        return Ok(stock);
    }

    // POST : ajouter un médicament
    [HttpPost]
    public async Task<IActionResult> AddToStock(
        [FromBody] CreateStockRequest request)
    {
        try
        {
            var stock = await _stockService.AddToStockAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = stock.Id },
                stock);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT : modifier un médicament
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateStock(
        int id,
        [FromBody] CreateStockRequest request)
    {
        try
        {
            var stock = await _stockService.UpdateStockAsync(
                id,
                request);

            if (stock is null)
                return NotFound(new
                {
                    message = "Produit introuvable dans votre stock."
                });

            return Ok(new
            {
                message = "Stock modifié avec succès.",
                stock
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // DELETE : supprimer un médicament
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteStock(int id)
    {
        var deleted = await _stockService.DeleteStockAsync(id);

        if (!deleted)
            return NotFound(new
            {
                message = "Produit introuvable dans votre stock."
            });

        return Ok(new
        {
            message = "Produit supprimé du stock avec succès."
        });
    }
}
