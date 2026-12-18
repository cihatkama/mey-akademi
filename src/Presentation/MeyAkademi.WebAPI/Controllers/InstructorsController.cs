using MeyAkademi.Application.DTOs.Instructors;
using MeyAkademi.Application.Interfaces.Services;

namespace MeyAkademi.WebAPI.Controllers;

public class InstructorsController(IInstructorService service)
    : CrudControllerBase<IInstructorService, InstructorDto, SaveInstructorRequest, SaveInstructorRequest>(service)
{
    protected override Guid GetId(InstructorDto dto) => dto.Id;
}
