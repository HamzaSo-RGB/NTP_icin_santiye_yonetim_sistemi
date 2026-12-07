using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.Business.Validators;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Repositories;

namespace SantiyeYS.Tests;

/// <summary>
/// TurkishIdentityValidator, EmployeeService, AttendanceService ve IPayrollCalculator birim testleri.
/// </summary>
public class HrAndPayrollTests
{
    private const string ValidTckn1 = "10000000146";
    private const string ValidTckn2 = "10000000214";

    private static (EmployeeService EmpService, AttendanceService AttService, AppDbContext Context, AppSession Session, int Project1Id, int Project2Id) CreateSut(RoleType role = RoleType.Admin)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options);
        var uow = new UnitOfWork(context);
        var session = new AppSession();
        session.SetUser(new UserDto(1, "test", "Test User", "t@local", 1, role.ToString(), role, true));

        var p1 = new Project { Name = "Şantiye 1", ProjectCode = "S-01", Address = "A", City = "İstanbul", StartDate = DateTime.Today.AddMonths(-3), Budget = 100000m };
        var p2 = new Project { Name = "Şantiye 2", ProjectCode = "S-02", Address = "B", City = "İzmir", StartDate = DateTime.Today.AddMonths(-3), Budget = 200000m };
        context.Projects.AddRange(p1, p2);
        context.SaveChanges();

        return (new EmployeeService(uow), new AttendanceService(uow, session), context, session, p1.Id, p2.Id);
    }

    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("10000000147", false)]
    [InlineData("00000000146", false)]
    [InlineData("12345", false)]
    public void TurkishIdentityValidator_ValidatesCorrectly(string tckn, bool expected)
    {
        Assert.Equal(expected, TurkishIdentityValidator.IsValid(tckn));
    }

    [Fact]
    public async Task EmployeeService_CreateAndValidateRules()
    {
        var (empService, _, _, _, p1Id, _) = CreateSut();

        var created = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Ahmet", "Demir", ValidTckn1, "05321112233", null, null, "Kalıp Ustası", 2000m, "Kalıp", p1Id));
        Assert.True(created.Id > 0);
        Assert.True(created.IsActive);

        // Aynı TCKN engellenir
        var dupEx = await Assert.ThrowsAsync<BusinessException>(() => empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Mehmet", "Kaya", ValidTckn1, "05321112244", null, null, "Demirci", 1800m, null, p1Id)));
        Assert.Equal("EMPLOYEE_TCKN_DUPLICATE", dupEx.ErrorCode);

        // Geçersiz telefon engellenir
        var phoneEx = await Assert.ThrowsAsync<BusinessException>(() => empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Ali", "Can", ValidTckn2, "123", null, null, "Demirci", 1800m, null, p1Id)));
        Assert.Equal("EMPLOYEE_PHONE_INVALID", phoneEx.ErrorCode);

        // İşten çıkış < işe giriş engellenir
        var termEx = await Assert.ThrowsAsync<BusinessException>(() => empService.UpdateEmployeeAsync(new UpdateEmployeeDto(
            created.Id, "Ahmet", "Demir", ValidTckn1, "05321112233", null, null, "Kalıp Ustası", 2000m, "Kalıp", p1Id, null, DateTime.Today, DateTime.Today.AddDays(-1))));
        Assert.Equal("EMPLOYEE_TERMINATION_DATE_INVALID", termEx.ErrorCode);
    }

    [Fact]
    public async Task AttendanceService_RulesAndMonthlyMatrix()
    {
        var (empService, attService, _, _, p1Id, p2Id) = CreateSut(RoleType.Admin);
        var emp = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Veli", "Yılmaz", ValidTckn1, "05334445566", null, null, "Formen", 2500m, null, p1Id));

        // Gelecek tarih yasak
        var futureEx = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today.AddDays(1), AttendanceStatus.Geldi)));
        Assert.Equal("ATTENDANCE_FUTURE_DATE", futureEx.ErrorCode);

        // Yanlış şantiye yasak
        var wrongProjEx = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p2Id, DateTime.Today, AttendanceStatus.Geldi)));
        Assert.Equal("ATTENDANCE_WRONG_PROJECT", wrongProjEx.ErrorCode);

        // Fazla mesai > 12 yasak
        var otEx = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today, AttendanceStatus.Geldi, 13)));
        Assert.Equal("ATTENDANCE_OVERTIME_INVALID", otEx.ErrorCode);

        // Toplu varsayılan Geldi + Aynı gün güncelleme (Upsert)
        int createdCount = await attService.CreateDefaultDailyAttendanceAsync(p1Id, DateTime.Today);
        Assert.Equal(1, createdCount);

        var updated = await attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today, AttendanceStatus.YarimGun, 2m, "Öğleden sonra izinli"));
        Assert.Equal(AttendanceStatus.YarimGun, updated.Status);

        var matrix = await attService.GetMonthlyMatrixAsync(p1Id, DateTime.Today.Year, DateTime.Today.Month);
        Assert.Single(matrix.Rows);
        Assert.Equal(AttendanceStatus.YarimGun, matrix.Rows[0].DailyStatuses[DateTime.Today.Day]);
        Assert.Equal(2m, matrix.Rows[0].TotalOvertimeHours);
    }

    [Fact]
    public async Task AttendanceService_PastMonthForbiddenForSantiyeSefi()
    {
        var (empService, attService, _, _, p1Id, _) = CreateSut(RoleType.SantiyeSefi);
        var emp = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Can", "Öztürk", ValidTckn1, "05334445566", null, null, "Usta", 2000m, null, p1Id));

        var lastMonth = DateTime.Today.AddMonths(-1);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p1Id, lastMonth, AttendanceStatus.Geldi)));
        Assert.Equal("ATTENDANCE_PAST_MONTH_FORBIDDEN", ex.ErrorCode);
    }

    [Fact]
    public void PayrollCalculators_PolymorphicStrategies_CalculateCorrectly()
    {
        var emp = new Employee { Id = 1, FirstName = "Ali", LastName = "Kaya", DailyWage = 1600m };
        var attendances = new List<Attendance>
        {
            new() { Status = AttendanceStatus.Geldi, OvertimeHours = 4m },
            new() { Status = AttendanceStatus.YarimGun, OvertimeHours = 0m },
            new() { Status = AttendanceStatus.Gelmedi, OvertimeHours = 0m }
        };
        var advances = new List<Advance>
        {
            new() { Amount = 500m, Status = AdvanceStatus.Onaylandi }
        };

        IPayrollCalculator dailyCalc = new DailyWagePayrollCalculator();
        var dailyResult = dailyCalc.Calculate(emp, attendances, advances, 2026, 12);
        // 1.5 gün * 1600 = 2400 + 4 * (200 * 1.5) = 1200 => Gross 3600 - 500 = 3100
        Assert.Equal(1.5m, dailyResult.WorkedDays);
        Assert.Equal(3600m, dailyResult.GrossPay);
        Assert.Equal(3100m, dailyResult.NetPay);

        IPayrollCalculator fixedCalc = new MonthlyFixedPayrollCalculator();
        var fixedResult = fixedCalc.Calculate(emp, attendances, advances, 2026, 12);
        // 30 - 1.5 = 28.5 gün * 1600 = 45600 + 1200 = 46800 - 500 = 46300
        Assert.Equal(28.5m, fixedResult.WorkedDays);
        Assert.Equal(46800m, fixedResult.GrossPay);
        Assert.Equal(46300m, fixedResult.NetPay);
    }
}
