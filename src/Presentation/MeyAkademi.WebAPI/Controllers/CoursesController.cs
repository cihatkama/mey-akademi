using MeyAkademi.Application.DTOs.Courses;
using MeyAkademi.Application.Interfaces.Services;

namespace MeyAkademi.WebAPI.Controllers;

public class CoursesController(ICourseService service)
    : CrudControllerBase<ICourseService, CourseDto, SaveCourseRequest, SaveCourseRequest>(service)
{
    protected override Guid GetId(CourseDto dto) => dto.Id;
}
