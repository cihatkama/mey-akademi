using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Instructors;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;

namespace MeyAkademi.Application.Features.Instructors;

public sealed class InstructorService(IUnitOfWork unitOfWork) : IInstructorService
{
    private readonly IGenericRepository<Instructor> _instructors = unitOfWork.Repository<Instructor>();

    public async Task<Result<IReadOnlyList<InstructorDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _instructors.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<InstructorDto>>.Success(
            items.OrderBy(i => i.LastName).ThenBy(i => i.FirstName).Select(i => i.ToDto()).ToList());
    }

    public async Task<Result<InstructorDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var instructor = await _instructors.GetByIdAsync(id, cancellationToken);
        return instructor is null
            ? Result<InstructorDto>.NotFound(Messages.NotFound("Eğitmen", id))
            : Result<InstructorDto>.Success(instructor.ToDto());
    }

    public async Task<Result<InstructorDto>> CreateAsync(SaveInstructorRequest request, CancellationToken cancellationToken = default)
    {
        var instructor = new Instructor();
        var error = await ApplyAsync(instructor, request, cancellationToken);
        if (error is not null)
            return error;

        await _instructors.AddAsync(instructor, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<InstructorDto>.Success(instructor.ToDto(), "Eğitmen oluşturuldu.");
    }

    public async Task<Result<InstructorDto>> UpdateAsync(Guid id, SaveInstructorRequest request, CancellationToken cancellationToken = default)
    {
        var instructor = await _instructors.GetByIdAsync(id, cancellationToken);
        if (instructor is null)
            return Result<InstructorDto>.NotFound(Messages.NotFound("Eğitmen", id));

        var error = await ApplyAsync(instructor, request, cancellationToken);
        if (error is not null)
            return error;

        _instructors.Update(instructor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<InstructorDto>.Success(instructor.ToDto(), "Eğitmen güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var instructor = await _instructors.GetByIdAsync(id, cancellationToken);
        if (instructor is null)
            return Result.NotFound(Messages.NotFound("Eğitmen", id));

        if (await unitOfWork.Repository<Course>().AnyAsync(c => c.InstructorId == id, cancellationToken))
            return Result.Conflict("Eğitmene atanmış dersler var; önce bu derslerin eğitmenini değiştirin.");

        _instructors.Remove(instructor);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Eğitmen silindi.");
    }

    private async Task<Result<InstructorDto>?> ApplyAsync(Instructor instructor, SaveInstructorRequest request, CancellationToken cancellationToken)
    {
        var email = Normalize.Email(request.Email);
        var departmentId = request.DepartmentId!.Value;

        if (await _instructors.AnyAsync(i => i.Email == email && i.Id != instructor.Id, cancellationToken))
            return Result<InstructorDto>.Conflict($"'{email}' e-posta adresiyle kayıtlı bir eğitmen zaten mevcut.");

        if (!await unitOfWork.Repository<Department>().AnyAsync(d => d.Id == departmentId, cancellationToken))
            return Result<InstructorDto>.Failure("Geçersiz bölüm.", Messages.NotFound("Bölüm", departmentId));

        instructor.FirstName = request.FirstName.Trim();
        instructor.LastName = request.LastName.Trim();
        instructor.Email = email;
        instructor.PhoneNumber = Normalize.Optional(request.PhoneNumber);
        instructor.Title = Normalize.Optional(request.Title);
        instructor.HireDate = request.HireDate!.Value;
        instructor.DepartmentId = departmentId;
        return null;
    }
}
