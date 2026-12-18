using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeyAkademi.UnitTests.Api;

public class CrudApiTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public CrudApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Department_FullCrudLifecycle()
    {
        var created = await PostAsync("/api/departments", new { code = " blm ", name = "Bilgisayar Mühendisliği" });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        Assert.Equal("BLM", created.Data.GetProperty("code").GetString());
        var id = created.Id;

        var fetched = await SendAsync(HttpMethod.Get, $"/api/departments/{id}");
        Assert.Equal(HttpStatusCode.OK, fetched.Status);

        var updated = await SendAsync(HttpMethod.Put, $"/api/departments/{id}", new { code = "BLM", name = "Bilgisayar Müh.", description = "Güncel" });
        Assert.Equal(HttpStatusCode.OK, updated.Status);
        Assert.Equal("Güncel", updated.Data.GetProperty("description").GetString());
        Assert.NotEqual(JsonValueKind.Null, updated.Data.GetProperty("updatedAtUtc").ValueKind);

        var list = await SendAsync(HttpMethod.Get, "/api/departments");
        Assert.Equal(1, list.Data.GetArrayLength());

        var deleted = await SendAsync(HttpMethod.Delete, $"/api/departments/{id}");
        Assert.Equal(HttpStatusCode.OK, deleted.Status);

        var afterDelete = await SendAsync(HttpMethod.Get, $"/api/departments/{id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.Status);

        // Yumuşak silinen kayıt benzersiz kodu bloklamamalı.
        var recreated = await PostAsync("/api/departments", new { code = "BLM", name = "Bilgisayar Mühendisliği" });
        Assert.Equal(HttpStatusCode.Created, recreated.Status);
    }

    [Fact]
    public async Task InvalidRequest_ReturnsResultWrappedValidationErrors()
    {
        var response = await PostAsync("/api/students", new { studentNumber = "1", firstName = "Ali", lastName = "Kaya", email = "gecersiz" });

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.False(response.Body.GetProperty("isSuccess").GetBoolean());
        Assert.Contains(response.Body.GetProperty("errors").EnumerateArray(), e => e.GetString()!.StartsWith("Email"));
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFound()
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/students/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.Status);
    }

    [Fact]
    public async Task Student_DuplicateNumberOrEmail_ReturnsConflict()
    {
        await CreateStudentAsync("2026001", "ayse@example.com");

        var sameNumber = await PostAsync("/api/students", NewStudent("2026001", "baska@example.com"));
        var sameEmail = await PostAsync("/api/students", NewStudent("2026002", "AYSE@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, sameNumber.Status);
        Assert.Equal(HttpStatusCode.Conflict, sameEmail.Status);
    }

    [Fact]
    public async Task Course_WithUnknownDepartment_ReturnsBadRequest()
    {
        var response = await PostAsync("/api/courses", new { code = "BLM101", title = "Programlama", credits = 4, capacity = 30, departmentId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
    }

    [Fact]
    public async Task Department_WithCourses_CannotBeDeleted()
    {
        var (departmentId, _) = await CreateCourseAsync(capacity: 10);

        var response = await SendAsync(HttpMethod.Delete, $"/api/departments/{departmentId}");
        Assert.Equal(HttpStatusCode.Conflict, response.Status);
    }

    [Fact]
    public async Task Enrollment_EnforcesDuplicatesCapacityAndReEnrollment()
    {
        var (_, courseId) = await CreateCourseAsync(capacity: 1);
        var student1 = await CreateStudentAsync("2026001", "s1@example.com");
        var student2 = await CreateStudentAsync("2026002", "s2@example.com");

        var first = await PostAsync("/api/enrollments", new { studentId = student1, courseId });
        Assert.Equal(HttpStatusCode.Created, first.Status);
        Assert.Equal("Active", first.Data.GetProperty("status").GetString());

        var duplicate = await PostAsync("/api/enrollments", new { studentId = student1, courseId });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);

        var full = await PostAsync("/api/enrollments", new { studentId = student2, courseId });
        Assert.Equal(HttpStatusCode.Conflict, full.Status);

        // Aktif kaydı olan ders ve öğrenci silinemez.
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Delete, $"/api/courses/{courseId}")).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Delete, $"/api/students/{student1}")).Status);

        // Not yalnızca tamamlanan kayıtlara girilebilir.
        var gradeOnActive = await SendAsync(HttpMethod.Put, $"/api/enrollments/{first.Id}", new { status = "Active", grade = 80 });
        Assert.Equal(HttpStatusCode.BadRequest, gradeOnActive.Status);

        var dropped = await SendAsync(HttpMethod.Put, $"/api/enrollments/{first.Id}", new { status = "Dropped" });
        Assert.Equal(HttpStatusCode.OK, dropped.Status);

        var second = await PostAsync("/api/enrollments", new { studentId = student2, courseId });
        Assert.Equal(HttpStatusCode.Created, second.Status);

        var byCourse = await SendAsync(HttpMethod.Get, $"/api/enrollments?courseId={courseId}");
        Assert.Equal(2, byCourse.Data.GetArrayLength());

        var byStudent = await SendAsync(HttpMethod.Get, $"/api/enrollments?studentId={student2}");
        Assert.Equal(1, byStudent.Data.GetArrayLength());

        var completed = await SendAsync(HttpMethod.Put, $"/api/enrollments/{second.Id}", new { status = "Completed", grade = 87.5 });
        Assert.Equal(HttpStatusCode.OK, completed.Status);
        Assert.Equal(87.5m, completed.Data.GetProperty("grade").GetDecimal());

        // Kontenjan boşaldı; bırakılan kayıt yeniden etkinleştirilir.
        var reEnrolled = await PostAsync("/api/enrollments", new { studentId = student1, courseId });
        Assert.Equal(HttpStatusCode.Created, reEnrolled.Status);
        Assert.Equal(first.Id, reEnrolled.Id);
    }

    [Fact]
    public async Task InactiveStudent_CannotEnroll()
    {
        var (_, courseId) = await CreateCourseAsync(capacity: 5);
        var studentId = await CreateStudentAsync("2026009", "pasif@example.com");

        var update = await SendAsync(HttpMethod.Put, $"/api/students/{studentId}",
            new { studentNumber = "2026009", firstName = "Ali", lastName = "Kaya", email = "pasif@example.com", status = "Suspended" });
        Assert.Equal(HttpStatusCode.OK, update.Status);

        var response = await PostAsync("/api/enrollments", new { studentId, courseId });
        Assert.Equal(HttpStatusCode.Conflict, response.Status);
    }

    // ---------------------------------------------------------------- helpers

    private static object NewStudent(string number, string email) =>
        new { studentNumber = number, firstName = "Ayşe", lastName = "Yılmaz", email };

    private async Task<Guid> CreateStudentAsync(string number, string email)
    {
        var response = await PostAsync("/api/students", NewStudent(number, email));
        Assert.Equal(HttpStatusCode.Created, response.Status);
        return response.Id;
    }

    private async Task<(Guid DepartmentId, Guid CourseId)> CreateCourseAsync(int capacity)
    {
        var department = await PostAsync("/api/departments", new { code = "BLM", name = "Bilgisayar Mühendisliği" });
        var instructor = await PostAsync("/api/instructors", new
        {
            firstName = "Mehmet",
            lastName = "Demir",
            email = "mehmet.demir@example.com",
            title = "Dr.",
            hireDate = "2020-09-01",
            departmentId = department.Id
        });
        Assert.Equal(HttpStatusCode.Created, instructor.Status);

        var course = await PostAsync("/api/courses", new
        {
            code = "BLM101",
            title = "Programlamaya Giriş",
            credits = 4,
            capacity,
            departmentId = department.Id,
            instructorId = instructor.Id
        });
        Assert.Equal(HttpStatusCode.Created, course.Status);
        return (department.Id, course.Id);
    }

    private Task<ApiResponse> PostAsync(string url, object body) => SendAsync(HttpMethod.Post, url, body);

    private async Task<ApiResponse> SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: Json);

        using var response = await _client.SendAsync(request);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        return new ApiResponse(response.StatusCode, json);
    }

    private sealed record ApiResponse(HttpStatusCode Status, JsonElement Body)
    {
        public JsonElement Data => Body.GetProperty("data");
        public Guid Id => Data.GetProperty("id").GetGuid();
    }
}
