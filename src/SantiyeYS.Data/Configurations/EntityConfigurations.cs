using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SantiyeYS.Core.Entities;

namespace SantiyeYS.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Username).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PasswordHash).IsRequired();
        builder.Property(x => x.PasswordSalt).IsRequired();

        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasIndex(x => x.Email).IsUnique();

        builder.HasOne(x => x.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(250);

        builder.HasIndex(x => x.Name).IsUnique();
    }
}

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ProjectCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300).IsRequired();
        builder.Property(x => x.City).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Budget).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasIndex(x => x.ProjectCode).IsUnique();
        builder.HasIndex(x => x.Name).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne(x => x.ProjectManager)
            .WithMany()
            .HasForeignKey(x => x.ProjectManagerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Tasks)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AssignedEmployee)
            .WithMany()
            .HasForeignKey(x => x.AssignedEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Parent)
            .WithMany(t => t.SubTasks)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Predecessor)
            .WithMany(t => t.Successors)
            .HasForeignKey(x => x.PredecessorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IdentityNumber).HasMaxLength(11).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(100);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Title).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DailyWage).HasPrecision(18, 2);
        builder.Property(x => x.Team).HasMaxLength(100);

        builder.HasIndex(x => x.IdentityNumber).IsUnique();

        builder.HasOne(x => x.Subcontractor)
            .WithMany(s => s.Employees)
            .HasForeignKey(x => x.SubcontractorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Project)
            .WithMany()
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OvertimeHours).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(250);

        builder.HasIndex(x => new { x.EmployeeId, x.Date }).IsUnique();

        builder.HasOne(x => x.Employee)
            .WithMany(e => e.Attendances)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Attendances)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AdvanceConfiguration : IEntityTypeConfiguration<Advance>
{
    public void Configure(EntityTypeBuilder<Advance> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasOne(x => x.Employee)
            .WithMany(e => e.Advances)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SubcontractorConfiguration : IEntityTypeConfiguration<Subcontractor>
{
    public void Configure(EntityTypeBuilder<Subcontractor> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CompanyName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ContactPerson).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(100);
        builder.Property(x => x.TaxNumber).HasMaxLength(20);
        builder.Property(x => x.TaxOffice).HasMaxLength(50);
        builder.Property(x => x.TradeCategory).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300);
    }
}

public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ContractNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.RetentionRate).HasPrecision(18, 2);

        builder.HasIndex(x => x.ContractNumber).IsUnique();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Contracts)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Subcontractor)
            .WithMany(s => s.Contracts)
            .HasForeignKey(x => x.SubcontractorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProgressPaymentConfiguration : IEntityTypeConfiguration<ProgressPayment>
{
    public void Configure(EntityTypeBuilder<ProgressPayment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Period).HasMaxLength(50).IsRequired();
        builder.Property(x => x.GrossAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalDeductions).HasPrecision(18, 2);
        builder.Property(x => x.NetAmount).HasPrecision(18, 2);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.ProgressPayments)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Subcontractor)
            .WithMany(s => s.ProgressPayments)
            .HasForeignKey(x => x.SubcontractorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Contract)
            .WithMany(c => c.ProgressPayments)
            .HasForeignKey(x => x.ContractId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProgressPaymentItemConfiguration : IEntityTypeConfiguration<ProgressPaymentItem>
{
    public void Configure(EntityTypeBuilder<ProgressPaymentItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2);

        builder.HasOne(x => x.ProgressPayment)
            .WithMany(p => p.Items)
            .HasForeignKey(x => x.ProgressPaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ContractItem)
            .WithMany()
            .HasForeignKey(x => x.ContractItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ContractItemConfiguration : IEntityTypeConfiguration<ContractItem>
{
    public void Configure(EntityTypeBuilder<ContractItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PozNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2);

        builder.HasOne(x => x.Contract)
            .WithMany(c => c.Items)
            .HasForeignKey(x => x.ContractId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MinimumStockLevel).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(300);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(250).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Warehouses)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ManagerEmployee)
            .WithMany()
            .HasForeignKey(x => x.ManagerEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.DocumentNumber).HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(300);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.StockMovements)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
            .WithMany(w => w.SourceStockMovements)
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DestinationWarehouse)
            .WithMany(w => w.DestinationStockMovements)
            .HasForeignKey(x => x.DestinationWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Material)
            .WithMany(m => m.StockMovements)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.HasIndex(x => x.RequestNumber).IsUnique();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.PurchaseRequests)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RequestedByUser)
            .WithMany()
            .HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.DeliveryAddress).HasMaxLength(300);

        builder.HasIndex(x => x.OrderNumber).IsUnique();

        builder.HasOne(x => x.PurchaseRequest)
            .WithMany()
            .HasForeignKey(x => x.PurchaseRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier)
            .WithMany(s => s.PurchaseOrders)
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SerialOrPlateNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Make).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Model).HasMaxLength(50).IsRequired();
        builder.Property(x => x.EquipmentType).HasMaxLength(50).IsRequired();
        builder.Property(x => x.HourlyRate).HasPrecision(18, 2);

        builder.HasIndex(x => x.SerialOrPlateNumber).IsUnique();
    }
}

