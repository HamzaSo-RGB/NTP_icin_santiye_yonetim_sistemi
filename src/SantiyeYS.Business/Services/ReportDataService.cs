using System.Globalization;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Hakediş, stok ve sözleşme raporu verisi sağlayan sözleşme.
/// </summary>
public interface IReportDataService
{
    /// <summary>Şantiye için belirtilen raporu oluşturur.</summary>
    Task<ReportDocumentDto> GetReportAsync(ReportKind kind, int projectId, CancellationToken cancellationToken = default);
}

/// <summary>Desteklenen rapor türleri.</summary>
public enum ReportKind
{
    ProgressPaymentSummary,
    StockStatus,
    ContractSummary
}

/// <summary>
/// Rapor verilerini Business katmanındaki domain ve servislerden hazırlar.
/// </summary>
public sealed class ReportDataService : IReportDataService
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStockService _stockService;

    public ReportDataService(IUnitOfWork unitOfWork, IStockService stockService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
    }

    /// <inheritdoc />
    public async Task<ReportDocumentDto> GetReportAsync(ReportKind kind, int projectId, CancellationToken cancellationToken = default)
    {
        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(projectId, cancellationToken)
            ?? throw new BusinessException("Rapor için seçilen şantiye bulunamadı.", "REPORT_PROJECT_NOT_FOUND");
        return kind switch
        {
            ReportKind.ProgressPaymentSummary => await BuildProgressPaymentReportAsync(project.Id, project.Name, cancellationToken),
            ReportKind.StockStatus => await BuildStockReportAsync(project.Id, project.Name, cancellationToken),
            ReportKind.ContractSummary => await BuildContractReportAsync(project.Id, project.Name, cancellationToken),
            _ => throw new BusinessException("Desteklenmeyen rapor türü seçildi.", "REPORT_KIND_INVALID")
        };
    }

    private async Task<ReportDocumentDto> BuildProgressPaymentReportAsync(int projectId, string projectName, CancellationToken cancellationToken)
    {
        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            payment => payment.ProjectId == projectId,
            query => query.OrderByDescending(payment => payment.CreatedAt),
            cancellationToken,
            payment => payment.Contract,
            payment => payment.Subcontractor);
        var rows = payments.Select(payment => (IReadOnlyList<string>)[
            payment.Period,
            payment.Contract.ContractNumber,
            payment.Subcontractor.CompanyName,
            payment.Status.ToString(),
            Money(payment.GrossAmount),
            Money(payment.TotalDeductions),
            Money(payment.NetAmount)]).ToList();
        return CreateDocument($"Hakediş Özeti - {projectName}", ["Dönem", "Sözleşme No", "Taşeron", "Durum", "Brüt (TL)", "Kesinti (TL)", "Net (TL)"], rows);
    }

    private async Task<ReportDocumentDto> BuildStockReportAsync(int projectId, string projectName, CancellationToken cancellationToken)
    {
        var balances = await _stockService.GetStockBalancesAsync(projectId, cancellationToken);
        var rows = balances.Select(balance => (IReadOnlyList<string>)[
            balance.MaterialCode,
            balance.MaterialName,
            balance.WarehouseName,
            balance.Unit.ToString(),
            balance.CurrentStock.ToString("N2", TurkishCulture),
            balance.MinimumStockLevel.ToString("N2", TurkishCulture),
            balance.CurrentStock < balance.MinimumStockLevel ? "Kritik" : "Normal"]).ToList();
        return CreateDocument($"Stok Durumu - {projectName}", ["Malzeme Kodu", "Malzeme", "Depo", "Birim", "Mevcut", "Minimum", "Durum"], rows);
    }

    private async Task<ReportDocumentDto> BuildContractReportAsync(int projectId, string projectName, CancellationToken cancellationToken)
    {
        var contracts = await _unitOfWork.Repository<Contract>().GetAsync(
            contract => contract.ProjectId == projectId,
            query => query.OrderBy(contract => contract.ContractNumber),
            cancellationToken,
            contract => contract.Subcontractor);
        var rows = contracts.Select(contract => (IReadOnlyList<string>)[
            contract.ContractNumber,
            contract.Title,
            contract.Subcontractor.CompanyName,
            contract.Status.ToString(),
            contract.StartDate.ToString("dd.MM.yyyy", TurkishCulture),
            contract.EndDate.ToString("dd.MM.yyyy", TurkishCulture),
            Money(contract.TotalAmount)]).ToList();
        return CreateDocument($"Sözleşme Özeti - {projectName}", ["Sözleşme No", "İş Tanımı", "Taşeron", "Durum", "Başlangıç", "Bitiş", "Toplam Bedel (TL)"], rows);
    }

    private static ReportDocumentDto CreateDocument(string title, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows) => new(title, DateTime.Now, columns, rows);
    private static string Money(decimal amount) => amount.ToString("N2", TurkishCulture);
}
