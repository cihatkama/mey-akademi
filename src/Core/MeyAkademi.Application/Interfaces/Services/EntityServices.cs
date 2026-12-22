using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Courses;
using MeyAkademi.Application.DTOs.Departments;
using MeyAkademi.Application.DTOs.Enrollments;
using MeyAkademi.Application.DTOs.Instructors;
using MeyAkademi.Application.DTOs.Students;

namespace MeyAkademi.Application.Interfaces.Services;

public interface IDepartmentService : ICrudService<DepartmentDto, SaveDepartmentRequest, SaveDepartmentRequest>;

public interface IInstructorService : ICrudService<InstructorDto, SaveInstructorRequest, SaveInstructorRequest>;

public interface IStudentService : ICrudService<StudentDto, CreateStudentRequest, UpdateStudentRequest>;

public interface ICourseService : ICrudService<CourseDto, SaveCourseRequest, SaveCourseRequest>;

public interface IEnrollmentService : ICrudService<EnrollmentDto, CreateEnrollmentRequest, UpdateEnrollmentRequest>
{
    Task<Result<IReadOnlyList<EnrollmentDto>>> FindAsync(Guid? studentId, Guid? courseId, CancellationToken cancellationToken = default);
}
