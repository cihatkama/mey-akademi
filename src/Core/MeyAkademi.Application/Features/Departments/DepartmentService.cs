using MeyAkademi.Application.Common;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs.Departments;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Application.Mappings;
using MeyAkademi.Domain.Entities;

namespace MeyAkademi.Application.Features.Departments;

public sealed class DepartmentService(IUnitOfWork unitOfWork) : IDepartmentService
{
    private readonly IGenericRepository<Department> _departments = unitOfWork.Repository<Department>();

    public async Task<Result<IReadOnlyList<DepartmentDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _departments.GetAllAsync(cancellationToken);
        return Result<IReadOnlyList<DepartmentDto>>.Success(items.OrderBy(d => d.Code).Select(d => d.ToDto()).ToList());
    }

    public async Task<Result<DepartmentDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await _departments.GetByIdAsync(id, cancellationToken);
        return department is null
            ? Result<DepartmentDto>.NotFound(Messages.NotFound("Bölüm", id))
            : Result<DepartmentDto>.Success(department.ToDto());
    }

    public async Task<Result<DepartmentDto>> CreateAsync(SaveDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var code = Normalize.Code(request.Code);
        if (await _departments.AnyAsync(d => d.Code == code, cancellationToken))
            return Result<DepartmentDto>.Conflict($"'{code}' kodlu bir bölüm zaten mevcut.");

        var department = new Department
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = Normalize.Optional(request.Description)
        };

        await _departments.AddAsync(department, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<DepartmentDto>.Success(department.ToDto(), "Bölüm oluşturuldu.");
    }

    public async Task<Result<DepartmentDto>> UpdateAsync(Guid id, SaveDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var department = await _departments.GetByIdAsync(id, cancellationToken);
        if (department is null)
            return Result<DepartmentDto>.NotFound(Messages.NotFound("Bölüm", id));

        var code = Normalize.Code(request.Code);
        if (await _departments.AnyAsync(d => d.Code == code && d.Id != id, cancellationToken))
            return Result<DepartmentDto>.Conflict($"'{code}' kodlu bir bölüm zaten mevcut.");

        department.Code = code;
        department.Name = request.Name.Trim();
        department.Description = Normalize.Optional(request.Description);

        _departments.Update(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<DepartmentDto>.Success(department.ToDto(), "Bölüm güncellendi.");
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await _departments.GetByIdAsync(id, cancellationToken);
        if (department is null)
            return Result.NotFound(Messages.NotFound("Bölüm", id));

        if (await unitOfWork.Repository<Course>().AnyAsync(c => c.DepartmentId == id, cancellationToken))
            return Result.Conflict("Bu bölüme bağlı dersler olduğu için bölüm silinemez.");

        if (await unitOfWork.Repository<Instructor>().AnyAsync(i => i.DepartmentId == id, cancellationToken))
            return Result.Conflict("Bu bölüme bağlı eğitmenler olduğu için bölüm silinemez.");

        _departments.Remove(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success("Bölüm silindi.");
    }
}
