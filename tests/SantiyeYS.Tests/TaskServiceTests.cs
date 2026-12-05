using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Repositories;

namespace SantiyeYS.Tests;

/// <summary>
/// TaskService iş kuralları, hiyerarşi, rollup ve yetkilendirme birim testleri.
/// </summary>
public class TaskServiceTests
{
    private static (TaskService Service, AppDbContext Context, AppSession Session, int ProjectId) CreateSut(RoleType role = RoleType.Admin)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options);
        var unitOfWork = new UnitOfWork(context);
        var session = new AppSession();
        var authService = new AuthorizationService();

        session.SetUser(new UserDto(1, "testuser", "Test Kullanıcı", "test@local", 1, role.ToString(), role, true));

        var project = new Project
        {
            Name = "Test Şantiyesi",
            ProjectCode = "TST-01",
            Address = "Test Adres",
            City = "İstanbul",
            StartDate = new DateTime(2026, 1, 1),
            Budget = 1_000_000m,
            Status = ProjectStatus.DevamEdiyor
        };
        context.Projects.Add(project);
        context.SaveChanges();

        var service = new TaskService(unitOfWork, session, authService);
        return (service, context, session, project.Id);
    }

    [Fact]
    public async Task CreateTask_ValidLeafTask_SucceedsAndCalculatesDurationAndStatus()
    {
        var (service, _, _, projectId) = CreateSut();
        var start = DateTime.Today.AddDays(1);
        var end = DateTime.Today.AddDays(10);

        var result = await service.CreateTaskAsync(new CreateTaskDto(
            projectId,
            "Hafriyat İşleri",
            "Temel kazısı",
            start,
            end,
            50));

        Assert.True(result.Id > 0);
        Assert.Equal("Hafriyat İşleri", result.Title);
        Assert.Equal(10, result.DurationDays);
        Assert.Equal("Devam Ediyor", result.ComputedStatus);
        Assert.Equal(0, result.DelayDays);
    }

    [Fact]
    public async Task CreateTask_DelayedTask_ComputesDelayedStatusAndDelayDays()
    {
        var (service, _, _, projectId) = CreateSut();
        var start = DateTime.Today.AddDays(-10);
        var end = DateTime.Today.AddDays(-3);

        var result = await service.CreateTaskAsync(new CreateTaskDto(
            projectId,
            "Geciken Beton Dökümü",
            null,
            start,
            end,
            80));

        Assert.Equal("Gecikmiş", result.ComputedStatus);
        Assert.Equal(3, result.DelayDays);
    }

    [Fact]
    public async Task CreateTask_EndDateBeforeStartDate_ThrowsBusinessException()
    {
        var (service, _, _, projectId) = CreateSut();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.CreateTaskAsync(
            new CreateTaskDto(projectId, "Hatalı Tarih", null, DateTime.Today.AddDays(5), DateTime.Today)));

        Assert.Equal("TASK_DATE_INVALID", ex.ErrorCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task CreateTask_ProgressOutOfRange_ThrowsBusinessException(int invalidProgress)
    {
        var (service, _, _, projectId) = CreateSut();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.CreateTaskAsync(
            new CreateTaskDto(projectId, "Hatalı İlerleme", null, DateTime.Today, DateTime.Today.AddDays(2), invalidProgress)));

        Assert.Equal("TASK_PROGRESS_INVALID", ex.ErrorCode);
    }

    [Fact]
    public async Task CreateTask_ChildOutsideParentDateRange_ThrowsBusinessException()
    {
        var (service, _, _, projectId) = CreateSut();

        var parent = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Üst Görev", null, new DateTime(2026, 5, 1), new DateTime(2026, 5, 10)));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.CreateTaskAsync(
            new CreateTaskDto(
                projectId,
                "Taşan Alt Görev",
                null,
                new DateTime(2026, 5, 1),
                new DateTime(2026, 5, 15),
                0,
                null,
                parent.Id)));

        Assert.Equal("TASK_CHILD_OUT_OF_PARENT_RANGE", ex.ErrorCode);
    }

    [Fact]
    public async Task UpdateTask_CircularParentOrPredecessor_ThrowsBusinessException()
    {
        var (service, _, _, projectId) = CreateSut();

        var parent = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Üst", null, new DateTime(2026, 6, 1), new DateTime(2026, 6, 20)));
        var child = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Alt", null, new DateTime(2026, 6, 1), new DateTime(2026, 6, 10), 0, null, parent.Id));

        // Üst görevi kendi alt görevinin altına almaya çalışmak -> döngüsel üst görev
        var parentCycleEx = await Assert.ThrowsAsync<BusinessException>(() => service.UpdateTaskAsync(
            new UpdateTaskDto(parent.Id, projectId, parent.Title, null, parent.StartDate, parent.EndDate, parent.ProgressPercentage, null, child.Id, null)));
        Assert.Equal("TASK_CIRCULAR_PARENT", parentCycleEx.ErrorCode);

        // Üst görevin öncülü olarak kendi alt görevini seçmek -> döngüsel bağımlılık
        var predCycleEx = await Assert.ThrowsAsync<BusinessException>(() => service.UpdateTaskAsync(
            new UpdateTaskDto(parent.Id, projectId, parent.Title, null, parent.StartDate, parent.EndDate, parent.ProgressPercentage, null, null, child.Id)));
        Assert.Equal("TASK_CIRCULAR_DEPENDENCY", predCycleEx.ErrorCode);
    }

    [Fact]
    public async Task CreateTask_PredecessorDateViolation_ThrowsBusinessException()
    {
        var (service, _, _, projectId) = CreateSut();

        var first = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Öncül", null, new DateTime(2026, 7, 1), new DateTime(2026, 7, 10)));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.CreateTaskAsync(
            new CreateTaskDto(
                projectId,
                "Ardıl",
                null,
                new DateTime(2026, 7, 8),
                new DateTime(2026, 7, 15),
                0,
                null,
                null,
                first.Id)));

        Assert.Equal("TASK_PREDECESSOR_DATE_INVALID", ex.ErrorCode);
    }

    [Fact]
    public async Task CreateAndUpdateChildTasks_RollsUpParentProgressAndDates()
    {
        var (service, _, _, projectId) = CreateSut();

        var parent = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Kaba İnşaat", null, new DateTime(2026, 8, 1), new DateTime(2026, 8, 30)));

        // Alt görev 1: 10 gün, %100
        await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Alt 1", null, new DateTime(2026, 8, 1), new DateTime(2026, 8, 10), 100, null, parent.Id));

        // Alt görev 2: 10 gün, %0
        await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Alt 2", null, new DateTime(2026, 8, 11), new DateTime(2026, 8, 20), 0, null, parent.Id));

        var updatedParent = await service.GetTaskByIdAsync(parent.Id);
        Assert.NotNull(updatedParent);
        Assert.Equal(new DateTime(2026, 8, 1), updatedParent!.StartDate);
        Assert.Equal(new DateTime(2026, 8, 20), updatedParent.EndDate);
        Assert.Equal(50, updatedParent.ProgressPercentage);
        Assert.True(updatedParent.HasChildren);
    }

    [Fact]
    public async Task UpdateTask_ParentWithChildren_ManualProgressChangeThrowsBusinessException()
    {
        var (service, _, _, projectId) = CreateSut();

        var parent = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Ana Görev", null, new DateTime(2026, 9, 1), new DateTime(2026, 9, 20)));
        await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Alt Görev", null, new DateTime(2026, 9, 1), new DateTime(2026, 9, 10), 40, null, parent.Id));

        var refreshedParent = await service.GetTaskByIdAsync(parent.Id);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.UpdateTaskAsync(
            new UpdateTaskDto(
                parent.Id,
                projectId,
                parent.Title,
                null,
                refreshedParent!.StartDate,
                refreshedParent.EndDate,
                90,
                null,
                null,
                null)));

        Assert.Equal("TASK_PARENT_PROGRESS_READONLY", ex.ErrorCode);
    }

    [Fact]
    public async Task DeleteTask_ParentTask_SoftDeletesChildrenInChain()
    {
        var (service, _, _, projectId) = CreateSut();

        var parent = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Silinecek Üst", null, new DateTime(2026, 10, 1), new DateTime(2026, 10, 20)));
        var child = await service.CreateTaskAsync(new CreateTaskDto(
            projectId, "Silinecek Alt", null, new DateTime(2026, 10, 1), new DateTime(2026, 10, 10), 0, null, parent.Id));

        await service.DeleteTaskAsync(parent.Id);

        Assert.Null(await service.GetTaskByIdAsync(parent.Id));
        Assert.Null(await service.GetTaskByIdAsync(child.Id));
    }

    [Theory]
    [InlineData(RoleType.Depocu)]
    [InlineData(RoleType.IsgUzmani)]
    public async Task CreateTask_UnauthorizedRole_ThrowsBusinessException(RoleType role)
    {
        var (service, _, _, projectId) = CreateSut(role);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => service.CreateTaskAsync(
            new CreateTaskDto(projectId, "Yetkisiz Görev", null, DateTime.Today, DateTime.Today.AddDays(1))));

        Assert.Equal("AUTH_FORBIDDEN", ex.ErrorCode);
    }
}
