using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Enrollments;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.Features.Enrollments;

public sealed class EnrollmentService(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IEnrollmentService
{
    private readonly IGenericRepository<Enrollment> _enrollments = unitOfWork.Repository<Enrollment>();

    public Task<Result<IReadOnlyList<EnrollmentDto>>> GetAllAsync(CancellationToken cancellationToken = default) =>
        FindAsync(null, null, cancellationToken);

    public async Task<Result<IReadOnlyList<EnrollmentDto>>> FindAsync(Guid? studentId, Guid? courseId, CancellationToken cancellationToken = default)
    {
        var items = await _enrollments.FindAsync(
            e => (studentId == null || e.StudentId == studentId) && (courseId == null || e.CourseId == courseId),
            cancellationToken);
        return Result<IReadOnlyList<EnrollmentDto>>.Success(items.OrderBy(e => e.EnrolledAtUtc).Select(e => e.ToDto()).ToList());
    }

    public async Task<Result<EnrollmentDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var enrollment = await _enrollments.GetByIdAsync(id, cancellationToken);
        return enrollment is null
            ? Result<EnrollmentDto>.NotFound(Messages.NotFound("Ders kaydı", id))
            : Result<EnrollmentDto>.Success(enrollment.ToDto());
    }

    public async Task<Result<EnrollmentDto>> CreateAsync(CreateEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        var studentId = request.StudentId!.Value;
        var courseId = request.CourseId!.Value;

        var student = await unitOfWork.Repository<Student>().GetByIdAsync(studentId, cancellationToken);
        if (student is null)
            return Result<EnrollmentDto>.Failure("Geçersiz öğrenci.", Messages.NotFound("Öğrenci", studentId));
        if (student.Status != StudentStatus.Active)
            return Result<EnrollmentDto>.Conflict("Yalnızca aktif öğrenciler derse kaydedilebilir.");

        var course = await unitOfWork.Repository<Course>().GetByIdAsync(courseId, cancellationToken);
        if (course is null)
            return Result<EnrollmentDto>.Failure("Geçersiz ders.", Messages.NotFound("Ders", courseId));

        var existing = (await _enrollments.FindAsync(e => e.StudentId == studentId && e.CourseId == courseId, cancellationToken))
            .SingleOrDefault();
        if (existing is not null && existing.Status != EnrollmentStatus.Dropped)
            return Result<EnrollmentDto>.Conflict("Öğrenci bu derse zaten kayıtlı.");

        if (await IsCourseFullAsync(course, cancellationToken))
            return Result<EnrollmentDto>.Conflict("Dersin kontenjanı dolu.");

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Daha önce bırakılmış bir kayıt varsa yeni satır açmak yerine yeniden etkinleştirilir.
        if (existing is not null)
        {
            existing.Status = EnrollmentStatus.Active;
            existing.Grade = null;
            existing.EnrolledAtUtc = now;
            _enrollments.Update(existing);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<EnrollmentDto>.Success(existing.ToDto(), "Ders kaydı yeniden etkinleştirildi.");
        }

        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            EnrolledAtUtc = now,
            Status = EnrollmentStatus.Active
        };

        await _enrollments.AddAsync(enrollment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<EnrollmentDto>.Success(enrollment.ToDto(), "Ders kaydı oluşturuldu.");
    }

    public async Task<Result<EnrollmentDto>> UpdateAsync(Guid id, UpdateEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        var enrollment = await _enrollments.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
            return Result<EnrollmentDto>.NotFound(Messages.NotFound("Ders kaydı", id));

        var status = request.Status!.Value;
        if (request.Grade is not null && status != EnrollmentStatus.Completed)
            return Result<EnrollmentDto>.Failure("Not yalnızca tamamlanmış ders kayıtlarına girilebilir.");

        if (status == EnrollmentStatus.Active && enrollment.Status != EnrollmentStatus.Active)
        {
            var course = await unitOfWork.Repository<Course>().GetByIdAsync(enrollment.CourseId, cancellationToken);
            if (course is null)
                return Result<EnrollmentDto>.Conflict("Kaydın bağlı olduğu ders artık mevcut değil.");
            if (await IsCourseFullAsync(course, cancellationToken))
                return Result<EnrollmentDto>.Conflict("Dersin kontenjanı dolu.");
        }

        enrollment.Status = status;
        enrollment.Grade = request.Grade;

        _enrollments.Update(enrollment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<EnrollmentDto>.Success(enrollment.ToDto(), "Ders kaydı güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var enrollment = await _enrollments.GetByIdAsync(id, cancellationToken);
        if (enrollment is null)
            return Result.NotFound(Messages.NotFound("Ders kaydı", id));

        _enrollments.Remove(enrollment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Ders kaydı silindi.");
    }

    private async Task<bool> IsCourseFullAsync(Course course, CancellationToken cancellationToken)
    {
        var activeCount = await _enrollments.CountAsync(
            e => e.CourseId == course.Id && e.Status == EnrollmentStatus.Active, cancellationToken);
        return activeCount >= course.Capacity;
    }
}
