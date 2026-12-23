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
using SantiyeYS.Data.Seed;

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

    [Fact]
    public async Task AdvanceService_ExceedsGrossReturnsWarning_SavesWhenConfirmed()
    {
        var (empService, attService, context, session, p1Id, _) = CreateSut(RoleType.Admin);
        var uow = new UnitOfWork(context);
        var authz = new AuthorizationService();
        var advService = new AdvanceService(uow, session, authz, new DailyWagePayrollCalculator());

        var emp = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Kemal", "Arslan", ValidTckn1, "05334445566", null, null, "Operatör", 1000m, null, p1Id));

        await attService.UpsertAttendanceAsync(new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today, AttendanceStatus.Geldi));

        // 1 günlük brüt 1000 TL iken 2500 TL avans -> uyarı dönmeli, kaydetmemeli
        var warnResult = await advService.CreateAdvanceAsync(new CreateAdvanceDto(emp.Id, 2500m, DateTime.Today, "Acil", ConfirmIfExceedsGross: false));
        Assert.False(warnResult.Saved);
        Assert.True(warnResult.RequiresConfirmation);
        Assert.NotNull(warnResult.WarningMessage);

        // Kullanıcı onaylarsa (ConfirmIfExceedsGross: true) kaydetmeli
        var savedResult = await advService.CreateAdvanceAsync(new CreateAdvanceDto(emp.Id, 2500m, DateTime.Today, "Acil", ConfirmIfExceedsGross: true));
        Assert.True(savedResult.Saved);
        Assert.False(savedResult.RequiresConfirmation);
        Assert.NotNull(savedResult.Advance);

        // Soft delete
        await advService.DeleteAdvanceAsync(savedResult.Advance!.Id);
        Assert.Empty(await advService.GetAdvancesAsync(emp.Id));
    }

    [Fact]
    public async Task AttendanceService_PassiveEmployee_ThrowsBusinessException()
    {
        var (empService, attService, _, _, p1Id, _) = CreateSut(RoleType.Admin);
        var emp = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Osman", "Koç", ValidTckn1, "05334445566", null, null, "Usta", 1800m, null, p1Id, null, DateTime.Today.AddDays(-10)));

        await empService.UpdateEmployeeAsync(new UpdateEmployeeDto(
            emp.Id, emp.FirstName, emp.LastName, emp.IdentityNumber, emp.PhoneNumber,
            null, null, emp.Title, emp.DailyWage, null, p1Id, null, emp.HireDate, DateTime.Today.AddDays(-1)));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today, AttendanceStatus.Geldi)));
        Assert.Equal("ATTENDANCE_EMPLOYEE_PASSIVE", ex.ErrorCode);
    }

    [Fact]
    public async Task PayrollService_CalculatesMonthlyProjectPayroll()
    {
        var (empService, attService, context, session, p1Id, _) = CreateSut(RoleType.Admin);
        var uow = new UnitOfWork(context);
        var authz = new AuthorizationService();
        var calc = new DailyWagePayrollCalculator();
        var advService = new AdvanceService(uow, session, authz, calc);
        var payrollService = new PayrollService(uow, calc);

        var emp = await empService.CreateEmployeeAsync(new CreateEmployeeDto(
            "Murat", "Aydın", ValidTckn1, "05334445566", null, null, "Tekniker", 2000m, null, p1Id));

        await attService.UpsertAttendanceAsync(new UpsertAttendanceDto(emp.Id, p1Id, DateTime.Today, AttendanceStatus.Geldi, 2m));
        await advService.CreateAdvanceAsync(new CreateAdvanceDto(emp.Id, 500m, DateTime.Today));

        var list = await payrollService.CalculateMonthlyPayrollAsync(p1Id, DateTime.Today.Year, DateTime.Today.Month);
        Assert.Single(list);
        Assert.Equal(1m, list[0].WorkedDays);
        Assert.Equal(2m, list[0].OvertimeHours);
        Assert.Equal(2750m, list[0].GrossPay); // 2000 + 2 * (250 * 1.5)
        Assert.Equal(500m, list[0].AdvanceDeductions);
        Assert.Equal(2250m, list[0].NetPay);
    }

    [Fact]
    public async Task HrServices_UnauthorizedRoles_ThrowBusinessException()
    {
        var (_, _, context, session, p1Id, _) = CreateSut(RoleType.Depocu);
        var uow = new UnitOfWork(context);
        var authz = new AuthorizationService();

        var empService = new EmployeeService(uow, session, authz);
        var attService = new AttendanceService(uow, session, authz);
        var advService = new AdvanceService(uow, session, authz, new DailyWagePayrollCalculator());

        var empEx = await Assert.ThrowsAsync<BusinessException>(() => empService.CreateEmployeeAsync(
            new CreateEmployeeDto("A", "B", ValidTckn1, "05321112233", null, null, "Usta", 1500m, null, p1Id)));
        Assert.Equal("AUTH_FORBIDDEN", empEx.ErrorCode);

        var attEx = await Assert.ThrowsAsync<BusinessException>(() => attService.UpsertAttendanceAsync(
            new UpsertAttendanceDto(1, p1Id, DateTime.Today, AttendanceStatus.Geldi)));
        Assert.Equal("AUTH_FORBIDDEN", attEx.ErrorCode);

        var advEx = await Assert.ThrowsAsync<BusinessException>(() => advService.CreateAdvanceAsync(
            new CreateAdvanceDto(1, 500m, DateTime.Today)));
        Assert.Equal("AUTH_FORBIDDEN", advEx.ErrorCode);
    }

    [Fact]
    public async Task DataSeeder_SeedsIdempotentlyWithoutDuplicatingRecords()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        using var context = new AppDbContext(options);

        await DataSeeder.SeedAsync(context);

        int empCount1 = await context.Employees.CountAsync();
        int subEmpCount1 = await context.Employees.CountAsync(e => e.SubcontractorId != null);
        int attCount1 = await context.Attendances.CountAsync();
        int advCount1 = await context.Advances.CountAsync();

        Assert.True(empCount1 >= 20);
        Assert.True(subEmpCount1 > 0);
        Assert.True(attCount1 > 0);
        Assert.True(advCount1 >= 6, $"Beklenen Advances >= 6, bulunan: {advCount1}");

        // İkinci kez çalıştırıldığında kayıtlar çoğalmamalı
        await DataSeeder.SeedAsync(context);

        Assert.Equal(empCount1, await context.Employees.CountAsync());
        Assert.Equal(attCount1, await context.Attendances.CountAsync());
        Assert.Equal(advCount1, await context.Advances.CountAsync());
    }
}
