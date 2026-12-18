using MeyAkademi.Application.Features.Analytics;
using MeyAkademi.Application.Features.ContactMessages;
using MeyAkademi.Application.Features.Exams;
using MeyAkademi.Application.Features.Courses;
using MeyAkademi.Application.Features.Departments;
using MeyAkademi.Application.Features.Enrollments;
using MeyAkademi.Application.Features.Instructors;
using MeyAkademi.Application.Features.Students;
using MeyAkademi.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MeyAkademi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<IContactMessageService, ContactMessageService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IInstructorService, InstructorService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IMockExamService, MockExamService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        // CQRS (MediatR), FluentValidation vb. kayıtlar yol haritasındaki sonraki adımda buraya eklenecek.
        return services;
    }
}
