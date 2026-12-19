namespace SantiyeYS.Business.Validators;

/// <summary>
/// 10 haneli Türkiye Vergi Kimlik Numarası (VKN) resmi doğrulama algoritması.
/// </summary>
public static class TurkishTaxNumberValidator
{
    /// <summary>
    /// Verilen vergi kimlik numarasının 10 hane ve resmi sağlama algoritmasına uygun olup olmadığını kontrol eder.
    /// </summary>
    public static bool IsValid(string? taxNumber)
    {
        if (string.IsNullOrWhiteSpace(taxNumber))
        {
            return false;
        }

        string trimmed = taxNumber.Trim();
        if (trimmed.Length != 10)
        {
            return false;
        }

        int[] digits = new int[10];
        for (int i = 0; i < 10; i++)
        {
            if (!char.IsDigit(trimmed[i]))
            {
                return false;
            }
            digits[i] = trimmed[i] - '0';
        }

        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int tmp = (digits[i] + (9 - i)) % 10;
            int pow = (1 << (9 - i)) % 9;
            sum += tmp == 9 ? 9 : (tmp * pow) % 9;
        }

        int checkDigit = (10 - (sum % 10)) % 10;
        return digits[9] == checkDigit;
    }
}
