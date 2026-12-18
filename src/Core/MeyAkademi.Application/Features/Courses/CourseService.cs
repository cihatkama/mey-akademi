using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Courses;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.Features.Courses;

public sealed class CourseService(IUnitOfWork unitOfWork) : ICourseService
{
    private readonly IGenericRepository<Course> _courses = unitOfWork.Repository<Course>();

    public async Task<Result<IReadOnlyList<CourseDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _courses.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<CourseDto>>.Success(items.OrderBy(c => c.Code).Select(c => c.ToDto()).ToList());
    }

    public async Task<Result<CourseDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _courses.GetByIdAsync(id, cancellationToken);
        return course is null
            ? Result<CourseDto>.NotFound(Messages.NotFound("Ders", id))
            : Result<CourseDto>.Success(course.ToDto());
    }

    public async Task<Result<CourseDto>> CreateAsync(SaveCourseRequest request, CancellationToken cancellationToken = default)
    {
        var course = new Course();
        var error = await ApplyAsync(course, request, cancellationToken);
        if (error is not null)
            return error;

        await _courses.AddAsync(course, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CourseDto>.Success(course.ToDto(), "Ders oluşturuldu.");
    }

    public async Task<Result<CourseDto>> UpdateAsync(Guid id, SaveCourseRequest request, CancellationToken cancellationToken = default)
    {
        var course = await _courses.GetByIdAsync(id, cancellationToken);
        if (course is null)
            return Result<CourseDto>.NotFound(Messages.NotFound("Ders", id));

        var activeCount = await unitOfWork.Repository<Enrollment>()
            .CountAsync(e => e.CourseId == id && e.Status == EnrollmentStatus.Active, cancellationToken);
        if (request.Capacity < activeCount)
            return Result<CourseDto>.Conflict($"Kontenjan, mevcut aktif kayıt sayısının ({activeCount}) altına düşürülemez.");

        var error = await ApplyAsync(course, request, cancellationToken);
        if (error is not null)
            return error;

        _courses.Update(course);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<CourseDto>.Success(course.ToDto(), "Ders güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _courses.GetByIdAsync(id, cancellationToken);
        if (course is null)
            return Result.NotFound(Messages.NotFound("Ders", id));

        if (await unitOfWork.Repository<Enrollment>().AnyAsync(e => e.CourseId == id && e.Status == EnrollmentStatus.Active, cancellationToken))
            return Result.Conflict("Derse aktif kayıtlı öğrenciler olduğu için ders silinemez.");

        _courses.Remove(course);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Ders silindi.");
    }

    private async Task<Result<CourseDto>?> ApplyAsync(Course course, SaveCourseRequest request, CancellationToken cancellationToken)
    {
        var code = Normalize.Code(request.Code);
        var departmentId = request.DepartmentId!.Value;

        if (await _courses.AnyAsync(c => c.Code == code && c.Id != course.Id, cancellationToken))
            return Result<CourseDto>.Conflict($"'{code}' kodlu bir ders zaten mevcut.");

        if (!await unitOfWork.Repository<Department>().AnyAsync(d => d.Id == departmentId, cancellationToken))
            return Result<CourseDto>.Failure("Geçersiz bölüm.", Messages.NotFound("Bölüm", departmentId));

        if (request.InstructorId is { } instructorId &&
            !await unitOfWork.Repository<Instructor>().AnyAsync(i => i.Id == instructorId, cancellationToken))
            return Result<CourseDto>.Failure("Geçersiz eğitmen.", Messages.NotFound("Eğitmen", instructorId));

        course.Code = code;
        course.Title = request.Title.Trim();
        course.Description = Normalize.Optional(request.Description);
        course.Credits = request.Credits;
        course.Capacity = request.Capacity;
        course.DepartmentId = departmentId;
        course.InstructorId = request.InstructorId;
        return null;
    }
}
