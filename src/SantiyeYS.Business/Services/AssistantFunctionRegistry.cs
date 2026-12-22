using System.Text.Json;
using System.Text.RegularExpressions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>Asistan fonksiyonlarının güvenli, tipli sonuç DTO'su.</summary>
public sealed record AssistantQueryResult<TRow>(string Summary, IReadOnlyList<TRow> Rows);

/// <summary>Asistan sorgularında kullanılan, hassas alan içermeyen ortak satır DTO'su.</summary>
public sealed record AssistantResultRow(
    string? Name = null,
    string? Detail = null,
    int? Count = null,
    decimal? Amount = null,
    decimal? Percent = null,
    DateTime? Date = null,
    decimal? Quantity = null,
    decimal? SecondaryAmount = null);

/// <summary>AI sorgu parametreleri ve salt okunur veri fonksiyonları için kategori registry'si.</summary>
public sealed class AssistantFunctionRegistry : IAssistantFunctionRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly Regex PhoneRegex = new(@"(?<!\d)(?:\+?90|0)?5\d{9}(?!\d)", RegexOptions.CultureInvariant);
    private static readonly Regex IdentityRegex = new(@"(?<!\d)\d{11}(?!\d)", RegexOptions.CultureInvariant);
    private static readonly Regex IbanRegex = new(@"\bTR\s?\d{2}(?:\s?\d{4}){5}\s?\d{2}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex AddressRegex = new(@"\b(?:adres|konum)\s*[:=]\s*[^;\r\n]+|\b(?:[\p{L}.-]+\s+){0,3}(?:mahallesi|mah\.?|sokağı|sokak|sok\.?|caddesi|cadde|cad\.?)\b[^;\r\n,]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private readonly Dictionary<string, IAssistantFunction> _functions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPayrollService _payrollService;

    /// <summary>Kategori bazlı, yalnızca tanımlı fonksiyonları içeren registry'yi oluşturur.</summary>
    public AssistantFunctionRegistry(IUnitOfWork unitOfWork, IPayrollService payrollService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _payrollService = payrollService ?? throw new ArgumentNullException(nameof(payrollService));
        Categories = new[]
        {
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.Personnel, "Personel", "Personel sayısı, puantaj durumu ve hareketleri.", new[] { "Aktif personel sayısı ve unvan dağılımı nedir?", "Bugün kimler izinli veya raporlu?" }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.AttendanceAndPayroll, "Puantaj ve maaş", "Aylık ücret, avans, fazla mesai ve devamsızlık özetleri.", new[] { "Bu ayın brüt ve net hakediş toplamı nedir?", "Bu ay en çok fazla mesai yapanlar kimler?" }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.Tasks, "Görevler", "İş programı, ilerleme ve gecikmiş görevler.", new[] { "Görev ilerleme özeti nedir?", "En kritik gecikmiş görevler hangileri?" }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.Stock, "Stok", "Depo bakiyeleri, kritik stoklar ve stok hareketleri.", new[] { "Kritik seviyedeki malzemeler hangileri?", "Son stok transferlerini göster." }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.Procurement, "Satın alma", "Talepler, siparişler ve tedarikçi toplamları.", new[] { "Onay bekleyen satın alma talepleri neler?", "Açık ve kısmen teslim siparişleri listele." }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.Subcontractors, "Taşeron ve sözleşme", "Sözleşme bedelleri ve taşeron hakedişleri.", new[] { "Sözleşme listesi ve bedelleri nedir?", "Onay bekleyen hakedişleri göster." }),
            new AssistantFunctionCategoryInfo(AssistantFunctionCategory.SiteAndReports, "Şantiye ve rapor", "Şantiye karşılaştırması, günlük raporlar ve hava etkisi.", new[] { "Son günlük raporların özeti nedir?", "Bu ay kaç yağışlı gün oldu?" })
        };
        _functions = BuildFunctions();
    }

    /// <inheritdoc />
    public IReadOnlyList<AssistantFunctionCategoryInfo> Categories { get; }

    /// <inheritdoc />
    public IReadOnlyList<AssistantFunctionDescriptor> GetFunctions(IReadOnlyCollection<AssistantFunctionCategory> categories)
    {
        ArgumentNullException.ThrowIfNull(categories);
        return _functions.Values
            .Where(function => categories.Contains(function.Category))
            .Select(function => new AssistantFunctionDescriptor(function.Name, function.Category, function.Description, function.ParametersSchema))
            .ToList();
    }

    /// <inheritdoc />
    public Task<object> ExecuteAsync(string functionName, int projectId, JsonElement parameters, CancellationToken cancellationToken = default)
    {
        if (projectId <= 0) throw new AssistantFunctionValidationException("Geçerli bir aktif şantiye seçilmelidir.");
        if (!_functions.TryGetValue(functionName, out var function))
            throw new AssistantFunctionValidationException("İstenen sorgu izin verilen fonksiyonlar arasında bulunamadı.");
        return function.ExecuteAsync(projectId, parameters, cancellationToken);
    }

    private Dictionary<string, IAssistantFunction> BuildFunctions()
    {
        var functions = new List<IAssistantFunction>();
        void Add<TParameters>(string name, AssistantFunctionCategory category, string description, string schema,
            Func<int, TParameters, CancellationToken, Task<AssistantQueryResult<AssistantResultRow>>> query)
            where TParameters : class, new() => functions.Add(new RegisteredFunction<TParameters>(name, category, description, schema, query));

        Add<EmptyParameters>("personnel.active_summary", AssistantFunctionCategory.Personnel, "Aktif personel sayısını ve unvan dağılımını özetler.", "{}", async (projectId, _, ct) =>
        {
            var people = await _unitOfWork.Repository<Employee>().GetAsync(e => e.ProjectId == projectId && e.IsActive && !e.TerminationDate.HasValue, ct);
            var rows = people.GroupBy(e => e.Title).OrderByDescending(g => g.Count()).Take(50)
                .Select(g => new AssistantResultRow(g.Key, Count: g.Count())).ToList();
            return Result($"Aktif personel toplamı: {people.Count}; unvan sayısı: {rows.Count}.", rows);
        });

        Add<DateParameters>("personnel.daily_attendance", AssistantFunctionCategory.Personnel, "Belirli günün puantaj durumlarını kişi adlarıyla özetler.", "{date?: string (yyyy-MM-dd)}", async (projectId, p, ct) =>
        {
            DateTime date = ValidateDate(p.Date ?? DateTime.Today, "Tarih");
            var records = await _unitOfWork.Repository<Attendance>().GetAsync(a => a.ProjectId == projectId && a.Date == date,
                q => q.OrderBy(a => a.Employee.FirstName).ThenBy(a => a.Employee.LastName), ct, a => a.Employee);
            var rows = records.Take(50).Select(a => new AssistantResultRow(a.Employee.FullName,
                $"{a.Employee.Title}; durum: {AttendanceName(a.Status)}", Date: a.Date, Quantity: a.OvertimeHours)).ToList();
            string summary = string.Join(", ", records.GroupBy(a => AttendanceName(a.Status)).Select(g => $"{g.Key}: {g.Count()}"));
            return Result($"{date:dd.MM.yyyy} puantajı — {summary}.", rows);
        });

        Add<DateRangeParameters>("personnel.leave_and_sick_list", AssistantFunctionCategory.Personnel, "Tarih aralığındaki izinli, mazeretli ve raporlu personeli listeler.", "{startDate: string, endDate: string}", async (projectId, p, ct) =>
        {
            var (start, end) = ValidateDateRange(p.StartDate, p.EndDate);
            var records = await _unitOfWork.Repository<Attendance>().GetAsync(a => a.ProjectId == projectId && a.Date >= start && a.Date <= end &&
                (a.Status == AttendanceStatus.Izinli || a.Status == AttendanceStatus.YillikIzin || a.Status == AttendanceStatus.Mazeretli || a.Status == AttendanceStatus.Raporlu),
                q => q.OrderBy(a => a.Date).ThenBy(a => a.Employee.FirstName), ct, a => a.Employee);
            var rows = records.Take(50).Select(a => new AssistantResultRow(a.Employee.FullName,
                $"{a.Employee.Title}; {AttendanceName(a.Status)}", Date: a.Date)).ToList();
            return Result($"{start:dd.MM.yyyy}–{end:dd.MM.yyyy} aralığında {records.Count} izin/rapor kaydı bulundu.", rows);
        });

        Add<MonthYearTitleParameters>("personnel.monthly_work_summary", AssistantFunctionCategory.Personnel, "Ay bazında personelin çalıştığı günleri ve fazla mesaisini özetler.", "{month?: integer 1-12, year?: integer 2000-2100, title?: string}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            string? title = ValidateOptionalText(p.Title, "Personel unvanı", 80);
            if (title != null && title.Length < 2) throw Invalid("Personel unvanı en az 2 karakter olmalıdır.");
            var employees = await _unitOfWork.Repository<Employee>().GetAsync(e => e.ProjectId == projectId &&
                (title == null || e.Title.Contains(title)), q => q.OrderBy(e => e.FirstName), ct);
            var ids = employees.Select(e => e.Id).ToHashSet();
            var (start, end) = MonthRange(year, month);
            var attendance = await _unitOfWork.Repository<Attendance>().GetAsync(a => a.ProjectId == projectId && ids.Contains(a.EmployeeId) && a.Date >= start && a.Date < end, ct);
            var rows = attendance.GroupBy(a => a.EmployeeId).Select(group =>
            {
                var employee = employees.First(e => e.Id == group.Key);
                decimal days = group.Sum(a => a.Status == AttendanceStatus.Geldi ? 1m : a.Status == AttendanceStatus.YarimGun ? 0.5m : 0m);
                return new AssistantResultRow(employee.FullName, employee.Title, Quantity: days, SecondaryAmount: group.Sum(a => a.OvertimeHours));
            }).OrderBy(r => r.Name).Take(50).ToList();
            return Result($"{month:D2}/{year} puantajında {rows.Count} personel satırı var; miktar çalışılan gün, ikincil tutar fazla mesai saatidir.", rows);
        });

        Add<DateRangeParameters>("personnel.employee_changes", AssistantFunctionCategory.Personnel, "Tarih aralığında işe başlayan ve işten ayrılan personeli listeler.", "{startDate: string, endDate: string}", async (projectId, p, ct) =>
        {
            var (start, end) = ValidateDateRange(p.StartDate, p.EndDate);
            var people = await _unitOfWork.Repository<Employee>().GetAsync(e => e.ProjectId == projectId &&
                (e.HireDate >= start && e.HireDate <= end || e.TerminationDate >= start && e.TerminationDate <= end), ct);
            var rows = people.SelectMany(e => new[]
                {
                    e.HireDate >= start && e.HireDate <= end ? new AssistantResultRow(e.FullName, $"{e.Title}; işe başladı", Date: e.HireDate) : null,
                    e.TerminationDate >= start && e.TerminationDate <= end ? new AssistantResultRow(e.FullName, $"{e.Title}; işten ayrıldı", Date: e.TerminationDate) : null
                })
                .Where(r => r != null).Select(r => r!).OrderBy(r => r.Date).Take(50).ToList();
            return Result($"Tarih aralığındaki personel hareketi: {rows.Count} kayıt.", rows);
        });

        Add<SubcontractorNameParameters>("personnel.subcontractor_count", AssistantFunctionCategory.Personnel, "Taşeron adına göre bağlı personel sayısını ve unvan dağılımını verir.", "{subcontractorName: string (2-80 karakter)}", async (projectId, p, ct) =>
        {
            string name = RequireText(p.SubcontractorName, "Taşeron adı", 80);
            var people = await _unitOfWork.Repository<Employee>().GetAsync(e => e.ProjectId == projectId && e.IsActive && !e.TerminationDate.HasValue && e.Subcontractor != null && e.Subcontractor.CompanyName.Contains(name), null, ct, e => e.Subcontractor!);
            var rows = people.GroupBy(e => e.Title).Select(g => new AssistantResultRow(g.Key, Count: g.Count())).Take(50).ToList();
            return Result($"'{name}' eşleşmesinde {people.Count} personel; {rows.Count} unvan grubu.", rows);
        });

        Add<MonthYearParameters>("payroll.monthly_totals", AssistantFunctionCategory.AttendanceAndPayroll, "Seçilen ayın brüt ve net personel hakediş toplamını verir.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var payroll = await _payrollService.CalculateMonthlyPayrollAsync(projectId, year, month, ct);
            var row = new AssistantResultRow($"{month:D2}/{year}", $"Personel adedi: {payroll.Count}", Count: payroll.Count,
                Amount: payroll.Sum(x => x.GrossPay), SecondaryAmount: payroll.Sum(x => x.NetPay));
            return Result($"Brüt toplam {row.Amount:N2} TL, net toplam {row.SecondaryAmount:N2} TL.", new[] { row });
        });

        Add<MonthYearParameters>("payroll.advance_totals", AssistantFunctionCategory.AttendanceAndPayroll, "Seçilen ayın kişi bazında onaylı ve ödenmiş avans toplamlarını listeler.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var employees = await _unitOfWork.Repository<Employee>().GetAsync(e => e.ProjectId == projectId, ct);
            var ids = employees.Select(e => e.Id).ToHashSet();
            var (start, end) = MonthRange(year, month);
            var advances = await _unitOfWork.Repository<Advance>().GetAsync(a => ids.Contains(a.EmployeeId) && a.RequestDate >= start && a.RequestDate < end &&
                (a.Status == AdvanceStatus.Onaylandi || a.Status == AdvanceStatus.Odendi), null, ct, a => a.Employee);
            var rows = advances.GroupBy(a => a.Employee.FullName).Select(g => new AssistantResultRow(g.Key, Count: g.Count(), Amount: g.Sum(a => a.Amount))).Take(50).ToList();
            return Result($"{month:D2}/{year} avans toplamı: {advances.Sum(a => a.Amount):N2} TL; {advances.Count} onaylı/ödenmiş kayıt.", rows);
        });

        Add<MonthYearParameters>("payroll.overtime_leaders", AssistantFunctionCategory.AttendanceAndPayroll, "Seçilen ay en fazla fazla mesai yapan personeli sıralar.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var (start, end) = MonthRange(year, month);
            var records = await _unitOfWork.Repository<Attendance>().GetAsync(a => a.ProjectId == projectId && a.Date >= start && a.Date < end && a.OvertimeHours > 0, null, ct, a => a.Employee);
            var rows = records.GroupBy(a => a.Employee.FullName).OrderByDescending(g => g.Sum(a => a.OvertimeHours)).Take(50)
                .Select(g => new AssistantResultRow(g.Key, "Fazla mesai saati", Count: g.Count(), Quantity: g.Sum(a => a.OvertimeHours))).ToList();
            return Result($"{month:D2}/{year} fazla mesai sıralamasında {rows.Count} personel var.", rows);
        });

        Add<MonthYearParameters>("payroll.absence_rate", AssistantFunctionCategory.AttendanceAndPayroll, "Şantiyenin seçilen aydaki devamsızlık oranını hesaplar.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var (start, end) = MonthRange(year, month);
            var records = await _unitOfWork.Repository<Attendance>().GetAsync(a => a.ProjectId == projectId && a.Date >= start && a.Date < end, ct);
            int absent = records.Count(a => a.Status == AttendanceStatus.Gelmedi);
            decimal rate = records.Count == 0 ? 0 : (decimal)absent / records.Count * 100m;
            return Result($"Devamsızlık {absent}/{records.Count} kayıt, oran %{rate:N1}.", new[] { new AssistantResultRow($"{month:D2}/{year}", "Gelmedi / puantaj kaydı", Count: absent, Percent: rate) });
        });

        Add<EmptyParameters>("tasks.progress_summary", AssistantFunctionCategory.Tasks, "Şantiyenin görev ilerleme yüzdesini özetler.", "{}", async (projectId, _, ct) =>
        {
            var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == projectId && t.ParentId == null, ct);
            decimal progress = tasks.Count == 0 ? 0 : tasks.Average(t => (decimal)t.ProgressPercentage);
            return Result($"Üst seviye {tasks.Count} görevin ortalama ilerlemesi %{progress:N1}.", new[] { new AssistantResultRow("Genel ilerleme", Count: tasks.Count, Percent: progress) });
        });

        Add<EmptyParameters>("tasks.overdue", AssistantFunctionCategory.Tasks, "Tamamlanmamış gecikmiş görevleri listeler.", "{}", async (projectId, _, ct) =>
        {
            var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == projectId && t.EndDate < DateTime.Today && t.ProgressPercentage < 100,
                q => q.OrderBy(t => t.EndDate), ct);
            var rows = tasks.Take(50).Select(t => new AssistantResultRow(t.Title, $"%{t.ProgressPercentage} tamamlandı", Count: (DateTime.Today - t.EndDate.Date).Days, Date: t.EndDate)).ToList();
            return Result($"Geciken tamamlanmamış görev sayısı: {tasks.Count}.", rows);
        });

        Add<EmptyParameters>("tasks.this_week", AssistantFunctionCategory.Tasks, "Bu hafta başlayan ve biten görevleri listeler.", "{}", async (projectId, _, ct) =>
        {
            DateTime today = DateTime.Today;
            DateTime start = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            DateTime end = start.AddDays(7);
            var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == projectId &&
                (t.StartDate >= start && t.StartDate < end || t.EndDate >= start && t.EndDate < end), q => q.OrderBy(t => t.StartDate), ct);
            var rows = tasks.Take(50).Select(t => new AssistantResultRow(t.Title,
                $"{(t.StartDate >= start && t.StartDate < end ? "başladı" : "bitti")}; ilerleme %{t.ProgressPercentage}", Date: t.StartDate >= start && t.StartDate < end ? t.StartDate : t.EndDate)).ToList();
            return Result($"Bu hafta {tasks.Count(t => t.StartDate >= start && t.StartDate < end)} görev başlıyor ve {tasks.Count(t => t.EndDate >= start && t.EndDate < end)} görev bitiyor.", rows);
        });

        Add<NameParameters>("tasks.by_name", AssistantFunctionCategory.Tasks, "Adı verilen görevin durumunu ve ilerlemesini döner.", "{name: string (2-120 karakter)}", async (projectId, p, ct) =>
        {
            string name = RequireText(p.Name, "Görev adı", 120);
            var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == projectId && t.Title.Contains(name), q => q.OrderBy(t => t.StartDate), ct);
            var rows = tasks.Take(50).Select(t => new AssistantResultRow(t.Title, $"Durum: {t.Status}; ilerleme %{t.ProgressPercentage}", Percent: t.ProgressPercentage, Date: t.EndDate)).ToList();
            return Result($"'{name}' için {tasks.Count} eşleşen görev bulundu.", rows);
        });

        Add<EmptyParameters>("tasks.critical_delays", AssistantFunctionCategory.Tasks, "En kritik gecikmiş beş görevi gecikme süresine göre sıralar.", "{}", async (projectId, _, ct) =>
        {
            var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == projectId && t.EndDate < DateTime.Today && t.ProgressPercentage < 100, ct);
            var rows = tasks.OrderByDescending(t => (DateTime.Today - t.EndDate.Date).Days).Take(5)
                .Select(t => new AssistantResultRow(t.Title, $"İlerleme %{t.ProgressPercentage}", Count: (DateTime.Today - t.EndDate.Date).Days, Date: t.EndDate)).ToList();
            return Result($"En kritik gecikmiş görev sayısı: {rows.Count} (en fazla 5 satır).", rows);
        });

        Add<EmptyParameters>("stock.critical_materials", AssistantFunctionCategory.Stock, "Minimum seviyenin altındaki malzemeleri depo bazında listeler.", "{}", async (projectId, _, ct) =>
        {
            var balances = await GetStockBalancesAsync(projectId, ct);
            var critical = balances.Where(x => x.Balance < x.Material.MinimumStockLevel).ToList();
            var rows = critical.Take(50).Select(x => new AssistantResultRow(x.Material.Name, $"Depo: {x.Warehouse.Name}; minimum {x.Material.MinimumStockLevel:N2} {x.Material.Unit}", Quantity: x.Balance)).ToList();
            return Result($"Kritik seviyenin altında {critical.Count} malzeme/depo kaydı var.", rows);
        });

        Add<MaterialNameParameters>("stock.material_by_warehouse", AssistantFunctionCategory.Stock, "Belirli malzemenin şantiye depolarındaki stok miktarını verir.", "{materialName: string (2-80 karakter)}", async (projectId, p, ct) =>
        {
            string name = RequireText(p.MaterialName, "Malzeme adı", 80);
            var balances = await GetStockBalancesAsync(projectId, ct);
            var matching = balances.Where(x => x.Material.Name.Contains(name, StringComparison.OrdinalIgnoreCase)).Take(50).ToList();
            var rows = matching.Select(x => new AssistantResultRow(x.Material.Name, $"Depo: {x.Warehouse.Name}; birim: {x.Material.Unit}", Quantity: x.Balance)).ToList();
            return Result($"'{name}' için {matching.Count} depo bakiyesi bulundu.", rows);
        });

        Add<EmptyParameters>("stock.warehouse_value", AssistantFunctionCategory.Stock, "Depo bazında mevcut stokların yaklaşık değerini hesaplar.", "{}", async (projectId, _, ct) =>
        {
            var balances = await GetStockBalancesAsync(projectId, ct);
            var rows = balances.GroupBy(x => x.Warehouse.Name).OrderBy(g => g.Key).Take(50)
                .Select(g => new AssistantResultRow(g.Key, "Tahmini stok değeri", Count: g.Count(), Amount: g.Sum(x => x.Balance * x.Material.UnitPrice))).ToList();
            return Result($"{rows.Count} depo için mevcut miktar × malzeme birim fiyatıyla yaklaşık stok değeri hesaplandı.", rows);
        });

        Add<EmptyParameters>("stock.recent_movements", AssistantFunctionCategory.Stock, "Son stok hareketlerini belge ve adres alanları olmadan listeler.", "{}", async (projectId, _, ct) =>
        {
            var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(m => m.ProjectId == projectId,
                q => q.OrderByDescending(m => m.MovementDate), ct, m => m.Material, m => m.Warehouse, m => m.DestinationWarehouse!);
            var rows = movements.Take(50).Select(m => new AssistantResultRow(m.Material.Name,
                $"{m.MovementType}; {m.Quantity:N2}; {m.Warehouse.Name}" + (m.DestinationWarehouse == null ? string.Empty : $" → {m.DestinationWarehouse.Name}"),
                Amount: m.TotalAmount, Date: m.MovementDate)).ToList();
            return Result($"Son {rows.Count} stok hareketi listelendi.", rows);
        });

        Add<MonthYearParameters>("stock.top_consumption", AssistantFunctionCategory.Stock, "Seçilen ay en fazla tüketilen malzemeleri miktara göre listeler.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var (start, end) = MonthRange(year, month);
            var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(m => m.ProjectId == projectId && m.MovementType == StockMovementType.Cikis && m.MovementDate >= start && m.MovementDate < end, null, ct, m => m.Material);
            var rows = movements.GroupBy(m => m.Material.Name).OrderByDescending(g => g.Sum(m => m.Quantity)).Take(50)
                .Select(g => new AssistantResultRow(g.Key, "Tüketilen miktar", Count: g.Count(), Quantity: g.Sum(m => m.Quantity))).ToList();
            return Result($"{month:D2}/{year} tüketiminde {rows.Count} malzeme listelendi.", rows);
        });

        Add<EmptyParameters>("stock.transfer_history", AssistantFunctionCategory.Stock, "Şantiyedeki depolar arası transfer geçmişini listeler.", "{}", async (projectId, _, ct) =>
        {
            var moves = await _unitOfWork.Repository<StockMovement>().GetAsync(m => m.ProjectId == projectId && m.MovementType == StockMovementType.Transfer,
                q => q.OrderByDescending(m => m.MovementDate), ct, m => m.Material, m => m.Warehouse, m => m.DestinationWarehouse!);
            var rows = moves.Take(50).Select(m => new AssistantResultRow(m.Material.Name,
                $"{m.Warehouse.Name} → {m.DestinationWarehouse?.Name ?? "hedef depo belirtilmemiş"}; {m.Quantity:N2}", Amount: m.TotalAmount, Date: m.MovementDate)).ToList();
            return Result($"{moves.Count} transfer kaydı bulundu.", rows);
        });

        Add<EmptyParameters>("procurement.pending_requests", AssistantFunctionCategory.Procurement, "Onay bekleyen satın alma taleplerini ve kalem sayılarını listeler.", "{}", async (projectId, _, ct) =>
        {
            var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(r => r.ProjectId == projectId && r.Status == PurchaseRequestStatus.Beklemede,
                q => q.OrderBy(r => r.RequestDate), ct, r => r.Items);
            var rows = requests.Take(50).Select(r => new AssistantResultRow(r.RequestNumber, $"Kalem sayısı: {r.Items.Count}; durum: {r.Status}", Count: r.Items.Count, Date: r.RequestDate)).ToList();
            return Result($"Onay bekleyen talep sayısı: {requests.Count}.", rows);
        });

        Add<EmptyParameters>("procurement.approved_not_ordered", AssistantFunctionCategory.Procurement, "Onaylı ancak henüz siparişe dönüşmemiş talepleri alışveriş listesi olarak verir.", "{}", async (projectId, _, ct) =>
        {
            var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(r => r.ProjectId == projectId && r.Status == PurchaseRequestStatus.Onaylandi, null, ct, r => r.Items);
            var ids = requests.Select(r => r.Id).ToHashSet();
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAsync(o => o.PurchaseRequestId.HasValue && ids.Contains(o.PurchaseRequestId.Value), ct);
            var ordered = orders.Select(o => o.PurchaseRequestId!.Value).ToHashSet();
            var pending = requests.Where(r => !ordered.Contains(r.Id)).ToList();
            var materialIds = pending.SelectMany(r => r.Items).Select(i => i.MaterialId).ToHashSet();
            var materials = await _unitOfWork.Repository<Material>().GetAsync(m => materialIds.Contains(m.Id), ct);
            var materialNames = materials.ToDictionary(m => m.Id, m => m.Name);
            var rows = pending.SelectMany(r => r.Items.Select(i => new AssistantResultRow(
                materialNames.TryGetValue(i.MaterialId, out var materialName) ? materialName : $"Malzeme kartı #{i.MaterialId} (erişilemiyor)",
                $"Talep {r.RequestNumber}; miktar {i.RequestedQuantity:N2} {i.Unit}", Count: 1, Date: r.RequestDate))).Take(50).ToList();
            return Result($"Siparişe dönüşmemiş onaylı talep sayısı: {pending.Count}; alışveriş listesi satırı: {rows.Count}.", rows.Take(50).ToList());
        });

        Add<EmptyParameters>("procurement.open_orders", AssistantFunctionCategory.Procurement, "Açık veya kısmen teslim edilmiş siparişleri durum ve tutarıyla listeler.", "{}", async (projectId, _, ct) =>
        {
            var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(r => r.ProjectId == projectId, ct);
            var ids = requests.Select(r => r.Id).ToHashSet();
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAsync(o => o.PurchaseRequestId.HasValue && ids.Contains(o.PurchaseRequestId.Value) &&
                (o.Status == PurchaseOrderStatus.TedarikciyeGonderildi || o.Status == PurchaseOrderStatus.KismiTeslim),
                q => q.OrderByDescending(o => o.OrderDate), ct, o => o.Supplier);
            var rows = orders.Take(50).Select(o => new AssistantResultRow(o.OrderNumber, $"{o.Supplier.CompanyName}; {o.Status}", Amount: o.TotalAmount, Date: o.OrderDate)).ToList();
            return Result($"Açık/kısmi teslim sipariş sayısı: {orders.Count}; tutar: {orders.Sum(o => o.TotalAmount):N2} TL.", rows);
        });

        Add<MonthYearParameters>("procurement.supplier_totals", AssistantFunctionCategory.Procurement, "Seçilen ayın tedarikçi bazında sipariş toplamlarını verir.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var (start, end) = MonthRange(year, month);
            var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(r => r.ProjectId == projectId, ct);
            var ids = requests.Select(r => r.Id).ToHashSet();
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAsync(o => o.PurchaseRequestId.HasValue && ids.Contains(o.PurchaseRequestId.Value) && o.OrderDate >= start && o.OrderDate < end, null, ct, o => o.Supplier);
            var rows = orders.GroupBy(o => o.Supplier.CompanyName).OrderByDescending(g => g.Sum(o => o.TotalAmount)).Take(50)
                .Select(g => new AssistantResultRow(g.Key, "Sipariş toplamı", Count: g.Count(), Amount: g.Sum(o => o.TotalAmount))).ToList();
            return Result($"{month:D2}/{year} tedarikçi sipariş toplamı {orders.Sum(o => o.TotalAmount):N2} TL.", rows);
        });

        Add<EmptyParameters>("procurement.recent_received", AssistantFunctionCategory.Procurement, "Son teslim alınan siparişleri tarih ve tutar bilgisiyle listeler.", "{}", async (projectId, _, ct) =>
        {
            var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(r => r.ProjectId == projectId, ct);
            var ids = requests.Select(r => r.Id).ToHashSet();
            var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAsync(o => o.PurchaseRequestId.HasValue && ids.Contains(o.PurchaseRequestId.Value) && o.Status == PurchaseOrderStatus.Tamamlandi,
                q => q.OrderByDescending(o => o.OrderDate), ct, o => o.Supplier);
            var rows = orders.Take(50).Select(o => new AssistantResultRow(o.OrderNumber, o.Supplier.CompanyName, Amount: o.TotalAmount, Date: o.OrderDate)).ToList();
            return Result($"Teslim alınan son siparişlerden {rows.Count} kayıt listelendi.", rows);
        });

        Add<EmptyParameters>("subcontractors.contract_list", AssistantFunctionCategory.Subcontractors, "Şantiye sözleşmelerini taşeron adı ve toplam bedeliyle listeler.", "{}", async (projectId, _, ct) =>
        {
            var contracts = await _unitOfWork.Repository<Contract>().GetAsync(c => c.ProjectId == projectId, q => q.OrderBy(c => c.ContractNumber), ct, c => c.Subcontractor);
            var rows = contracts.Take(50).Select(c => new AssistantResultRow(c.ContractNumber, $"{c.Title}; {c.Subcontractor.CompanyName}; {c.Status}", Amount: c.TotalAmount, Date: c.StartDate)).ToList();
            return Result($"Şantiyede {contracts.Count} sözleşme var; toplam bedel {contracts.Sum(c => c.TotalAmount):N2} TL.", rows);
        });

        Add<EmptyParameters>("subcontractors.payment_totals", AssistantFunctionCategory.Subcontractors, "Taşeron bazında hak edilen, ödenen ve kalan hakediş tutarlarını hesaplar.", "{}", async (projectId, _, ct) =>
        {
            var contracts = await _unitOfWork.Repository<Contract>().GetAsync(c => c.ProjectId == projectId, null, ct, c => c.Subcontractor);
            var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(p => p.ProjectId == projectId, null, ct, p => p.Subcontractor);
            var rows = contracts.GroupBy(c => c.Subcontractor.CompanyName).Take(50).Select(g =>
            {
                var due = payments.Where(p => p.Subcontractor.CompanyName == g.Key && p.Status is ProgressPaymentStatus.Incelemede or ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi).Sum(p => p.GrossAmount);
                var paid = payments.Where(p => p.Subcontractor.CompanyName == g.Key && p.Status == ProgressPaymentStatus.Odendi).Sum(p => p.NetAmount);
                return new AssistantResultRow(g.Key, $"Hak edilen: {due:N2} TL; kalan sözleşme bedeli: {Math.Max(0, g.Sum(c => c.TotalAmount) - due):N2} TL; ödenen: {paid:N2} TL", Amount: due);
            }).ToList();
            return Result("Taşeron hakediş ve sözleşme bakiyeleri hesaplandı.", rows);
        });

        Add<EmptyParameters>("subcontractors.pending_payments", AssistantFunctionCategory.Subcontractors, "İncelemede olan, onay bekleyen taşeron hakedişlerini listeler.", "{}", async (projectId, _, ct) =>
        {
            var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(p => p.ProjectId == projectId && p.Status == ProgressPaymentStatus.Incelemede,
                q => q.OrderBy(p => p.CreatedAt), ct, p => p.Subcontractor, p => p.Contract);
            var rows = payments.Take(50).Select(p => new AssistantResultRow(p.Subcontractor.CompanyName,
                $"Sözleşme: {p.Contract.ContractNumber}; hakediş no: {p.PaymentNumber}; durum: {p.Status}", Amount: p.GrossAmount, Date: p.CreatedAt)).ToList();
            return Result($"Onay bekleyen hakediş sayısı: {payments.Count}; brüt toplam {payments.Sum(p => p.GrossAmount):N2} TL.", rows);
        });

        Add<EmptyParameters>("subcontractors.contract_progress", AssistantFunctionCategory.Subcontractors, "Sözleşme bazında hakedişlerin sözleşme bedeline oranını hesaplar.", "{}", async (projectId, _, ct) =>
        {
            var contracts = await _unitOfWork.Repository<Contract>().GetAsync(c => c.ProjectId == projectId, null, ct, c => c.Subcontractor);
            var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(p => p.ProjectId == projectId, ct);
            var rows = contracts.Take(50).Select(c =>
            {
                decimal billed = payments.Where(p => p.ContractId == c.Id && (p.Status == ProgressPaymentStatus.Onaylandi || p.Status == ProgressPaymentStatus.Odendi)).Sum(p => p.GrossAmount);
                decimal percent = c.TotalAmount == 0 ? 0 : Math.Min(100m, billed / c.TotalAmount * 100m);
                return new AssistantResultRow(c.ContractNumber, c.Subcontractor.CompanyName, Amount: billed, Percent: percent);
            }).ToList();
            return Result($"{rows.Count} sözleşmenin hakediş ilerlemesi hesaplandı.", rows);
        });

        Add<AllProjectsParameters>("sites.comparison", AssistantFunctionCategory.SiteAndReports, "Şantiyeleri personel, görev ilerlemesi ve bütçe kullanımı açısından karşılaştırır.", "{allProjects?: boolean}", async (projectId, p, ct) =>
        {
            var projects = await _unitOfWork.Repository<Project>().GetAsync(p.AllProjects ? null : x => x.Id == projectId, q => q.OrderBy(x => x.Name), ct);
            var rows = new List<AssistantResultRow>();
            foreach (var project in projects.Take(50))
            {
                var staff = await _unitOfWork.Repository<Employee>().CountAsync(e => e.ProjectId == project.Id && e.IsActive && !e.TerminationDate.HasValue, ct);
                var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(t => t.ProjectId == project.Id && t.ParentId == null, ct);
                var expenses = await _unitOfWork.Repository<Expense>().GetAsync(e => e.ProjectId == project.Id, ct);
                decimal progress = tasks.Count == 0 ? 0 : tasks.Average(t => (decimal)t.ProgressPercentage);
                decimal spent = expenses.Sum(e => e.Amount);
                rows.Add(new AssistantResultRow(project.Name, $"Aktif personel: {staff}; bütçe: {project.Budget:N2} TL; harcama: {spent:N2} TL", Count: staff, Amount: project.Budget, Percent: progress));
            }
            return Result($"{rows.Count} şantiye için personel, ortalama görev ilerlemesi (%) ve bütçe karşılaştırması hazırlandı.", rows);
        });

        Add<EmptyParameters>("reports.recent_summary", AssistantFunctionCategory.SiteAndReports, "Son günlük raporları tarih, hava durumu ve işçi sayısıyla özetler.", "{}", async (projectId, _, ct) =>
        {
            var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(r => r.ProjectId == projectId,
                q => q.OrderByDescending(r => r.ReportDate), ct);
            var rows = reports.Take(10).Select(r => new AssistantResultRow(r.ReportDate.ToString("dd.MM.yyyy"),
                RedactReportText($"Hava: {r.WeatherCondition}; sahadaki çalışan: {r.TotalWorkersCount}; çalışma özeti: {r.WorkDoneSummary}"), Count: r.TotalWorkersCount, Date: r.ReportDate)).ToList();
            return Result($"Son {rows.Count} günlük rapor özetlendi.", rows);
        });

        Add<EmptyParameters>("reports.issues_and_blockers", AssistantFunctionCategory.SiteAndReports, "Günlük raporlarda kayıtlı sorun ve engelleri listeler.", "{}", async (projectId, _, ct) =>
        {
            var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(r => r.ProjectId == projectId && r.IssuesAndBlockers != null && r.IssuesAndBlockers != string.Empty,
                q => q.OrderByDescending(r => r.ReportDate), ct);
            var rows = reports.Take(50).Select(r => new AssistantResultRow(r.ReportDate.ToString("dd.MM.yyyy"), RedactReportText(r.IssuesAndBlockers), Date: r.ReportDate)).ToList();
            return Result($"Sorun veya engel bildirimi içeren rapor sayısı: {reports.Count}.", rows);
        });

        Add<DateParameters>("reports.by_date", AssistantFunctionCategory.SiteAndReports, "Belirli günün günlük raporundaki çalışma, hava ve engel özetini döner.", "{date: string (yyyy-MM-dd)}", async (projectId, p, ct) =>
        {
            DateTime date = ValidateDate(p.Date ?? throw Invalid("Rapor tarihi gereklidir."), "Rapor tarihi");
            DateTime nextDate = date.AddDays(1);
            var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(r => r.ProjectId == projectId && r.ReportDate >= date && r.ReportDate < nextDate, null, ct);
            var rows = reports.Take(50).Select(r => new AssistantResultRow(date.ToString("dd.MM.yyyy"),
                RedactReportText($"Hava: {r.WeatherCondition}; çalışan: {r.TotalWorkersCount}; çalışma: {r.WorkDoneSummary}; engel: {r.IssuesAndBlockers}"), Count: r.TotalWorkersCount, Date: date)).ToList();
            return Result($"{date:dd.MM.yyyy} tarihli rapor sayısı: {reports.Count}.", rows);
        });

        Add<MonthYearParameters>("reports.rainy_days", AssistantFunctionCategory.SiteAndReports, "Seçilen aydaki yağışlı rapor günlerinin sayısını listeler.", "{month?: integer 1-12, year?: integer 2000-2100}", async (projectId, p, ct) =>
        {
            var (year, month) = ValidateMonthYear(p.Year, p.Month);
            var (start, end) = MonthRange(year, month);
            var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(r => r.ProjectId == projectId && r.ReportDate >= start && r.ReportDate < end, ct);
            var rainyDays = reports.Where(r => ContainsAny(r.WeatherCondition, "yağmur", "yağış", "sağanak", "rain", "fırtına"))
                .GroupBy(r => r.ReportDate.Date).OrderBy(g => g.Key).ToList();
            var rows = rainyDays.Take(50).Select(g => new AssistantResultRow(
                RedactReportText(string.Join(", ", g.Select(r => r.WeatherCondition).Distinct())), Date: g.Key)).ToList();
            return Result($"{month:D2}/{year} döneminde {rainyDays.Count} yağışlı/hava etkili rapor günü var.", rows);
        });

        if (functions.Count != 35) throw new InvalidOperationException($"AI sorgu fonksiyonu sayısı 35 olmalı; bulunan: {functions.Count}.");
        return functions.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<List<(Material Material, Warehouse Warehouse, decimal Balance)>> GetStockBalancesAsync(int projectId, CancellationToken cancellationToken)
    {
        var warehouses = await _unitOfWork.Repository<Warehouse>().GetAsync(w => w.ProjectId == projectId || w.ProjectId == null, cancellationToken);
        var materials = await _unitOfWork.Repository<Material>().GetAllAsync(cancellationToken);
        var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(m => m.ProjectId == projectId, cancellationToken);
        var balancesByStock = new Dictionary<(int MaterialId, int WarehouseId), decimal>();
        foreach (var movement in movements)
        {
            var sourceKey = (movement.MaterialId, movement.WarehouseId);
            balancesByStock[sourceKey] = balancesByStock.GetValueOrDefault(sourceKey) + (movement.MovementType switch
            {
                StockMovementType.Giris or StockMovementType.Iade => movement.Quantity,
                StockMovementType.Cikis or StockMovementType.Transfer => -movement.Quantity,
                _ => 0m
            });
            if (movement.MovementType == StockMovementType.Transfer && movement.DestinationWarehouseId is int destinationId)
            {
                var destinationKey = (movement.MaterialId, destinationId);
                balancesByStock[destinationKey] = balancesByStock.GetValueOrDefault(destinationKey) + movement.Quantity;
            }
        }

        return warehouses.SelectMany(warehouse => materials.Select(material =>
            (material, warehouse, balancesByStock.GetValueOrDefault((material.Id, warehouse.Id))))).ToList();
    }

    private static AssistantQueryResult<AssistantResultRow> Result(string summary, IReadOnlyList<AssistantResultRow> rows) =>
        new(summary, rows.Take(50).ToList());

    private static string? RedactReportText(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        string redacted = IdentityRegex.Replace(PhoneRegex.Replace(value, "[kişisel veri]"), "[kişisel veri]");
        redacted = IbanRegex.Replace(redacted, "[kişisel veri]");
        return AddressRegex.Replace(redacted, "[adres]");
    }

    private static DateTime ValidateDate(DateTime date, string label)
    {
        if (date.Year < 2000 || date.Date > DateTime.Today) throw Invalid($"{label}, 01.01.2000 ile bugün arasında olmalıdır.");
        return date.Date;
    }

    private static (DateTime Start, DateTime End) ValidateDateRange(DateTime? startDate, DateTime? endDate)
    {
        if (!startDate.HasValue || !endDate.HasValue) throw Invalid("Başlangıç ve bitiş tarihlerini belirtiniz.");
        DateTime start = ValidateDate(startDate.Value, "Başlangıç tarihi");
        DateTime end = ValidateDate(endDate.Value, "Bitiş tarihi");
        if (end < start) throw Invalid("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        if ((end - start).TotalDays > 366) throw Invalid("Tarih aralığı en fazla 366 gün olabilir.");
        return (start, end);
    }

    private static (int Year, int Month) ValidateMonthYear(int? year, int? month)
    {
        int targetYear = year ?? DateTime.Today.Year;
        int targetMonth = month ?? DateTime.Today.Month;
        if (targetMonth is < 1 or > 12) throw Invalid("Ay 1 ile 12 arasında olmalıdır.");
        if (targetYear is < 2000 or > 2100) throw Invalid("Yıl 2000 ile 2100 arasında olmalıdır.");
        if (new DateTime(targetYear, targetMonth, 1) > DateTime.Today.AddMonths(1)) throw Invalid("Gelecekteki dönem sorgulanamaz.");
        return (targetYear, targetMonth);
    }

    private static (DateTime Start, DateTime End) MonthRange(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        return (start, start.AddMonths(1));
    }

    private static string RequireText(string? value, string label, int maxLength)
    {
        string? text = ValidateOptionalText(value, label, maxLength);
        if (text == null || text.Length < 2) throw Invalid($"{label} en az 2 karakter olmalıdır.");
        if (text.Any(char.IsControl)) throw Invalid($"{label} geçersiz karakter içeriyor.");
        return text;
    }

    private static string? ValidateOptionalText(string? value, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string text = value.Trim();
        if (text.Length > maxLength) throw Invalid($"{label} en fazla {maxLength} karakter olabilir.");
        if (text.Any(char.IsControl)) throw Invalid($"{label} geçersiz karakter içeriyor.");
        return text;
    }

    private static string AttendanceName(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Geldi => "Geldi",
        AttendanceStatus.Gelmedi => "Gelmedi",
        AttendanceStatus.YillikIzin or AttendanceStatus.Izinli => "İzinli",
        AttendanceStatus.Raporlu => "Raporlu",
        AttendanceStatus.Mazeretli => "Mazeretli",
        AttendanceStatus.YarimGun => "Yarım gün",
        AttendanceStatus.HaftaTatili => "Hafta tatili",
        AttendanceStatus.ResmiTatil => "Resmî tatil",
        _ => "Diğer"
    };

    private static bool ContainsAny(string value, params string[] terms) => terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
    private static AssistantFunctionValidationException Invalid(string message) => new(message);

    private sealed class RegisteredFunction<TParameters> : IAssistantFunction where TParameters : class, new()
    {
        private readonly Func<int, TParameters, CancellationToken, Task<AssistantQueryResult<AssistantResultRow>>> _query;

        public RegisteredFunction(string name, AssistantFunctionCategory category, string description, string parametersSchema,
            Func<int, TParameters, CancellationToken, Task<AssistantQueryResult<AssistantResultRow>>> query)
        {
            Name = name;
            Category = category;
            Description = description;
            ParametersSchema = parametersSchema;
            _query = query;
        }

        public string Name { get; }
        public AssistantFunctionCategory Category { get; }
        public string Description { get; }
        public string ParametersSchema { get; }

        public async Task<object> ExecuteAsync(int projectId, JsonElement parameters, CancellationToken cancellationToken = default)
        {
            TParameters parsed;
            try
            {
                parsed = parameters.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                    ? new TParameters()
                    : parameters.Deserialize<TParameters>(JsonOptions) ?? throw Invalid("Fonksiyon parametreleri okunamadı.");
            }
            catch (JsonException)
            {
                throw Invalid("Fonksiyon parametrelerinin biçimi geçersiz. Tarihleri YYYY-MM-DD, ay ve yılı sayı olarak gönderiniz.");
            }
            var result = await _query(projectId, parsed, cancellationToken);
            var rows = result.Rows.Take(50).Select(row => row with
            {
                Name = RedactReportText(row.Name),
                Detail = RedactReportText(row.Detail)
            }).ToList();
            return new AssistantQueryResult<AssistantResultRow>(RedactReportText(result.Summary) ?? string.Empty, rows);
        }
    }

    private sealed class EmptyParameters { public EmptyParameters() { } }
    private sealed class DateParameters { public DateParameters() { } public DateTime? Date { get; set; } }
    private sealed class DateRangeParameters { public DateRangeParameters() { } public DateTime? StartDate { get; set; } public DateTime? EndDate { get; set; } }
    private sealed class MonthYearParameters { public MonthYearParameters() { } public int? Month { get; set; } public int? Year { get; set; } }
    private sealed class MonthYearTitleParameters { public MonthYearTitleParameters() { } public int? Month { get; set; } public int? Year { get; set; } public string? Title { get; set; } }
    private sealed class SubcontractorNameParameters { public SubcontractorNameParameters() { } public string? SubcontractorName { get; set; } }
    private sealed class NameParameters { public NameParameters() { } public string? Name { get; set; } }
    private sealed class MaterialNameParameters { public MaterialNameParameters() { } public string? MaterialName { get; set; } }
    private sealed class AllProjectsParameters { public AllProjectsParameters() { } public bool AllProjects { get; set; } }
}
