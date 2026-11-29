using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye bütçe kalemi / maliyet merkezi.
/// </summary>
public class BudgetItem : BaseEntity
{
    /// <summary>
    /// Ait olduğu proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Bütçe kodu (örn: BGT-BETON, BGT-DEMIR).
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Bütçe kalemi adı / başlığı.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Planlanan / tahsis edilen bütçe tutarı (TL).
    /// </summary>
    public decimal PlannedAmount { get; set; }

    /// <summary>
    /// İlgili harcama kategorisi.
    /// </summary>
    public ExpenseCategory Category { get; set; } = ExpenseCategory.GenelGider;

    /// <summary>
    /// Kaleme ait gerçekleşen harcamalar.
    /// </summary>
    public virtual ICollection<Expense> Expenses { get; set; } = new List<Expense>();
}

/// <summary>
/// Şantiye gerçekleşen gider / masraf kaydı.
/// </summary>
public class Expense : BaseEntity
{
    /// <summary>
    /// İlgili proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Varsa ilgili bütçe kalemi ID (Opsiyonel).
    /// </summary>
    public int? BudgetItemId { get; set; }
    public virtual BudgetItem? BudgetItem { get; set; }

    /// <summary>
    /// Harcama kategorisi.
    /// </summary>
    public ExpenseCategory Category { get; set; }

    /// <summary>
    /// Harcama tutarı (TL).
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Harcama tarihi.
    /// </summary>
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Fatura, fiş veya dekont numarası.
    /// </summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>
    /// Harcama açıklaması.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Ödemenin yapıldığı kişi/firma.
    /// </summary>
    public string? Payee { get; set; }
}