public class EquipmentAssignmentConfiguration : IEntityTypeConfiguration<EquipmentAssignment>
{
    public void Configure(EntityTypeBuilder<EquipmentAssignment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AssignmentPurpose).HasMaxLength(250);

        builder.HasOne(x => x.Equipment)
            .WithMany(e => e.Assignments)
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.EquipmentAssignments)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.OperatorEmployee)
            .WithMany(e => e.EquipmentAssignments)
            .HasForeignKey(x => x.OperatorEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class EquipmentMaintenanceConfiguration : IEntityTypeConfiguration<EquipmentMaintenance>
{
    public void Configure(EntityTypeBuilder<EquipmentMaintenance> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MaintenanceType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Cost).HasPrecision(18, 2);
        builder.Property(x => x.ServiceProvider).HasMaxLength(150);

        builder.HasOne(x => x.Equipment)
            .WithMany(e => e.Maintenances)
            .HasForeignKey(x => x.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class BudgetItemConfiguration : IEntityTypeConfiguration<BudgetItem>
{
    public void Configure(EntityTypeBuilder<BudgetItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PlannedAmount).HasPrecision(18, 2);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.BudgetItems)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Payee).HasMaxLength(150);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Expenses)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BudgetItem)
            .WithMany(b => b.Expenses)
            .HasForeignKey(x => x.BudgetItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SafetyIncidentConfiguration : IEntityTypeConfiguration<SafetyIncident>
{
    public void Configure(EntityTypeBuilder<SafetyIncident> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Location).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.PreventiveActions).HasMaxLength(1000);
        builder.Property(x => x.ReportedBy).HasMaxLength(100).IsRequired();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.SafetyIncidents)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.InjuredEmployee)
            .WithMany()
            .HasForeignKey(x => x.InjuredEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SafetyTrainingConfiguration : IEntityTypeConfiguration<SafetyTraining>
{
    public void Configure(EntityTypeBuilder<SafetyTraining> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.TrainerName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DurationHours).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(500);
    }
}

public class SafetyTrainingAttendeeConfiguration : IEntityTypeConfiguration<SafetyTrainingAttendee>
{
    public void Configure(EntityTypeBuilder<SafetyTrainingAttendee> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CertificateNumber).HasMaxLength(50);

        builder.HasOne(x => x.SafetyTraining)
            .WithMany(t => t.Attendees)
            .HasForeignKey(x => x.SafetyTrainingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Employee)
            .WithMany(e => e.SafetyTrainings)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PpeIssueConfiguration : IEntityTypeConfiguration<PpeIssue>
{
    public void Configure(EntityTypeBuilder<PpeIssue> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PpeType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(50).IsRequired();

        builder.HasOne(x => x.Employee)
            .WithMany(e => e.PpeIssues)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class QualityInspectionConfiguration : IEntityTypeConfiguration<QualityInspection>
{
    public void Configure(EntityTypeBuilder<QualityInspection> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InspectorName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.QualityInspections)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PunchItemConfiguration : IEntityTypeConfiguration<PunchItem>
{
    public void Configure(EntityTypeBuilder<PunchItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ResponsibleParty).HasMaxLength(150);

        builder.HasOne(x => x.QualityInspection)
            .WithMany(q => q.PunchItems)
            .HasForeignKey(x => x.QualityInspectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class DailyReportConfiguration : IEntityTypeConfiguration<DailyReport>
{
    public void Configure(EntityTypeBuilder<DailyReport> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.WeatherCondition).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Temperature).HasPrecision(18, 2);
        builder.Property(x => x.WorkDoneSummary).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.IssuesAndBlockers).HasMaxLength(2000);
        builder.Property(x => x.SafetyNotes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.ProjectId, x.ReportDate }).IsUnique();

        builder.HasOne(x => x.Project)
            .WithMany(p => p.DailyReports)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PreparedByUser)
            .WithMany()
            .HasForeignKey(x => x.PreparedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class DailyReportPhotoConfiguration : IEntityTypeConfiguration<DailyReportPhoto>
{
    public void Configure(EntityTypeBuilder<DailyReportPhoto> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Caption).HasMaxLength(250);

        builder.HasOne(x => x.DailyReport)
            .WithMany(d => d.Photos)
            .HasForeignKey(x => x.DailyReportId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
