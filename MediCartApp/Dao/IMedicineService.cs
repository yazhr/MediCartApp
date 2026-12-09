using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    // Service contract for Medicine catalog CRUD operations
    public interface IMedicineService
    {
        Medicine? GetMedicineById(int medicineId);
        List<Medicine> GetAllMedicines();
        bool AddMedicine(Medicine medicineData);
        bool UpdateMedicine(Medicine medicineData);
        bool DeleteMedicine(int medicineId);
    }
}