using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Domain.Enums;

namespace MeyAkademi.Application.Features.Students;

public sealed class StudentService(IUnitOfWork unitOfWork, TimeProvider timeProvider) : IStudentService
{
    private readonly IGenericRepository<Student> _students = unitOfWork.Repository<Student>();

    public async Task<Result<IReadOnlyList<StudentDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _students.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<StudentDto>>.Success(items.OrderBy(s => s.StudentNumber).Select(s => s.ToDto()).ToList());
    }

    public async Task<Result<StudentDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var student = await _students.GetByIdAsync(id, cancellationToken);
        return student is null
            ? Result<StudentDto>.NotFound(Messages.NotFound("Öğrenci", id))
            : Result<StudentDto>.Success(student.ToDto());
    }

    public async Task<Result<StudentDto>> CreateAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var student = new Student { Status = StudentStatus.Active };
        var error = await ApplyAsync(student, request, cancellationToken);
        if (error is not null)
            return error;

        await _students.AddAsync(student, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<StudentDto>.Success(student.ToDto(), "Öğrenci oluşturuldu.");
    }

    public async Task<Result<StudentDto>> UpdateAsync(Guid id, UpdateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var student = await _students.GetByIdAsync(id, cancellationToken);
        if (student is null)
            return Result<StudentDto>.NotFound(Messages.NotFound("Öğrenci", id));

        var error = await ApplyAsync(student, request, cancellationToken);
        if (error is not null)
            return error;

        student.Status = request.Status!.Value;

        _students.Update(student);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<StudentDto>.Success(student.ToDto(), "Öğrenci güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var student = await _students.GetByIdAsync(id, cancellationToken);
        if (student is null)
            return Result.NotFound(Messages.NotFound("Öğrenci", id));

        if (await unitOfWork.Repository<Enrollment>().AnyAsync(e => e.StudentId == id && e.Status == EnrollmentStatus.Active, cancellationToken))
            return Result.Conflict("Öğrencinin aktif ders kayıtları var; önce bu kayıtları sonlandırın.");

        if (await unitOfWork.Repository<ExamResult>().AnyAsync(r => r.StudentId == id, cancellationToken))
            return Result.Conflict("Öğrencinin deneme sınavı sonuçları var; öğrenciyi silmek yerine durumunu değiştirin.");

        _students.Remove(student);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Öğrenci silindi.");
    }

    private async Task<Result<StudentDto>?> ApplyAsync(Student student, CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var number = request.StudentNumber.Trim();
        var email = Normalize.Email(request.Email);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        if (request.DateOfBirth is { } dob && dob >= today)
            return Result<StudentDto>.Failure("Doğum tarihi bugünden önce olmalıdır.");

        if (request.Field is { } field && !Enum.IsDefined(field))
            return Result<StudentDto>.Failure("Geçersiz alan.");

        if (await _students.AnyAsync(s => s.StudentNumber == number && s.Id != student.Id, cancellationToken))
            return Result<StudentDto>.Conflict($"'{number}' numaralı bir öğrenci zaten mevcut.");

        if (await _students.AnyAsync(s => s.Email == email && s.Id != student.Id, cancellationToken))
            return Result<StudentDto>.Conflict($"'{email}' e-posta adresiyle kayıtlı bir öğrenci zaten mevcut.");

        student.StudentNumber = number;
        student.FirstName = request.FirstName.Trim();
        student.LastName = request.LastName.Trim();
        student.Email = email;
        student.PhoneNumber = Normalize.Optional(request.PhoneNumber);
        student.DateOfBirth = request.DateOfBirth;
        student.GradeLevel = request.GradeLevel;
        student.Section = Normalize.Optional(request.Section)?.ToUpperInvariant();
        student.Field = request.Field;
        student.ParentName = Normalize.Optional(request.ParentName);
        student.ParentPhone = Normalize.Optional(request.ParentPhone);
        student.EnrollmentDate = request.EnrollmentDate ?? (student.EnrollmentDate == default ? today : student.EnrollmentDate);
        return null;
    }
}
