using MeyAkademi.Application.DTOs;
using MeyAkademi.Application.Features.ContactMessages;
using MeyAkademi.Domain.Entities;
using MeyAkademi.Persistence.Contexts;
using MeyAkademi.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeyAkademi.UnitTests.ContactMessages;

public sealed class ContactMessageServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;
    private readonly ContactMessageService _service;

    public ContactMessageServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ApplicationDbContext(options);
        _context.Database.EnsureCreated();

        _service = new ContactMessageService(
            new GenericRepository<ContactMessage>(_context),
            new UnitOfWork(_context));
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesTrimmedMessage()
    {
        var result = await _service.CreateAsync(new CreateContactMessageRequest(
            "  Ahmet Yılmaz ", "ahmet@ornek.com", "Bursluluk Sınavı Başvurusu", " Bilgi almak istiyorum. "));

        Assert.True(result.IsSuccess);

        _context.ChangeTracker.Clear();
        var saved = await _context.ContactMessages.SingleAsync();
        Assert.Equal(result.Data, saved.Id);
        Assert.Equal("Ahmet Yılmaz", saved.FullName);
        Assert.Equal("ahmet@ornek.com", saved.Email);
        Assert.Equal("Bursluluk Sınavı Başvurusu", saved.Subject);
        Assert.Equal("Bilgi almak istiyorum.", saved.Message);
        Assert.False(saved.IsRead);
        Assert.False(saved.IsDeleted);
    }

    [Theory]
    [InlineData("", "ahmet@ornek.com", "Konu", "Mesaj")]
    [InlineData("Ahmet", "gecersiz-eposta", "Konu", "Mesaj")]
    [InlineData("Ahmet", "ahmet@ornek.com", "  ", "Mesaj")]
    [InlineData("Ahmet", "ahmet@ornek.com", "Konu", null)]
    public async Task CreateAsync_InvalidRequest_ReturnsFailureAndSavesNothing(
        string? fullName, string? email, string? subject, string? message)
    {
        var result = await _service.CreateAsync(new CreateContactMessageRequest(fullName, email, subject, message));

        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        Assert.Equal(0, await _context.ContactMessages.CountAsync());
    }

    [Fact]
    public async Task Remove_SoftDeletesAndHidesFromQueries()
    {
        var result = await _service.CreateAsync(new CreateContactMessageRequest(
            "Ayşe Demir", "ayse@ornek.com", "Genel Bilgi Talebi", "Merhaba"));
        var repository = new GenericRepository<ContactMessage>(_context);

        var entity = await repository.GetByIdAsync(result.Data);
        repository.Remove(entity!);
        await new UnitOfWork(_context).SaveChangesAsync();

        Assert.Null(await repository.GetByIdAsync(result.Data));
        var raw = await _context.ContactMessages.IgnoreQueryFilters().SingleAsync();
        Assert.True(raw.IsDeleted);
        Assert.NotNull(raw.UpdatedAtUtc);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
