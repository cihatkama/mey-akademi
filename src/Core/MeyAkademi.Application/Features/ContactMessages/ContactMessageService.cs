using System.Net.Mail;
using MeyAkademi.Application.Common.Models;
using MeyAkademi.Application.DTOs;
using MeyAkademi.Application.Interfaces.Repositories;
using MeyAkademi.Application.Interfaces.Services;
using MeyAkademi.Domain.Entities;

namespace MeyAkademi.Application.Features.ContactMessages;

public sealed class ContactMessageService : IContactMessageService
{
    private readonly IGenericRepository<ContactMessage> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ContactMessageService(IGenericRepository<ContactMessage> repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> CreateAsync(CreateContactMessageRequest request, CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim() ?? string.Empty;
        var subject = request.Subject?.Trim() ?? string.Empty;
        var message = request.Message?.Trim() ?? string.Empty;

        var errors = Validate(fullName, email, subject, message);
        if (errors.Count > 0)
        {
            return Result<Guid>.Failure("Lütfen form alanlarını kontrol ediniz.", errors.ToArray());
        }

        var entity = new ContactMessage
        {
            FullName = fullName,
            Email = email,
            Subject = subject,
            Message = message
        };

        await _repository.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(entity.Id);
    }

    private static List<string> Validate(string fullName, string email, string subject, string message)
    {
        var errors = new List<string>();

        if (fullName.Length == 0)
            errors.Add("Ad soyad alanı zorunludur.");
        else if (fullName.Length > ContactMessage.FullNameMaxLength)
            errors.Add($"Ad soyad en fazla {ContactMessage.FullNameMaxLength} karakter olabilir.");

        if (email.Length == 0)
            errors.Add("E-posta alanı zorunludur.");
        else if (email.Length > ContactMessage.EmailMaxLength || !IsValidEmail(email))
            errors.Add("Geçerli bir e-posta adresi giriniz.");

        if (subject.Length == 0)
            errors.Add("Konu alanı zorunludur.");
        else if (subject.Length > ContactMessage.SubjectMaxLength)
            errors.Add($"Konu en fazla {ContactMessage.SubjectMaxLength} karakter olabilir.");

        if (message.Length == 0)
            errors.Add("Mesaj alanı zorunludur.");
        else if (message.Length > ContactMessage.MessageMaxLength)
            errors.Add($"Mesaj en fazla {ContactMessage.MessageMaxLength} karakter olabilir.");

        return errors;
    }

    private static bool IsValidEmail(string email) =>
        MailAddress.TryCreate(email, out var address) && address.Address == email;
}
