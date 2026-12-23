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
/// Vergi no doğrulama, Taşeron, Sözleşme, Hakediş, kesinti stratejileri ve Seeder birim testleri.
/// </summary>
public class SubcontractingTests
{
    private const string ValidVkn1 = "1000000018";
    private const string ValidVkn2 = "2000000026";

    private static (SubcontractorService SubSvc, ContractService ContractSvc, ProgressPaymentService PaySvc, AppDbContext Context, AppSession Session, int ProjectId) CreateSut(RoleType role = RoleType.Admin)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new AppDbContext(options);
        var uow = new UnitOfWork(context);
        var session = new AppSession();
        var authz = new AuthorizationService();
        session.SetUser(new UserDto(1, "test", "Test User", "t@local", 1, role.ToString(), role, true));

        var proj = new Project { Name = "Test Şantiye", ProjectCode = "T-01", Address = "A", City = "İstanbul", StartDate = DateTime.Today, Budget = 1_000_000m };
        context.Projects.Add(proj);
        context.SaveChanges();

        return (
            new SubcontractorService(uow),
            new ContractService(uow),
            new ProgressPaymentService(uow, session, authz),
            context,
            session,
            proj.Id);
    }

    [Theory]
    [InlineData("1000000018", true)]
    [InlineData("1000000019", false)]
    [InlineData("12345", false)]
    public void TurkishTaxNumberValidator_ValidatesCorrectly(string vkn, bool expected)
    {
        Assert.Equal(expected, TurkishTaxNumberValidator.IsValid(vkn));
    }

    [Fact]
    public async Task ContractService_CalculatesTotalFromItems()
    {
        var (subSvc, contractSvc, _, _, _, projectId) = CreateSut();
        var sub = await subSvc.CreateSubcontractorAsync(new CreateSubcontractorDto(
            "Test Taşeron Ltd.", "Ali Veli", "05321112233", "a@b.com", "Kadıköy", ValidVkn1, "Kalıp", null));

        var contract = await contractSvc.CreateContractAsync(new CreateContractDto(
            projectId,
            sub.Id,
            "SZL-01",
            "Kaba İşler",
            DateTime.Today,
            DateTime.Today.AddMonths(6),
            ContractStatus.Yururlukte,
            5m,
            new[]
            {
                new CreateContractItemDto("POZ-1", "Kalıp", "m2", 100m, 500m),
                new CreateContractItemDto("POZ-2", "Demir", "Ton", 10m, 2000m)
            }));

        Assert.Equal(70_000m, contract.TotalAmount);
        Assert.Equal(2, contract.Items.Count);
    }

    [Fact]
    public async Task ProgressPaymentService_CumulativeQuantityRules_Enforced()
    {
        var (subSvc, contractSvc, paySvc, _, _, projectId) = CreateSut();
        var sub = await subSvc.CreateSubcontractorAsync(new CreateSubcontractorDto(
            "Taşeron A", "Yetkili", "05321112233", null, null, ValidVkn1, "Kalıp", null));

        var contract = await contractSvc.CreateContractAsync(new CreateContractDto(
            projectId, sub.Id, "SZL-02", "Kalıp", DateTime.Today, DateTime.Today.AddMonths(3), ContractStatus.Yururlukte, 5m,
            new[] { new CreateContractItemDto("POZ-1", "Kalıp", "m2", 100m, 1000m) }));

        int itemId = contract.Items[0].Id;

        // Sözleşme miktarını (100) aşan kümülatif (120) -> hata
        var overEx = await Assert.ThrowsAsync<BusinessException>(() => paySvc.CreatePaymentAsync(
            new CreateProgressPaymentDto(contract.Id, "Ekim 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(itemId, 120m) })));
        Assert.Equal("PAYMENT_CUMULATIVE_EXCEEDS_CONTRACT", overEx.ErrorCode);

        // 40 m2 hakediş oluştur ve onayla
        var pp1 = await paySvc.CreatePaymentAsync(
            new CreateProgressPaymentDto(contract.Id, "Ekim 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(itemId, 40m) }));
        await paySvc.ChangeStatusAsync(pp1.Id, ProgressPaymentStatus.Incelemede);
        await paySvc.ChangeStatusAsync(pp1.Id, ProgressPaymentStatus.Onaylandi);

        // Önceki onaylı kümülatiften (40) küçük (30) -> hata
        var decEx = await Assert.ThrowsAsync<BusinessException>(() => paySvc.CreatePaymentAsync(
            new CreateProgressPaymentDto(contract.Id, "Kasım 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(itemId, 30m) })));
        Assert.Equal("PAYMENT_CUMULATIVE_DECREASE", decEx.ErrorCode);
    }

    [Fact]
    public async Task ProgressPaymentService_StatusTransitions_AndLockedWhenApproved()
    {
        var (subSvc, contractSvc, paySvc, _, _, projectId) = CreateSut();
        var sub = await subSvc.CreateSubcontractorAsync(new CreateSubcontractorDto(
            "Taşeron B", "Yetkili", "05321112233", null, null, ValidVkn1, "Elektrik", null));
        var contract = await contractSvc.CreateContractAsync(new CreateContractDto(
            projectId, sub.Id, "SZL-03", "Elektrik", DateTime.Today, DateTime.Today.AddMonths(3), ContractStatus.Yururlukte, 5m,
            new[] { new CreateContractItemDto("POZ-1", "Kablo", "m", 100m, 100m) }));

        var pp = await paySvc.CreatePaymentAsync(new CreateProgressPaymentDto(
            contract.Id, "Ekim 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(contract.Items[0].Id, 50m) }));

        // Taslak -> Onaylandi doğrudan geçiş yasak
        var badTrans = await Assert.ThrowsAsync<BusinessException>(() => paySvc.ChangeStatusAsync(pp.Id, ProgressPaymentStatus.Onaylandi));
        Assert.Equal("PAYMENT_INVALID_STATUS_TRANSITION", badTrans.ErrorCode);

        await paySvc.ChangeStatusAsync(pp.Id, ProgressPaymentStatus.Incelemede);
        await paySvc.ChangeStatusAsync(pp.Id, ProgressPaymentStatus.Onaylandi);

        // Onaylı hakediş değiştirilemez ve silinemez
        var lockUpd = await Assert.ThrowsAsync<BusinessException>(() => paySvc.UpdatePaymentAsync(
            new UpdateProgressPaymentDto(pp.Id, "Ekim 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(contract.Items[0].Id, 60m) })));
        Assert.Equal("PAYMENT_LOCKED", lockUpd.ErrorCode);

        var lockDel = await Assert.ThrowsAsync<BusinessException>(() => paySvc.DeletePaymentAsync(pp.Id));
        Assert.Equal("PAYMENT_LOCKED", lockDel.ErrorCode);
    }

    [Fact]
    public async Task DeductionRules_AndEndToEndNetCalculation_MatchesManualMath()
    {
        var (subSvc, contractSvc, paySvc, _, _, projectId) = CreateSut();
        var sub = await subSvc.CreateSubcontractorAsync(new CreateSubcontractorDto(
            "Taşeron C", "Yetkili", "05321112233", null, null, ValidVkn1, "Mekanik", null));
        var contract = await contractSvc.CreateContractAsync(new CreateContractDto(
            projectId, sub.Id, "SZL-04", "Mekanik", DateTime.Today, DateTime.Today.AddMonths(3), ContractStatus.Yururlukte, 5m,
            new[] { new CreateContractItemDto("POZ-1", "Boru", "m", 200m, 1000m) }));

        // Brüt: 100 * 1000 = 100.000 TL
        // Teminat (%5): 5.000 TL
        // Avans Mahsubu: 10.000 TL
        // Damga Vergisi (0.00948): 948 TL
        // Stopaj (%3): 3.000 TL
        // Toplam Kesinti: 18.948 TL
        // KDV (%20): 20.000 TL
        // Net Ödenecek: 100.000 - 18.948 + 20.000 = 101.052 TL
        var pp = await paySvc.CreatePaymentAsync(new CreateProgressPaymentDto(
            contract.Id, "Kasım 2026", 10_000m, 3m, 20m, new[] { new CreateProgressPaymentItemDto(contract.Items[0].Id, 100m) }));

        Assert.Equal(100_000m, pp.GrossAmount);
        Assert.Equal(18_948m, pp.TotalDeductions);
        Assert.Equal(20_000m, pp.VatAmount);
        Assert.Equal(101_052m, pp.NetAmount);
    }

    [Fact]
    public async Task ProgressPaymentService_AuthorizationRules_Enforced()
    {
        var (subSvc, contractSvc, _, context, session, projectId) = CreateSut(RoleType.Admin);
        var sub = await subSvc.CreateSubcontractorAsync(new CreateSubcontractorDto(
            "Taşeron D", "Yetkili", "05321112233", null, null, ValidVkn1, "Kalıp", null));
        var contract = await contractSvc.CreateContractAsync(new CreateContractDto(
            projectId, sub.Id, "SZL-05", "Kalıp", DateTime.Today, DateTime.Today.AddMonths(3), ContractStatus.Yururlukte, 5m,
            new[] { new CreateContractItemDto("POZ-1", "Kalıp", "m2", 100m, 100m) }));

        // Şantiye Şefi taslak oluşturup incelemeye gönderebilir ama onaylayamaz
        session.SetUser(new UserDto(2, "sefi", "Şef", "s@local", 3, "Şantiye Şefi", RoleType.SantiyeSefi, true));
        var paySvc = new ProgressPaymentService(new UnitOfWork(context), session, new AuthorizationService());

        var pp = await paySvc.CreatePaymentAsync(new CreateProgressPaymentDto(
            contract.Id, "Aralık 2026", 0m, 0m, 20m, new[] { new CreateProgressPaymentItemDto(contract.Items[0].Id, 20m) }));
        await paySvc.ChangeStatusAsync(pp.Id, ProgressPaymentStatus.Incelemede);

        var approveEx = await Assert.ThrowsAsync<BusinessException>(() => paySvc.ChangeStatusAsync(pp.Id, ProgressPaymentStatus.Onaylandi));
        Assert.Equal("AUTH_FORBIDDEN", approveEx.ErrorCode);
    }

    [Fact]
    public async Task DataSeeder_SeedsSubcontractorsContractsAndPaymentsIdempotently()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        using var context = new AppDbContext(options);
        await DataSeeder.SeedAsync(context);

        int subCount = await context.Subcontractors.CountAsync();
        int contractCount = await context.Contracts.CountAsync();
        int paymentCount = await context.ProgressPayments.CountAsync();

        Assert.True(subCount >= 3, $"Beklenen taşeron >= 3, bulunan: {subCount}");
        Assert.True(contractCount >= 3, $"Beklenen sözleşme >= 3, bulunan: {contractCount}");
        Assert.True(paymentCount >= 9, $"Beklenen hakediş >= 9, bulunan: {paymentCount}");

        // İkinci kez çalıştırıldığında çoğalmamalı
        await DataSeeder.SeedAsync(context);
        Assert.Equal(subCount, await context.Subcontractors.CountAsync());
        Assert.Equal(contractCount, await context.Contracts.CountAsync());
        Assert.Equal(paymentCount, await context.ProgressPayments.CountAsync());
    }
}
