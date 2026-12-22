using MeyAkademi.Application.DTOs.Courses;
using MeyAkademi.Application.DTOs.Departments;
using MeyAkademi.Application.DTOs.Enrollments;
using MeyAkademi.Application.DTOs.Instructors;
using MeyAkademi.Application.DTOs.Students;
using MeyAkademi.Domain.Entities;

namespace MeyAkademi.Application.Mappings;

public static class EntityMappings
{
    public static DepartmentDto ToDto(this Department d) =>
        new(d.Id, d.Code, d.Name, d.Description, d.CreatedAtUtc, d.UpdatedAtUtc);

    public static InstructorDto ToDto(this Instructor i) =>
        new(i.Id, i.FirstName, i.LastName, i.Email, i.PhoneNumber, i.Title, i.HireDate, i.DepartmentId, i.CreatedAtUtc, i.UpdatedAtUtc);

    public static StudentDto ToDto(this Student s) =>
        new(s.Id, s.StudentNumber, s.FirstName, s.LastName, s.Email, s.PhoneNumber, s.DateOfBirth, s.EnrollmentDate, s.Status, s.CreatedAtUtc, s.UpdatedAtUtc,
            s.GradeLevel, s.Section, s.Field, s.ParentName, s.ParentPhone);

    public static CourseDto ToDto(this Course c) =>
        new(c.Id, c.Code, c.Title, c.Description, c.Credits, c.Capacity, c.DepartmentId, c.InstructorId, c.CreatedAtUtc, c.UpdatedAtUtc);

    public static EnrollmentDto ToDto(this Enrollment e) =>
        new(e.Id, e.StudentId, e.CourseId, e.EnrolledAtUtc, e.Status, e.Grade, e.CreatedAtUtc, e.UpdatedAtUtc);
}
