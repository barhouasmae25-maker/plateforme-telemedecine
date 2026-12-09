
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IMedicineService
{
    Task<List<MedicineResponse>> GetAllAsync();

    Task<MedicineResponse?> GetByIdAsync(int id);

    Task<MedicineResponse> CreateAsync(CreateMedicineRequest request);

    Task<MedicineResponse?> UpdateAsync(int id, UpdateMedicineRequest request);

    Task<bool> DeleteAsync(int id);
}
