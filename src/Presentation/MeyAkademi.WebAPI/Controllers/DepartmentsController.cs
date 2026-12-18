using MeyAkademi.Application.DTOs.Departments;
using MeyAkademi.Application.Interfaces.Services;

namespace MeyAkademi.WebAPI.Controllers;

public class DepartmentsController(IDepartmentService service)
    : CrudControllerBase<IDepartmentService, DepartmentDto, SaveDepartmentRequest, SaveDepartmentRequest>(service)
{
    protected override Guid GetId(DepartmentDto dto) => dto.Id;
}
