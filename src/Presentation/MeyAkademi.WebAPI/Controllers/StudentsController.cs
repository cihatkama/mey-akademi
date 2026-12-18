using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Application.Interfaces.Services;

namespace MeyAkademi.WebAPI.Controllers;

public class StudentsController(IStudentService service)
    : CrudControllerBase<IStudentService, StudentDto, CreateStudentRequest, UpdateStudentRequest>(service)
{
    protected override Guid GetId(StudentDto dto) => dto.Id;
}
